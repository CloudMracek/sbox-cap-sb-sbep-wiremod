using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

public static partial class util
{
	/// <summary>util.QuickTrace(origin, dir, filter): util.TraceLine from origin to origin + dir.</summary>
	public static TraceRes QuickTrace( Vec3 origin, Vec3 dir, IEnumerable<Entity?>? filter = null )
	{
		var t = new Trace { start = origin, endpos = origin + dir };
		if ( filter != null ) t.filter = filter.Where( e => e != null ).Select( e => e! ).ToList();
		return TraceLine( t );
	}

	/// <summary>util.Effect(name, effectdata, allowOverride, ignorePredictionOrRecipientFilter): the two flags change nothing here.</summary>
	public static void Effect( string name, EffectData d, bool allowOverride, bool ignorePrediction ) => Effect( name, d );

	/// <summary>util.tobool(value) of the stargate lib (the same truth table as the Gmod.tobool of the shim).</summary>
	public static bool tobool( object? v ) => Gmod.tobool( v );
}

public static partial class Gmod
{
	// enums of GMod the scripts name
	public const int MOVETYPE_WALK = 2, MOVETYPE_NOCLIP = 8, MOVETYPE_VPHYSICS = 6;
	public const int SOLID_VPHYSICS = 6, RENDERMODE_TRANSALPHA = 4, SIMPLE_USE = 3, COLLISION_GROUP_PROJECTILE = 13;
}

/// <summary>game.SinglePlayer(): the engine layer knows; a dedicated or multiplayer world answers false.</summary>
public static partial class game
{
	public static bool SinglePlayer() => GmodWorld.Current.IsSinglePlayer?.Invoke() ?? false;
}

/// <summary>concommand.Add(name, fn): the console commands scripts register; the engine layer runs them with <see cref="GmodWorld.RunConCommand"/>.</summary>
public static class concommand
{
	public static void Add( string name, Action<Entity, string, string[]> fn ) => GmodWorld.Current.ConCommands[name] = fn;
}

public sealed partial class GmodWorld
{
	/// <summary>concommand.Add registrations: (player, command, args).</summary>
	public readonly Dictionary<string, Action<Entity, string, string[]>> ConCommands = new();

	/// <summary>A player ran a console command (ply:ConCommand): the registered function gets (ply, cmd, args). False when nobody listens.</summary>
	public bool RunConCommand( Entity ply, string cmd, params string[] args )
	{
		if ( !ConCommands.TryGetValue( cmd, out var fn ) ) return false;
		Enter();
		fn( ply, cmd, args );
		return true;
	}

	/// <summary>The one GmodWorld of a WireWorld (made on first use and kept in its Globals).</summary>
	public static GmodWorld For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( HookKey, out var g ) ) return (GmodWorld)g;
		var world = new GmodWorld( w );
		w.Globals[HookKey] = world;
		return world;
	}

	/// <summary>Model radius for the touch test of a trigger entity (Entity:SetTrigger): the engine layer answers from the model bounds.</summary>
	public Func<Entity, double?>? ModelRadius;
	/// <summary>
	/// The radius of the touch test when the engine layer knows no model bounds: 0, nothing touches. GAP: the real trigger is the vphysics
	/// shape of the model (SOLID_VPHYSICS + SetTrigger), a hollow tube for a ring, which a sphere cannot stand for (a player standing in
	/// the ring would count as touched). The engine layer answers with <see cref="TouchProbe"/> / <see cref="ModelRadius"/> when it can.
	/// </summary>
	public double DefaultTouchRadius = 0;
	/// <summary>game.SinglePlayer().</summary>
	public Func<bool>? IsSinglePlayer;
	/// <summary>StarGate.IsIrisClosed: gate:IsBlocked(true) for gates that have it (the engine layer knows the iris); null for entities without.</summary>
	public Func<Entity, bool?>? IsBlocked;

	/// <summary>The classes the engine has as entities (info_target, env_laser) made by ents.Create.</summary>
	void RegisterBuiltins()
	{
		Register( "info_target", () => new InfoTarget() );
		Register( "env_laser", () => new EnvLaser() );
		TouchProbe ??= DefaultTouchProbe;
	}

	/// <summary>The touching entities of a trigger: everything whose origin is within the model radius, the entities with a NoCollide to it excepted.</summary>
	IEnumerable<Entity> DefaultTouchProbe( Entity self )
	{
		var r = ModelRadius?.Invoke( self ) ?? DefaultTouchRadius;
		if ( r <= 0 ) yield break;
		foreach ( var e in ents.FindInSphere( self.GetPos(), r ) )
			if ( e != self && !IsNoCollide( self, e ) ) yield return e;
	}
}

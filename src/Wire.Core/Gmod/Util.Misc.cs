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
	public static void Effect( string name, EffectData d, bool allowOverride ) => Effect( name, d );
	public static void Effect( string name, EffectData d, bool allowOverride, bool ignorePrediction ) => Effect( name, d );

	/// <summary>util.tobool(value) of the stargate lib (the same truth table as the Gmod.tobool of the shim).</summary>
	public static bool tobool( object? v ) => Gmod.tobool( v );
}

/// <summary>concommand.Add(name, fn): the console commands scripts register; the engine layer runs them with <see cref="GmodWorld.RunConCommand"/>.</summary>
public static class concommand
{
	public static void Add( string name, Action<Entity, string, string[]> fn )
	{
		var w = GmodWorld.Current;
		w.ConCommands[name] = fn;
		if ( w.IsClient ) w.ClientConCommands.Add( name );
	}
}

public sealed partial class GmodWorld
{
	/// <summary>concommand.Add registrations: (player, command, args).</summary>
	public readonly Dictionary<string, Action<Entity, string, string[]>> ConCommands = new();

	/// <summary>The commands a CLIENT block registered (concommand.Add after the world became a client): they run on the client.</summary>
	public readonly HashSet<string> ClientConCommands = new();
	/// <summary>A client world's console command for the server (cmd, args): the engine layer sends it and runs it there as the player.</summary>
	public Action<string, string[]>? ForwardConCommand;

	/// <summary>The console's split of a command line: whitespace separates, a "quoted" part is one argument without its quotes.</summary>
	public static List<string> SplitCommand( string line )
	{
		var parts = new List<string>();
		var i = 0;
		while ( i < line.Length )
		{
			if ( char.IsWhiteSpace( line[i] ) ) { i++; continue; }
			if ( line[i] == '"' )
			{
				var end = line.IndexOf( '"', i + 1 );
				if ( end < 0 ) end = line.Length;
				parts.Add( line.Substring( i + 1, end - i - 1 ) );
				i = end + 1;
				continue;
			}
			var j = i;
			while ( j < line.Length && !char.IsWhiteSpace( line[j] ) ) j++;
			parts.Add( line.Substring( i, j - i ) );
			i = j;
		}
		return parts;
	}

	/// <summary>A player ran a console command (ply:ConCommand): the registered function gets (ply, cmd, args). False when nobody listens.</summary>
	public bool RunConCommand( Entity ply, string cmd, params string[] args )
	{
		if ( !ConCommands.TryGetValue( cmd, out var fn ) ) return false;
		Enter();
		fn( ply, cmd, args );
		return true;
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
		Register( "env_fire", () => new EnvFire() );
		Register( "prop_physics", () => new PropPhysics() );
		Register( "info_particle_system", () => new InfoParticleSystem() );
		Register( "prop_dynamic_override", () => new PropDynamicOverride() );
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

using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Cap.Stargate;

/// <summary>
/// The engine glue of the iris entities (stargate_iris, goauld_iris; <see cref="CapKind.Iris"/> devices). They are engine entities that the
/// translated gates find with <c>ents.FindInSphere(pos, 10)</c> and <c>e.IsIris</c> (<see cref="Wire.Gmod.Entity.IsIris"/>, answered by
/// <see cref="Wire.Cap.Weapons.SwepHost"/> through <see cref="Wire.Gmod.GmodWorld.StargateOf"/>). This host runs what the iris entity does by
/// itself every tick: IrisProtection every 15 s and the touch of ENT:Touch for 0.1 s after the iris closed.
/// </summary>
public sealed class IrisHost
{
	const string Key = "cap.iris.host";
	readonly WireWorld world;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, double> next = new();

	IrisHost( WireWorld w )
	{
		world = w;
		Wire.Cap.Iris.StargateIris.Register( Wire.Gmod.GmodWorld.For( w ) ); // scripted_ents.Register of entities/stargate_iris
		w.AddThinkHook( Key, Tick );
	}

	public static IrisHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (IrisHost)h;
		var host = new IrisHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.Kind == CapKind.Iris;
	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d ) { devices.Remove( d ); next.Remove( d ); }

	/// <summary>The iris hit effect (stargate_iris ENT:HitIris): the hit sound and effect of the iris that is up.</summary>
	public void Hit( CapEntityDevice iris )
	{
		if ( iris.ActiveFlag ) CapFxBus.For( world ).Raise( iris, "iris_hit", default );
	}

	/// <summary>True when an iris_computer governs the iris (stargate_iris ENT:IsComputer): one locked to that iris, or an unlocked one (LockedIris == itself) within 1000 units.</summary>
	bool IsComputer( CapEntityDevice iris )
	{
		if ( iris.GameEntity is not { IsValid: true } e ) return false;
		var gw = Wire.Gmod.GmodWorld.For( world );
		var ie = gw.Wrap( e );
		foreach ( var v in Wire.Cap.Weapons.SwepHost.For( world ).Computers )
		{
			if ( !v.IsValid() ) continue;
			if ( v.LockedIris == ie ) return true;
			else if ( v.LockedIris == v && ( e.GetPos() - v.GetPos() ).Length <= 1000 ) return true;
		}
		return false;
	}

	void Tick()
	{
		if ( !Live ) return;
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in devices.ToArray() )
		{
			// stargate_iris:IrisProtection: every 15 s an activated iris that no computer controls opens by itself
			if ( !next.TryGetValue( d, out var at ) ) next[d] = at = world.CurTime + 15;
			if ( world.CurTime >= at )
			{
				next[d] = world.CurTime + 15;
				if ( d.ActiveFlag && !IsComputer( d ) ) d.IrisEntityToggle();
			}
			// ENT:Touch: for 0.1 s after closing, whatever is stuck in the iris takes damage down to 1 hp, then 10 more
			if ( d.ActiveFlag && world.CurTime - d.IrisClosedAt <= 0.1 && d.GameEntity is { IsValid: true } ge )
				foreach ( var b in world.GameOrEmpty.FindInSphere( ge.GetPos(), 60 ) )
				{
					if ( !b.IsValid || b.IsWorld() ) continue;
					if ( b is IGamePlayer p && p.Alive() ) p.Kill();
					else if ( b.IsNPC() && b.Health() > 0 ) b.TakeDamage( Math.Max( 1000, b.Health() * 2 ), null, null );
				}
		}
	}
}

using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Cap.Transport;

/// <summary>
/// Runs <see cref="AtlNetwork"/> (atlantis_transporter) and <see cref="AsgardTransporter"/> (transporter) for the entities of a world
/// through <see cref="IGameWorld"/>: finds bodies in the cabin or sphere, moves them when the sims say so, publishes the outputs.
/// </summary>
public sealed class TransportHost
{
	const string Key = "cap.transport.host";
	public readonly AtlNetwork Net = new();
	readonly WireWorld world;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, AtlNode> atl = new();
	readonly Dictionary<AtlNode, CapEntityDevice> owners = new();
	readonly Dictionary<CapEntityDevice, AsgardTransporter> asgard = new();
	readonly Dictionary<IGameEntity, TpBody> bodies = new();

	TransportHost( WireWorld w )
	{
		world = w;
		Net.FindBox = ( mn, mx ) => Bodies( world.GameOrEmpty.FindInBox( mn, mx ), null, 0, null );
		Net.Constrained = n => owners.TryGetValue( n, out var d ) && d.GameEntity is { } e && w.GameOrEmpty.GetAllConstrainedEntities( e ) is { } l ? l : Array.Empty<object>();
		w.AddThinkHook( Key, Tick );
	}

	public static TransportHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (TransportHost)h;
		var host = new TransportHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public static bool Handles( CapEntityDevice d ) => d.Kind == CapKind.AtlTransporter || d.ClassName == "transporter";

	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d ) { devices.Remove( d ); asgard.Remove( d ); if ( atl.Remove( d, out var n ) ) { owners.Remove( n ); Net.Remove( n ); } }
	public AtlNode? NodeOf( CapEntityDevice d ) { Sync(); return atl.TryGetValue( d, out var n ) ? n : null; }
	public AsgardTransporter? AsgardOf( CapEntityDevice d ) { Sync(); return asgard.TryGetValue( d, out var a ) ? a : null; }

	public bool AtlTeleport( CapEntityDevice d )
	{
		var n = NodeOf( d );
		if ( n == null ) return false;
		Net.Now = world.CurTime;
		var ok = n.Teleport();
		if ( ok && n.Target != null && owners.TryGetValue( n.Target, out var td ) ) { CapFxBus.For( world ).Raise( d, "atl_start", n.Pos ); CapFxBus.For( world ).Raise( td, "atl_start", n.Target.Pos ); }
		Publish();
		return ok;
	}

	/// <summary>Wire inputs of both transporters; true when the name was one of theirs.</summary>
	public bool Input( CapEntityDevice d, string name, object value )
	{
		double v = value is double x ? x : 0;
		if ( d.Kind == CapKind.AtlTransporter )
		{
			var n = NodeOf( d );
			if ( n == null ) return false;
			switch ( name )
			{
				case "Teleport": if ( v > 0 ) AtlTeleport( d ); return true;
				case "Destination": d.AtlDest = value as string ?? ""; n.Destination = d.AtlDest; return true;
				case "Group": d.AtlGroupValue = value as string ?? ""; n.SetGroup( d.AtlGroupValue ); return true;
				case "Toggle Doors": if ( v > 0 ) { n.ToggleDoors(); Publish(); } return true;
				case "Lock Doors": n.DoorsLocked = v > 0; if ( n.DoorsLocked ) n.DoorsOpen = false; Publish(); return true;
				case "Lock Console": n.ConsoleLocked = v > 0; return true;
				case "Should be closed": n.OnlyClosed = v > 0; return true;
				case "Disable auto-open": n.NoAutoOpen = v > 0; return true;
				case "Disable auto-close": n.NoAutoClose = v > 0; return true;
			}
			return false;
		}
		var a = AsgardOf( d );
		if ( a == null ) return false;
		switch ( name )
		{
			case "Origin": if ( value is Vec3 o ) a.Origin = o; return true;
			case "Dest": if ( value is Vec3 t ) a.Destination = t; return true;
			case "Origin X": a.Origin = a.Origin with { X = v }; return true;
			case "Origin Y": a.Origin = a.Origin with { Y = v }; return true;
			case "Origin Z": a.Origin = a.Origin with { Z = v }; return true;
			case "Dest X": a.Destination = a.Destination with { X = v }; return true;
			case "Dest Y": a.Destination = a.Destination with { Y = v }; return true;
			case "Dest Z": a.Destination = a.Destination with { Z = v }; return true;
			case "Teleport Everything": a.TeleportEverything = v != 0; return true;
			case "Send": if ( v != 0 ) AsgardTeleport( d, a.Origin, a.Destination ); return true;
			case "Retrieve": if ( v != 0 ) AsgardTeleport( d, a.Destination, a.Origin ); return true;
		}
		return false;
	}

	public bool AsgardTeleport( CapEntityDevice d, Vec3 from, Vec3 to )
	{
		var a = AsgardOf( d );
		if ( a == null ) return false;
		var ok = a.Teleport( from, to, world.CurTime );
		if ( ok ) CapFxBus.For( world ).Raise( d, "asgard_tp", from, to );
		Publish();
		return ok;
	}

	void Tick()
	{
		if ( !Live ) return;
		Sync();
		Net.Update( world.CurTime );
		foreach ( var a in asgard.Values ) a.Update( world.CurTime );
		Apply();
		Publish();
	}

	void Sync()
	{
		if ( !Live ) return;
		Net.Now = world.CurTime;
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in new List<CapEntityDevice>( atl.Keys ) ) if ( !d.IsValid ) Untrack( d );
		foreach ( var d in devices )
		{
			if ( d.GameEntity is not { IsValid: true } e ) continue;
			if ( d.Kind == CapKind.AtlTransporter )
			{
				if ( !atl.TryGetValue( d, out var n ) )
				{
					n = Net.Add( e.GetPos(), e.GetAngles() );
					atl[d] = n; owners[n] = d;
					n.Group = d.AtlGroupValue.Length > 0 ? d.AtlGroupValue : n.Group;
				}
				if ( !n.Busy ) { n.Pos = e.GetPos(); n.Angles = e.GetAngles(); }
				if ( d.AtlNameValue != n.Name && !n.SetName( d.AtlNameValue ) ) d.AtlNameValue = n.Name;
				if ( d.AtlGroupValue.Length > 0 && d.AtlGroupValue != n.Group ) n.SetGroup( d.AtlGroupValue );
				n.Private = d.AtlPriv; n.Local = d.AtlLoc; n.Destination = d.AtlDest;
			}
			else if ( d.ClassName == "transporter" )
			{
				if ( !asgard.TryGetValue( d, out var a ) )
				{
					a = new AsgardTransporter { Owner = d.Ply };
					a.Find = ( c, r ) => Bodies( world.GameOrEmpty.FindInSphere( c, r ), c, r, d );
					a.InWorld = p => world.GameOrEmpty.IsInWorld( p );
					a.ConstrainedToSelf = () => d.GameEntity is { } self && world.GameOrEmpty.GetAllConstrainedEntities( self ) is { } l ? Handles( l ) : Array.Empty<object>();
					a.Jammers = ( c, r ) => Jammers();
					asgard[d] = a;
				}
				a.Pos = e.GetPos();
			}
		}
	}

	static IEnumerable<object> Handles( IReadOnlyList<IGameEntity> l ) { var r = new List<object>(); foreach ( var e in l ) r.Add( e ); return r; }

	IEnumerable<Jammer> Jammers()
	{
		foreach ( var d in devices )
			if ( d.Kind == CapKind.Jammer && d.GameEntity is { IsValid: true } e ) yield return new Jammer( e.GetPos(), d.JamRadius, d.ActiveFlag, d.JamImmune, d.Ply );
	}

	void Publish()
	{
		foreach ( var (d, n) in atl )
		{
			d.Busy = n.Busy; d.ActiveFlag = n.Wire_Active; d.OpenFlag = n.DoorsOpen;
			d.Teleports = n.Arrivals;
			if ( d.HasPort( "Active", true ) ) WireLib.TriggerOutput( d, "Active", n.Wire_Active ? 1.0 : 0.0 );
			if ( d.HasPort( "Doors Opened", true ) ) WireLib.TriggerOutput( d, "Doors Opened", n.DoorsOpen ? 1.0 : 0.0 );
		}
		foreach ( var (d, a) in asgard )
		{
			if ( d.HasPort( "Targets at Origin", true ) ) WireLib.TriggerOutput( d, "Targets at Origin", (double)a.TargetsAtOrigin );
			if ( d.HasPort( "Targets at Destination", true ) ) WireLib.TriggerOutput( d, "Targets at Destination", (double)a.TargetsAtDestination );
			if ( d.HasPort( "Teleport Distance", true ) ) WireLib.TriggerOutput( d, "Teleport Distance", (a.Origin - a.Destination).Length );
		}
	}

	IEnumerable<TpBody> Bodies( IReadOnlyList<IGameEntity> found, Vec3? center, double radius, CapEntityDevice? self )
	{
		var game = world.GameOrEmpty;
		var list = new List<TpBody>();
		foreach ( var e in found )
		{
			if ( !e.IsValid || e.IsWorld() ) continue;
			if ( center is { } c && (e.GetPos() - c).Length > radius ) continue;
			if ( self != null && ReferenceEquals( e, self.GameEntity ) ) continue;
			if ( !bodies.TryGetValue( e, out var b ) ) bodies[e] = b = new TpBody( e, e.GetPos() );
			b.Pos = e.GetPos(); b.Angles = e.GetAngles(); b.Class = e.ClassName; b.Model = e.GetModel() ?? "";
			b.IsPlayer = e.IsPlayer(); b.IsNpc = e.IsNPC(); b.Valid = true;
			b.HasPhysics = b.IsPlayer || e.GetPhysicsObject() is { IsValid: true };
			b.Parented = e.GetParent() != null;
			var con = game.GetAllConstrainedEntities( e );
			b.ConstrainedToWorld = con is { Count: > 1 } && ContainsWorld( con );
			b.Constrained = new List<TpBody>();
			if ( con != null ) foreach ( var o in con ) if ( o.IsValid && !ReferenceEquals( o, e ) && o.GetPhysicsObject() is { IsValid: true } ) b.Constrained.Add( BodyOf( o ) );
			b.Constrained.Add( b );
			list.Add( b );
		}
		return list;
	}

	TpBody BodyOf( IGameEntity e )
	{
		if ( !bodies.TryGetValue( e, out var b ) ) bodies[e] = b = new TpBody( e, e.GetPos() );
		b.Pos = e.GetPos(); b.Class = e.ClassName; b.Model = e.GetModel() ?? ""; b.HasPhysics = true; b.Valid = true;
		return b;
	}

	static bool ContainsWorld( IReadOnlyList<IGameEntity> l ) { foreach ( var e in l ) if ( e.IsWorld() ) return true; return false; }

	void Apply()
	{
		var moved = new List<TpBody>( Net.Moved );
		foreach ( var a in asgard.Values ) { moved.AddRange( a.Moved ); a.Moved.Clear(); }
		Net.Moved.Clear();
		foreach ( var b in moved )
		{
			if ( b.Handle is not IGameEntity e || !e.IsValid ) continue;
			e.SetPos( b.Pos );
			if ( b.IsPlayer ) e.GetPlayer()?.SetEyeAngles( new Ang( e.EyeAngles().P, b.Angles.Y, 0 ) );
			else e.SetAngles( b.Angles );
			if ( !b.IsPlayer && e.GetPhysicsObject() is { IsValid: true } ph ) ph.SetPos( b.Pos );
		}
		foreach ( var dead in new List<IGameEntity>( bodies.Keys ) ) if ( !dead.IsValid ) bodies.Remove( dead );
	}
}

using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Cap.Rings;

/// <summary>Runs <see cref="RingNetwork"/> for the ring_base_* and ring_panel_* devices of a world through <see cref="IGameWorld"/>.</summary>
public sealed class RingsHost
{
	const string Key = "cap.rings.host";
	public readonly RingNetwork Net = new();
	readonly WireWorld world;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, RingNode> nodes = new();
	readonly Dictionary<RingNode, CapEntityDevice> owners = new();
	readonly Dictionary<IGameEntity, RingBody> bodies = new();
	readonly Dictionary<IGameEntity, Vec3> before = new();
	string panelAddress = "";

	RingsHost( WireWorld w )
	{
		world = w;
		Net.Find = Find;
		Net.Floor = ( a, b ) => Trace( a, b );
		Net.Ceiling = ( a, b ) => Trace( a, b );
		Net.ConstrainedTo = n => owners.TryGetValue( n, out var d ) && d.GameEntity is { } e && w.GameOrEmpty.GetAllConstrainedEntities( e ) is { } l ? l : Array.Empty<object>();
		w.AddThinkHook( Key, Tick );
	}

	public static RingsHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (RingsHost)h;
		var host = new RingsHost( w );
		w.Globals[Key] = host;
		return host;
	}

	public bool Live => world.Game != null;
	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d ) { devices.Remove( d ); if ( nodes.Remove( d, out var n ) ) { owners.Remove( n ); Net.Remove( n ); } }
	public RingNode? NodeOf( CapEntityDevice d ) { Sync(); return nodes.TryGetValue( d, out var n ) ? n : null; }

	public bool Dial( CapEntityDevice d, string address )
	{
		var n = NodeOf( d );
		if ( n == null ) return false;
		Net.Now = world.CurTime;
		var ok = n.Dial( address );
		Publish();
		return ok;
	}

	/// <summary>The ring panel: nearest ring base within its range dials the address typed so far ("" dials the nearest ring).</summary>
	public bool PanelDial( CapEntityDevice panel, string address )
	{
		Sync();
		if ( panel.GameEntity is not { } e ) return false;
		RingNode? best = null; double bd = 1000;
		foreach (var (n, o) in owners)
		{
			if ( o.GameEntity is not { } re ) continue;
			var dist = (re.GetPos() - e.GetPos()).Length;
			if ( dist <= bd ) { bd = dist; best = n; }
		}
		if ( best == null || best.Busy ) return false;
		panelAddress = "";
		Net.Now = world.CurTime;
		var ok = best.Dial( address );
		Publish();
		return ok;
	}

	void Tick()
	{
		if ( !Live ) return;
		Sync();
		Net.Update( world.CurTime );
		Apply();
		Publish();
	}

	void Sync()
	{
		if ( !Live ) return;
		Net.Now = world.CurTime;
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in new List<CapEntityDevice>( nodes.Keys ) ) if ( !d.IsValid ) Untrack( d );
		foreach ( var d in devices )
		{
			if ( d.Kind != CapKind.Rings || d.GameEntity is not { IsValid: true } e ) continue;
			if ( !nodes.TryGetValue( d, out var n ))
			{
				n = Net.Add( d.ClassName, e.GetPos() );
				nodes[d] = n; owners[n] = d;
				if ( d.RingAddr.Length > 0 ) n.SetAddress( d.RingAddr );
			}
			if ( n.Phase == RingPhase.Idle ) { n.Pos = e.GetPos(); n.Up = e.GetUp(); }
			if ( d.RingAddr != (n.Address ?? "") ) { if ( !n.SetAddress( d.RingAddr ) ) d.RingAddr = n.Address ?? ""; }
		}
	}

	void Publish()
	{
		foreach ( var (d, n) in nodes )
		{
			d.Busy = n.Busy; d.ActiveFlag = n.Busy; d.Dialling = n.Phase == RingPhase.Idle ? "" : d.Dialling;
			d.Teleports = n.Dialled;
			if ( d.HasPort( "Usable", true ) ) WireLib.TriggerOutput( d, "Usable", n.WireUsable ? 1.0 : 0.0 );
			if ( d.HasPort( "Active", true ) ) WireLib.TriggerOutput( d, "Active", n.WireActive ? 1.0 : 0.0 );
		}
	}

	Vec3? Trace( Vec3 a, Vec3 b )
	{
		var r = world.GameOrEmpty.TraceLine( new TraceData { Start = a, EndPos = b } );
		return r.Hit ? r.HitPos : null;
	}

	IEnumerable<RingBody> Find( Vec3 center, double radius )
	{
		var game = world.GameOrEmpty;
		var list = new List<RingBody>();
		foreach ( var e in game.FindInSphere( center, radius ) )
		{
			if ( !e.IsValid || e.IsWorld() || (e.GetPos() - center).Length > radius ) continue;
			if ( !bodies.TryGetValue( e, out var b ) ) bodies[e] = b = new RingBody( e, e.GetPos() );
			b.Pos = e.GetPos(); b.Class = e.ClassName; b.IsPlayer = e.IsPlayer();
			b.HasPhysics = b.IsPlayer || e.GetPhysicsObject() is { IsValid: true };
			b.Parented = e.GetParent() != null;
			b.ConstrainedToWorld = game.GetAllConstrainedEntities( e ) is { } c && c.Count > 1 && Contains( c );
			before[e] = b.Pos;
			list.Add( b );
		}
		return list;
	}

	static bool Contains( IReadOnlyList<IGameEntity> l ) { foreach ( var e in l ) if ( e.IsWorld() ) return true; return false; }

	void Apply()
	{
		foreach ( var (e, old) in before )
		{
			if ( !e.IsValid || !bodies.TryGetValue( e, out var b ) || (b.Pos - old).Length < 0.01 ) continue;
			e.SetPos( b.Pos );
			if ( e.GetPhysicsObject() is { IsValid: true } ph ) ph.SetPos( b.Pos );
		}
		before.Clear();
		Net.Moved.Clear();
		foreach ( var dead in new List<IGameEntity>( bodies.Keys ) ) if ( !dead.IsValid ) bodies.Remove( dead );
	}
}

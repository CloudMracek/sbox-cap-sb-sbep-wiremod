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
	readonly Dictionary<CapEntityDevice, RingPanel> panels = new();
	readonly Dictionary<RingPanel, CapEntityDevice> panelOwners = new();
	/// <summary>The ring_panel_* devices and ring bases are looked up by the engine layer through these.</summary>
	public CapEntityDevice? OwnerOf( RingNode n ) => owners.TryGetValue( n, out var d ) ? d : null;

	RingsHost( WireWorld w )
	{
		world = w;
		Net.Find = Find;
		Net.Floor = ( a, b ) => Trace( a, b );
		Net.Ceiling = CeilingTrace;
		Net.Fx = ( n, name, a, b, f, id ) => { if ( owners.TryGetValue( n, out var d ) ) CapFxBus.For( w ).Raise( d, name, a, b, f, id ); };
		Net.PanelFx = ( p, name, f ) => { if ( panelOwners.TryGetValue( p, out var d ) ) CapFxBus.For( w ).Raise( d, name, default, default, f ); };
		Net.NodeId = b => b.Handle is IGameEntity e ? e.EntIndex : 0;
		Net.LaserTrace = ( from, to, n ) =>
		{
			var filter = new List<IGameEntity>();
			if ( owners.TryGetValue( n, out var d ) && d.GameEntity is { } ge ) filter.Add( ge );
			var r = w.GameOrEmpty.TraceLine( new TraceData { Start = from, EndPos = to, Filter = filter } );
			var end = r.Hit ? r.HitPos : to;
			return Wire.Cap.Shield.ShieldHost.For( w ).Intercept( from, end, 50, 0, out var at ) ? at : end;
		};
		Net.Blast = ( n, at, radius, dmg ) =>
		{
			if ( !owners.TryGetValue( n, out var d ) ) return;
			w.GameOrEmpty.BlastDamage( d.GameEntity, d.Ply, at, radius, dmg );
		};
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
	public void Untrack( CapEntityDevice d )
	{
		devices.Remove( d );
		if ( nodes.Remove( d, out var n ) ) { owners.Remove( n ); Net.Remove( n ); }
		if ( panels.Remove( d, out var p ) ) { panelOwners.Remove( p ); Net.Panels.Remove( p ); p.Removed = true; }
	}
	public RingPanel? PanelOf( CapEntityDevice d ) { Sync(); return panels.TryGetValue( d, out var p ) ? p : null; }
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

	/// <summary>ENT:Use of a ring panel; <paramref name="button"/> is the aimed button (null for none).</summary>
	public RingPanelUse PanelUse( CapEntityDevice panel, string? button )
	{
		var p = PanelOf( panel );
		if ( p == null ) return RingPanelUse.None;
		Net.Now = world.CurTime;
		var r = p.Use( button );
		Publish();
		return r;
	}

	/// <summary>The dial window of the panel (ring_panel "DoCallback" net message): the address typed in the window.</summary>
	public bool PanelDial( CapEntityDevice panel, string address )
	{
		var p = PanelOf( panel );
		if ( p == null ) return false;
		Net.Now = world.CurTime;
		p.RingBase ??= p.FindRing();
		var ok = p.DoCallback( address );
		Net.RaisePanel( p, "panel_snd", 3 );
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
		foreach ( var d in new List<CapEntityDevice>( panels.Keys ) ) if ( !d.IsValid ) Untrack( d );
		foreach ( var d in devices )
		{
			if ( d.Kind == CapKind.RingPanel && d.GameEntity is { IsValid: true } pe )
			{
				if ( !panels.TryGetValue( d, out var pn ) ) { pn = new RingPanel( Net, d.ClassName, pe.GetPos() ); panels[d] = pn; panelOwners[pn] = d; Net.Panels.Add( pn ); }
				pn.Pos = pe.GetPos();
				continue;
			}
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

	public void Flush() => Publish();

	void Publish()
	{
		foreach ( var (d, n) in nodes )
		{
			d.Busy = n.Busy; d.ActiveFlag = n.WireActive; d.Dialling = n.Phase == RingPhase.Idle ? "" : d.Dialling;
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

	/// <summary>ring_base DoRings trace: from 110 up to the wire range, players ignored; the result says whether the world was hit.</summary>
	RingHit CeilingTrace( Vec3 a, Vec3 b )
	{
		var filter = new List<IGameEntity>();
		foreach ( var p in world.GameOrEmpty.GetAllPlayers() ) filter.Add( p );
		var r = world.GameOrEmpty.TraceLine( new TraceData { Start = a, EndPos = b, Filter = filter } );
		return r.Hit ? new RingHit( r.HitPos, r.HitWorld ) : new RingHit( b, false );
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

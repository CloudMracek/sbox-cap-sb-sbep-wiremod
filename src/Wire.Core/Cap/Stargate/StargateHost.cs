using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Cap.Stargate;

/// <summary>
/// Runs <see cref="SgNetwork"/> for the stargate, DHD and iris devices of a <see cref="WireWorld"/>, through <see cref="IGameWorld"/>:
/// entity poses come from the game, bodies near an event horizon are found with FindInSphere and a teleport is written back
/// with SetPos / SetAngles / SetVelocity. Without a game world nothing is simulated and the devices keep their stand-in state.
/// </summary>
public sealed class StargateHost
{
	const string Key = "cap.stargate.host";
	public readonly SgNetwork Net = new();
	readonly WireWorld world;
	readonly List<CapEntityDevice> devices = new();
	readonly Dictionary<CapEntityDevice, SgGate> gates = new();
	readonly Dictionary<CapEntityDevice, SgDhd> dhds = new();
	readonly Dictionary<IGameEntity, SgBody> bodies = new();
	readonly Dictionary<IGameEntity, (Vec3 Pos, Ang Ang, bool Alive, bool Dissolved)> before = new();

	StargateHost( WireWorld w )
	{
		world = w;
		Net.Bodies = FindBodies;
		Net.OnFx = ( g, name, f, id ) =>
		{
			foreach ( var (d, sg) in gates ) if ( ReferenceEquals( sg, g ) ) { CapFxBus.For( world ).Raise( d, name, default, default, f, id ); break; }
		};
		w.AddThinkHook( Key, Tick );
	}

	public static StargateHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (StargateHost)h;
		var host = new StargateHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>True while a game world is attached: the simulation owns the device state.</summary>
	public bool Live => world.Game != null;

	public void Track( CapEntityDevice d ) { if ( !devices.Contains( d ) ) devices.Add( d ); }
	public void Untrack( CapEntityDevice d )
	{
		devices.Remove( d );
		if ( gates.Remove( d, out var g ) ) { g.Abort(); Net.Gates.Remove( g ); }
		dhds.Remove( d );
	}

	public SgGate? GateOf( CapEntityDevice d ) => gates.TryGetValue( d, out var g ) ? g : null;
	public SgDhd? DhdOf( CapEntityDevice d ) => dhds.TryGetValue( d, out var h ) ? h : null;

	// ---- device actions ----

	public bool Dial( CapEntityDevice d, string address, bool slow )
	{
		Sync();
		return gates.TryGetValue( d, out var g ) && g.Dial( address.EndsWith( '#' ) || address.Length != 6 ? address : address + "#", slow );
	}

	/// <summary>The DHD menu's dial: the DHD's own gate dials slowly (ring and chevrons as on the DHD) unless it is busy or open.</summary>
	public bool DialFromPanel( CapEntityDevice dhd, string address )
	{
		Sync();
		var g = DhdOf( dhd )?.Gate;
		if ( g == null || !dhds[dhd].InRange || g.Active || g.IsOpen ) return false;
		var ok = g.Dial( address, true );
		Publish();
		return ok;
	}

	public void Abort( CapEntityDevice d )
	{
		if ( gates.TryGetValue( d, out var g ) ) g.Abort();
		Publish();
	}

	/// <summary>DHD Press Button: the ASCII code of the key (13 is Enter, the red button).</summary>
	public void Press( CapEntityDevice dhd, double code )
	{
		Sync();
		if ( !dhds.TryGetValue( dhd, out var h ) ) return;
		if ( code == 13 ) { h.Dial(); Publish(); return; }
		var c = char.ToUpperInvariant( (char)(int)code );
		if ( code >= 128 && code <= 137 ) c = (char)(code - 80);
		if ( char.IsAsciiLetterOrDigit( c ) || c == '@' || c == '#' ) h.Press( c );
		Publish();
	}

	// ---- per tick ----

	void Tick()
	{
		if ( !Live ) return;
		Sync();
		Net.Update( world.CurTime );
		Net.Kills.Clear();
		ApplyBodies();
		Publish();
	}

	/// <summary>Creates, moves and removes the sim objects to match the devices.</summary>
	public void Sync()
	{
		if ( !Live ) return;
		devices.RemoveAll( d => !d.IsValid );
		foreach ( var d in new List<CapEntityDevice>( gates.Keys ) ) if ( !d.IsValid ) Untrack( d );
		foreach ( var d in devices )
		{
			if ( d.GameEntity is not { IsValid: true } e ) continue;
			switch ( d.Kind )
			{
				case CapKind.Gate:
					if ( !gates.TryGetValue( d, out var g ) )
					{
						if ( d.GateAddr.Length == 0 ) d.GateAddr = RandomAddress( d.EntIndex );
						g = Net.Add( d.GateNm.Length > 0 ? d.GateNm : d.ClassName, GateData.KindOf( d.ClassName ), d.GateAddr, e.GetPos(), e.GetAngles(), d.GateGrp );
						gates[d] = g;
					}
					g.Pos = e.GetPos(); g.Angles = e.GetAngles();
					g.Address = d.GateAddr; g.Group = d.GateGrp; g.Private = d.PrivateGate; g.Blocked = d.BlockedGate; g.Local = d.LocaleGate;
					if ( g.Status == SgStatus.Idle && d.GateNm.Length > 0 ) g.Name = d.GateNm;
					break;
				case CapKind.Dhd:
					if ( !dhds.TryGetValue( d, out var h ) ) dhds[d] = h = new SgDhd( null, e.GetPos() );
					h.Pos = e.GetPos();
					h.Gate = LockedGate( d ) ?? NearestGate( h.Pos, Net.Cfg.DhdRange );
					break;
			}
		}
		// Irises: a stargate_iris / goauld_iris entity guards the nearest gate; a gate's own iris toggle does the same.
		foreach ( var g in gates.Values ) if ( g.Iris != null ) g.Iris.Activated = false;
		foreach ( var (d, g) in gates )
			if ( d.IrisOn ) (g.Iris ??= new SgIris( g.Pos )).Activated = true;
		foreach ( var d in devices )
		{
			if ( d.Kind != CapKind.Iris || d.GameEntity is not { IsValid: true } e ) continue;
			var near = NearestGate( e.GetPos(), 400 );
			if ( near == null ) continue;
			var ir = near.Iris ??= new SgIris( near.Pos );
			ir.Shield = d.ClassName == "goauld_iris" && false;
			if ( d.ActiveFlag || d.IrisOn ) ir.Activated = true;
		}
	}

	SgGate? LockedGate( CapEntityDevice dhd )
	{
		if ( dhd.Inputs == null || !dhd.Inputs.TryGetValue( "Lock to Gate", out var i ) || i.Value is not IGameEntity ge ) return null;
		return world.GameOrEmpty.NodeOf( ge ) is CapEntityDevice g && gates.TryGetValue( g, out var sg ) ? sg : null;
	}

	SgGate? NearestGate( Vec3 pos, double range )
	{
		SgGate? best = null; double bd = range;
		foreach ( var g in gates.Values )
		{
			var dist = (g.Pos - pos).Length;
			if ( dist <= bd ) { bd = dist; best = g; }
		}
		return best;
	}

	/// <summary>Pushes the sim state onto the device flags and wire outputs.</summary>
	void Publish()
	{
		foreach ( var (d, g) in gates )
		{
			d.ActiveFlag = g.Active; d.OpenFlag = g.IsOpen; d.InboundFlag = g.Inbound;
			d.Chevron = g.Chevrons; d.ChevMask = g.ChevMask; d.ChevTotal = g.ChevTotal; d.RingAngle = g.Ring.Angle; d.RingSpeed = g.Ring.Speed;
			d.Dialling = g.Status == SgStatus.Idle || g.Status == SgStatus.Failed ? "" : g.Pending;
			d.Received = g.Inbound ? g.Partner?.Address ?? "" : d.Received;
			d.Refresh();
		}
		foreach ( var (d, h) in dhds )
		{
			d.ActiveFlag = h.Gate?.Active ?? false;
			d.OpenFlag = h.Gate?.IsOpen ?? false;
			d.DialString = h.Entered;
			if ( d.HasPort( "Pressed Buttons", true ) ) WireLib.TriggerOutput( d, "Pressed Buttons", h.Entered );
			d.Refresh();
		}
	}

	static string RandomAddress( int seed )
	{
		const string letters = "ABCDEFGHIJKLMNPQRSTUVWXYZ";
		var s = new char[6]; long x = seed * 2654435761L + 12345;
		for ( int i = 0; i < 6; i++ ) { x = (x * 1103515245 + 12345) & 0x7fffffff; s[i] = letters[(int)(x % letters.Length)]; }
		return new string( s );
	}

	// ---- bodies ----

	IEnumerable<SgBody> FindBodies( Vec3 center, double radius )
	{
		var game = world.GameOrEmpty;
		var list = new List<SgBody>();
		foreach ( var e in game.FindInSphere( center, radius ) )
		{
			if ( !e.IsValid || e.IsWorld() || (e.GetPos() - center).Length > radius + e.BoundingRadius() ) continue;
			if ( game.NodeOf( e ) is CapEntityDevice cd && cd.Kind is CapKind.Gate or CapKind.Dhd or CapKind.Iris ) continue;
			if ( !bodies.TryGetValue( e, out var b ) ) bodies[e] = b = new SgBody( e.ClassName, e.GetPos(), e.GetVelocity() );
			if ( !before.ContainsKey( e ) )
			{
				b.Pos = e.GetPos(); b.Vel = e.GetVelocity(); b.Angles = e.GetAngles();
				b.IsPlayer = e.IsPlayer(); b.IsNpc = e.IsNPC(); b.Health = e.Health();
				b.Alive = !e.IsPlayer() || ((IGamePlayer)e).Alive();
				b.AttachedToGate = e.GetParent() is { } p && IsGateEntity( p );
				before[e] = (b.Pos, b.Angles, b.Alive, b.Dissolved);
			}
			list.Add( b );
		}
		return list;
	}

	bool IsGateEntity( IGameEntity e ) => world.GameOrEmpty.NodeOf( e ) is CapEntityDevice { Kind: CapKind.Gate };

	/// <summary>Writes what the sim did to the bodies back to the game: teleports, kills, dissolves.</summary>
	readonly Dictionary<IGameEntity, int> tpSeen = new();

	void ApplyBodies()
	{
		foreach ( var (e, old) in before )
		{
			if ( !e.IsValid || !bodies.TryGetValue( e, out var b ) ) continue;
			if ( old.Alive && !b.Alive )
			{
				if ( e is IGamePlayer p ) p.Kill(); else e.TakeDamage( Math.Max( 1000, e.Health() * 2 ), null, null );
			}
			if ( !old.Dissolved && b.Dissolved && !b.IsPlayer ) e.Dissolve( 0, 0 );
			if ( b.IsPlayer && b.Alive && b.Teleports != (tpSeen.TryGetValue( e, out var seen ) ? seen : 0) )
			{
				// StarGate.CalcView.TeleportEffectStart: the client of the player teleported plays the fov pulse and white flash
				tpSeen[e] = b.Teleports;
				foreach ( var (gd, gg) in gates )
					if ( ReferenceEquals( gg.EH, b.LastTarget ) ) { CapFxBus.For( world ).Raise( gd, "eh_tp", b.Pos ); break; }
			}
			if ( b.Alive && (b.Pos - old.Pos).Length > 0.01 )
			{
				e.SetPos( b.Pos ); e.SetAngles( b.Angles );
				if ( e.GetPhysicsObject() is { IsValid: true } ph ) { ph.SetPos( b.Pos ); ph.SetAngles( b.Angles ); ph.SetVelocity( b.Vel ); }
				else e.SetVelocity( b.Vel );
			}
		}
		before.Clear();
		foreach ( var dead in new List<IGameEntity>( bodies.Keys ) ) if ( !dead.IsValid ) bodies.Remove( dead );
	}
}

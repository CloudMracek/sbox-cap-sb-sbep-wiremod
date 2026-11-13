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

	/// <summary>The ring wire inputs of stargate_sg1 (Rotate Ring, Ring Speed Mode, Chevron Encode, Chevron 7 Lock, Encode Symbol, Lock Symbol, SGC Type).</summary>
	public bool WireInput( CapEntityDevice d, string name, double v, string text = "" )
		=> gates.TryGetValue( d, out var g ) && g.WireInput( name, v, text );

	public SgGate? GateOf( CapEntityDevice d ) => gates.TryGetValue( d, out var g ) ? g : null;
	public SgDhd? DhdOf( CapEntityDevice d ) => dhds.TryGetValue( d, out var h ) ? h : null;

	// ---- device actions ----

	public bool Dial( CapEntityDevice d, string address, bool slow )
	{
		Sync();
		return gates.TryGetValue( d, out var g ) && g.Dial( address.EndsWith( '#' ) || address.Length != 6 ? address : address + "#", slow );
	}

	/// <summary>The DHD menu's dial: the DHD's own gate dials slowly (ring and chevrons as on the DHD) unless it is busy or open.</summary>
	public bool DialFromPanel( CapEntityDevice dhd, string address, bool fast = false )
	{
		Sync();
		var g = DhdOf( dhd )?.Gate;
		if ( g == null || !dhds[dhd].InRange || g.Active || g.IsOpen ) return false;
		var ok = g.Dial( address, !fast );
		Publish();
		return ok;
	}

	/// <summary>The menu's address book for the DHD's gate (SAddressSelect list).</summary>
	public List<DhdMenuRow> MenuRows( CapEntityDevice dhd, string search )
	{
		Sync();
		var g = DhdOf( dhd )?.Gate;
		return g == null ? new List<DhdMenuRow>() : DhdMenu.Rows( Net, g, search );
	}

	/// <summary>The menu's abort button: stops the dialling gate or closes it.</summary>
	public void AbortFromDhd( CapEntityDevice dhd )
	{
		Sync();
		DhdOf( dhd )?.Gate?.Abort();
		Publish();
	}

	public void Abort( CapEntityDevice d )
	{
		if ( gates.TryGetValue( d, out var g ) ) g.Abort();
		Publish();
	}

	/// <summary>DHD Press Button (ENT:TriggerInput): the ASCII code of the key; 13 is Enter (the central button), 127 / 8 backspace, 128..137 the numpad digits.</summary>
	public void Press( CapEntityDevice dhd, double code )
	{
		Sync();
		if ( !dhds.TryGetValue( dhd, out var h ) || code < 1 ) return;
		var g = group();
		if ( code == 13 ) h.PressButton( "DIAL", false, true );
		else if ( code == 127 || code == 8 )
		{
			var e = h.Gate;
			if ( e == null ) return;
			if ( !Net.Cfg.DhdCloseIncoming && e.IsOpen && e.Inbound ) return;
			if ( e.IsOpen ) e.Abort();
			else if ( e.ButtonMode && h.Address.Count > 0 ) h.PressButton( h.Address[^1], false, true );
		}
		else
		{
			var c = char.ToUpperInvariant( (char)(int)code );
			if ( code >= 128 && code <= 137 ) c = (char)(code - 80);
			else if ( code == 139 ) c = '*';
			bool ok = char.IsAsciiLetterOrDigit( c ) && (g || c != '0') || c == '@' || c == '#' || c == '*' || !g && c == '!';
			if ( ok ) h.PressButton( c.ToString(), false, true );
		}
		Publish();
		bool group() => Net.Cfg.GroupSystem;
	}

	/// <summary>Use on a DHD button (named by the Lua button table): the original +use. DhdResult.Menu means the pressing client opens the dial menu.</summary>
	public DhdResult UseButton( CapEntityDevice dhd, string button )
	{
		Sync();
		if ( !dhds.TryGetValue( dhd, out var h ) ) return DhdResult.None;
		DhdResult r;
		if ( h.ButtonsMode ) r = h.ButtonMode( button ) ? DhdResult.Ok : DhdResult.None;
		else if ( button == "IRIS" )
		{
			// dhd_base: only the city DHD, unless "Disable Iris Toggle"; StarGate.FindIris(gate):Toggle() (busy rules apply)
			r = DhdResult.None;
			if ( dhd.ClassName == "dhd_city" && In( dhd, "Disable Iris Toggle" ) <= 0 && h.Gate != null )
				foreach ( var (gd, gg) in gates )
					if ( ReferenceEquals( gg, h.Gate ) )
					{
						if ( irisDev.TryGetValue( gg, out var ie ) ) { if ( ie.IrisEntityToggle() ) r = DhdResult.Ok; }
						else { gd.IrisToggle(); r = DhdResult.Ok; }
					}
		}
		else r = h.PressButton( button );
		Publish();
		return r;
	}

	// ---- per tick ----

	void Tick()
	{
		if ( !Live ) return;
		Sync();
		Net.Update( world.CurTime );
		Net.Kills.Clear();
		IrisTick();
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
					if ( !dhds.TryGetValue( d, out var h ) )
					{
						dhds[d] = h = new SgDhd( null, e.GetPos() );
						var dev = d;
						h.OnSound = k => CapFxBus.For( world ).Raise( dev, "dhd_snd", default, default, 0, k == "lock" ? 1 : 0 );
					}
					h.Pos = e.GetPos(); h.ClassName = d.ClassName;
					h.Gate = LockedGate( d ) ?? NearestGate( h.Pos, Net.Cfg.DhdRange );
					h.Disabled = In( d, "Disable DHD" ) >= 1 || h.ButtonsMode && false;
					h.ButtonsMode = In( d, "Buttons Mode" ) >= 1;
					if ( h.ButtonsMode ) h.Disabled = false;
					h.DisableBtns = h.ButtonsMode && In( d, "Lock Buttons" ) >= 1;
					h.DisableMainBut = h.ButtonsMode && In( d, "Lock Main Button" ) >= 1;
					h.NoSound = In( d, "Wire Disable DHD Sound" ) > 0;
					h.DisMenu = In( d, "Disable Menu" ) >= 1;
					h.HideLetters = In( d, "Hide Letters" ) >= 1;
					h.DisRingRotate = In( d, "Disable Ring Rotation" ) >= 1 || In( d, "Slow Mode" ) >= 1;
					d.DhdFlags = (h.Disabled ? 1 : 0) | (h.ButtonsMode ? 2 : 0) | (h.HideLetters ? 4 : 0) | (h.DisableBtns ? 8 : 0) | (h.DisableMainBut ? 16 : 0) | (h.DisRingRotate ? 32 : 0) | (h.DisMenu ? 64 : 0) | (Net.Cfg.GroupSystem ? 128 : 0) | (!Net.Cfg.CanDialGroupsDhd || (h.Gate?.Local ?? false) ? 256 : 0);
					break;
			}
		}
		foreach ( var g in gates.Values ) g.Concept = false;
		foreach ( var h in dhds.Values ) if ( h.ClassName == "dhd_concept" && h.Gate != null && (h.Gate.Pos - h.Pos).Length <= Net.Cfg.DhdRange ) h.Gate.Concept = true;
		// Irises: a stargate_iris / goauld_iris entity guards the nearest gate (FindGate, 150 units); a gate's own iris toggle does the same.
		foreach ( var g in gates.Values ) if ( g.Iris != null ) g.Iris.Activated = false;
		irisDev.Clear();
		foreach ( var (d, g) in gates )
			if ( d.IrisOn ) (g.Iris ??= new SgIris( g.Pos )).Activated = true;
		foreach ( var d in devices )
		{
			if ( d.Kind != CapKind.Iris || d.GameEntity is not { IsValid: true } e ) continue;
			var near = NearestGate( e.GetPos(), 150 );
			if ( near == null ) continue;
			var ir = near.Iris ??= new SgIris( near.Pos );
			ir.Shield = d.IrisIsShield;
			irisDev[near] = d;
			if ( d.ActiveFlag ) ir.Activated = true;
		}
	}

	readonly Dictionary<SgGate, CapEntityDevice> irisDev = new();
	readonly Dictionary<SgIris, int> irisHits = new();
	readonly Dictionary<CapEntityDevice, (double Next, int Events)> irisProt = new();

	/// <summary>The iris entity that guards a gate (stargate_base:GetIris), or null.</summary>
	public CapEntityDevice? IrisEntityOf( CapEntityDevice gate ) => gates.TryGetValue( gate, out var g ) && irisDev.TryGetValue( g, out var i ) ? i : null;

	/// <summary>iris_computer:FindGate: the nearest gate within 1000 units and the iris that guards it.</summary>
	public (CapEntityDevice? Gate, CapEntityDevice? Iris) FindGateIris( CapEntityDevice comp )
	{
		if ( comp.GameEntity is not { IsValid: true } e ) return (null, null);
		Sync();
		CapEntityDevice? best = null; double bd = 1000; SgGate? bg = null;
		foreach ( var (d, g) in gates )
		{
			var dist = (g.Pos - e.GetPos()).Length;
			if ( dist <= bd ) { bd = dist; best = d; bg = g; }
		}
		return (best, bg != null && irisDev.TryGetValue( bg, out var i ) ? i : null);
	}

	/// <summary>True when an iris_computer governs the iris (ENT:IsComputer): one within 1000 units that is not locked to another iris.</summary>
	bool IsComputer( CapEntityDevice iris )
	{
		if ( iris.GameEntity is not { IsValid: true } e ) return false;
		foreach ( var c in devices )
			if ( c is CapIrisComputer comp && comp.GameEntity is { IsValid: true } ce && (ce.GetPos() - e.GetPos()).Length <= 1000 && (comp.LockedIris == null || ReferenceEquals( comp.LockedIris, iris )) ) return true;
		return false;
	}

	/// <summary>Per tick: the iris effects (hit sound, IrisProtection every 15 s, the 0.1 s touch kill) and the iris computers.</summary>
	void IrisTick()
	{
		foreach ( var (g, d) in irisDev )
		{
			if ( g.Iris is not { } ir ) continue;
			irisHits.TryGetValue( ir, out var seen );
			if ( ir.Hits != seen ) { irisHits[ir] = ir.Hits; if ( ir.Activated ) CapFxBus.For( world ).Raise( d, "iris_hit", default ); }
			// stargate_iris:IrisProtection: every 15 s an activated iris that no computer controls opens by itself
			if ( !irisProt.TryGetValue( d, out var pr ) ) irisProt[d] = pr = (world.CurTime + 15, d.IrisEvents);
			if ( world.CurTime >= pr.Next )
			{
				irisProt[d] = (world.CurTime + 15, pr.Events);
				if ( d.ActiveFlag && !IsComputer( d ) ) d.IrisEntityToggle();
			}
			// ENT:Touch: for 0.1 s after closing, whatever is stuck in the iris takes damage down to 1 hp, then 10 more
			if ( d.ActiveFlag && world.CurTime - d.IrisClosedAt <= 0.1 && d.GameEntity is { IsValid: true } ge )
				foreach ( var b in FindBodies( ge.GetPos(), 60 ) )
					if ( (b.IsPlayer || b.IsNpc) && b.Alive && !b.GodMode ) { b.Alive = false; b.Health = 0; }
		}
		foreach ( var d in devices ) if ( d is CapIrisComputer c ) c.Think( this, world.CurTime );
	}
	static double In( CapEntityDevice d, string name ) => d.Inputs != null && d.Inputs.TryGetValue( name, out var i ) && i.Value is double v ? v : 0;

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
			d.ActiveSegment = g.ActiveSegment; d.RingSymbol = g.RingSymbol; d.RingRotation = g.RingRotation; d.DialingSymbol = g.DialingSymbol; d.DialedSymbol = g.DialedSymbol;
			d.SgcTypeOn = g.SgcType; d.EarthOrigin = g.Concept;
			if ( g.Status == SgStatus.Failed && g.FailChevrons < 0 ) d.Chevron = g.FailChevrons;
			d.Dialling = g.Status == SgStatus.Idle || g.Status == SgStatus.Failed ? "" : g.Pending;
			d.Received = g.Inbound ? g.Partner?.Address ?? "" : d.Received;
			d.Refresh();
		}
		foreach ( var (d, h) in dhds )
		{
			d.ActiveFlag = h.Gate?.Active ?? false;
			d.OpenFlag = h.Gate?.IsOpen ?? false;
			d.DialString = h.Entered;
			d.DhdLit = string.Join( ",", h.Lit );
			if ( d.HasPort( "Pressed Buttons", true ) ) WireLib.TriggerOutput( d, "Pressed Buttons", h.AddressText );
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
	readonly Dictionary<IGameEntity, int> enterSeen = new();
	readonly Random fxRng = new();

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
			if ( b.Enters != (enterSeen.TryGetValue( e, out var es ) ? es : 0) )
			{
				// event_horizon ENT:EnterEffectEntity: the gulp sound and the ring at the entered horizon, and (unless an iris blocked it) at the exit 0.05 s later
				enterSeen[e] = b.Enters;
				int snd = fxRng.Next( 1, 9 );
				double size = e.BoundingRadius();
				foreach ( var (gd, gg) in gates )
				{
					if ( ReferenceEquals( gg.EH, b.EnterSrc ) ) CapFxBus.For( world ).Raise( gd, "eh_enter", b.EnterPos, default, size, snd );
					else if ( !b.EnterBlocked && ReferenceEquals( gg.EH, b.EnterDst ) ) CapFxBus.For( world ).Raise( gd, "eh_enter", b.Pos, new Vec3( 1, 0, 0 ), size, fxRng.Next( 1, 9 ) );
				}
			}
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

using System;
using System.Collections.Generic;

namespace Wire.Cap.Stargate;

/// <summary>Event horizon of one open gate (event_horizon entity): kawoosh, teleport rules, iris interaction.</summary>
public sealed class EventHorizon
{
	public SgGate Gate;
	public SgGate? Target => Gate.Partner;
	public bool Open;
	public double OpenedAt;
	public bool Outgoing;
	public EventHorizon( SgGate g ) { Gate = g; }

	/// <summary>Local forward axis and position of the horizon plane in world space.</summary>
	public Vec3 Normal => SourceMath.AngleVectors( Gate.Angles ).Forward;

	/// <summary>Kawoosh: only the dialling (outgoing) side hurts, only during the first seconds.</summary>
	public bool KawooshActive( double now )
	{
		if ( !Open || !Outgoing ) return false;
		var (_, _, destroy) = GateData.KawooshDamage( Gate.Data.Kawoosh );
		return now - OpenedAt < destroy;
	}

	public double KawooshRadius => Gate.Radius * GateData.KawooshDamage( Gate.Data.Kawoosh ).RadiusMul * 3;

	/// <summary>Entity touches the horizon (EventHorizon:StartTouch/Teleport).</summary>
	public TouchResult Touch( SgBody b, double now )
	{
		if ( !Open || Target == null || !Target.EH.Open ) return TouchResult.None;
		if ( b.NotTeleportable || b.AttachedToGate || !b.Alive ) return TouchResult.Ignored;
		// one shot cooldown so a body is not bounced back immediately
		if ( b.LastTarget == this && now - b.LastTeleport < 1.0 ) return TouchResult.Ignored;
		// Moving away from the front face never enters
		var n = Normal;
		var rel = b.Pos - Gate.Pos;
		if ( rel.Dot( n ) < -40 && b.Vel.Dot( n ) <= 0 ) return TouchResult.Ignored;
		// Iris on the receiving side kills / absorbs
		var iris = Target.Iris;
		if ( iris != null && iris.Activated )
		{
			iris.Hits++; iris.LastHitPos = Target.Pos;
			if ( iris.Shield ) return TouchResult.IrisProtected;
			if ( !b.GodMode ) { b.Alive = false; b.Health = 0; }
			if ( !b.IsPlayer && !b.IsNpc ) b.Dissolved = true;
			return b.Alive ? TouchResult.IrisProtected : TouchResult.Killed;
		}
		// Iris on the entering side blocks entry too
		if ( Gate.Iris != null && Gate.Iris.Activated ) return TouchResult.IrisProtected;

		// Transform through the gate pair: rotate 180 degrees about the up axis (yaw) and keep offsets.
		var src = Gate; var dst = Target;
		var local = SourceMath.WorldToLocal( b.Pos, b.Angles, src.Pos, src.Angles );
		var flip = new Vec3( -local.Pos.X, -local.Pos.Y, local.Pos.Z );
		var (wp, wa) = SourceMath.LocalToWorld( flip, local.Ang, dst.Pos, dst.Angles );
		var fwdOut = SourceMath.AngleVectors( dst.Angles ).Forward;
		// make sure the body is placed in front of the destination horizon
		if ( (wp - dst.Pos).Dot( fwdOut ) < 10 ) wp = wp + fwdOut * 40;
		double speed = Math.Sqrt( b.Vel.Dot( b.Vel ) );
		b.Pos = wp; b.Angles = wa;
		b.Vel = speed < 1 ? Vec3.Zero : fwdOut * speed;
		b.LastTarget = dst.EH; b.LastTeleport = now; b.Teleports++;
		return TouchResult.Teleported;
	}
}

public enum SgStatus { Idle, Dialling, Opening, Open, Closing, Failed }

/// <summary>One stargate. Dialling follows the stargate_base sequence: chevrons, lock, FindGate, open both horizons.</summary>
public sealed class SgGate
{
	public string Name;
	public GateKind Kind;
	public GateData Data;
	public SgNetwork Net;
	public string Address = "";
	public string Group = "";
	public Vec3 Pos;
	public Ang Angles;
	public double Radius = 150;
	public bool Private, Blocked, Buried, Local;
	public SgIris? Iris;
	public SgGate? Partner;
	public EventHorizon EH;
	public SgStatus Status = SgStatus.Idle;
	public bool Inbound;
	public int Chevrons;
	public string Dialled = "";
	public string DialFailReason = "";
	public double OpenedUntil;
	internal double NextStep;
	internal int Epoch;
	internal string Pending = "";
	internal SgGate? Target;
	internal int Phase;   // 0 chevrons, 1 wait to open, 2 open, 3 closing, 5 slow dial (ring motor)

	/// <summary>The ring (func_rotating) of the gate and the chevrons that are lit (bit n-1 = physical chevron n, as ActivateChevron).</summary>
	public readonly RingMotor Ring = new();
	public int ChevMask;
	/// <summary>Number of chevrons of the current dial (stargate_sg1 dialling.lua: 7, or the address length - 1 for 8 to 10 symbols).</summary>
	public int ChevTotal = 7;
	double motorT;
	bool tracking;
	char trackSymbol;
	readonly List<(double T, Action Run)> sched = new();

	void At( double t, Action a ) { sched.Add( (t, a) ); }
	void Fx( string name, double f = 0, int id = 0 ) => Net.OnFx?.Invoke( this, name, f, id );
	void Light( int chev, bool on ) { if ( chev < 1 || chev > 9 ) return; if ( on ) ChevMask |= 1 << (chev - 1); else ChevMask &= ~(1 << (chev - 1)); }

	/// <summary>Chevron of the gate that lights for the i-th symbol (the lock chevron is 7, longer addresses use 8 and 9 before it).</summary>
	public static int Phys( int i, int chevs ) => i == chevs ? 7 : i == 7 && chevs >= 8 ? 8 : i == 8 && chevs == 9 ? 9 : i;
	public static int ChevsOf( int entries ) => entries >= 8 && entries <= 10 ? entries - 1 : 7;

	public bool Active => Status != SgStatus.Idle && Status != SgStatus.Failed;
	public bool IsOpen => Status == SgStatus.Open;

	public SgGate( SgNetwork net, string name, GateKind kind, string address, Vec3 pos, Ang ang, string group = "" )
	{
		Net = net; Name = name; Kind = kind; Data = GateData.For( kind ); Address = address; Pos = pos; Angles = ang; Group = group;
		EH = new EventHorizon( this );
	}

	/// <summary>Start dialling an address (6 chars + "#" origin or 7 chars). Mirrors StargateBase:DialGate / Sequence:DialGate.</summary>
	public bool Dial( string address, bool slow = false )
	{
		if ( Active ) return false;
		address = address.ToUpperInvariant();
		Pending = address; Status = SgStatus.Dialling; Chevrons = 0; Dialled = ""; DialFailReason = "";
		Phase = 0; Epoch++; Inbound = false; Partner = null;
		Target = Net.FindGate( this, address );
		int count = address.EndsWith( '#' ) ? address.Length : address.Length + 1;
		ChevTotal = ChevsOf( count );
		ChevMask = 0; sched.Clear(); tracking = false;
		double t0 = Net.Now;
		if ( slow )
		{
			// SetStatus d=0.1, all chevrons off, ring stopped; then one spin per symbol (OUTBOUND DIALLING (slow))
			Phase = 5; NextStep = double.MaxValue;
			At( t0 + 0.1, () => BeginSymbol( 1, t0 + 0.1 ) );
			return true;
		}
		double total = Data.DialFastTime;
		stepLen = total / Math.Max( 7, ChevTotal );
		NextStep = t0 + stepLen;
		// fast dial: the ring starts turning 0.9 s after the status, the last chevron slot stops it 0.8 s before the lock
		At( t0 + 1.0, () => RingStart( t0 + 1.0 ) );
		At( t0 + stepLen * ChevTotal - 0.8, RingStopAll );
		return true;
	}

	void RingStart( double t )
	{
		Ring.Reverse(); Ring.MaxSpeed = 30; Ring.Start();
		Fx( "sg_ring", 97 );
	}

	void RingStopAll() { Ring.Stop(); Fx( "sg_ringstop" ); }

	/// <summary>ActivateRing(true,false) for the i-th symbol, then SetRingMoving 0.5 s later: the tick hook watches for the stop window.</summary>
	void BeginSymbol( int i, double t )
	{
		if ( Status != SgStatus.Dialling ) return;
		char sym = i - 1 < Pending.Length ? Pending[i - 1] : '#';
		if ( RingMotor.SymbolAngle( sym ) < 0 ) { Fail( "abort" ); return; }
		Ring.Reverse(); Ring.MaxSpeed = 30; Ring.Start();
		Fx( "sg_ring", 97 );
		At( t + 0.5, () => { tracking = true; trackSymbol = sym; slowI = i; } );
	}
	int slowI;

	/// <summary>RingTickSG1: the ring is on the stop window; ActivateRing(false,true) and PauseActions(true) release the sequence.</summary>
	void OnRingStop( double ts )
	{
		tracking = false;
		Ring.Stop();
		int i = slowI, chevs = ChevTotal;
		if ( i < chevs )
		{
			int s = i == 7 && chevs >= 8 || i == 8 && chevs == 9 ? i + 1 : i;
			At( ts + 0.87, () => { Fx( "sg_ringstop" ); Fx( "sg_chev", 0 ); } );          // StopRingSound, ChevronSound (slow)
			At( ts + 1.27, () => { Fx( "sg_c7", 0.4, 0 ); Light( 7, true ); } );          // Chevron7Animation, chevron 7 lights
			At( ts + 2.57, () => { Light( s, true ); Chevrons = i; Dialled += trackSymbol; } );
			At( ts + 2.97, () => Light( 7, false ) );
			At( ts + 3.37, () => BeginSymbol( i + 1, ts + 3.37 ) );
		}
		else
		{
			double tl = ts + 0.97;
			At( tl, () =>
			{
				Fx( "sg_ringstop" );
				Light( 7, true ); Fx( "sg_c7", 0, 1 );                                      // Chevron7Animation(nodelay): LockUnlockLong
				Chevrons = i; Dialled += trackSymbol;
				Fx( "sg_chev", 2 );                                                         // ChevronSound(7): lock
				LockOn( tl, Math.Max( 0.1, CalcDelaySlow() - 0.1 ) );
			} );
		}
	}

	// ---- DHD button mode (stargate_base events.lua OnButt*, stargate_sg1 dialling.lua OnButtonChevron) ----

	/// <summary>The gate is being dialled by DHD buttons (NewActive: active, not dialling): chevrons follow the pressed buttons.</summary>
	public bool ButtonMode => Status == SgStatus.Dialling && Phase == 6;
	/// <summary>The DHD that locked this gate as its target with the origin button (OnButtLock): the incoming chevrons are lit.</summary>
	internal SgGate? LockedBy;
	internal bool Locking => LockedBy != null;

	/// <summary>Sequence:OnButtonChevron for the button just pressed (lightup) or removed: ring, chevron light, chevron 7 lock, wire state.</summary>
	public void ButtonChevron( bool lightup, int n, string symbol, bool fail, bool noRing )
	{
		double now = Net.Now;
		int dialchev = lightup ? n : n + 1;
		if ( symbol != "#" && dialchev != 9 ) { if ( dialchev == 7 || dialchev == 8 ) dialchev++; } else dialchev = 7;
		bool ring = Net.Cfg.DhdRing && !noRing && (Kind is GateKind.Sg1 or GateKind.Infinity or GateKind.Movie);
		if ( n >= 1 )
		{
			if ( !ButtonMode )
			{
				Epoch++; Status = SgStatus.Dialling; Phase = 6; NextStep = double.MaxValue; Inbound = false; Partner = null;
				Chevrons = 0; Dialled = ""; Pending = ""; ChevMask = 0; sched.Clear(); tracking = false;
			}
			if ( ring && !Ring.On ) { Ring.Reverse(); Ring.MaxSpeed = 30; Ring.Start(); Fx( "sg_ring", 97 ); }
		}
		else
		{
			Ring.Stop(); Fx( "sg_ringstop" );
			if ( ButtonMode ) { Status = SgStatus.Idle; Phase = 0; Chevrons = 0; Dialled = ""; ChevMask = 0; Pending = ""; }
			return;
		}
		if ( lightup )
		{
			if ( dialchev == 7 && ring ) At( now + 0.9, () => { Ring.Stop(); Fx( "sg_ringstop" ); } );
			if ( !fail )
			{
				Light( dialchev, true );
				if ( dialchev != 7 ) Fx( "sg_chev", 4 );           // ButtChevSounds
			}
			Chevrons = n;
			if ( dialchev == 7 )
			{
				Fx( "sg_c7", 0, 1 );                                  // Chevron7Animation(true)
				if ( !fail ) Fx( "sg_chev", 2 ); else At( now + 2.0, () => Fx( "sg_chev", 2 ) );
			}
		}
		else
		{
			Light( dialchev, false );
			Chevrons = n;
		}
	}

	/// <summary>The gate that is called by the pressed address: OnButtCheckStargate (can the DHD lock it).</summary>
	internal SgGate? ButtonTarget( string address )
	{
		var t = Net.FindGate( this, address );
		if ( t == null || t.Private && false || Buried ) return null;
		if ( Net.Cfg.DialBlocked && t.Blocked ) return null;
		return t;
	}

	/// <summary>OnButtLockStargate: the called gate shows the incoming chevrons (InstantOpen) while the caller waits for the red button.</summary>
	public bool ButtonLock( string address, int symbols )
	{
		var t = ButtonTarget( address );
		if ( t == null || t.Active && t.LockedBy != this ) return false;
		ButtonUnlock();
		Target = t; t.LockedBy = this;
		t.Status = SgStatus.Dialling; t.Phase = 7; t.NextStep = double.MaxValue; t.Inbound = true; t.Partner = null; t.sched.Clear();
		t.ChevTotal = ChevsOf( symbols ); t.Chevrons = t.ChevTotal; t.ChevMask = 0; t.Dialled = "";
		for ( int i = 1; i <= t.ChevTotal; i++ ) t.Light( Phys( i, t.ChevTotal ), true );
		t.Fx( "sg_chev", 3 );
		return true;
	}

	public void ButtonUnlockIfLocked() { if ( Target != null && Target.LockedBy == this ) ButtonUnlock(); }

	/// <summary>The caller removed a button or gave up: the called gate drops its incoming chevrons (DialFail).</summary>
	public void ButtonUnlock()
	{
		var t = Target;
		if ( t != null && t.LockedBy == this )
		{
			t.LockedBy = null; t.Status = SgStatus.Idle; t.Phase = 0; t.Inbound = false; t.Chevrons = 0; t.ChevMask = 0; t.Dialled = "";
		}
		Target = null;
	}

	/// <summary>OnButtActivateStargate: the red button with the origin entered; the horizons open after 0.5 s plus the delay difference.</summary>
	public bool ButtonOpen( string address )
	{
		Pending = address;
		int count = address.Length + 1;   // the symbols and DIAL
		ChevTotal = ChevsOf( count );
		var t = Target ?? ButtonTarget( address );
		if ( t == null || t.Active && t.LockedBy != this || !ButtonMode ) { ButtonFail(); return false; }
		Target = t; t.LockedBy = null;
		Phase = 0; sched.Clear(); tracking = false;
		Dialled = address.TrimEnd( '#' ) + "#";
		Chevrons = ChevTotal; ChevMask = 0;
		for ( int i = 1; i <= ChevTotal; i++ ) Light( Phys( i, ChevTotal ), true );
		t.Status = SgStatus.Idle; t.Phase = 0; t.Inbound = false;
		LockOn( Net.Now, 0.5 + Math.Max( 0, t.Data.OpeningDelay - Data.OpeningDelay ) );
		return true;
	}

	/// <summary>Sequence:OnButtonDialFail + DialFail: the lights go out and the fail sound plays.</summary>
	public void ButtonFail()
	{
		ButtonUnlock();
		Fail( "no gate" );
	}

	/// <summary>StargateBase:CalcDelaySlow(target): the slower of the two gates, plus the difference of their horizon delays.</summary>
	double CalcDelaySlow()
	{
		var t = Target;
		double dly = Data.DialSlowDelay;
		if ( t == null ) return dly;
		if ( t.Data.DialSlowDelay > dly ) dly = t.Data.DialSlowDelay;
		if ( t.Data.OpeningDelay > Data.OpeningDelay ) dly += t.Data.OpeningDelay - Data.OpeningDelay;
		return dly;
	}

	void RunRing( double now )
	{
		if ( !Ring.On && Ring.Speed <= 0 ) { motorT = now; return; }
		while ( motorT + RingMotor.Tick <= now )
		{
			motorT += RingMotor.Tick;
			Ring.Step( RingMotor.Tick );
			if ( tracking && Status == SgStatus.Dialling && Ring.ShouldStop( trackSymbol ) ) { OnRingStop( motorT ); break; }
		}
	}

	void RunSched( double now )
	{
		for ( ; ; )
		{
			int k = -1;
			for ( int j = 0; j < sched.Count; j++ ) if ( sched[j].T <= now && (k < 0 || sched[j].T < sched[k].T) ) k = j;
			if ( k < 0 ) return;
			var e = sched[k]; sched.RemoveAt( k );
			e.Run();
		}
	}
	double stepLen;

	/// <summary>Abort while dialling or close an open gate (StopGate).</summary>
	public void Abort()
	{
		if ( Status == SgStatus.Dialling || Status == SgStatus.Opening ) Fail( "abort" );
		else if ( Status == SgStatus.Open && !Inbound ) Close();
	}

	internal void Fail( string reason )
	{
		Epoch++; Status = SgStatus.Failed; DialFailReason = reason; Chevrons = 0; Dialled = ""; ChevMask = 0;
		sched.Clear(); tracking = false;
		if ( Ring.On ) RingStopAll();
		NextStep = Net.Now + 1.0; Phase = 4;
	}

	public void Close()
	{
		if ( Status != SgStatus.Open && Status != SgStatus.Opening ) return;
		Status = SgStatus.Closing; Phase = 3; NextStep = Net.Now + Data.OpenTime * 0.5;
		EH.Open = false;
		if ( Partner != null && Partner.Status == SgStatus.Open ) { Partner.Status = SgStatus.Closing; Partner.Phase = 3; Partner.NextStep = NextStep; Partner.EH.Open = false; }
	}

	internal void Update( double now )
	{
		if ( Status == SgStatus.Open && now >= OpenedUntil && !Inbound ) { Close(); return; }
		RunRing( now );
		RunSched( now );
		if ( Status == SgStatus.Idle || now < NextStep ) return;
		switch ( Phase )
		{
			case 0:
				Chevrons++;
				int count = ChevTotal;
				if ( Chevrons - 1 < Pending.Length ) Dialled += Pending[Chevrons - 1];
				Light( Phys( Chevrons, count ), true );
				if ( Chevrons >= count )
				{
					Fx( "sg_c7", 0, 1 ); Fx( "sg_chev", 2 );
					LockOn( now, Data.OpeningDelay );
				}
				else { Fx( "sg_chev", 1 ); NextStep = now + stepLen; }
				break;
			case 1:
				Status = SgStatus.Open; Phase = 2;
				EH.Open = true; EH.Outgoing = true; EH.OpenedAt = now;
				var p = Partner!; p.Status = SgStatus.Open; p.Phase = 2;
				p.EH.Open = true; p.EH.Outgoing = false; p.EH.OpenedAt = now;
				OpenedUntil = now + Net.Cfg.AutocloseMinutes * 60;
				break;
			case 3:
				Reset( now );
				break;
			case 4:
				Status = SgStatus.Idle; Phase = 0; Failed();
				break;
		}
	}
	/// <summary>The lock chevron is down: resolve the target now, then the horizons open after <paramref name="wait"/> seconds.</summary>
	void LockOn( double now, double wait )
	{
		var t = Target;
		if ( t == null ) { Fail( "no gate" ); return; }
		if ( t.Active && t.LockedBy != this ) { Fail( "busy" ); return; }
		if ( Net.Cfg.DialBlocked && t.Blocked ) { Fail( "blocked" ); return; }
		if ( Buried ) { Fail( "buried" ); return; }
		Partner = t; t.Partner = this; t.Inbound = true; t.Status = SgStatus.Opening; t.Dialled = ""; t.Chevrons = ChevTotal; t.ChevTotal = ChevTotal;
		t.ChevMask = 0;
		for ( int i = 1; i <= ChevTotal; i++ ) t.Light( Phys( i, ChevTotal ), true );
		t.Fx( "sg_chev", 3 );
		Status = SgStatus.Opening; Phase = 1; NextStep = now + wait;
	}

	void Failed() { Pending = ""; }

	void Reset( double now )
	{
		var p = Partner;
		Status = SgStatus.Idle; Phase = 0; Chevrons = 0; Dialled = ""; Inbound = false; Partner = null; EH.Open = false; ChevMask = 0;
		if ( p != null && p.Partner == this ) { p.Status = SgStatus.Idle; p.Phase = 0; p.Chevrons = 0; p.Dialled = ""; p.Inbound = false; p.Partner = null; p.EH.Open = false; p.ChevMask = 0; }
	}
}

public sealed class SgNetwork
{
	public SgConfig Cfg = new();
	public List<SgGate> Gates = new();
	public double Now;
	/// <summary>Spatial query used by the kawoosh to find bodies in front of a gate.</summary>
	/// <summary>Audible and visible events of the gates (sg_ring pitch, sg_ringstop, sg_chev kind, sg_c7 delay/long) for the engine layer.</summary>
	public Action<SgGate, string, double, int>? OnFx;
	public Func<Vec3, double, IEnumerable<SgBody>> Bodies = (_, _) => Array.Empty<SgBody>();
	public List<SgBody> Kills = new();

	public SgGate Add( string name, GateKind kind, string address, Vec3 pos, Ang ang, string group = "" )
	{
		var g = new SgGate( this, name, kind, address, pos, ang, group );
		Gates.Add( g ); return g;
	}

	/// <summary>StargateBase:FindGate (stargate_base/modules/lib.lua) with the group system: the dialled symbols plus the implied DIAL make 8 to 10 entries.
	/// 6 symbols and '#' reach the own group; 6 + first group letter + '#' another two letter group; 6 + three group letters (or two and '#') the Universe / 3 letter groups.
	/// Without the group system, and for the legacy 6 or 7 symbol strings without origin, the plain address match applies.</summary>
	public SgGate? FindGate( SgGate from, string address )
	{
		address = address.ToUpperInvariant();
		if ( Cfg.GroupSystem && address.Length >= 7 && address.Length <= 9 && address.IndexOf( '#' ) >= 6 ) return FindGrouped( from, address );
		var core = address.EndsWith( '#' ) ? address[..^1] : address;
		bool hasOrigin = address.EndsWith( '#' );
		if ( core.Length != 6 && core.Length != 7 ) return null;
		foreach ( var g in Gates )
		{
			if ( g == from || g.Private ) continue;
			if ( !string.Equals( g.Address, core, StringComparison.OrdinalIgnoreCase ) ) continue;
			if ( Cfg.GroupSystem && hasOrigin && g.Group != from.Group ) continue;     // 6 chars only reach the local group
			if ( Cfg.GroupSystem && !hasOrigin && core.Length == 7 && g.Group == from.Group ) continue;
			return g;
		}
		return null;
	}

	SgGate? FindGrouped( SgGate from, string a )
	{
		var found = new List<SgGate>();
		var g = from.Group;
		bool fromSgu = from.Kind == GateKind.Universe;
		foreach ( var v in Gates )
		{
			if ( v == from || (v.Kind == GateKind.Supergate) != (from.Kind == GateKind.Supergate) ) continue;
			bool caddress = true;
			for ( int i = 0; i < 6; i++ ) if ( v.Address.IndexOf( a[i] ) < 0 ) { caddress = false; break; }
			if ( !caddress ) continue;
			var group = v.Group;
			double range = (from.Pos - v.Pos).Length, cRange = Cfg.SguFindRange;
			if ( a.Length == 7 )
			{
				if ( a[6] == '#' && (group == g || fromSgu) && (!fromSgu || cRange == 0 || cRange > 0 && group.Length == 3 && g.Length == 3 && range <= cRange) ) found.Add( v );
			}
			else if ( a.Length == 8 )
			{
				if ( !v.Local && !from.Local && group.Length > 0 && group[0] == a[6] && a[7] == '#'
					&& (g.Length == 2 && group != g && group.Length == 2 || cRange > 0 && group.Length == 3 && g.Length == 3 && range > cRange) ) found.Add( v );
			}
			else if ( !v.Local && !from.Local && group.Length >= 2 )
			{
				if ( group[0] == a[6] && group[1] == a[7] && (group.Length != 2 && g.Length == 2 && group.Length == 3 && group[2] == a[8] || a[8] == '#' && group.Length == 2 && g.Length != 2) ) found.Add( v );
			}
		}
		if ( found.Count == 0 ) return null;
		if ( found.Count > 1 && Cfg.AtlantisOverride ) foreach ( var v in found ) if ( v.Kind == GateKind.Atlantis ) return v;
		return found[0];
	}

	public void Update( double now )
	{
		Now = now;
		foreach ( var g in Gates ) g.Update( now );
		foreach ( var g in Gates )
		{
			if ( !g.EH.Open ) continue;
			var (_, _, _) = GateData.KawooshDamage( g.Data.Kawoosh );
			var fwd = g.EH.Normal;
			if ( g.EH.KawooshActive( now ) )
				foreach ( var b in Bodies( g.Pos + fwd * (g.EH.KawooshRadius * 0.5), g.EH.KawooshRadius ) )
					if ( b.Alive && !b.NoDissolve && !b.AttachedToGate && (b.Pos - g.Pos).Dot( fwd ) > 0 )
					{
						if ( !b.GodMode ) { b.Alive = false; b.Health = 0; Kills.Add( b ); }
						if ( !b.IsPlayer ) b.Dissolved = true;
					}
			foreach ( var b in Bodies( g.Pos, g.Radius ) ) g.EH.Touch( b, now );
		}
	}

	/// <summary>Advance time in steps (test helper).</summary>
	public void Run( double from, double to, double dt = 0.1 ) { for ( var t = from; t <= to; t += dt ) Update( t ); }
}

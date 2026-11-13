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
	internal int Phase;   // 0 chevrons, 1 wait to open, 2 open, 3 closing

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
		double total = slow ? Data.DialFastTime * 3 : Data.DialFastTime;
		stepLen = total / Math.Max( 7, count );
		NextStep = Net.Now + stepLen;
		return true;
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
		Epoch++; Status = SgStatus.Failed; DialFailReason = reason; Chevrons = 0; Dialled = "";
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
		if ( Status == SgStatus.Idle || now < NextStep ) return;
		switch ( Phase )
		{
			case 0:
				Chevrons++;
				int count = Pending.EndsWith( '#' ) ? Pending.Length : Pending.Length + 1;
				if ( Chevrons - 1 < Pending.Length ) Dialled += Pending[Chevrons - 1];
				if ( Chevrons >= count )
				{
					// lock: resolve target now
					var t = Target;
					if ( t == null ) { Fail( "no gate" ); return; }
					if ( t.Active ) { Fail( "busy" ); return; }
					if ( Net.Cfg.DialBlocked && t.Blocked ) { Fail( "blocked" ); return; }
					if ( Buried ) { Fail( "buried" ); return; }
					Partner = t; t.Partner = this; t.Inbound = true; t.Status = SgStatus.Opening; t.Dialled = ""; t.Chevrons = count;
					Status = SgStatus.Opening; Phase = 1; NextStep = now + Data.OpeningDelay;
				}
				else NextStep = now + stepLen;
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
	void Failed() { Pending = ""; }

	void Reset( double now )
	{
		var p = Partner;
		Status = SgStatus.Idle; Phase = 0; Chevrons = 0; Dialled = ""; Inbound = false; Partner = null; EH.Open = false;
		if ( p != null && p.Partner == this ) { p.Status = SgStatus.Idle; p.Phase = 0; p.Chevrons = 0; p.Dialled = ""; p.Inbound = false; p.Partner = null; p.EH.Open = false; }
	}
}

/// <summary>DHD: buttons build the address, the red button dials/opens; the DHD drives its linked gate.</summary>
public sealed class SgDhd
{
	public SgGate? Gate;
	public Vec3 Pos;
	public string Entered = "";
	public SgDhd( SgGate? gate, Vec3 pos ) { Gate = gate; Pos = pos; }

	public bool InRange => Gate != null && (Gate.Pos - Pos).Length <= Gate.Net.Cfg.DhdRange;

	public bool Press( char symbol )
	{
		if ( Gate == null || !InRange ) return false;
		if ( symbol == '*' || symbol == '@' && Entered.Length == 0 && false ) return false;
		if ( symbol == '#' ) { return Dial(); }
		if ( Gate.Active ) { if ( Gate.IsOpen && !Gate.Inbound && symbol == '*' ) Gate.Abort(); return false; }
		if ( Entered.Length >= 8 || Entered.IndexOf( symbol ) >= 0 ) return false;
		Entered += symbol;
		return true;
	}

	/// <summary>Central (red) button: dial what has been entered; on an open outgoing gate close it.</summary>
	public bool Dial()
	{
		if ( Gate == null || !InRange ) return false;
		if ( Gate.IsOpen && !Gate.Inbound ) { Gate.Abort(); Entered = ""; return true; }
		if ( Gate.IsOpen && Gate.Inbound && Gate.Net.Cfg.DhdCloseIncoming ) { Gate.Partner?.Abort(); Entered = ""; return true; }
		if ( Gate.Active || Entered.Length < 6 ) return false;
		var a = Entered; Entered = "";
		return Gate.Dial( a.EndsWith( '#' ) ? a : a + "#" );
	}
}

public sealed class SgNetwork
{
	public SgConfig Cfg = new();
	public List<SgGate> Gates = new();
	public double Now;
	/// <summary>Spatial query used by the kawoosh to find bodies in front of a gate.</summary>
	public Func<Vec3, double, IEnumerable<SgBody>> Bodies = (_, _) => Array.Empty<SgBody>();
	public List<SgBody> Kills = new();

	public SgGate Add( string name, GateKind kind, string address, Vec3 pos, Ang ang, string group = "" )
	{
		var g = new SgGate( this, name, kind, address, pos, ang, group );
		Gates.Add( g ); return g;
	}

	/// <summary>StargateBase:FindGate. Address 6 chars + '#'. With the group system, 7-char addresses (no '#') reach other groups.</summary>
	public SgGate? FindGate( SgGate from, string address )
	{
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

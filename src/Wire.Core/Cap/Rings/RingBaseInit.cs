using System;
using System.Collections.Generic;

namespace Wire.Cap.Rings;

/// <summary>A bone of a ragdoll or vehicle (ring_base:GetBones): moved to the landing with the same offset.</summary>
public sealed class RingBone
{
	public Vec3 Pos;
	public RingBone( Vec3 pos ) { Pos = pos; }
}

/// <summary>Something near a ring transporter: a prop, player or ragdoll (an entity in ring_base:DoTeleport's FindInSphere).</summary>
public sealed class RingBody
{
	public object Handle;
	public string Class = "prop_physics";
	public Vec3 Pos, Velocity;
	public bool IsPlayer, HasPhysics = true, Parented, NotTeleportable, GateSpawnerProtected, ConstrainedToWorld, IsWorld;
	/// <summary>Vehicles and ragdolls: the physics objects that follow the entity.</summary>
	public List<RingBone>? Bones;
	public int Teleports;
	public RingBody( object handle, Vec3 pos ) { Handle = handle; Pos = pos; }
}

/// <summary>What a ring trace hit: the position (the end of the trace on a miss) and whether it was the world.</summary>
public readonly record struct RingHit( Vec3 Pos, bool World );

public enum RingPhase { Idle, Extending, Teleporting, Returning }

/// <summary>One of the five ring_ring entities of a ring_base.</summary>
public sealed class RingPart
{
	/// <summary>Where the ring spawns and returns to (StartPos).</summary>
	public Vec3 Start;
	/// <summary>Where GotoPos sends it, and the time (since DoRings) it leaves.</summary>
	public Vec3 Target;
	public double Leave;
	/// <summary>Seconds after the start of ReturnRings at which it flies home (ReturnPos).</summary>
	public double Return;
}

/// <summary>One ring_base_* entity (lua/entities/ring_base/init.lua).</summary>
public sealed class RingNode
{
	/// <summary>ring_base.ReturnRings: when each of the five rings is called back.</summary>
	public static readonly double[] ReturnTimes = { 0.2, 0.7, 1.0, 1.2, 1.4 };
	/// <summary>ring_base.DoRings: when each ring leaves (the rings that reach the ceiling leave the first one 0.1 s earlier).</summary>
	public static readonly double[] LeaveCeiling = { 3.6, 3.5, 3.0, 2.5, 2.0 };
	public static readonly double[] LeaveNormal = { 3.7, 3.5, 3.0, 2.5, 2.0 };
	/// <summary>Spacing of the rings along the axis (num = 20).</summary>
	public const double RingSpacing = 20;
	/// <summary>ring_ring.PhysicsSimulate: shadow control arriving in one second; the ring counts as arrived within 10 units (Think).</summary>
	public const double ArriveSeconds = 1, ArriveDistance = 10;

	public readonly RingNetwork Net;
	public string Class;
	public string? Address;
	public Vec3 Pos, Up = new( 0, 0, 1 );
	public bool Busy, Master, Laser, Removed;
	public RingPhase Phase;
	public double WireRange = 1024;
	public RingNode? Other;
	public Vec3 EndPos;               // world position of the teleport sphere (ENT.EndPos in world space)
	public HashSet<object> Ents = new();
	public RingPart[] Rings = new RingPart[0];
	/// <summary>The rings are heading for the ceiling (the trace hit something) instead of rising from the base.</summary>
	public bool Ceiling;
	/// <summary>How many of the five rings have reported their position (ENT.Ready).</summary>
	public int Ready;
	/// <summary>Net time DoRings / ReturnRings started, for the rings' own timelines.</summary>
	public double ExtendStart, ReturnStart = -1;
	internal double WaitTime;
	public bool WireActive => Phase != RingPhase.Idle;
	public bool WireUsable => !Busy;
	public int Dialled;
	/// <summary>The ori ring: OriFix 1 (the rings sit one step higher and the sphere 25 units up), the glowing material flashes on a teleport.</summary>
	public int OriFix => Class == "ring_base_ori" ? 1 : 0;
	/// <summary>Where the laser easter egg hit last.</summary>
	public Vec3 LaserEnd;

	public RingNode( RingNetwork net, string cls, Vec3 pos ) { Net = net; Class = cls; Pos = pos; }

	/// <summary>ENT:SetRingAddress: digits only, refused when another ring has the address.</summary>
	public bool SetAddress( string address )
	{
		var adr = Digits( address );
		foreach ( var r in Net.Rings ) if ( r != this && r.Address == adr ) return false;
		Address = adr; return true;
	}

	internal static string Digits( string s )
	{
		var sb = new System.Text.StringBuilder();
		foreach ( var c in s ) if ( c >= '0' && c <= '9' ) sb.Append( c );
		return sb.ToString();
	}

	/// <summary>ENT:Dial: "" dials the nearest free ring, otherwise the ring with that address. A non-numeric address fails.</summary>
	public bool Dial( string address )
	{
		if ( Busy ) return false;
		if ( address != "" )
		{
			var adr = Digits( address );
			return Start( adr != "" ? adr : " " );
		}
		return Start( "" );
	}

	/// <summary>ENT:StartSequence: find the partner, start polling for the rings, send both ring sets out.</summary>
	bool Start( string address )
	{
		WaitTime = Net.Now + 10;
		var nearest = Net.FindNearest( this, address );
		if ( nearest == null || nearest.Busy ) { Net.Failures++; Net.Raise( this, "ring_fail", Pos ); return false; }
		if ( nearest == this ) return false;
		Other = nearest; Master = true; nearest.Other = this; nearest.Master = false;
		ReadyChecks();
		DoRings(); nearest.DoRings();
		return true;
	}

	/// <summary>ENT:DoRings: busy, five rings spawn and leave one after the other; the teleport sphere is 50 units up, or at the ceiling the trace found.</summary>
	void DoRings()
	{
		Busy = true; Phase = RingPhase.Extending;
		ReturnStart = -1; ExtendStart = Net.Now;
		bool down = Up.Dot( new Vec3( 0, 0, -1 ) ) > 1 / Math.Sqrt( 2 );
		var start = down ? Pos - Up * 15 : Pos;
		Ents = new();
		Ready = 0;
		var hit = Net.Ceiling( Pos + Up * 110, Pos + Up * WireRange );
		var dist = (hit.Pos - Pos).Length;
		// "traceRes.HitWorld or (dist < 999 and dist > 100) and dir == -1": a world hit sends the rings to the ceiling whichever way the base faces
		Ceiling = hit.World || (dist < 999 && dist > 100 && down);
		var leave = Ceiling ? LeaveCeiling : LeaveNormal;
		Rings = new RingPart[5];
		for ( int k = 1; k <= 5; k++ )
		{
			var target = Ceiling
				? hit.Pos - Up * 110 + Up * RingSpacing * (k - OriFix)
				: Pos + Up * RingSpacing * (k + OriFix);
			var part = Rings[k - 1] = new RingPart { Start = start, Target = target, Leave = leave[k - 1], Return = ReturnTimes[k - 1] };
			// ring_ring:Think reports once it is within 10 units of the desired position; the shadow controller closes the gap exponentially
			var d = (target - start).Length;
			var arrive = d <= ArriveDistance ? 0 : ArriveSeconds * Math.Log( d / ArriveDistance );
			Net.At( Net.Now + part.Leave + arrive, () => { if ( !Removed ) Ready++; }, this );
		}
		EndPos = Ceiling ? hit.Pos - Up * 50 : Pos + Up * 50 + Up * OriFix * 25;
		// the ring_transporter2 sound and the start of the five rings: start point, ceiling hit, ceiling flag, ori offset
		Net.Raise( this, "ring_up", start, hit.Pos, Ceiling ? 1 : 0, OriFix );
	}

	/// <summary>ENT:ReadyChecks, polled every 0.2 s: both ring sets in place starts the teleport 0.3 s later, a dead partner or the 10 s timeout calls the rings back.</summary>
	internal void ReadyChecks()
	{
		if ( Removed ) return;
		if ( Other == null || Other.Removed )
		{
			if ( Ready == 5 ) { Net.At( Net.Now + 0.3, ReturnRings, this ); return; }
			Net.At( Net.Now + 0.2, ReadyChecks, this );
			return;
		}
		if ( Other.Ready == 5 && Ready == 5 )
		{
			var other = Other;
			Net.At( Net.Now + 0.3, DoTeleport, this );
			Net.At( Net.Now + 0.3, other.DoTeleport, other );
			foreach ( var h in Net.ConstrainedTo( this ) ) Ents.Add( h );
			foreach ( var h in Net.ConstrainedTo( other ) ) other.Ents.Add( h );
			Net.Raise( this, "ring_core", EndPos, other.EndPos, 1 );
			if ( other.Class == "ring_base_ori" ) Net.Raise( other, "ring_material", other.Pos );
			if ( Class == "ring_base_ori" ) Net.Raise( this, "ring_material", Pos );
			foreach ( var b in Net.Find( EndPos, 80 ) ) if ( b.IsPlayer ) Net.Raise( this, "ring_flash", b.Pos, default, 1, Net.NodeId( b ) );
		}
		else
		{
			if ( WaitTime < Net.Now )
			{
				ReturnRings();
				if ( Other is { Removed: false } o ) o.ReturnRings();
				return;
			}
			Net.At( Net.Now + 0.2, ReadyChecks, this );
		}
	}

	/// <summary>ENT:ReturnRings: the sound, the five rings flying home one after the other, free again after 3 s.</summary>
	internal void ReturnRings()
	{
		if ( Removed ) return;
		Net.Raise( this, "ring_down", Pos );
		if ( Phase != RingPhase.Returning ) { Phase = RingPhase.Returning; ReturnStart = Net.Now; }
		Net.At( Net.Now + 3, () => { if ( !Removed ) { Busy = false; Phase = RingPhase.Idle; Rings = new RingPart[0]; Net.Raise( this, "ring_up_anim", Pos ); } }, this );
		Ents = new();
	}

	bool Allowed( RingBody b, RingNode other )
	{
		if ( b.IsWorld ) return false;
		var c = b.Class.ToLowerInvariant();
		if ( Net.Disallowed.Contains( c ) || c.Contains( "stargate_" ) || c.Contains( "ring_" ) || RingNetwork.Protected.Contains( c ) ) return false;
		if ( other.Ents.Contains( b.Handle ) || Ents.Contains( b.Handle ) ) return false;
		if ( b.NotTeleportable || b.Parented || b.GateSpawnerProtected ) return false;
		if ( Net.PlayersOnly && !b.IsPlayer ) return false;
		return b.HasPhysics;
	}

	/// <summary>ENT:DoTeleport: everything within 80 units of the end position goes to the same offset at the other end.</summary>
	internal void DoTeleport()
	{
		if ( Removed ) return;
		var other = Other;
		if ( other == null ) { Ready = 0; Net.At( Net.Now + 0.1, ReturnRings, this ); return; }
		foreach ( var b in Net.Find( EndPos, 80 ) )
		{
			if ( !Allowed( b, other ) ) continue;
			Ents.Add( b.Handle );
			if ( !Net.AllowTeleport( b, this ) ) continue;
			if ( b.ConstrainedToWorld ) continue;
			var dest = other.EndPos + (b.Pos - EndPos);
			// stuck in ground fix: a hit within 5 units below lifts the body to the surface
			var ground = Net.Floor( dest, dest + new Vec3( 0, 0, -5 ) );
			if ( ground != null ) dest = ground.Value + new Vec3( 0, 0, 4 );
			if ( b.Bones != null )
				foreach ( var bone in b.Bones )
				{
					var bd = other.EndPos + (bone.Pos - EndPos);
					var g = Net.Floor( bd, bd + new Vec3( 0, 0, -5 ) );
					if ( g != null ) bd = g.Value + new Vec3( 0, 0, 10 );
					bone.Pos = bd;
				}
			b.Pos = dest; b.Teleports++;
			Net.Moved.Add( b );
			if ( b.IsPlayer ) Net.Raise( this, "ring_flash", dest, default, 0, Net.NodeId( b ) );
		}
		Phase = RingPhase.Teleporting;
		Net.At( Net.Now + 0.1, ReturnRings, this );
		Ready = 0;
		Dialled++;
	}

	// ---- wire inputs (TriggerInput) ----

	/// <summary>"Dial Closest": a true value dials the closest free ring when not busy.</summary>
	public void WireDialClosest( bool b ) { if ( b && !Busy ) Dial( "" ); }
	/// <summary>"Dial Address": a non empty value dials that address when not busy.</summary>
	public void WireDialAddress( string value ) { if ( !Busy && value != "" ) Dial( value ); }
	/// <summary>"Set Range": a true value sets the trace range when not busy.</summary>
	public void WireSetRange( double value ) { if ( value != 0 && !Busy ) WireRange = value; }
	/// <summary>"UnUsable": the busy flag follows the input.</summary>
	public void WireUnusable( bool b ) { Busy = b; }

	/// <summary>ENT:DoCallback: the dial menu / the panels call this; "1" range is the 1024 trace range.</summary>
	public void DoCallback( string address ) { if ( !Busy ) Dial( address ); }

	// ---- easter egg: the O'Neill beam ----

	/// <summary>ENT:StartLaser: busy and beaming straight up for 30 s.</summary>
	public void StartLaser()
	{
		Busy = true; Laser = true;
		Net.Raise( this, "ring_laser", Pos + Up * 20, Pos + Up * 20, 1 );
		laserToken = Net.Now;
		var tok = laserToken;
		Net.At( Net.Now + 30, () => { if ( laserToken == tok ) StopLaser(); }, this );
		NextLaser = Net.Now + 0.1;
	}

	/// <summary>ENT:StopLaser.</summary>
	public void StopLaser()
	{
		if ( !Laser && !Busy ) return;
		Laser = false; Busy = false;
		Net.Raise( this, "ring_laser", Pos, Pos, 0 );
	}
	double laserToken, NextLaser;

	internal void Update( double now )
	{
		if ( Laser && now >= NextLaser )
		{
			NextLaser = now + 0.1;
			// energy_laser:Think: trace straight up from 20 units above, blast damage 50 in 250 units at the end; shields take the hit
			var from = Pos + Up * 20;
			var hit = Net.LaserTrace( from, from + Up * 1e14, this );
			LaserEnd = hit;
			Net.Blast( this, hit, 250, 50 );
			Net.Raise( this, "ring_laser", from, hit, 2 );
		}
	}

	/// <summary>ENT:OnRemove: the partner loses its link and calls its rings back.</summary>
	internal void OnRemove()
	{
		Removed = true;
		if ( Other is { Removed: false, Busy: true } o )
		{
			o.Other = null;
			o.ReadyChecks();
		}
		if ( Laser ) { Laser = false; Net.Raise( this, "ring_laser", Pos, Pos, 0 ); }
	}
}

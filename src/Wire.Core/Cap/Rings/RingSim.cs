using System;
using System.Collections.Generic;

namespace Wire.Cap.Rings;

/// <summary>Something near a ring transporter: a prop, player or ragdoll (an entity in ring_base:DoTeleport's FindInSphere).</summary>
public sealed class RingBody
{
	public object Handle;
	public string Class = "prop_physics";
	public Vec3 Pos;
	public bool IsPlayer, HasPhysics = true, Parented, NotTeleportable, GateSpawnerProtected, ConstrainedToWorld, IsWorld;
	public int Teleports;
	public RingBody( object handle, Vec3 pos ) { Handle = handle; Pos = pos; }
}

public enum RingPhase { Idle, Extending, Teleporting, Returning }

/// <summary>One ring_base_* entity (lua/entities/ring_base/init.lua).</summary>
public sealed class RingNode
{
	public readonly RingNetwork Net;
	public string Class;
	public string? Address;
	public Vec3 Pos, Up = new( 0, 0, 1 );
	public bool Busy, Master, Unusable, Laser, Removed;
	public RingPhase Phase;
	public double WireRange = 1024;
	public RingNode? Other;
	public Vec3 EndPos;               // world position of the teleport sphere (ENT.EndPos in world space)
	public HashSet<object> Ents = new();
	internal double WaitTime, ReadyAt, StateUntil;
	public bool WireActive => Busy;
	public bool WireUsable => !Busy;
	public int Dialled;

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

	/// <summary>ENT:StartSequence: find the partner, send both ring sets out.</summary>
	bool Start( string address )
	{
		WaitTime = Net.Now + 10;
		var nearest = Net.FindNearest( this, address );
		if ( nearest == null || nearest.Busy ) { Net.Failures++; return false; }
		if ( nearest == this ) return false;
		Other = nearest; Master = true; nearest.Other = this; nearest.Master = false;
		Extend(); nearest.Extend();
		return true;
	}

	/// <summary>ENT:DoRings: busy, rings fly out; the teleport sphere is 50 units up, or at the ceiling when the ring faces down.</summary>
	void Extend()
	{
		Busy = true; Phase = RingPhase.Extending; Ents = new();
		bool down = Up.Dot( new Vec3( 0, 0, -1 ) ) > 1 / Math.Sqrt( 2 );
		if ( down )
		{
			var hit = Net.Ceiling( Pos + Up * 110, Pos + Up * WireRange );
			var d = hit == null ? double.MaxValue : (hit.Value - Pos).Length;
			EndPos = hit != null && d < 999 && d > 100 ? hit.Value - Up * 50 : Pos + Up * 50;
			ReadyAt = Net.Now + 3.6 + RingTravel;
		}
		else { EndPos = Pos + Up * 50; ReadyAt = Net.Now + 3.7 + RingTravel; }
		foreach ( var h in Net.ConstrainedTo( this ) ) Ents.Add( h );
	}

	/// <summary>Time the last ring needs to reach its station once it is released (the Lua waits for all five to report in).</summary>
	public const double RingTravel = 0.6;

	internal void Update( double now )
	{
		switch ( Phase )
		{
			case RingPhase.Extending:
				if ( Other == null || Other.Removed )
				{
					if ( now >= ReadyAt + 0.3 ) Return( now );
					break;
				}
				if ( Master && now >= Math.Max( ReadyAt, Other.ReadyAt ) + 0.3 && Other.Phase == RingPhase.Extending )
				{
					DoTeleport( now ); Other.DoTeleport( now );
				}
				else if ( now > WaitTime && Master ) { var o = Other; Return( now ); o?.Return( now ); }
				break;
			case RingPhase.Teleporting:
				if ( now >= StateUntil ) Return( now );
				break;
			case RingPhase.Returning:
				if ( now >= StateUntil ) { Busy = Unusable; Phase = RingPhase.Idle; Other = null; Master = false; }
				break;
		}
	}

	void Return( double now ) { Phase = RingPhase.Returning; StateUntil = now + 3; Ents = new(); }

	bool Allowed( RingBody b, RingNode other )
	{
		if ( b.IsWorld || !b.HasPhysics || b.Parented || b.NotTeleportable || b.GateSpawnerProtected ) return false;
		var c = b.Class.ToLowerInvariant();
		if ( Net.Disallowed.Contains( c ) || c.Contains( "stargate_" ) || c.Contains( "ring_" ) || RingNetwork.Protected.Contains( c ) ) return false;
		if ( other.Ents.Contains( b.Handle ) || Ents.Contains( b.Handle ) ) return false;
		if ( Net.PlayersOnly && !b.IsPlayer ) return false;
		return true;
	}

	/// <summary>ENT:DoTeleport: everything within 80 units of the end position goes to the same offset at the other end.</summary>
	void DoTeleport( double now )
	{
		var other = Other!;
		foreach ( var b in Net.Find( EndPos, 80 ) )
		{
			if ( !Allowed( b, other ) ) continue;
			Ents.Add( b.Handle );
			if ( b.ConstrainedToWorld ) continue;
			if ( !Net.AllowTeleport( b, this ) ) continue;
			var dest = other.EndPos + (b.Pos - EndPos);
			// stuck in ground fix: a hit within 5 units below lifts the body to the surface
			var ground = Net.Floor( dest, dest + new Vec3( 0, 0, -5 ) );
			if ( ground != null ) dest = ground.Value + new Vec3( 0, 0, 4 );
			b.Pos = dest; b.Teleports++;
			Net.Moved.Add( b );
		}
		Phase = RingPhase.Teleporting; StateUntil = now + 0.1;
		Dialled++;
	}
}

/// <summary>All ring transporters of a map plus the hooks into the game world.</summary>
public sealed class RingNetwork
{
	public static readonly HashSet<string> Protected = new()
	{
		"ramp", "func_door", "func_door_rotating", "func_movelinear", "func_rot_button", "func_rotating", "func_detail", "func_brush", "prop_door_rotating",
	};
	public readonly List<RingNode> Rings = new();
	public readonly List<RingBody> Moved = new();
	public readonly HashSet<string> Disallowed = new();
	public bool PlayersOnly;           // rings_players_only
	public double Now;
	public int Failures;
	public Func<Vec3, double, IEnumerable<RingBody>> Find = (_, _) => Array.Empty<RingBody>();
	public Func<Vec3, Vec3, Vec3?> Floor = (_, _) => null;
	public Func<Vec3, Vec3, Vec3?> Ceiling = (_, _) => null;
	public Func<RingNode, IEnumerable<object>> ConstrainedTo = _ => Array.Empty<object>();
	public Func<RingBody, RingNode, bool> AllowTeleport = (_, _) => true;

	public RingNode Add( string cls, Vec3 pos, string? address = null, Vec3? up = null )
	{
		var r = new RingNode( this, cls, pos );
		if ( up != null ) r.Up = up.Value;
		Rings.Add( r );
		if ( address != null ) r.SetAddress( address );
		return r;
	}

	public void Remove( RingNode r )
	{
		r.Removed = true; Rings.Remove( r );
		if ( r.Other is { Busy: true } o ) o.Other = null;
	}

	/// <summary>ENT:FindNearest. Empty address: nearest ring that is idle (the ring itself when none); otherwise the idle one with that address, or null.</summary>
	public RingNode? FindNearest( RingNode from, string address )
	{
		if ( address == "" )
		{
			RingNode best = from; double dist = -1;
			foreach ( var r in Rings )
			{
				if ( r == from || r.Busy || r.Laser ) continue;
				var d = (from.Pos - r.Pos).Length;
				if ( d < dist || dist < 0 ) { dist = d; best = r; }
			}
			return best;
		}
		foreach ( var r in Rings ) if ( r.Address == address && !r.Busy && !r.Laser ) return r;
		return null;
	}

	public void Update( double now )
	{
		Now = now;
		foreach ( var r in Rings.ToArray() ) r.Update( now );
	}
}

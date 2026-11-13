using System;
using System.Collections.Generic;

namespace Wire.Cap.Transport;

/// <summary>An entity a transporter may move.</summary>
public sealed class TpBody
{
	public object Handle;
	public string Class = "prop_physics", Model = "";
	public Vec3 Pos;
	public Ang Angles;
	public bool IsPlayer, IsNpc, HasPhysics = true, Parented, Protected, IsWorld, Moveable = true, Valid = true;
	public int Teleports;
	/// <summary>Everything constrained to it (including itself) with their motion state, for contraption rules.</summary>
	public List<TpBody> Constrained = new();
	public bool ConstrainedToWorld;
	public TpBody( object handle, Vec3 pos ) { Handle = handle; Pos = pos; }
}

/// <summary>atlantis_transporter (lua/entities/atlantis_transporter/init.lua).</summary>
public sealed class AtlNode
{
	public readonly AtlNetwork Net;
	public string Name = "", Group = "ATL", Destination = "";
	public bool Private, Local, Busy, Fail, DoorsOpen, DoorsLocked, OnlyClosed, NoAutoOpen, NoAutoClose, ShouldClose, ConsoleLocked, Wire_Active;
	public Vec3 Pos;
	public Ang Angles;
	public AtlNode? Target;
	public HashSet<object> Ents = new(), EntsTP = new();
	internal double TeleportAt = -1, BusyUntil = -1, OpenDoorsAt = -1, CloseDoorsAt = -1;
	internal bool PendingOpenDoors;
	public int Warnings, Arrivals;

	public AtlNode( AtlNetwork net, Vec3 pos, Ang ang ) { Net = net; Pos = pos; Angles = ang; }

	/// <summary>SetAtlName: names are unique; an empty name clears.</summary>
	public bool SetName( string name )
	{
		name = name.Trim();
		if ( name != "" ) foreach ( var n in Net.Nodes ) if ( n != this && n.Name == name ) return false;
		Name = name; return true;
	}

	public void SetGroup( string grp ) => Group = grp.Trim();

	public void ToggleDoors() { if ( !DoorsLocked || DoorsOpen ) DoorsOpen = !DoorsOpen; }

	/// <summary>ENT:FindTransporter: nearest public one in the group (or any when neither is local); by name when given.</summary>
	public AtlNode? FindTransporter( string name )
	{
		AtlNode? best = null; double dist = double.MaxValue;
		foreach ( var e in Net.Nodes )
		{
			if ( e == this ) continue;
			if ( name == "" )
			{
				if ( !e.Private && (e.Group == Group || (!Local && !e.Local)) )
				{
					var d = (Pos - e.Pos).Length;
					if ( d < dist ) { dist = d; best = e; }
				}
			}
			else if ( e.Name != "" && e.Name == name && (e.Group == Group || (!Local && !e.Local)) ) return e;
		}
		return best;
	}

	// The two corner points of ENT:FindPlayer / DoTeleport; FindInBox gets them ordered into an axis aligned box.
	(Vec3 Min, Vec3 Max) Box()
	{
		var (f, r, u) = SourceMath.AngleVectors( Angles );
		var a = Pos + r * 50;
		var b = Pos + f * -70 + u * 120 + r * -40;
		return (new Vec3( Math.Min( a.X, b.X ), Math.Min( a.Y, b.Y ), Math.Min( a.Z, b.Z ) ), new Vec3( Math.Max( a.X, b.X ), Math.Max( a.Y, b.Y ), Math.Max( a.Z, b.Z ) ));
	}

	public bool FindPlayer()
	{
		var (mn, mx) = Box();
		foreach ( var b in Net.FindBox( mn, mx ) ) if ( b.IsPlayer || b.IsNpc ) return true;
		return false;
	}

	/// <summary>ENT:Teleport: starts the sequence; both consoles teleport after the door animation.</summary>
	public bool Teleport()
	{
		if ( DoorsOpen && OnlyClosed || Busy ) return false;
		var t = FindTransporter( Destination );
		Target = t;
		if ( t == null || t.Busy ) { Warnings++; return false; }
		t.Target = this;
		Busy = true; t.Busy = true; ShouldClose = false;
		double dly = 1.3;
		if ( DoorsOpen ) { DoorsOpen = false; dly = 2.2; }
		if ( t.DoorsOpen ) { t.DoorsOpen = false; dly = 2.2; }
		EntsTP = new(); t.EntsTP = new();
		foreach ( var e in Net.Constrained( this ) ) Ents.Add( e );
		foreach ( var e in Net.Constrained( t ) ) t.Ents.Add( e );
		TeleportAt = Net.Now + dly;
		t.TeleportAt = Net.Now + dly + 0.0001;   // the Lua runs self first, then target (same timer callback)
		t.PendingOpenDoors = true; PendingOpenDoors = false;
		return true;
	}

	bool CanTeleport( TpBody b )
		=> !b.Model.Contains( '*' ) && !Net.Disallowed.Contains( b.Class ) && !b.Class.Contains( "stargate_" ) && !b.Class.Contains( "ring_" )
		&& !AtlNetwork.Protected.Contains( b.Class ) && !b.IsWorld && !Ents.Contains( b.Handle ) && !b.Protected && !b.Parented;

	void DoTeleport()
	{
		if ( Target != null )
		{
			Target.Fail = true;
			var (mn, mx) = Box();
			double dyaw = Target.Angles.Y - Angles.Y;
			foreach ( var v in Net.FindBox( mn, mx ) )
			{
				if ( Target.EntsTP.Contains( v.Handle ) ) continue;
				var local = SourceMath.WorldToLocal( v.Pos, new Ang( 0, 0, 0 ), Pos, Angles ).Pos;
				var pos = SourceMath.LocalToWorld( local, new Ang( 0, 0, 0 ), Target.Pos, Target.Angles ).Pos;
				if ( v.IsPlayer )
				{
					if ( !Net.AllowTeleport( v, this ) ) { Ents.Add( v.Handle ); continue; }
					v.Pos = pos + new Vec3( 0, 0, 4 );
					v.Angles = new Ang( v.Angles.P, v.Angles.Y + dyaw, v.Angles.R );
					EntsTP.Add( v.Handle ); Target.Fail = false; v.Teleports++; Net.Moved.Add( v );
				}
				else if ( (CanTeleport( v ) && v.HasPhysics) || v.IsNpc )
				{
					Ents.Add( v.Handle );
					if ( !Net.AllowTeleport( v, this ) ) continue;
					if ( v.ConstrainedToWorld ) continue;
					v.Pos = pos; v.Angles = new Ang( v.Angles.P, v.Angles.Y + dyaw, v.Angles.R );
					EntsTP.Add( v.Handle ); v.Teleports++; Net.Moved.Add( v );
					if ( v.IsNpc ) Target.Fail = false;
				}
			}
		}
		Ents = new();
		Wire_Active = true;
		Arrivals++;
		if ( Target != null && PendingOpenDoors && !Fail && !NoAutoOpen ) OpenDoorsAt = Net.Now + 1.6;
		BusyUntil = Net.Now + 1.6;
	}

	internal void Update( double now )
	{
		if ( TeleportAt >= 0 && now >= TeleportAt ) { TeleportAt = -1; DoTeleport(); }
		if ( OpenDoorsAt >= 0 && now >= OpenDoorsAt )
		{
			OpenDoorsAt = -1; ToggleDoors();
			if ( !NoAutoClose ) ShouldClose = true;
		}
		if ( BusyUntil >= 0 && now >= BusyUntil ) { BusyUntil = -1; Busy = false; Fail = false; Wire_Active = false; PendingOpenDoors = false; }
		// auto close: three seconds after the cabin empties
		if ( ShouldClose && !FindPlayer() )
		{
			if ( CloseDoorsAt < 0 ) { CloseDoorsAt = now + 3; ShouldClose = false; }
		}
		if ( CloseDoorsAt >= 0 && now >= CloseDoorsAt )
		{
			CloseDoorsAt = -1;
			if ( !FindPlayer() ) { if ( DoorsOpen ) ToggleDoors(); } else ShouldClose = true;
		}
		if ( DoorsLocked && DoorsOpen ) DoorsOpen = false;
	}
}

public sealed class AtlNetwork
{
	public static readonly HashSet<string> Protected = new()
	{
		"ramp", "func_door", "func_door_rotating", "func_movelinear", "func_rot_button", "func_rotating", "prop_door_rotating", "atlantis_transporter", "atlantis_transporter_doors",
	};
	public readonly List<AtlNode> Nodes = new();
	public readonly HashSet<string> Disallowed = new();
	public readonly List<TpBody> Moved = new();
	public double Now;
	public Func<Vec3, Vec3, IEnumerable<TpBody>> FindBox = (_, _) => Array.Empty<TpBody>();
	public Func<AtlNode, IEnumerable<object>> Constrained = _ => Array.Empty<object>();
	public Func<TpBody, AtlNode, bool> AllowTeleport = (_, _) => true;

	public AtlNode Add( Vec3 pos, Ang ang ) { var n = new AtlNode( this, pos, ang ); Nodes.Add( n ); return n; }
	public void Remove( AtlNode n ) { Nodes.Remove( n ); }
	public void Update( double now ) { Now = now; foreach ( var n in Nodes.ToArray() ) n.Update( now ); }
}

/// <summary>A jamming device (CapJammingDevice): blocks transport within its size unless the owner is immune.</summary>
public sealed record Jammer( Vec3 Pos, double Size, bool Enabled, bool Immunity, object? Owner );

/// <summary>The Asgard transporter (lua/entities/transporter.lua): beams what stands at one point to another point.</summary>
public sealed class AsgardTransporter
{
	public Vec3 Pos, Origin, Destination;
	public bool TeleportEverything;
	public double BusyTime = 5, Energy = double.MaxValue, Next;
	public object? Owner;
	public readonly HashSet<string> Disallowed = new();
	public HashSet<object> Exceptions = new();
	public int TargetsAtOrigin, TargetsAtDestination;
	public string LastResult = "";
	public Func<Vec3, double, IEnumerable<TpBody>> Find = (_, _) => Array.Empty<TpBody>();
	public Func<Vec3, double, IEnumerable<Jammer>> Jammers = (_, _) => Array.Empty<Jammer>();
	public Func<Vec3, bool> InWorld = _ => true;
	public Func<IEnumerable<object>> ConstrainedToSelf = () => Array.Empty<object>();
	public Func<TpBody, bool> Allow = _ => true;
	readonly List<(double At, TpBody Body, Vec3 Dest)> pending = new();
	public readonly List<TpBody> Moved = new();

	bool Valid( TpBody e )
	{
		if ( !e.HasPhysics || e.Protected || e.IsWorld || e.Parented ) return false;
		var c = e.Class.ToLowerInvariant();
		return !(Disallowed.Contains( c ) || c.StartsWith( "func_" ) || c.Contains( "func_" ) || e.Model.Contains( '*' ) || c == "prop_door_rotating");
	}

	/// <summary>ENT:FindObjects: players and NPCs; with Teleport Everything also valid props, whole small contraptions included.</summary>
	public Dictionary<object, TpBody> FindObjects( Vec3 pos, bool quick = false )
	{
		var objects = new Dictionary<object, TpBody>();
		foreach ( var e in Find( pos, 130 ) )
		{
			if ( !e.Valid || !Allow( e ) ) continue;
			if ( e.IsPlayer || e.IsNpc ) { objects[e.Handle] = e; continue; }
			if ( !TeleportEverything || Exceptions.Contains( e.Handle ) || !Valid( e ) ) continue;
			bool allow = true;
			if ( !quick )
			{
				if ( e.Constrained.Count < 50 )
				{
					foreach ( var v in e.Constrained )
					{
						if ( Exceptions.Contains( v.Handle ) ) { allow = false; break; }
						if ( v.HasPhysics && !v.Moveable ) { allow = false; break; }
					}
					if ( allow ) foreach ( var v in e.Constrained ) if ( v.HasPhysics && Valid( v ) ) objects[v.Handle] = v;
				}
				else allow = false;
			}
			if ( allow ) objects[e.Handle] = e;
		}
		return objects;
	}

	bool Jammed( Vec3 at )
	{
		foreach ( var j in Jammers( at, 1024 ) )
			if ( j.Enabled && (at - j.Pos).Length < j.Size && !(j.Immunity && Equals( j.Owner, Owner )) ) return true;
		return false;
	}

	/// <summary>ENT:Teleport(from, to): returns false (with the reason in <see cref="LastResult"/>) when nothing happens.</summary>
	public bool Teleport( Vec3 from, Vec3 to, double now )
	{
		if ( Next > now ) { LastResult = "busy"; return false; }
		if ( !InWorld( to ) ) { LastResult = "wrong"; return false; }
		if ( Jammed( from ) || Jammed( to ) ) { LastResult = "jamming"; return false; }
		Exceptions = new( ConstrainedToSelf() );
		var entities = FindObjects( from );
		TargetsAtOrigin = entities.Count;
		TargetsAtDestination = FindObjects( to, true ).Count;
		if ( entities.Count == 0 ) { LastResult = "nothing"; return false; }
		var distance = (from - to).Length;
		var needed = distance / 5 * entities.Count;
		if ( Energy < needed ) { LastResult = "energy"; return false; }
		Energy -= needed;
		Next = now + BusyTime;
		var diff = to - from;
		foreach ( var v in entities.Values )
		{
			var dest = v.Pos + diff + new Vec3( 0, 0, 1 );
			if ( !InWorld( dest ) ) continue;
			pending.Add( (now + 0.8, v, dest) );   // the body fades out and in for 0.8 s before it appears
		}
		LastResult = "ok";
		return true;
	}

	public void Update( double now )
	{
		for ( int i = pending.Count - 1; i >= 0; i-- )
		{
			var (at, b, dest) = pending[i];
			if ( now < at ) continue;
			pending.RemoveAt( i );
			if ( !b.Valid ) continue;
			b.Pos = dest; b.Teleports++; Moved.Add( b );
		}
	}

	public int Pending => pending.Count;
}

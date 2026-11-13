using System;
using System.Collections.Generic;

namespace Wire.Cap.Rings;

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
	/// <summary>The trace of DoRings from 110 units above the base to the range: the hit, or the end of the trace.</summary>
	public Func<Vec3, Vec3, RingHit> Ceiling = ( _, e ) => new RingHit( e, false );
	public Func<RingNode, IEnumerable<object>> ConstrainedTo = _ => Array.Empty<object>();
	public Func<RingBody, RingNode, bool> AllowTeleport = (_, _) => true;
	/// <summary>The laser trace: the end position of the beam.</summary>
	public Func<Vec3, Vec3, RingNode, Vec3> LaserTrace = ( _, e, _ ) => e;
	public Action<RingNode, Vec3, double, double> Blast = ( _, _, _, _ ) => { };
	/// <summary>Visible and audible events: (node, name, a, b, f, id).</summary>
	public Action<RingNode, string, Vec3, Vec3, double, int>? Fx;
	public Func<RingBody, int> NodeId = _ => 0;
	/// <summary>The panels' sounds: (panel, name, which).</summary>
	public Action<RingPanel, string, double>? PanelFx;
	/// <summary>ring_panel "menu" setting, ring "code" (the laser) and "class" (rings that answer it).</summary>
	public bool AllowMenu = true;
	public string LaserCode = "3571", LaserClasses = "ancient";

	/// <summary>The panels of <see cref="RingPanel"/>, ticked with the network.</summary>
	public readonly List<RingPanel> Panels = new();
	// scheduled actions (the Lua timer.Simple calls), kept in time order
	readonly List<(double At, long Seq, Action Run, RingNode? Owner)> timers = new();
	long seq;

	internal void RaisePanel( RingPanel p, string name, double f ) => PanelFx?.Invoke( p, name, f );

	internal void Raise( RingNode n, string name, Vec3 a, Vec3 b = default, double f = 0, int id = 0 ) => Fx?.Invoke( n, name, a, b, f, id );

	/// <summary>timer.Simple: runs <paramref name="run"/> at <paramref name="at"/>, unless its ring was removed meanwhile.</summary>
	internal void At( double at, Action run, RingNode? owner = null )
	{
		var item = (at, ++seq, run, owner);
		int i = timers.Count;
		while ( i > 0 && (timers[i - 1].At > at) ) i--;
		timers.Insert( i, item );
	}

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
		Rings.Remove( r );
		r.OnRemove();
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
		var tick = now;
		while ( timers.Count > 0 && timers[0].At <= tick )
		{
			var t = timers[0];
			timers.RemoveAt( 0 );
			Now = Math.Max( Now, t.At );
			if ( t.Owner is { Removed: true } ) continue;
			t.Run();
		}
		Now = now;
		foreach ( var r in Rings.ToArray() ) r.Update( now );
		foreach ( var p in Panels.ToArray() ) p.Update( now );
	}
}

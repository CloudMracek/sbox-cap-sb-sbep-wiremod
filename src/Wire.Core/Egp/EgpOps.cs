using System;
using System.Collections.Generic;
using Wire.E2;

namespace Wire.Egp;

/// <summary>A message the server would send to the clients (the umsg/net traffic of transmitreceive.lua), recorded for hosts and tests.</summary>
public sealed record EgpMessage( string Kind, Entities.EgpScreen Screen, object? Player, int Bytes, int Objects );

/// <summary>One entry of EGP.Queue[ply].</summary>
public sealed class EgpQueueItem
{
	public Entities.EgpScreen Ent = null!;
	public string Action = "";
	/// <summary>The objects of an "Object" item (a removal is an object with <see cref="EgpObject.Remove"/> set).</summary>
	public List<EgpObject> Objects = new();
	public object? Arg;
	public bool SkipToAdd;
}

/// <summary>EGP's global tables (EGP.Queue, Frames, IntervalCheck, ScrHW, RunByEGPQueue) for one world.</summary>
public sealed class EgpState
{
	public const int MaxObjects = 300, MaxVertices = 1024, MaxPerSec = 10000, FrameLimit = 256, TextLimit = 512;

	public readonly Dictionary<object, List<EgpQueueItem>> Queue = new( ReferenceEqualityComparer.Instance );
	public readonly Dictionary<object, Dictionary<object, List<EgpObject>>> Frames = new( ReferenceEqualityComparer.Instance );
	public readonly Dictionary<object, int> FrameCounts = new( ReferenceEqualityComparer.Instance );
	public readonly Dictionary<object, (double Bytes, double Time)> Interval = new( ReferenceEqualityComparer.Instance );
	public readonly Dictionary<object, double[]> ScrHW = new( ReferenceEqualityComparer.Instance );
	public readonly List<EgpMessage> Sent = new();
	public const int SentCap = 1000;

	public bool RunByQueue;
	public Entities.EgpScreen? RunByQueueEnt;
	public object? RunByQueuePlayer;
	double alreadyChecking = -1;
	readonly WireWorld world;

	public EgpState( WireWorld w )
	{
		world = w;
		w.Timers.Create( "EGP_Queue_Process", 1, 0, () =>
		{
			foreach ( var ply in new List<object>( Queue.Keys ) )
			{
				if ( ply is IGamePlayer p && !p.IsValid ) { Queue.Remove( ply ); continue; }
				SendQueueItem( ply );
			}
		} );
	}

	public static EgpState Of( WireWorld w )
	{
		if ( w.Globals.TryGetValue( "egp", out var o ) && o is EgpState s ) return s;
		var n = new EgpState( w );
		w.Globals["egp"] = n;
		return n;
	}

	// ---- queue ----
	List<EgpQueueItem> Q( object ply )
	{
		if ( !Queue.TryGetValue( ply, out var q ) ) Queue[ply] = q = new();
		return q;
	}

	public void AddQueueObject( Entities.EgpScreen ent, object ply, EgpObject obj )
	{
		var q = Q( ply );
		if ( q.Count > 0 )
		{
			var last = q[^1];
			if ( last.Ent == ent && last.Action == "Object" )
			{
				for ( int k = 0; k < last.Objects.Count; k++ )
				{
					var v = last.Objects[k];
					if ( v.Index == obj.Index && !v.Remove )
					{
						last.Objects[k] = obj;
						return;
					}
				}
				last.Objects.Add( obj );
				return;
			}
		}
		q.Add( new EgpQueueItem { Ent = ent, Action = "Object", Objects = new() { obj } } );
	}

	public void AddQueue( Entities.EgpScreen ent, object ply, string action, object? arg = null )
	{
		var q = Q( ply );
		if ( q.Count > 0 && q[^1].Ent == ent && q[^1].Action == action ) return;
		q.Add( new EgpQueueItem { Ent = ent, Action = action, Arg = arg } );
	}

	public void InsertQueue( Entities.EgpScreen ent, object ply, string action, object? arg = null, bool skipToAdd = false )
		=> Q( ply ).Insert( 0, new EgpQueueItem { Ent = ent, Action = action, Arg = arg, SkipToAdd = skipToAdd } );

	public void InsertQueueObjects( Entities.EgpScreen ent, object ply, List<EgpObject> objs )
	{
		var q = Q( ply );
		if ( q.Count > 0 && q[0].Ent == ent && q[0].Action == "Object" ) q[0].Objects.AddRange( objs );
		else q.Insert( 0, new EgpQueueItem { Ent = ent, Action = "Object", Objects = new( objs ) } );
	}

	public List<EgpQueueItem> QueueItemsForScreen( object ply, Entities.EgpScreen ent )
	{
		var r = new List<EgpQueueItem>();
		if ( Queue.TryGetValue( ply, out var q ) ) foreach ( var i in q ) if ( i.Ent == ent ) r.Add( i );
		return r;
	}

	// ---- interval ----
	/// <summary>EGP:CheckInterval(ply): false while the byte budget of the last second is used up.</summary>
	public bool CheckInterval( object ply )
	{
		Interval.TryGetValue( ply, out var t );
		var bytes = Math.Max( 0, t.Bytes - (world.CurTime - t.Time) * MaxPerSec );
		Interval[ply] = (bytes, world.CurTime);
		return bytes < MaxPerSec;
	}

	void Wrote( object ply, int bytes )
	{
		Interval.TryGetValue( ply, out var t );
		Interval[ply] = (t.Bytes + bytes, t.Time);
	}

	public double BytesLeft( object ply )
	{
		CheckInterval( ply );
		return MaxPerSec - Interval[ply].Bytes;
	}

	void Record( string kind, Entities.EgpScreen ent, object ply, int bytes, int objs )
	{
		Wrote( ply, bytes );
		if ( Sent.Count >= SentCap ) Sent.RemoveAt( 0 );
		Sent.Add( new EgpMessage( kind, ent, ply, bytes, objs ) );
	}

	/// <summary>EGP:SendQueueItem(ply): sends the head of the queue (or defers it while over the byte budget).</summary>
	public void SendQueueItem( object ply )
	{
		if ( !Queue.TryGetValue( ply, out var q ) || q.Count == 0 ) return;
		var item = q[0];
		q.RemoveAt( 0 );
		Run( item, ply );

		if ( world.CurTime != alreadyChecking )
		{
			alreadyChecking = world.CurTime;
			if ( QueueItemsForScreen( ply, item.Ent ).Count == 0 ) TriggerQueueChips( ply, item.Ent );
		}
	}

	void TriggerQueueChips( object ply, Entities.EgpScreen ent )
	{
		RunByQueue = true; RunByQueueEnt = ent; RunByQueuePlayer = ply;
		try
		{
			foreach ( var n in new List<WireNode>( world.Nodes ) )
			{
				if ( n is not E2Chip chip || chip.Context == null ) continue;
				if ( !E2.Lib.EntityLib.IsFriend( ply, chip.Context.Player ) ) continue;
				if ( chip.Context.Data.TryGetValue( "EGP", out var d ) && d is EgpChipData cd && cd.RunOnEgp.Contains( ent ) ) chip.Execute();
			}
		}
		finally { RunByQueue = false; RunByQueueEnt = null; RunByQueuePlayer = null; }
	}

	void Run( EgpQueueItem item, object ply )
	{
		var ent = item.Ent;
		if ( !ent.IsValid ) return;
		// every Send* checks the interval first and puts itself back at the head when over budget
		if ( !CheckInterval( ply ) ) { Q( ply ).Insert( 0, item ); return; }
		switch ( item.Action )
		{
			case "Object": SendObjects( item, ply ); return;
			case "ClearScreen": ent.RenderTable.Clear(); Record( "ClearScreen", ent, ply, 4, 0 ); break;
			case "SaveFrame": Record( "SaveFrame", ent, ply, 6, 0 ); break;
			case "LoadFrame": Record( "LoadFrame", ent, ply, 6, 0 ); break;
			case "SetScale":
				{
					var (x, y) = ((double[], double[]))item.Arg!;
					EgpOps.SetScale( ent, x, y );
					Record( "SetScale", ent, ply, 18, 0 );
					break;
				}
			case "MoveTopLeft": ent.TopLeft = (bool)item.Arg!; Record( "MoveTopLeft", ent, ply, 5, 0 ); break;
			case "EditFiltering": ent.GpuTextureFiltering = (int)(double)item.Arg!; Record( "EditFiltering", ent, ply, 5, 0 ); break;
			case "SetVertex": Record( "SetVertex", ent, ply, 8, 0 ); break;
			case "SetText": Record( "SetText", ent, ply, 8, 0 ); break;
		}
		SendQueueItem( ply );
	}

	void SendObjects( EgpQueueItem item, object ply )
	{
		var ent = item.Ent;
		var objs = item.Objects;
		var bytes = 6;
		var reorder = false;
		foreach ( var o in objs )
		{
			bytes += o.Remove ? 3 : 10 + (o.F.TryGetValue( "vertices", out var vs ) && vs is List<EgpVertex> l ? l.Count * 4 : 0);
			if ( o.Remove ) continue;
			if ( o.ChangeOrder != null ) reorder = true;
			if ( o.F.TryGetValue( "text", out var t ) && t is string s && s.Length > 1024 )
				InsertQueue( ent, ply, "SetText", o.Index );
			if ( o is EgpPoly p && p.VerticesUpdate )
			{
				if ( p.Vertices.Count <= 255 ) p.VerticesUpdate = false;
				else InsertQueue( ent, ply, "SetVertex", o.Index );
			}
		}
		Record( "Object", ent, ply, bytes, objs.Count );
		if ( reorder ) EgpOps.PerformReorder( ent );
		SendQueueItem( ply );
	}
}

/// <summary>self.data.EGP of an E2 chip.</summary>
public sealed class EgpChipData
{
	public readonly HashSet<Entities.EgpScreen> RunOnEgp = new();
	public readonly List<Entities.EgpScreen> UpdatesNeeded = new();
}

/// <summary>EGP.* helper functions (usefulfunctions.lua, parenting.lua, objects.lua).</summary>
public static class EgpOps
{
	public static double Round( double v ) => Math.Floor( v + 0.5 );

	public static bool ValidEgp( Entities.EgpScreen? e ) => e != null && e.IsValid && e.IsEgp;

	/// <summary>EGP:HasObject(ent, index): (found, 1-based position, object).</summary>
	public static (bool Ok, int Pos, EgpObject? Obj) HasObject( Entities.EgpScreen? ent, object? index )
	{
		if ( !ValidEgp( ent ) || ent!.RenderTable.Count == 0 ) return (false, 0, null);
		double idx;
		if ( index is EgpObject o )
		{
			if ( !o.IsValid || o.Egp != ent ) return (false, 0, null);
			idx = o.Index;
		}
		else if ( index is double d ) idx = Math.Clamp( Round( d ), 1, EgpState.MaxObjects );
		else return (false, 0, null);
		for ( int i = 0; i < ent.RenderTable.Count; i++ )
			if ( ent.RenderTable[i].Index == idx ) return (true, i + 1, ent.RenderTable[i]);
		return (false, 0, null);
	}

	/// <summary>EGP:CreateObject(ent, class, settings): edits the object at that index when the class matches, replaces it otherwise, appends when new.</summary>
	public static (bool Ok, EgpObject? Obj) Create( Entities.EgpScreen ent, EgpClass cls, Dictionary<string, object?> settings )
	{
		var index = Math.Clamp( Round( settings.TryGetValue( "index", out var iv ) && iv is double d ? d : 1 ), 1, EgpState.MaxObjects );
		settings["index"] = index;
		var (ok, pos, cur) = HasObject( ent, index );
		if ( ok && cur != null )
		{
			if ( cur.Class == cls )
			{
				settings.Remove( "index" );
				var r = cur.EditObject( settings );
				return (r, cur);
			}
			var nobj = Make( ent, cls, settings, (int)index );
			ent.RenderTable[pos - 1] = nobj;
			return (true, nobj);
		}
		var n = Make( ent, cls, settings, (int)index );
		ent.RenderTable.Add( n );
		return (true, n);
	}

	static EgpObject Make( Entities.EgpScreen ent, EgpClass cls, Dictionary<string, object?> settings, int index )
	{
		var o = EgpObject.Instance( cls );
		settings.Remove( "index" );
		o.EditObject( settings );
		o.Index = index;
		o.Egp = ent;
		return o;
	}

	/// <summary>EGP:SetOrder(ent, from, to, dir): <paramref name="from"/> is the position in the render table (1-based).</summary>
	public static bool SetOrder( Entities.EgpScreen ent, int from, double to, double dir = 0 )
	{
		if ( ent.RenderTable.Count == 0 ) return false;
		if ( from < 1 || from > ent.RenderTable.Count ) return false;
		to = Math.Clamp( Round( to ), 1, ent.RenderTable.Count );
		ent.RenderTable[from - 1].ChangeOrder = (to, dir);
		return true;
	}

	/// <summary>EGP.PerformReorder(ent): moves the flagged objects to their requested positions.</summary>
	public static void PerformReorder( Entities.EgpScreen ent )
	{
		var done = new Dictionary<int, int>();
		var maxn = ent.RenderTable.Count;
		for ( int i = 1; i <= ent.RenderTable.Count; i++ ) ReorderEx( ent, i, maxn, done );
	}

	static int? ReorderEx( Entities.EgpScreen ent, int originIdx, int maxn, Dictionary<int, int> done )
	{
		if ( originIdx < 1 || originIdx > ent.RenderTable.Count ) return null;
		var obj = ent.RenderTable[originIdx - 1];
		var idx = obj.Index;
		if ( done.TryGetValue( idx, out var prev ) ) return prev;
		done[idx] = originIdx;
		if ( obj.ChangeOrder == null ) return null;
		var (target, dir) = obj.ChangeOrder.Value;
		double targetIdx;
		if ( dir == 0 ) targetIdx = target;
		else
		{
			var (ok, k, _) = HasObject( ent, target );
			if ( ok ) targetIdx = (ReorderEx( ent, k, maxn, done ) ?? k) + dir;
			else targetIdx = target;
		}
		if ( targetIdx > 0 )
		{
			var t = (int)Math.Clamp( targetIdx, 1, maxn );
			if ( originIdx != t )
			{
				ent.RenderTable.RemoveAt( originIdx - 1 );
				ent.RenderTable.Insert( t - 1, obj );
			}
			obj.ChangeOrder = null;
			done[idx] = t;
			return t;
		}
		return originIdx;
	}

	// ---- parenting ----
	public static bool CheckParents( Entities.EgpScreen ent, EgpObject child, double parentIndex )
	{
		var seen = new HashSet<double>();
		double cur = parentIndex;
		while ( cur != 0 && cur != -1 )
		{
			if ( cur == child.Index ) return false;
			if ( !seen.Add( cur ) ) return false;
			var (ok, _, p) = HasObject( ent, cur );
			if ( !ok || p == null ) return true;
			cur = p.NumOr( "parent", 0 );
		}
		return true;
	}

	/// <summary>EGP:SetParent(ent, index, parentindex): index and parentindex are object indexes (numbers) or objects.</summary>
	public static (bool Ok, EgpObject? Obj) SetParent( Entities.EgpScreen ent, object index, object parentindex )
	{
		EgpObject? v;
		bool ok;
		if ( index is double ) (ok, _, v) = HasObject( ent, index );
		else { v = index as EgpObject; ok = v != null; }
		if ( !ok || v == null ) return (false, null);
		if ( parentindex is double pd && pd == -1 )
			return v.Set( "parent", -1.0 ) ? (true, v) : (false, null);
		double pi;
		if ( parentindex is double pn )
		{
			if ( !HasObject( ent, pn ).Ok ) return (false, null);
			pi = pn;
		}
		else if ( parentindex is EgpObject po ) pi = po.Index;
		else return (false, null);
		v.AddParentIndexes();
		pi = Math.Clamp( pi, 1, EgpState.MaxObjects );
		if ( v.Num( "parent" ) == pi ) return (false, null);
		if ( v.Num( "parent" ) == v.Index ) return (false, null);
		if ( !CheckParents( ent, v, pi ) ) return (false, null);
		return v.Set( "parent", pi ) ? (true, v) : (false, null);
	}

	/// <summary>EGP:UnParent(ent, index): the object (or its index) loses its parent and keeps its screen position.</summary>
	public static (bool Ok, EgpObject? Obj) UnParent( Entities.EgpScreen ent, object index )
	{
		EgpObject? v;
		bool ok;
		if ( index is double ) (ok, _, v) = HasObject( ent, index );
		else { v = index as EgpObject; ok = v != null && v.IsValid; }
		if ( !ok || v == null ) return (false, null);
		var (hasV, pos, _) = GetGlobalPos( ent, v );
		v.RemoveParentIndexes( hasV );
		if ( v.NumOr( "parent", 0 ) == 0 ) return (false, null);
		return v.EditObject( ("x", pos.X), ("y", pos.Y), ("angle", pos.Angle), ("parent", 0.0) ) ? (true, v) : (false, null);
	}

	public static bool UnParent( Entities.EgpScreen ent, EgpObject obj ) => UnParent( ent, (object)obj ).Ok;

	/// <summary>EGP:GetGlobalPos(ent, obj): (has vertices, (x, y, angle)); parents are applied up the chain.</summary>
	public static (bool HasVertices, (double X, double Y, double Angle) Pos, EgpObject? Obj) GetGlobalPos( Entities.EgpScreen ent, EgpObject obj )
		=> GetGlobalPos( ent, obj, 0 );

	static (bool, (double X, double Y, double Angle), EgpObject?) GetGlobalPos( Entities.EgpScreen ent, EgpObject obj, int depth )
	{
		var hasV = obj.Class!.HasVertices;
		var parent = obj.NumOr( "parent", 0 );
		if ( !obj.IsParented || parent == 0 || depth > 32 )
			return (hasV, (obj.NumOr( "x", 0 ), obj.NumOr( "y", 0 ), obj.NumOr( "angle", 0 )), obj);

		double lx = obj.Num( "_x" ) ?? 0, ly = obj.Num( "_y" ) ?? 0, la = obj.Num( "_angle" ) ?? 0;
		if ( parent == -1 )
		{
			var (p, a) = SourceMath.LocalToWorld( new Vec3( lx, ly, 0 ), new Ang( 0, la, 0 ), new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
			return (hasV, (p.X, p.Y, -a.Y), obj);
		}
		var (ok, _, pobj) = HasObject( ent, parent );
		if ( !ok || pobj == null )
		{
			var (ok1, _, first) = HasObject( ent, 1.0 );
			if ( !ok1 || first == null || first == obj ) return (hasV, (obj.NumOr( "x", 0 ), obj.NumOr( "y", 0 ), obj.NumOr( "angle", 0 )), obj);
			pobj = first;
		}
		var (_, pp, _) = GetGlobalPos( ent, pobj, depth + 1 );
		var (wp, wa) = SourceMath.LocalToWorld( new Vec3( lx, ly, 0 ), new Ang( 0, -la, 0 ), new Vec3( pp.X, pp.Y, 0 ), new Ang( 0, -pp.Angle, 0 ) );
		return (hasV, (wp.X, wp.Y, -wa.Y), obj);
	}

	/// <summary>EGP:GetGlobalVertices(ent, obj): the vertices (poly) or pair coordinates (line) in screen space.</summary>
	public static (bool Ok, List<EgpVertex> Vertices)? GetGlobalVertices( Entities.EgpScreen ent, EgpObject obj )
	{
		if ( !obj.Class!.HasVertices ) return null;
		var fake = obj.NumOr( "parent", 0 ) != 0 && obj.IsParented;
		var src = MakeArray( obj, fake );
		var (_, gp, _) = GetGlobalPos( ent, obj );
		double ox = fake ? obj.Num( "_x" ) ?? obj.NumOr( "x", 0 ) : obj.NumOr( "x", 0 );
		double oy = fake ? obj.Num( "_y" ) ?? obj.NumOr( "y", 0 ) : obj.NumOr( "y", 0 );
		var gvec = new Vec3( gp.X, gp.Y, 0 );
		var ang = new Ang( 0, obj.NumOr( "angle", 0 ) - gp.Angle, 0 );
		var r = new List<EgpVertex>();
		foreach ( var v in src )
		{
			var (p, _) = SourceMath.LocalToWorld( new Vec3( v.X - ox, v.Y - oy, 0 ), new Ang( 0, 0, 0 ), gvec, ang );
			r.Add( new EgpVertex( p.X, p.Y, v.U, v.V ) );
		}
		return (true, r);
	}

	static List<EgpVertex> MakeArray( EgpObject obj, bool fake )
	{
		var r = new List<EgpVertex>();
		var c = obj.Class!;
		if ( c.VerticesField != null )
		{
			var key = fake && obj.F.ContainsKey( "_" + c.VerticesField ) ? "_" + c.VerticesField : c.VerticesField;
			foreach ( var v in (List<EgpVertex>)obj.F[key]! ) r.Add( v.Clone() );
		}
		else if ( c.VerticesPairs != null )
		{
			foreach ( var p in c.VerticesPairs )
			{
				var a = obj.Num( fake ? "_" + p[0] : p[0] ) ?? obj.Num( p[0] );
				var b = obj.Num( fake ? "_" + p[1] : p[1] ) ?? obj.Num( p[1] );
				if ( a != null && b != null ) r.Add( new EgpVertex( a.Value, b.Value ) );
			}
		}
		return r;
	}

	/// <summary>EGP.WorldToLocal(object, x, y): the point relative to the object's global position, turned by its global angle.</summary>
	public static (double X, double Y) WorldToLocal( EgpObject obj, double x, double y )
	{
		var (_, p, _) = GetGlobalPos( obj.Egp!, obj );
		x -= p.X; y -= p.Y;
		var theta = p.Angle * Math.PI / 180;
		if ( theta != 0 )
		{
			double c = Math.Cos( theta ), sn = Math.Sin( theta );
			(x, y) = (x * c - y * sn, y * c + x * sn);
		}
		return (x, y);
	}

	// ---- scaling ----
	/// <summary>EGP:SetScale(ent, x, y)</summary>
	public static void SetScale( Entities.EgpScreen ent, double[] x, double[] y )
	{
		ent.XScale = new[] { x[0], x[1] };
		ent.YScale = new[] { y[0], y[1] };
		ent.Scaling = x[0] != 0 || x[1] != 512 || y[0] != 0 || y[1] != 512;
	}

	/// <summary>EGP:IsAllowed(E2, Ent)</summary>
	public static bool IsAllowed( E2Context s, Entities.EgpScreen? ent )
	{
		if ( !ValidEgp( ent ) || s.Entity == null || !s.Entity.IsValid ) return false;
		var owner = ent!.EgpOwner ?? ent.Ply;
		return ReferenceEquals( owner, s.Player ) || E2.Lib.EntityLib.IsFriend( owner, s.Player );
	}

	// ---- frames ----
	public static bool SaveFrame( EgpState st, object ply, Entities.EgpScreen ent, object index )
	{
		if ( !st.Frames.TryGetValue( ply, out var fr ) ) st.Frames[ply] = fr = new();
		st.FrameCounts.TryGetValue( ply, out var count );
		var has = fr.ContainsKey( index );
		if ( count > EgpState.FrameLimit && !has ) return false;
		if ( !has ) st.FrameCounts[ply] = count + 1;
		fr[index] = CopyTable( ent.RenderTable );
		return true;
	}

	public static (bool Ok, List<EgpObject>? Frame) LoadFrame( EgpState st, object ply, object index )
	{
		if ( !st.Frames.TryGetValue( ply, out var fr ) ) { st.Frames[ply] = new(); return (false, null); }
		return fr.TryGetValue( index, out var f ) ? (true, CopyTable( f )) : (false, null);
	}

	public static List<EgpObject> CopyTable( List<EgpObject> t )
	{
		var r = new List<EgpObject>( t.Count );
		foreach ( var o in t ) r.Add( o.Copy() );
		return r;
	}

	/// <summary>EGP:IsDifferent(a, b): upstream's comparison only separates empty from non-empty tables.</summary>
	public static bool IsDifferent( List<EgpObject> a, List<EgpObject> b ) => !(a.Count == 0 && b.Count == 0);

	// ---- DoAction ----
	/// <summary>EGP:DoAction(Ent, E2, Action, ...), with the E2 op costs added to <c>s.Prf</c>.</summary>
	public static void DoAction( Entities.EgpScreen ent, E2Context s, string action, object? a1 = null, object? a2 = null )
	{
		var st = EgpState.Of( ent.World );
		var ply = s.Player!;
		switch ( action )
		{
			case "SendObject":
				{
					var obj = a1 as EgpObject;
					if ( obj == null || obj.NoDraw ) return;
					if ( s.Entity != null && s.Entity.IsValid ) s.Prf += 30;
					st.AddQueueObject( ent, ply, obj );
					break;
				}
			case "RemoveObject":
				{
					var idx = (double)a1!;
					int remove = -1;
					for ( int i = 0; i < ent.RenderTable.Count; i++ )
					{
						s.Prf += 0.3;
						var v = ent.RenderTable[i];
						if ( v.Index == idx ) remove = i;
						else if ( v.Num( "parent" ) == idx ) UnParent( ent, v );
					}
					if ( remove >= 0 ) ent.RenderTable.RemoveAt( remove );
					st.AddQueueObject( ent, ply, EgpObject.MakeRemoval( (int)idx ) );
					break;
				}
			case "ClearScreen":
				{
					if ( s.Entity != null && s.Entity.IsValid ) s.Prf += 20;
					if ( st.Queue.TryGetValue( ply, out var q ) )
						for ( int i = 0; i < q.Count; )
							if ( q[i].Ent == ent ) { s.Prf += 0.3; q.RemoveAt( i ); } else i++;
					ent.RenderTable = new();
					st.AddQueue( ent, ply, "ClearScreen" );
					break;
				}
			case "SaveFrame":
				{
					if ( a1 == null ) return;
					if ( s.Entity != null && s.Entity.IsValid ) s.Prf += 10;
					if ( SaveFrame( st, ply, ent, a1 ) ) st.AddQueue( ent, ply, "SaveFrame", a1 );
					break;
				}
			case "LoadFrame":
				{
					if ( a1 == null ) return;
					if ( s.Entity != null && s.Entity.IsValid ) s.Prf += 10;
					var (ok, frame) = LoadFrame( st, ply, a1 );
					if ( ok ) ent.RenderTable = frame!;
					st.AddQueue( ent, ply, "LoadFrame", a1 );
					break;
				}
			case "SetScale": st.AddQueue( ent, ply, "SetScale", ((double[])a1!, (double[])a2!) ); break;
			case "MoveTopLeft": st.AddQueue( ent, ply, "MoveTopLeft", a1 ); break;
			case "EditFiltering": st.AddQueue( ent, ply, "EditFiltering", a1 ); break;
		}
	}
}

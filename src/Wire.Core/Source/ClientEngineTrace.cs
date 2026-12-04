using System;
using System.Collections.Generic;
using System.IO;
using Vector = System.Numerics.Vector3;

namespace Wire.Source;

// enginetrace->GetPointContents / UTIL_TraceModel for the client precipitation code.
// The data is the map's own BSP: tools/maps/ents.py writes <map>.collision (world node tree with leaf contents, and the
// brush planes of every func_precipitation model). GetPointContents is CM_PointContents over that tree.
// GAP: contents of solid entities (CEngineTrace::GetPointContents ORs them in) are not included; hull traces are lines.
public static class ClientEngineTrace
{
	public const int CONTENTS_EMPTY = 0;
	public const int CONTENTS_SOLID = 0x1;
	public const int CONTENTS_GRATE = 0x8;
	const float DIST_EPSILON = 0.03125f;

	struct Node { public Vector n; public float dist; public int c0, c1; }
	class Brush { public int contents; public List<(Vector n, float d)> sides = new(); }

	static Node[] s_nodes = Array.Empty<Node>();
	static int[] s_leafContents = Array.Empty<int>();
	static readonly Dictionary<int, List<Brush>> s_models = new();

	public static bool Loaded => s_nodes.Length > 0;

	public static void Load( byte[] data )
	{
		s_models.Clear();
		using var r = new BinaryReader( new MemoryStream( data ) );
		if ( r.ReadUInt32() != 0x4C4F434B ) { s_nodes = Array.Empty<Node>(); return; } // "KCOL"
		int nn = (int)r.ReadUInt32(), nl = (int)r.ReadUInt32(), nm = (int)r.ReadUInt32();
		s_nodes = new Node[nn];
		for ( int i = 0; i < nn; i++ )
		{
			s_nodes[i].n = new Vector( r.ReadSingle(), r.ReadSingle(), r.ReadSingle() );
			s_nodes[i].dist = r.ReadSingle();
			s_nodes[i].c0 = r.ReadInt32();
			s_nodes[i].c1 = r.ReadInt32();
		}
		s_leafContents = new int[nl];
		for ( int i = 0; i < nl; i++ ) s_leafContents[i] = r.ReadInt32();
		for ( int m = 0; m < nm; m++ )
		{
			int model = (int)r.ReadUInt32();
			int nb = (int)r.ReadUInt32();
			var list = new List<Brush>();
			for ( int b = 0; b < nb; b++ )
			{
				var br = new Brush { contents = r.ReadInt32() };
				int ns = (int)r.ReadUInt32();
				for ( int s = 0; s < ns; s++ )
					br.sides.Add( (new Vector( r.ReadSingle(), r.ReadSingle(), r.ReadSingle() ), r.ReadSingle()) );
				list.Add( br );
			}
			s_models[model] = list;
		}
	}

	// CM_PointContents: walk the node tree, negative child = -1-leaf.
	public static int GetPointContents( Vector p )
	{
		if ( s_nodes.Length == 0 ) return CONTENTS_EMPTY;
		int num = 0;
		while ( num >= 0 )
		{
			ref var n = ref s_nodes[num];
			num = Vector.Dot( n.n, p ) - n.dist >= 0 ? n.c0 : n.c1;
		}
		int leaf = -1 - num;
		return leaf >= 0 && leaf < s_leafContents.Length ? s_leafContents[leaf] : CONTENTS_EMPTY;
	}

	public struct TraceResult { public float fraction; public bool startsolid, allsolid; }

	// UTIL_TraceModel( vecStart, vecEnd, mins, maxs, ent, COLLISION_GROUP_NONE, &tr ): ray against the model's brushes (CM_ClipBoxToBrush with a point box).
	public static TraceResult TraceModel( int model, Vector start, Vector end )
	{
		var tr = new TraceResult { fraction = 1 };
		if ( !s_models.TryGetValue( model, out var brushes ) ) return tr;
		foreach ( var b in brushes )
		{
			float enter = -1, leave = 1;
			bool getout = false, startout = false;
			bool ok = true;
			foreach ( var (n, d) in b.sides )
			{
				float d1 = Vector.Dot( n, start ) - d, d2 = Vector.Dot( n, end ) - d;
				if ( d2 > 0 ) getout = true;
				if ( d1 > 0 ) startout = true;
				if ( d1 > 0 && (d2 >= DIST_EPSILON || d2 >= d1) ) { ok = false; break; }
				if ( d1 <= 0 && d2 <= 0 ) continue;
				if ( d1 > d2 )
				{
					float f = (d1 - DIST_EPSILON) / (d1 - d2);
					if ( f < 0 ) f = 0;
					if ( f > enter ) enter = f;
				}
				else
				{
					float f = (d1 + DIST_EPSILON) / (d1 - d2);
					if ( f > 1 ) f = 1;
					if ( f < leave ) leave = f;
				}
			}
			if ( !ok ) continue;
			if ( !startout )
			{
				tr.startsolid = true;
				if ( !getout ) tr.allsolid = true;
				tr.fraction = 0;
				return tr;
			}
			if ( enter < leave && enter > -1 && enter < tr.fraction )
				tr.fraction = enter < 0 ? 0 : enter;
		}
		return tr;
	}
}

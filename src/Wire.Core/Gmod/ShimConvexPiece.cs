using System;
using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>
/// One convex piece of the vphysics solid of a model (a .phy file: <see cref="ModelHulls"/>, read by tools/cap/phy-hulls.py): its vertices in the
/// frame of the model and the triangles of its hull. The engine layer answers no shape for a scripted model, so a trigger entity
/// (Entity:SetTrigger on a SOLID_VPHYSICS model, the event horizon) is tested against the piece itself: <see cref="Intersects"/> is the
/// separating axis test of the piece against a convex point set (the corners of an entity's collision box), in the frame of the model.
/// The piece may be flat (the horizon of the Orlin gate has no thickness): the face normals and edge directions stand for it all the same.
/// </summary>
public sealed class ConvexPiece
{
	public readonly Vec3[] Vertices;
	public readonly int[] Triangles;
	/// <summary>The largest distance of a vertex from the origin of the model.</summary>
	public readonly double Radius;
	readonly Vec3[] normals;
	readonly Vec3[] edges;

	public ConvexPiece( Vec3[] vertices, int[] triangles )
	{
		Vertices = vertices;
		Triangles = triangles;
		foreach ( var v in vertices ) Radius = Math.Max( Radius, v.Length );
		var n = new List<Vec3>();
		var e = new List<Vec3>();
		var seenN = new HashSet<(long, long, long)>();
		var seenE = new HashSet<(long, long, long)>();
		for ( int i = 0; i + 2 < triangles.Length; i += 3 )
		{
			var a = vertices[triangles[i]]; var b = vertices[triangles[i + 1]]; var c = vertices[triangles[i + 2]];
			Add( n, seenN, ( b - a ).Cross( c - a ) );
			Add( e, seenE, b - a ); Add( e, seenE, c - b ); Add( e, seenE, a - c );
		}
		normals = n.ToArray();
		edges = e.ToArray();
	}

	/// <summary>Adds the direction once (a direction and its opposite are the same axis); degenerate ones are dropped.</summary>
	static void Add( List<Vec3> list, HashSet<(long, long, long)> seen, Vec3 v )
	{
		var l = v.Length;
		if ( l < 1e-6 ) return;
		var d = v / l;
		if ( d.X < -1e-9 || ( Math.Abs( d.X ) <= 1e-9 && ( d.Y < -1e-9 || ( Math.Abs( d.Y ) <= 1e-9 && d.Z < 0 ) ) ) ) d = -d;
		if ( seen.Add( ((long)Math.Round( d.X * 1e4 ), (long)Math.Round( d.Y * 1e4 ), (long)Math.Round( d.Z * 1e4 )) ) ) list.Add( d );
	}

	/// <summary>
	/// True when the convex hull of <paramref name="points"/> touches this piece. <paramref name="axes"/> are the edge directions of the point set
	/// (the three edges of a box); both in the frame of the model.
	/// </summary>
	public bool Intersects( IReadOnlyList<Vec3> points, IReadOnlyList<Vec3> axes )
	{
		foreach ( var n in normals ) if ( Separated( n, points ) ) return false;
		foreach ( var a in axes ) if ( Separated( a, points ) ) return false;
		foreach ( var e in edges )
			foreach ( var a in axes )
			{
				var x = e.Cross( a );
				if ( x.Length < 1e-6 ) continue;
				if ( Separated( x, points ) ) return false;
			}
		return true;
	}

	bool Separated( Vec3 axis, IReadOnlyList<Vec3> points )
	{
		double min1 = double.MaxValue, max1 = double.MinValue, min2 = double.MaxValue, max2 = double.MinValue;
		foreach ( var v in Vertices ) { var d = v.Dot( axis ); if ( d < min1 ) min1 = d; if ( d > max1 ) max1 = d; }
		foreach ( var v in points ) { var d = v.Dot( axis ); if ( d < min2 ) min2 = d; if ( d > max2 ) max2 = d; }
		return max1 < min2 || max2 < min1;
	}
}

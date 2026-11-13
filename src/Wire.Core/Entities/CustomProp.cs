using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>
/// gmod_wire_customprop (base_anim): a prop whose physics is a set of convex hulls. The spawn limits, mesh checks, the mesh wire
/// format and the custom physics modes live here; building the physics is IGameWorld.CreateCustomProp. The mesh stream is the
/// uncompressed bytes: util.Compress / Decompress (LZMA) is the host's, as in the string library.
/// </summary>
public class WireCustomProp
{
	public string ClassName => "gmod_wire_customprop";
	public string PrintName => "Wiremod Custom Prop";

	// ---- cvars (shared.lua) ----
	public const double PropsMax = 16;

	/// <summary>wire_customprops_hullsize_max, _minvertexdistance, _vertices_max, _convexes_max (defaults when no limits are given).</summary>
	public sealed record Limits( double HullSizeMax = 2048, double MinVertexDistance = 0.2, double VerticesMax = 64, double ConvexesMax = 12 )
	{
		public static Limits Of( WireWorld w )
		{
			var g = w.Game;
			if ( g == null ) return new Limits();
			return new Limits( g.GetCvarNumber( "wire_customprops_hullsize_max", 2048 ), g.GetCvarNumber( "wire_customprops_minvertexdistance", 0.2 ),
				Math.Max( 4, g.GetCvarNumber( "wire_customprops_vertices_max", 64 ) ), Math.Max( 1, g.GetCvarNumber( "wire_customprops_convexes_max", 12 ) ) );
		}
	}

	/// <summary>NetworkVar String "PhysMaterial".</summary>
	public string PhysMaterial = "";

	// ---- custom physics (init.lua) ----
	public int? CustomPhysicsMode;
	public bool HasMotionController;
	/// <summary>customForceMode (SIM_*), customForceLinear, customForceAngular.</summary>
	public int CustomForceMode;
	public Vec3 CustomForceLinear, CustomForceAngular;
	public sealed class ShadowForce
	{
		public Vec3 Pos; public Ang Angle;
		public double SecondsToArrive = 1, DampFactor = 0.2, MaxAngular = 1000, MaxAngularDamp = 1000, MaxSpeed = 1000, MaxSpeedDamp = 1000, TeleportDistance = 1000, DeltaTime;
	}
	public ShadowForce CustomShadowForce = new();
	public byte[]? MeshData;

	public enum Sim { Nothing = 0, Local = 1 }

	/// <summary>ENT:EnableCustomPhysics(mode): a truthy mode starts the motion controller, nil stops it.</summary>
	public void EnableCustomPhysics( int? mode )
	{
		CustomPhysicsMode = mode;
		HasMotionController = mode != null;
	}

	/// <summary>
	/// ENT:PhysicsSimulate(physObj, dt): mode 1 returns (angular, linear, forceMode); mode 2 runs ComputeShadowControl (<paramref name="shadow"/>)
	/// and returns SIM_NOTHING; anything else SIM_NOTHING.
	/// </summary>
	public (Vec3 Angular, Vec3 Linear, int Mode)? PhysicsSimulate( Action<ShadowForce>? shadow, double dt )
	{
		if ( CustomPhysicsMode == 1 ) return (CustomForceAngular, CustomForceLinear, CustomForceMode);
		if ( CustomPhysicsMode == 2 )
		{
			CustomShadowForce.DeltaTime = dt;
			shadow?.Invoke( CustomShadowForce );
		}
		return null; // SIM_NOTHING
	}

	// ---- wire format (shared.lua) ----

	public static byte[] WriteInt16( int n ) => new[] { (byte)(n & 0xFF), (byte)((n >> 8) & 0xFF) };
	public static (int Value, int Pos) ReadInt16( byte[] data, int pos ) => (data[pos] + data[pos + 1] * 256, pos + 2);

	public static int QuantizeFloat16( double f, double min, double max )
	{
		var range = max - min;
		if ( range <= 0 ) return 0;
		return (int)Math.Floor( (Math.Max( min, Math.Min( max, f ) ) - min) / range * 65535 + 0.5 );
	}

	public static double DequantizeFloat16( int i, double min, double max )
	{
		var range = max - min;
		if ( range <= 0 ) return min;
		return min + (i / 65535.0) * range;
	}

	/// <summary>meshToStream before util.Compress.</summary>
	public static byte[] MeshToStream( IReadOnlyList<IReadOnlyList<Vec3>> convexes, Limits? lim = null )
	{
		lim ??= new Limits();
		var HullSizeMax = lim.HullSizeMax;
		return MeshToStreamImpl( convexes, HullSizeMax );
	}

	static byte[] MeshToStreamImpl( IReadOnlyList<IReadOnlyList<Vec3>> convexes, double HullSizeMax )
	{
		var buf = new List<byte>();
		buf.AddRange( WriteInt16( convexes.Count ) );
		foreach ( var convex in convexes )
		{
			buf.AddRange( WriteInt16( convex.Count ) );
			foreach ( var v in convex )
			{
				buf.AddRange( WriteInt16( QuantizeFloat16( v.X, -HullSizeMax, HullSizeMax ) ) );
				buf.AddRange( WriteInt16( QuantizeFloat16( v.Y, -HullSizeMax, HullSizeMax ) ) );
				buf.AddRange( WriteInt16( QuantizeFloat16( v.Z, -HullSizeMax, HullSizeMax ) ) );
			}
		}
		return buf.ToArray();
	}

	/// <summary>streamToMesh after util.Decompress; throws (Lua assert) past the convex / vertex limits.</summary>
	public static List<List<Vec3>> StreamToMesh( byte[] data, Limits? lim = null )
	{
		lim ??= new Limits();
		var HullSizeMax = lim.HullSizeMax; var ConvexesMax = lim.ConvexesMax; var VerticesMax = lim.VerticesMax;
		var mesh = new List<List<Vec3>>();
		if ( data == null || data.Length == 0 ) return mesh;
		var (n, pos) = ReadInt16( data, 0 );
		if ( n > ConvexesMax ) throw new InvalidOperationException( "Exceeded the max convexes per prop (max: " + Lua.Num( ConvexesMax ) + ", got: " + n + ")" );
		for ( var i = 0; i < n; i++ )
		{
			int nv; (nv, pos) = ReadInt16( data, pos );
			if ( nv > VerticesMax ) throw new InvalidOperationException( "Exceeded the max vertices per convex (max: " + Lua.Num( VerticesMax ) + ", got: " + nv + ")" );
			var convex = new List<Vec3>();
			for ( var j = 0; j < nv; j++ )
			{
				int x, y, z;
				(x, pos) = ReadInt16( data, pos ); (y, pos) = ReadInt16( data, pos ); (z, pos) = ReadInt16( data, pos );
				convex.Add( new Vec3( DequantizeFloat16( x, -HullSizeMax, HullSizeMax ), DequantizeFloat16( y, -HullSizeMax, HullSizeMax ), DequantizeFloat16( z, -HullSizeMax, HullSizeMax ) ) );
			}
			mesh.Add( convex );
		}
		return mesh;
	}

	/// <summary>checkMesh: throws the Lua assert messages.</summary>
	public static void CheckMesh( IReadOnlyList<IReadOnlyList<Vec3>> convexes, Limits? lim = null )
	{
		lim ??= new Limits();
		var HullSizeMax = lim.HullSizeMax; var ConvexesMax = lim.ConvexesMax; var VerticesMax = lim.VerticesMax; var MinVertexDistance = lim.MinVertexDistance;
		if ( convexes.Count <= 0 ) throw new InvalidOperationException( "Invalid number of convexes (" + convexes.Count + ")" );
		if ( convexes.Count > ConvexesMax ) throw new InvalidOperationException( "Exceeded the max convexes per prop (max: " + Lua.Num( ConvexesMax ) + ", got: " + convexes.Count + ")" );
		foreach ( var convex in convexes )
		{
			if ( convex.Count > VerticesMax ) throw new InvalidOperationException( "Exceeded the max vertices per convex (max: " + Lua.Num( VerticesMax ) + ", got: " + convex.Count + ")" );
			if ( convex.Count <= 4 ) throw new InvalidOperationException( "Invalid number of vertices (" + convex.Count + ")" );
			for ( var k = 0; k < convex.Count; k++ )
			{
				var v = convex[k];
				if ( !(Math.Abs( v.X ) < HullSizeMax && Math.Abs( v.Y ) < HullSizeMax && Math.Abs( v.Z ) < HullSizeMax) ) throw new InvalidOperationException( "The custom prop cannot exceed a hull size of " + Lua.Num( HullSizeMax ) );
				if ( double.IsNaN( v.X ) || double.IsNaN( v.Y ) || double.IsNaN( v.Z ) ) throw new InvalidOperationException( "Your mesh contains nan values!" );
				for ( var i = 0; i < k; i++ )
					if ( SourceMath.DistToSqr( convex[i], v ) < MinVertexDistance ) throw new InvalidOperationException( "No two vertices can have a distance less than " + Lua.Num( Math.Sqrt( MinVertexDistance ) ) );
			}
		}
	}

	// ---- spawning ----

	sealed class Counts
	{
		public readonly Dictionary<IGamePlayer, int> Spawned = new();
		/// <summary>CallOnRemove("wire_customprop_remove"): entity index to owner, run from the EntityRemoved hook.</summary>
		public readonly Dictionary<int, IGamePlayer> Owners = new();
		public readonly object Key = new();
	}

	static Counts CountsOf( WireWorld w )
	{
		if ( w.Globals.TryGetValue( "wire_customprops", out var r ) ) return (Counts)r;
		var c = new Counts();
		w.Globals["wire_customprops"] = c;
		w.Hooks.OnEntityRemoved( c.Key, ent =>
		{
			if ( !c.Owners.Remove( ent.EntIndex, out var ply ) ) return;
			if ( ply.IsValid ) c.Spawned[ply] = c.Spawned.GetValueOrDefault( ply, 1 ) - 1;
		} );
		return c;
	}

	public static int Spawned( WireWorld w, IGamePlayer ply ) => CountsOf( w ).Spawned.GetValueOrDefault( ply );

	/// <summary>WireLib.CustomProp.CanSpawn(ply).</summary>
	public static bool CanSpawn( WireWorld w, IGamePlayer ply )
		=> Spawned( w, ply ) < (w.Game?.GetCvarNumber( "wire_customprops_max", PropsMax ) ?? PropsMax);

	/// <summary>WireLib.CustomProp.Create(ply, pos, ang, meshConvexes): the entity, or null and the error. Invalid meshes raise as in the Lua (asserts).</summary>
	public static (IGameEntity? Ent, string? Error) Create( WireWorld w, IGamePlayer ply, Vec3 pos, Ang ang, IReadOnlyList<IReadOnlyList<Vec3>> convexes )
	{
		if ( !CanSpawn( w, ply ) ) return (null, "Max amount of custom props spawned for this player reached!");
		var lim = Limits.Of( w );
		var stream = MeshToStream( convexes, lim );
		CheckMesh( convexes, lim );
		var ent = w.Game!.CreateCustomProp( ply, convexes, stream, pos, ang );
		if ( ent == null ) throw new InvalidOperationException( "Custom prop has invalid physics!" );
		var counts = CountsOf( w );
		counts.Owners[ent.EntIndex] = ply;
		counts.Spawned[ply] = counts.Spawned.GetValueOrDefault( ply ) + 1;
		return (ent, null);
	}
}

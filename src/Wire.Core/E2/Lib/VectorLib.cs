using System;
using System.Collections.Generic;
using System.Text;
using Wire.Gates;
using static Wire.SourceMath;

namespace Wire.E2.Lib;

/// <summary>
/// core/vector.lua. Vectors are GMod Vector userdata: float components (see <see cref="SourceMath"/>); arithmetic
/// written in Lua upstream runs on doubles and is rounded when the Vector is built.
/// </summary>
public static class VectorLib
{
	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;
	static Vec3 Vv( object? v ) => v is Vec3 x ? x : throw new E2InternalException( "attempt to index a nil value" );
	static Ang Aa( object? v ) => v is Ang x ? x : throw new E2InternalException( "attempt to index a nil value" );
	static double[] Arr( object? v ) => (double[])v!;
	static double B( bool b ) => b ? 1.0 : 0.0;

	const double Rad2Deg = 180 / Math.PI;
	const double Deg2Rad = Math.PI / 180;

	/// <summary>string.format("vec(%g,%g,%g)", v:Unpack())</summary>
	public static string Format( Vec3 v ) => G.Fmt( "vec(%g,%g,%g)", v.X, v.Y, v.Z );

	/// <summary>indexget/indexset: this[floor(clamp(index, 1, 3) + 0.5)]</summary>
	public static int Component( double index ) => (int)Math.Floor( G.Clamp( index, 1, 3 ) + 0.5 );

	public static double Get( Vec3 v, int i ) => i == 1 ? v.X : i == 2 ? v.Y : v.Z;

	public static Vec3 With( Vec3 v, int i, double value ) => i switch
	{
		1 => v with { X = F( value ) },
		2 => v with { Y = F( value ) },
		_ => v with { Z = F( value ) },
	};

	// ---- CONTENTS_* names (vector.lua's contents table) ----

	static readonly string[] ContentNames =
	{
		"solid", "window", "aux", "grate", "slime", "water", "blocklos", "opaque", "testfogvolume", "team4", "team3",
		"team1", "team2", "ignore_nodraw_opaque", "moveable", "areaportal", "playerclip", "monsterclip", "current_0",
		"current_90", "current_180", "current_270", "current_up", "current_down", "origin", "monster", "debris",
		"detail", "translucent", "ladder", "hitbox",
	};

	// The module-level caches upstream: shared by every chip, and pointContentsArray hands out the cached table itself.
	static readonly Dictionary<int, List<object?>> cachePartsArray = new() { [0] = new List<object?>() };
	static readonly Dictionary<int, HashSet<string>> cacheLookupTable = new() { [0] = new HashSet<string> { "empty" } };
	static readonly Dictionary<int, string> cacheConcatenatedParts = new() { [0] = "empty" };

	static readonly object cacheLock = new();

	static void GenerateContents( int n )
	{
		var parts = new List<object?>();
		var lookup = new HashSet<string>();
		for ( int i = 0; i <= 30; i++ )
		{
			int v = 1 << i;
			if ( (n & v) != 0 )
			{
				var name = ContentNames[i];
				lookup.Add( name );
				parts.Add( name );
			}
		}
		var sb = new StringBuilder();
		for ( int i = 0; i < parts.Count; i++ ) { if ( i > 0 ) sb.Append( ',' ); sb.Append( (string)parts[i]! ); }
		cachePartsArray[n] = parts;
		cacheLookupTable[n] = lookup;
		cacheConcatenatedParts[n] = sb.ToString();
	}

	static T Cached<T>( Dictionary<int, T> cache, int n )
	{
		lock ( cacheLock )
		{
			if ( !cache.TryGetValue( n, out var v ) ) { GenerateContents( n ); v = cache[n]; }
			return v;
		}
	}

	static int PointContents( E2Context s, Vec3 p ) => (s.Entity?.World.GameOrEmpty ?? EmptyGameWorld.Instance).PointContents( p );

	public static void Register( E2Registry r )
	{
		r.RegisterConstant( "VECTOR_ORIGIN", Vec( 0, 0, 0 ) );
		r.RegisterConstant( "VECTOR_UP", Vec( 0, 0, 1 ) );

		r.SetCost( 1 );

		r.Def( "vector vec()", ( s, a, t ) => Vec( 0, 0, 0 ) );

		r.SetCost( 2 );

		r.Def( "vector vec(x)", ( s, a, t ) => { var x = N( a[0] ); return Vec( x, x, x ); } );
		r.Def( "vector vec(x, y, z)", ( s, a, t ) => Vec( N( a[0] ), N( a[1] ), N( a[2] ) ) );
		r.Def( "vector vec(vector2 v2)", ( s, a, t ) => { var v = Arr( a[0] ); return Vec( v[0], v[1], 0 ); } );
		r.Def( "vector vec(vector2 v2, z)", ( s, a, t ) => { var v = Arr( a[0] ); return Vec( v[0], v[1], N( a[1] ) ); } );
		r.Def( "vector vec(vector4 v4)", ( s, a, t ) => { var v = Arr( a[0] ); return Vec( v[0], v[1], v[2] ); } );
		r.Def( "vector vec(angle ang)", ( s, a, t ) => { var g = Aa( a[0] ); return Vec( g.P, g.Y, g.R ); } );

		r.Def( "number operator_is(vector this)", ( s, a, t ) => { var v = Vv( a[0] ); return IsZero( v.X, v.Y, v.Z ) ? 0.0 : 1.0; } );

		r.SetCost( 1 );

		r.Def( "vector operator_neg(vector v)", ( s, a, t ) => Neg( Vv( a[0] ) ) );
		r.Def( "vector operator+(lhs, vector rhs)", ( s, a, t ) => { double l = N( a[0] ); var v = Vv( a[1] ); return Vec( l + v.X, l + v.Y, l + v.Z ); } );
		r.Def( "vector operator+(vector lhs, rhs)", ( s, a, t ) => { var v = Vv( a[0] ); double n = N( a[1] ); return Vec( v.X + n, v.Y + n, v.Z + n ); } );
		r.Def( "vector operator+(vector lhs, vector rhs)", ( s, a, t ) => Add( Vv( a[0] ), Vv( a[1] ) ) );
		r.Def( "vector operator-(lhs, vector rhs)", ( s, a, t ) => { double l = N( a[0] ); var v = Vv( a[1] ); return Vec( l - v.X, l - v.Y, l - v.Z ); } );
		r.Def( "vector operator-(vector lhs, rhs)", ( s, a, t ) => { var v = Vv( a[0] ); double n = N( a[1] ); return Vec( v.X - n, v.Y - n, v.Z - n ); } );
		r.Def( "vector operator-(vector lhs, vector rhs)", ( s, a, t ) => Sub( Vv( a[0] ), Vv( a[1] ) ) );
		r.Def( "vector operator*(lhs, vector rhs)", ( s, a, t ) => Mul( Vv( a[1] ), N( a[0] ) ) );
		r.Def( "vector operator*(vector lhs, rhs)", ( s, a, t ) => Mul( Vv( a[0] ), N( a[1] ) ) );
		r.Def( "vector operator*(vector lhs, vector rhs)", ( s, a, t ) => { Vec3 l = Vv( a[0] ), v = Vv( a[1] ); return Vec( l.X * v.X, l.Y * v.Y, l.Z * v.Z ); } );
		r.Def( "vector operator/(lhs, vector rhs)", ( s, a, t ) => { double l = N( a[0] ); var v = Vv( a[1] ); return Vec( l / v.X, l / v.Y, l / v.Z ); } );
		r.Def( "vector operator/(vector lhs, rhs)", ( s, a, t ) => Div( Vv( a[0] ), N( a[1] ) ) );
		r.Def( "vector operator/(vector lhs, vector rhs)", ( s, a, t ) => { Vec3 l = Vv( a[0] ), v = Vv( a[1] ); return Vec( l.X / v.X, l.Y / v.Y, l.Z / v.Z ); } );

		r.RegisterOperator( "indexget", "vn", "n", ( s, a, t ) => Get( Vv( a[0] ), Component( N( a[1] ) ) ) );
		// Returns the changed vector: the compiler stores it back (see E2Compiler.ValueTypeContainers).
		r.RegisterOperator( "indexset", "vnn", "", ( s, a, t ) => With( Vv( a[0] ), Component( N( a[1] ) ), N( a[2] ) ) );

		r.Def( "string operator+(string lhs, vector rhs)", ( s, a, t ) =>
		{
			var lhs = S( a[0] );
			s.Prf += lhs.Length * 0.01;
			return lhs + Format( Vv( a[1] ) );
		} );
		r.Def( "string operator+(vector lhs, string rhs)", ( s, a, t ) =>
		{
			var rhs = S( a[1] );
			s.Prf += rhs.Length * 0.01;
			return Format( Vv( a[0] ) ) + rhs;
		} );

		r.SetCost( 10 );

		r.Def( "vector randvec()", ( s, a, t ) =>
		{
			double x, y, sq;
			do
			{
				x = NumberLib.Random() * 2 - 1;
				y = NumberLib.Random() * 2 - 1;
				sq = x * x + y * y;
			} while ( !(sq <= 1.0) );
			double f = 2 * Math.Sqrt( 1 - sq );
			return Vec( x * f, y * f, sq * 2 - 1 );
		} );

		r.SetCost( 5 );

		// VectorRand(min, max): a uniform float per component.
		r.Def( "vector randvec(number min, number max)", ( s, a, t ) =>
		{
			double min = N( a[0] ), max = N( a[1] );
			return Vec( min + NumberLib.Random() * (max - min), min + NumberLib.Random() * (max - min), min + NumberLib.Random() * (max - min) );
		} );
		r.Def( "vector randvec(vector min, vector max)", ( s, a, t ) =>
		{
			Vec3 min = Vv( a[0] ), max = Vv( a[1] );
			return Vec( min.X + NumberLib.Random() * (max.X - min.X), min.Y + NumberLib.Random() * (max.Y - min.Y), min.Z + NumberLib.Random() * (max.Z - min.Z) );
		} );

		r.SetCost( 2 );

		r.Def( "number vector:length()", ( s, a, t ) => Length( Vv( a[0] ) ) );
		r.Def( "number vector:length2()", ( s, a, t ) => LengthSqr( Vv( a[0] ) ) );
		r.Def( "number vector:distance(vector other)", ( s, a, t ) => Distance( Vv( a[0] ), Vv( a[1] ) ) );
		r.Def( "number vector:distance2(vector other)", ( s, a, t ) => DistToSqr( Vv( a[0] ), Vv( a[1] ) ) );
		r.Def( "vector vector:normalized()", ( s, a, t ) => Normalized( Vv( a[0] ) ) );
		r.Def( "number vector:dot(vector other)", ( s, a, t ) => Dot( Vv( a[0] ), Vv( a[1] ) ) );
		r.Def( "vector vector:cross(vector other)", ( s, a, t ) => Cross( Vv( a[0] ), Vv( a[1] ) ) );

		r.SetCost( 10 );

		r.Def( "matrix vector:outerProduct(vector other)", ( s, a, t ) =>
		{
			Vec3 v = Vv( a[0] ), o = Vv( a[1] );
			return new double[] { v.X * o.X, v.X * o.Y, v.X * o.Z, v.Y * o.X, v.Y * o.Y, v.Y * o.Z, v.Z * o.X, v.Z * o.Y, v.Z * o.Z };
		} );

		r.SetCost( 15 );

		r.Def( "vector vector:rotateAroundAxis(vector axis, degrees)", ( s, a, t ) =>
		{
			Vec3 axis = Vv( a[1] ), v = Vv( a[0] );
			double degrees = N( a[2] );
			double x = axis.X, y = axis.Y, z = axis.Z, tx = v.X, ty = v.Y, tz = v.Z;
			double ca = Math.Cos( degrees * Deg2Rad ), sa = Math.Sin( degrees * Deg2Rad );
			double length = Math.Pow( x * x + y * y + z * z, 0.5 );
			x /= length; y /= length; z /= length;
			return Vec(
				(ca + Math.Pow( x, 2 ) * (1 - ca)) * tx + (x * y * (1 - ca) - z * sa) * ty + (x * z * (1 - ca) + y * sa) * tz,
				(y * x * (1 - ca) + z * sa) * tx + (ca + Math.Pow( y, 2 ) * (1 - ca)) * ty + (y * z * (1 - ca) - x * sa) * tz,
				(z * x * (1 - ca) - y * sa) * tx + (z * y * (1 - ca) + x * sa) * ty + (ca + Math.Pow( z, 2 ) * (1 - ca)) * tz );
		} );

		r.SetCost( 5 );

		r.Def( "vector vector:rotate(angle ang)", ( s, a, t ) => Rotate( Vv( a[0] ), Aa( a[1] ) ) );
		r.Def( "vector vector:rotate(normal pitch, normal yaw, normal roll)", ( s, a, t ) => Rotate( Vv( a[0] ), SourceMath.Ang( N( a[1] ), N( a[2] ), N( a[3] ) ) ) );
		r.Def( "vector2 vector:dehomogenized()", ( s, a, t ) =>
		{
			var v = Vv( a[0] );
			if ( v.Z == 0 ) return new double[] { v.X, v.Y };
			return new double[] { v.X / v.Z, v.Y / v.Z };
		} );
		r.Def( "vector positive(vector rv1)", ( s, a, t ) =>
		{
			var v = Vv( a[0] );
			return Vec( v.X >= 0 ? v.X : -v.X, v.Y >= 0 ? v.Y : -v.Y, v.Z >= 0 ? v.Z : -v.Z );
		} );

		r.SetCost( 3 );

		r.Def( "vector toRad(vector rv1)", ( s, a, t ) => Mul( Vv( a[0] ), Deg2Rad ) );
		r.Def( "vector toDeg(vector rv1)", ( s, a, t ) => Mul( Vv( a[0] ), Rad2Deg ) );

		r.SetCost( 5 );

		r.Def( "vector clamp(vector vec, min, max)", ( s, a, t ) =>
		{
			var vec = Vv( a[0] );
			double min = N( a[1] ), max = N( a[2] );
			if ( min < 0 ) min = 0;
			double length = vec.X * vec.X + vec.Y * vec.Y + vec.Z * vec.Z;
			if ( length < min * min ) length = min * Math.Pow( length, -0.5 );
			else if ( length > max * max ) length = max * Math.Pow( length, -0.5 );
			else return vec;
			return Mul( vec, length );
		} );

		r.SetCost( 1 );

		r.Def( "number vector:x()", ( s, a, t ) => Vv( a[0] ).X );
		r.Def( "number vector:y()", ( s, a, t ) => Vv( a[0] ).Y );
		r.Def( "number vector:z()", ( s, a, t ) => Vv( a[0] ).Z );

		r.SetCost( 2 );

		r.Def( "vector vector:setX(x)", ( s, a, t ) => Vv( a[0] ) with { X = F( N( a[1] ) ) } );
		r.Def( "vector vector:setY(y)", ( s, a, t ) => Vv( a[0] ) with { Y = F( N( a[1] ) ) } );
		r.Def( "vector vector:setZ(z)", ( s, a, t ) => Vv( a[0] ) with { Z = F( N( a[1] ) ) } );

		r.SetCost( 6 );

		r.Def( "vector round(vector rv1)", ( s, a, t ) =>
		{
			var v = Vv( a[0] );
			return Vec( Math.Floor( v.X + 0.5 ), Math.Floor( v.Y + 0.5 ), Math.Floor( v.Z + 0.5 ) );
		} );
		r.Def( "vector round(vector rv1, decimals)", ( s, a, t ) =>
		{
			var v = Vv( a[0] );
			double shf = Math.Pow( 10, N( a[1] ) );
			return Vec( Math.Floor( v.X * shf + 0.5 ) / shf, Math.Floor( v.Y * shf + 0.5 ) / shf, Math.Floor( v.Z * shf + 0.5 ) / shf );
		} );
		r.Def( "vector ceil(vector rv1)", ( s, a, t ) => { var v = Vv( a[0] ); return Vec( Math.Ceiling( v.X ), Math.Ceiling( v.Y ), Math.Ceiling( v.Z ) ); } );
		r.Def( "vector ceil(vector rv1, decimals)", ( s, a, t ) =>
		{
			var v = Vv( a[0] );
			double shf = Math.Pow( 10, N( a[1] ) );
			return Vec( Math.Ceiling( v.X * shf ) / shf, Math.Ceiling( v.Y * shf ) / shf, Math.Ceiling( v.Z * shf ) / shf );
		} );
		r.Def( "vector floor(vector rv1)", ( s, a, t ) => { var v = Vv( a[0] ); return Vec( Math.Floor( v.X ), Math.Floor( v.Y ), Math.Floor( v.Z ) ); } );
		r.Def( "vector floor(vector rv1, decimals)", ( s, a, t ) =>
		{
			var v = Vv( a[0] );
			double shf = Math.Pow( 10, N( a[1] ) );
			return Vec( Math.Floor( v.X * shf ) / shf, Math.Floor( v.Y * shf ) / shf, Math.Floor( v.Z * shf ) / shf );
		} );

		r.SetCost( 10 );

		r.Def( "vector min(vector vec1, vector vec2)", ( s, a, t ) => { Vec3 v1 = Vv( a[0] ), v2 = Vv( a[1] ); return LengthSqr( v1 ) < LengthSqr( v2 ) ? v1 : v2; } );
		r.Def( "vector max(vector vec1, vector vec2)", ( s, a, t ) => { Vec3 v1 = Vv( a[0] ), v2 = Vv( a[1] ); return LengthSqr( v1 ) > LengthSqr( v2 ) ? v1 : v2; } );
		r.Def( "vector maxVec(vector rv1, vector rv2)", ( s, a, t ) =>
		{
			Vec3 v1 = Vv( a[0] ), v2 = Vv( a[1] );
			return Vec( v1.X > v2.X ? v1.X : v2.X, v1.Y > v2.Y ? v1.Y : v2.Y, v1.Z > v2.Z ? v1.Z : v2.Z );
		} );
		r.Def( "vector minVec(vector rv1, vector rv2)", ( s, a, t ) =>
		{
			Vec3 v1 = Vv( a[0] ), v2 = Vv( a[1] );
			return Vec( v1.X < v2.X ? v1.X : v2.X, v1.Y < v2.Y ? v1.Y : v2.Y, v1.Z < v2.Z ? v1.Z : v2.Z );
		} );
		r.Def( "vector mod(vector rv1, rv2)", ( s, a, t ) =>
		{
			var v = Vv( a[0] );
			double d = N( a[1] );
			return Vec( Lua.Mod( v.X, v.X >= 0 ? d : -d ), Lua.Mod( v.Y, v.Y >= 0 ? d : -d ), Lua.Mod( v.Z, v.Z >= 0 ? d : -d ) );
		} );
		r.Def( "vector mod(vector rv1, vector rv2)", ( s, a, t ) =>
		{
			Vec3 v = Vv( a[0] ), d = Vv( a[1] );
			return Vec( Lua.Mod( v.X, v.X >= 0 ? d.X : -d.X ), Lua.Mod( v.Y, v.Y >= 0 ? d.Y : -d.Y ), Lua.Mod( v.Z, v.Z >= 0 ? d.Z : -d.Z ) );
		} );
		r.Def( "vector clamp(vector value, vector min, vector max)", ( s, a, t ) =>
		{
			Vec3 v = Vv( a[0] ), lo = Vv( a[1] ), hi = Vv( a[2] );
			static double C( double x, double l, double h ) => x < l ? l : x > h ? h : x;
			return Vec( C( v.X, lo.X, hi.X ), C( v.Y, lo.Y, hi.Y ), C( v.Z, lo.Z, hi.Z ) );
		} );
		r.Def( "vector lerp(vector from, vector to, fraction)", ( s, a, t ) => LerpVector( N( a[2] ), Vv( a[0] ), Vv( a[1] ) ) );
		r.Def( "vector mix(vector to, vector from, fraction)", ( s, a, t ) => LerpVector( N( a[2] ), Vv( a[1] ), Vv( a[0] ) ), "[deprecated = \"Use lerp instead\"]" );
		r.Def( "vector bezier(vector startVec, vector tangent, vector endVec, ratio)", ( s, a, t ) => QuadraticBezier( N( a[3] ), Vv( a[0] ), Vv( a[1] ), Vv( a[2] ) ) );
		r.Def( "vector bezier(vector startVec, vector tangent1, vector tangent2, vector endVec, ratio)", ( s, a, t ) => CubicBezier( N( a[4] ), Vv( a[0] ), Vv( a[1] ), Vv( a[2] ), Vv( a[3] ) ) );

		r.SetCost( 2 );

		r.Def( "vector shiftR(vector vec)", ( s, a, t ) => { var v = Vv( a[0] ); return new Vec3( v.Z, v.X, v.Y ); } );
		r.Def( "vector shiftL(vector vec)", ( s, a, t ) => { var v = Vv( a[0] ); return new Vec3( v.Y, v.Z, v.X ); } );

		r.SetCost( 5 );

		r.Def( "number inrange(vector vec, vector min, vector max)", ( s, a, t ) =>
		{
			Vec3 v = Vv( a[0] ), lo = Vv( a[1] ), hi = Vv( a[2] );
			if ( v.X < lo.X || v.Y < lo.Y || v.Z < lo.Z ) return 0.0;
			if ( v.X > hi.X || v.Y > hi.Y || v.Z > hi.Z ) return 0.0;
			return 1.0;
		} );

		r.SetCost( 3 );

		r.Def( "angle vector:toAngle()", ( s, a, t ) => VectorAngles( Vv( a[0] ) ) );
		r.Def( "angle vector:toAngle(vector up)", ( s, a, t ) => VectorAngles( Vv( a[0] ), Vv( a[1] ) ) );

		r.SetCost( 20 );

		r.Def( "number pointHasContent(vector point, string has)", ( s, a, t ) =>
		{
			var contents = Cached( cacheLookupTable, PointContents( s, Vv( a[0] ) ) );
			var has = Lua.Lower( S( a[1] ).Replace( " ", "_" ) );
			foreach ( var m in LuaPattern.Gmatch( has, "([^,]+),?" ) )
				if ( contents.Contains( (string)m[0] ) ) return 1.0;
			return 0.0;
		} );

		r.SetCost( 15 );

		r.Def( "string pointContents(vector point)", ( s, a, t ) => Cached( cacheConcatenatedParts, PointContents( s, Vv( a[0] ) ) ) );
		r.Def( "array pointContentsArray(vector point)", ( s, a, t ) => Cached( cachePartsArray, PointContents( s, Vv( a[0] ) ) ) );

		r.SetCost( 15 );

		r.Def( "vector toWorld(vector localpos, angle localang, vector worldpos, angle worldang)", ( s, a, t ) => LocalToWorld( Vv( a[0] ), Aa( a[1] ), Vv( a[2] ), Aa( a[3] ) ).Pos );
		r.Def( "angle toWorldAng(vector localpos, angle localang, vector worldpos, angle worldang)", ( s, a, t ) => LocalToWorld( Vv( a[0] ), Aa( a[1] ), Vv( a[2] ), Aa( a[3] ) ).Ang );
		r.Def( "array toWorldPosAng(vector localpos, angle localang, vector worldpos, angle worldang)", ( s, a, t ) =>
		{
			var (p, g) = LocalToWorld( Vv( a[0] ), Aa( a[1] ), Vv( a[2] ), Aa( a[3] ) );
			return new List<object?> { p, g };
		} );
		r.Def( "vector toLocal(vector localpos, angle localang, vector worldpos, angle worldang)", ( s, a, t ) => WorldToLocal( Vv( a[0] ), Aa( a[1] ), Vv( a[2] ), Aa( a[3] ) ).Pos );
		r.Def( "angle toLocalAng(vector localpos, angle localang, vector worldpos, angle worldang)", ( s, a, t ) => WorldToLocal( Vv( a[0] ), Aa( a[1] ), Vv( a[2] ), Aa( a[3] ) ).Ang );
		r.Def( "array toLocalPosAng(vector localpos, angle localang, vector worldpos, angle worldang)", ( s, a, t ) =>
		{
			var (p, g) = WorldToLocal( Vv( a[0] ), Aa( a[1] ), Vv( a[2] ), Aa( a[3] ) );
			return new List<object?> { p, g };
		} );

		r.Def( "number bearing(vector originpos, angle originangle, vector pos)", ( s, a, t ) =>
		{
			var pos = WorldToLocal( Vv( a[2] ), global::Wire.Ang.Zero, Vv( a[0] ), Aa( a[1] ) ).Pos;
			return Rad2Deg * -Math.Atan2( pos.Y, pos.X );
		} );
		r.Def( "number elevation(vector originpos, angle originangle, vector pos)", ( s, a, t ) =>
		{
			var pos = WorldToLocal( Vv( a[2] ), global::Wire.Ang.Zero, Vv( a[0] ), Aa( a[1] ) ).Pos;
			double len = Length( pos );
			if ( len < 0 ) return 0.0;
			return Rad2Deg * Math.Asin( pos.Z / len );
		} );
		r.Def( "angle heading(vector originpos,angle originangle, vector pos)", ( s, a, t ) =>
		{
			var pos = WorldToLocal( Vv( a[2] ), global::Wire.Ang.Zero, Vv( a[0] ), Aa( a[1] ) ).Pos;
			double len = Length( pos );
			double bearing = Rad2Deg * -Math.Atan2( pos.Y, pos.X );
			if ( len < 0 ) return SourceMath.Ang( 0, bearing, 0 );
			return SourceMath.Ang( Rad2Deg * Math.Asin( pos.Z / len ), bearing, 0 );
		} );

		r.SetCost( 10 );

		r.Def( "number vector:isInWorld()", ( s, a, t ) =>
		{
			var v = Vv( a[0] );
			return B( s.Entity != null ? s.Entity.World.IsInWorld( v ) : EmptyGameWorld.Instance.IsInWorld( v ) );
		} );

		r.SetCost( 5 );

		r.Def( "string toString(vector vec)", ( s, a, t ) => Format( Vv( a[0] ) ) );
		r.Def( "string vector:toString() = e2function string toString(vector vec)", ( s, a, t ) => Format( Vv( a[0] ) ) );
	}
}

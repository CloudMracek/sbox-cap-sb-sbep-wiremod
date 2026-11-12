using System;
using static Wire.SourceMath;

namespace Wire.E2.Lib;

/// <summary>
/// core/vector2.lua: vector2 and vector4. Both are plain Lua tables upstream ({x, y} / {x, y, z, w}): doubles,
/// shared by reference (double[] here), so indexset changes the table in place. The vector4 half is mostly
/// legacy registerFunction / registerOperator calls, ported as such (legacy cost +10, no e2function header).
/// </summary>
public static class Vector2Lib
{
	static double N( object? v ) => (double)v!;
	static double[] X( object? v ) => (double[])v!;
	static Vec3 Vv( object? v ) => v is Vec3 x ? x : throw new E2InternalException( "attempt to index a nil value" );
	static double B( bool b ) => b ? 1.0 : 0.0;

	static double[] V2( double x, double y ) => new[] { x, y };
	static double[] V4( double x, double y, double z, double w ) => new[] { x, y, z, w };
	static double Abs( double x ) => x >= 0 ? x : -x;
	static double ModSigned( double x, double d ) => Lua.Mod( x, x >= 0 ? d : -d );
	static double Clamp( double x, double lo, double hi ) => x < lo ? lo : x > hi ? hi : x;
	static double Max( double a, double b ) => a > b ? a : b;
	static double Min( double a, double b ) => a < b ? a : b;
	static int Index( double index, int n ) => (int)Math.Floor( G( index, n ) + 0.5 ) - 1;
	static double G( double index, int n ) => Wire.Gates.G.Clamp( index, 1, n );

	/// <summary>("[%s,%s]"):format(...): %s is tostring.</summary>
	public static string Format( double[] v )
	{
		var parts = new string[v.Length];
		for ( int i = 0; i < v.Length; i++ ) parts[i] = Lua.Num( v[i] );
		return "[" + string.Join( ",", parts ) + "]";
	}

	public static void Register( E2Registry r )
	{
		RegisterVector2( r );
		RegisterVector4( r );
	}

	static void RegisterVector2( E2Registry r )
	{
		r.SetCost( 1 );

		r.Def( "vector2 vec2()", ( s, a, t ) => V2( 0, 0 ) );

		r.SetCost( 2 );

		r.Def( "vector2 vec2(number x,  number y)", ( s, a, t ) => V2( N( a[0] ), N( a[1] ) ) );
		r.Def( "vector2 vec2(number xy)", ( s, a, t ) => V2( N( a[0] ), N( a[0] ) ) );
		r.Def( "vector2 vec2(vector v)", ( s, a, t ) => { var v = Vv( a[0] ); return V2( v.X, v.Y ); } );
		r.Def( "vector2 vec2(vector4 v4)", ( s, a, t ) => { var v = X( a[0] ); return V2( v[0], v[1] ); } );

		// both components non-zero (sic)
		r.Def( "number operator_is(vector2 this)", ( s, a, t ) => { var v = X( a[0] ); return B( v[0] != 0 && v[1] != 0 ); } );
		r.Def( "number operator==(vector2 lhs, vector2 rhs)", ( s, a, t ) => { double[] l = X( a[0] ), v = X( a[1] ); return B( l[0] == v[0] && l[1] == v[1] ); } );
		r.Def( "vector2 operator_neg(vector2 v2)", ( s, a, t ) => { var v = X( a[0] ); return V2( -v[0], -v[1] ); } );
		r.Def( "vector2 operator+(vector2 lhs, vector2 rhs)", ( s, a, t ) => { double[] l = X( a[0] ), v = X( a[1] ); return V2( l[0] + v[0], l[1] + v[1] ); } );
		r.Def( "vector2 operator-(vector2 lhs, vector2 rhs)", ( s, a, t ) => { double[] l = X( a[0] ), v = X( a[1] ); return V2( l[0] - v[0], l[1] - v[1] ); } );
		r.Def( "vector2 operator+(vector2 lhs, number rhs)", ( s, a, t ) => { var l = X( a[0] ); double n = N( a[1] ); return V2( l[0] + n, l[1] + n ); } );
		r.Def( "vector2 operator-(vector2 lhs, number rhs)", ( s, a, t ) => { var l = X( a[0] ); double n = N( a[1] ); return V2( l[0] - n, l[1] - n ); } );
		r.Def( "vector2 operator*(number lhs, vector2 rhs)", ( s, a, t ) => { double n = N( a[0] ); var v = X( a[1] ); return V2( n * v[0], n * v[1] ); } );
		r.Def( "vector2 operator*(vector2 lhs, number rhs)", ( s, a, t ) => { var l = X( a[0] ); double n = N( a[1] ); return V2( l[0] * n, l[1] * n ); } );
		r.Def( "vector2 operator*(vector2 lhs, vector2 rhs)", ( s, a, t ) => { double[] l = X( a[0] ), v = X( a[1] ); return V2( l[0] * v[0], l[1] * v[1] ); } );
		r.Def( "vector2 operator/(number lhs, vector2 rhs)", ( s, a, t ) => { double n = N( a[0] ); var v = X( a[1] ); return V2( n / v[0], n / v[1] ); } );
		r.Def( "vector2 operator/(vector2 lhs, number rhs)", ( s, a, t ) => { var l = X( a[0] ); double n = N( a[1] ); return V2( l[0] / n, l[1] / n ); } );
		r.Def( "vector2 operator/(vector2 lhs, vector2 rhs)", ( s, a, t ) => { double[] l = X( a[0] ), v = X( a[1] ); return V2( l[0] / v[0], l[1] / v[1] ); } );

		r.RegisterOperator( "indexget", "xv2n", "n", ( s, a, t ) => X( a[0] )[Index( N( a[1] ), 2 )] );
		r.RegisterOperator( "indexset", "xv2nn", "", ( s, a, t ) => { X( a[0] )[Index( N( a[1] ), 2 )] = N( a[2] ); return null; } );

		r.SetCost( 3 );

		r.Def( "number vector2:length()", ( s, a, t ) => { var v = X( a[0] ); return Math.Pow( v[0] * v[0] + v[1] * v[1], 0.5 ); } );
		r.Def( "number vector2:length2()", ( s, a, t ) => { var v = X( a[0] ); return v[0] * v[0] + v[1] * v[1]; } );
		r.Def( "number vector2:distance(vector2 other)", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), o = X( a[1] );
			double d1 = v[0] - o[0], d2 = v[1] - o[1];
			return Math.Pow( d1 * d1 + d2 * d2, 0.5 );
		} );
		r.Def( "number vector2:distance2(vector2 other)", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), o = X( a[1] );
			double d1 = v[0] - o[0], d2 = v[1] - o[1];
			return d1 * d1 + d2 * d2;
		} );
		r.Def( "vector2 vector2:normalized()", ( s, a, t ) =>
		{
			var v = X( a[0] );
			double len = Math.Pow( v[0] * v[0] + v[1] * v[1], 0.5 );
			return len > 0 ? V2( v[0] / len, v[1] / len ) : V2( 0, 0 );
		} );
		r.Def( "number vector2:dot(vector2 other)", ( s, a, t ) => { double[] v = X( a[0] ), o = X( a[1] ); return v[0] * o[0] + v[1] * o[1]; } );
		r.Def( "number vector2:cross(vector2 other)", ( s, a, t ) => { double[] v = X( a[0] ), o = X( a[1] ); return v[0] * o[1] - v[1] * o[0]; } );
		r.Def( "matrix2 vector2:outerProduct(vector2 other)", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), o = X( a[1] );
			return new[] { v[0] * o[0], v[0] * o[1], v[1] * o[0], v[1] * o[1] };
		} );
		r.Def( "vector2 vector2:rotate(number rot)", ( s, a, t ) =>
		{
			var v = X( a[0] );
			double ang = N( a[1] ) * Math.PI / 180;
			return V2( Math.Cos( ang ) * v[0] - Math.Sin( ang ) * v[1], Math.Sin( ang ) * v[0] + Math.Cos( ang ) * v[1] );
		} );
		r.Def( "vector2 positive(vector2 rv1)", ( s, a, t ) => { var v = X( a[0] ); return V2( Abs( v[0] ), Abs( v[1] ) ); } );

		r.SetCost( 2 );

		r.Def( "vector2 toRad(vector2 xv2)", ( s, a, t ) => { var v = X( a[0] ); return V2( v[0] * Math.PI / 180, v[1] * Math.PI / 180 ); } );
		r.Def( "vector2 toDeg(vector2 xv2)", ( s, a, t ) => { var v = X( a[0] ); return V2( v[0] * 180 / Math.PI, v[1] * 180 / Math.PI ); } );

		r.SetCost( 3 );

		r.Def( "vector2 clamp(vector2 Input, Min, Max)", ( s, a, t ) =>
		{
			var input = X( a[0] );
			double min = N( a[1] ), max = N( a[2] );
			if ( min < 0 ) min = 0;
			double x = input[0], y = input[1];
			double length = x * x + y * y;
			if ( length < min * min ) length = min * Math.Pow( length, -0.5 );
			else if ( length > max * max ) length = max * Math.Pow( length, -0.5 );
			else return input;
			return V2( x * length, y * length );
		} );

		r.SetCost( 1 );

		r.Def( "number vector2:x()", ( s, a, t ) => X( a[0] )[0] );
		r.Def( "number vector2:y()", ( s, a, t ) => X( a[0] )[1] );
		r.Def( "vector2 vector2:setX(number x)", ( s, a, t ) => V2( N( a[1] ), X( a[0] )[1] ) );
		r.Def( "vector2 vector2:setY(number y)", ( s, a, t ) => V2( X( a[0] )[0], N( a[1] ) ) );

		r.SetCost( 4 );

		r.Def( "vector2 round(vector2 rv1)", ( s, a, t ) => { var v = X( a[0] ); return V2( Math.Floor( v[0] + 0.5 ), Math.Floor( v[1] + 0.5 ) ); } );
		r.Def( "vector2 round(vector2 rv1, decimals)", ( s, a, t ) =>
		{
			var v = X( a[0] );
			double shf = Math.Pow( 10, N( a[1] ) );
			return V2( Math.Floor( v[0] * shf + 0.5 ) / shf, Math.Floor( v[1] * shf + 0.5 ) / shf );
		} );
		r.Def( "vector2 ceil( vector2 rv1 )", ( s, a, t ) => { var v = X( a[0] ); return V2( Math.Ceiling( v[0] ), Math.Ceiling( v[1] ) ); } );
		r.Def( "vector2 ceil(vector2 rv1, decimals)", ( s, a, t ) =>
		{
			var v = X( a[0] );
			double shf = Math.Pow( 10, N( a[1] ) );
			return V2( Math.Ceiling( v[0] * shf ) / shf, Math.Ceiling( v[1] * shf ) / shf );
		} );
		r.Def( "vector2 floor(vector2 rv1)", ( s, a, t ) => { var v = X( a[0] ); return V2( Math.Floor( v[0] ), Math.Floor( v[1] ) ); } );
		r.Def( "vector2 floor(vector2 rv1, decimals)", ( s, a, t ) =>
		{
			var v = X( a[0] );
			double shf = Math.Pow( 10, N( a[1] ) );
			return V2( Math.Floor( v[0] * shf ) / shf, Math.Floor( v[1] * shf ) / shf );
		} );
		// returns one of the arguments itself (the same table)
		r.Def( "vector2 min(vector2 rv1, vector2 rv2)", ( s, a, t ) =>
		{
			double[] v1 = X( a[0] ), v2 = X( a[1] );
			return Math.Pow( v1[0] * v1[0] + v1[1] * v1[1], 0.5 ) < Math.Pow( v2[0] * v2[0] + v2[1] * v2[1], 0.5 ) ? v1 : v2;
		} );
		r.Def( "vector2 max(vector2 rv1, vector2 rv2)", ( s, a, t ) =>
		{
			double[] v1 = X( a[0] ), v2 = X( a[1] );
			return Math.Pow( v1[0] * v1[0] + v1[1] * v1[1], 0.5 ) > Math.Pow( v2[0] * v2[0] + v2[1] * v2[1], 0.5 ) ? v1 : v2;
		} );
		r.Def( "vector2 maxVec(vector2 rv1, vector2 rv2)", ( s, a, t ) => { double[] v1 = X( a[0] ), v2 = X( a[1] ); return V2( Max( v1[0], v2[0] ), Max( v1[1], v2[1] ) ); } );
		r.Def( "vector2 minVec(vector2 rv1, vector2 rv2)", ( s, a, t ) => { double[] v1 = X( a[0] ), v2 = X( a[1] ); return V2( Min( v1[0], v2[0] ), Min( v1[1], v2[1] ) ); } );
		r.Def( "vector2 mod(vector2 rv1, number rv2)", ( s, a, t ) => { var v = X( a[0] ); double d = N( a[1] ); return V2( ModSigned( v[0], d ), ModSigned( v[1], d ) ); } );
		r.Def( "vector2 mod(vector2 rv1, vector2 rv2)", ( s, a, t ) => { double[] v = X( a[0] ), d = X( a[1] ); return V2( ModSigned( v[0], d[0] ), ModSigned( v[1], d[1] ) ); } );
		r.Def( "vector2 clamp(vector2 rv1, vector2 rv2, vector2 rv3)", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), lo = X( a[1] ), hi = X( a[2] );
			return V2( Clamp( v[0], lo[0], hi[0] ), Clamp( v[1], lo[1], hi[1] ) );
		} );
		r.Def( "vector2 mix(vector2 vec1, vector2 vec2, ratio)", ( s, a, t ) =>
		{
			double[] v1 = X( a[0] ), v2 = X( a[1] );
			double f = N( a[2] );
			return V2( v1[0] * f + v2[0] * (1 - f), v1[1] * f + v2[1] * (1 - f) );
		} );
		r.Def( "vector2 bezier(vector2 startVec, vector2 control, vector2 endVec, ratio)", ( s, a, t ) =>
		{
			double[] p0 = X( a[0] ), p1 = X( a[1] ), p2 = X( a[2] );
			double ratio = N( a[3] );
			double dif = 1 - ratio, dif2 = Math.Pow( dif, 2 ), ratio2 = Math.Pow( ratio, 2 );
			return V2( dif2 * p0[0] + (2 * dif * ratio * p1[0]) + ratio2 * p2[0], dif2 * p0[1] + (2 * dif * ratio * p1[1]) + ratio2 * p2[1] );
		} );

		r.SetCost( 2 );

		r.Def( "vector2 shift(vector2 rv1)", ( s, a, t ) => { var v = X( a[0] ); return V2( v[1], v[0] ); } );
		r.Def( "number inrange(vector2 rv1, vector2 rv2, vector2 rv3)", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), lo = X( a[1] ), hi = X( a[2] );
			if ( v[0] < lo[0] || v[1] < lo[1] || v[0] > hi[0] || v[1] > hi[1] ) return 0.0;
			return 1.0;
		} );
		r.Def( "number vector2:toAngle()", ( s, a, t ) => { var v = X( a[0] ); return Math.Atan2( v[1], v[0] ) * 180 / Math.PI; } );

		r.SetCost( 5 );

		r.Def( "string toString(vector2 v)", ( s, a, t ) => Format( X( a[0] ) ) );
		r.Def( "string vector2:toString() = e2function string toString(vector2 v)", ( s, a, t ) => Format( X( a[0] ) ) );

		r.SetCost( 5 );

		r.Def( "vector2 randvec2()", ( s, a, t ) =>
		{
			double ang = NumberLib.Random() * Math.PI * 2;
			return V2( Math.Cos( ang ), Math.Sin( ang ) );
		} );
		r.Def( "vector2 randvec2(min,max)", ( s, a, t ) =>
		{
			double min = N( a[0] ), max = N( a[1] );
			return V2( min + NumberLib.Random() * (max - min), min + NumberLib.Random() * (max - min) );
		} );
		r.Def( "vector2 randvec2( vector2 min, vector2 max )", ( s, a, t ) =>
		{
			double[] min = X( a[0] ), max = X( a[1] );
			return V2( min[0] + NumberLib.Random() * (max[0] - min[0]), min[1] + NumberLib.Random() * (max[1] - min[1]) );
		} );
	}

	static void RegisterVector4( E2Registry r )
	{
		r.SetCost( 1 );

		r.RegisterFunction( "vec4", "", "xv4", ( s, a, t ) => V4( 0, 0, 0, 0 ) );

		r.SetCost( 4 );

		r.RegisterFunction( "vec4", "n", "xv4", ( s, a, t ) => { var n = N( a[0] ); return V4( n, n, n, n ); } );
		r.RegisterFunction( "vec4", "nnnn", "xv4", ( s, a, t ) => V4( N( a[0] ), N( a[1] ), N( a[2] ), N( a[3] ) ) );
		r.RegisterFunction( "vec4", "xv2", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( v[0], v[1], 0, 0 ); } );
		r.RegisterFunction( "vec4", "xv2nn", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( v[0], v[1], N( a[1] ), N( a[2] ) ); } );
		r.RegisterFunction( "vec4", "xv2xv2", "xv4", ( s, a, t ) => { double[] v = X( a[0] ), w = X( a[1] ); return V4( v[0], v[1], w[0], w[1] ); } );
		r.RegisterFunction( "vec4", "v", "xv4", ( s, a, t ) => { var v = Vv( a[0] ); return V4( v.X, v.Y, v.Z, 0 ); } );
		r.RegisterFunction( "vec4", "vn", "xv4", ( s, a, t ) => { var v = Vv( a[0] ); return V4( v.X, v.Y, v.Z, N( a[1] ) ); } );

		r.RegisterOperator( "is", "xv4", "n", ( s, a, t ) =>
		{
			var v = X( a[0] );
			return B( v[0] != 0 || v[1] != 0 || v[2] != 0 || v[3] != 0 );
		}, 2, new E2Attrs() );
		r.RegisterOperator( "eq", "xv4xv4", "n", ( s, a, t ) =>
		{
			double[] l = X( a[0] ), v = X( a[1] );
			return B( l[0] == v[0] && l[1] == v[1] && l[2] == v[2] && l[3] == v[3] );
		}, 2, new E2Attrs() );

		r.RegisterOperator( "neg", "xv4", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( -v[0], -v[1], -v[2], -v[3] ); } );
		r.RegisterOperator( "add", "xv4xv4", "xv4", ( s, a, t ) => { double[] l = X( a[0] ), v = X( a[1] ); return V4( l[0] + v[0], l[1] + v[1], l[2] + v[2], l[3] + v[3] ); } );
		r.RegisterOperator( "sub", "xv4xv4", "xv4", ( s, a, t ) => { double[] l = X( a[0] ), v = X( a[1] ); return V4( l[0] - v[0], l[1] - v[1], l[2] - v[2], l[3] - v[3] ); } );
		r.RegisterOperator( "add", "xv4n", "xv4", ( s, a, t ) => { var l = X( a[0] ); double n = N( a[1] ); return V4( l[0] + n, l[1] + n, l[2] + n, l[3] + n ); } );
		r.RegisterOperator( "sub", "xv4n", "xv4", ( s, a, t ) => { var l = X( a[0] ); double n = N( a[1] ); return V4( l[0] - n, l[1] - n, l[2] - n, l[3] - n ); } );
		r.RegisterOperator( "mul", "nxv4", "xv4", ( s, a, t ) => { double n = N( a[0] ); var v = X( a[1] ); return V4( n * v[0], n * v[1], n * v[2], n * v[3] ); } );
		r.RegisterOperator( "mul", "xv4n", "xv4", ( s, a, t ) => { var l = X( a[0] ); double n = N( a[1] ); return V4( l[0] * n, l[1] * n, l[2] * n, l[3] * n ); } );
		r.RegisterOperator( "mul", "xv4xv4", "xv4", ( s, a, t ) => { double[] l = X( a[0] ), v = X( a[1] ); return V4( l[0] * v[0], l[1] * v[1], l[2] * v[2], l[3] * v[3] ); } );
		r.RegisterOperator( "div", "nxv4", "xv4", ( s, a, t ) => { double n = N( a[0] ); var v = X( a[1] ); return V4( n / v[0], n / v[1], n / v[2], n / v[3] ); } );
		r.RegisterOperator( "div", "xv4n", "xv4", ( s, a, t ) => { var l = X( a[0] ); double n = N( a[1] ); return V4( l[0] / n, l[1] / n, l[2] / n, l[3] / n ); } );
		r.RegisterOperator( "div", "xv4xv4", "xv4", ( s, a, t ) => { double[] l = X( a[0] ), v = X( a[1] ); return V4( l[0] / v[0], l[1] / v[1], l[2] / v[2], l[3] / v[3] ); } );

		r.RegisterOperator( "indexget", "xv4n", "n", ( s, a, t ) => X( a[0] )[Index( N( a[1] ), 4 )] );
		r.RegisterOperator( "indexset", "xv4nn", "", ( s, a, t ) => { X( a[0] )[Index( N( a[1] ), 4 )] = N( a[2] ); return null; } );

		r.SetCost( 7 );

		r.RegisterFunction( "length", "xv4:", "n", ( s, a, t ) => { var v = X( a[0] ); return Math.Pow( v[0] * v[0] + v[1] * v[1] + v[2] * v[2] + v[3] * v[3], 0.5 ); } );
		r.RegisterFunction( "length2", "xv4:", "n", ( s, a, t ) => { var v = X( a[0] ); return v[0] * v[0] + v[1] * v[1] + v[2] * v[2] + v[3] * v[3]; } );
		r.RegisterFunction( "distance", "xv4:xv4", "n", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), o = X( a[1] );
			double d1 = v[0] - o[0], d2 = v[1] - o[1], d3 = v[2] - o[2], d4 = v[3] - o[3];
			return Math.Pow( d1 * d1 + d2 * d2 + d3 * d3 + d4 * d4, 0.5 );
		} );
		// upstream only declares rvd1..rvd3 here, so rvd4 is a nil global and the call always errors
		r.RegisterFunction( "distance2", "xv4:xv4", "n", ( s, a, t ) =>
		{
			X( a[0] ); X( a[1] );
			throw new E2InternalException( "entities/gmod_wire_expression2/core/vector2.lua:605: attempt to perform arithmetic on global 'rvd4' (a nil value)" );
		} );
		r.RegisterFunction( "dot", "xv4:xv4", "n", ( s, a, t ) => { double[] v = X( a[0] ), o = X( a[1] ); return v[0] * o[0] + v[1] * o[1] + v[2] * o[2] + v[3] * o[3]; } );

		r.SetCost( 15 );

		r.RegisterFunction( "outerProduct", "xv4:xv4", "xm4", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), o = X( a[1] );
			var m = new double[16];
			for ( int i = 0; i < 4; i++ ) for ( int j = 0; j < 4; j++ ) m[i * 4 + j] = v[i] * o[j];
			return m;
		} );

		r.SetCost( 7 );

		r.RegisterFunction( "normalized", "xv4:", "xv4", ( s, a, t ) =>
		{
			var v = X( a[0] );
			double len = Math.Pow( v[0] * v[0] + v[1] * v[1] + v[2] * v[2] + v[3] * v[3], 0.5 );
			return len > 0 ? V4( v[0] / len, v[1] / len, v[2] / len, v[3] / len ) : V4( 0, 0, 0, 0 );
		} );

		r.SetCost( 3 );

		r.RegisterFunction( "dehomogenized", "xv4:", "v", ( s, a, t ) =>
		{
			var v = X( a[0] );
			double w = v[3];
			if ( w == 0 ) return Vec( v[0], v[1], v[2] );
			return Vec( v[0] / w, v[1] / w, v[2] / w );
		} );

		r.SetCost( 4 );

		r.RegisterFunction( "positive", "xv4", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( Abs( v[0] ), Abs( v[1] ), Abs( v[2] ), Abs( v[3] ) ); } );

		r.SetCost( 2 );

		r.RegisterFunction( "x", "xv4:", "n", ( s, a, t ) => X( a[0] )[0] );
		r.RegisterFunction( "y", "xv4:", "n", ( s, a, t ) => X( a[0] )[1] );
		r.RegisterFunction( "z", "xv4:", "n", ( s, a, t ) => X( a[0] )[2] );
		r.RegisterFunction( "w", "xv4:", "n", ( s, a, t ) => X( a[0] )[3] );

		r.SetCost( 3 );

		r.RegisterFunction( "setX", "xv4:n", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( N( a[1] ), v[1], v[2], v[3] ); } );
		r.RegisterFunction( "setY", "xv4:n", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( v[0], N( a[1] ), v[2], v[3] ); } );
		r.RegisterFunction( "setZ", "xv4:n", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( v[0], v[1], N( a[1] ), v[3] ); } );
		r.RegisterFunction( "setW", "xv4:n", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( v[0], v[1], v[2], N( a[1] ) ); } );

		r.SetCost( 8 );

		r.Def( "vector4 round(vector4 rv1)", ( s, a, t ) => Map4( X( a[0] ), x => Math.Floor( x + 0.5 ) ) );
		r.Def( "vector4 round(vector4 rv1, decimals)", ( s, a, t ) => { double shf = Math.Pow( 10, N( a[1] ) ); return Map4( X( a[0] ), x => Math.Floor( x * shf + 0.5 ) / shf ); } );
		r.Def( "vector4 ceil( vector4 rv1 )", ( s, a, t ) => Map4( X( a[0] ), Math.Ceiling ) );
		r.Def( "vector4 ceil(vector4 rv1, decimals)", ( s, a, t ) => { double shf = Math.Pow( 10, N( a[1] ) ); return Map4( X( a[0] ), x => Math.Ceiling( x * shf ) / shf ); } );
		r.Def( "vector4 floor(vector4 rv1)", ( s, a, t ) => Map4( X( a[0] ), Math.Floor ) );
		r.Def( "vector4 floor(vector4 rv1, decimals)", ( s, a, t ) => { double shf = Math.Pow( 10, N( a[1] ) ); return Map4( X( a[0] ), x => Math.Floor( x * shf ) / shf ); } );

		r.SetCost( 13 );

		r.RegisterFunction( "min", "xv4xv4", "xv4", ( s, a, t ) => { double[] v1 = X( a[0] ), v2 = X( a[1] ); return Len4( v1 ) < Len4( v2 ) ? v1 : v2; } );
		r.RegisterFunction( "max", "xv4xv4", "xv4", ( s, a, t ) => { double[] v1 = X( a[0] ), v2 = X( a[1] ); return Len4( v1 ) > Len4( v2 ) ? v1 : v2; } );
		r.RegisterFunction( "maxVec", "xv4xv4", "xv4", ( s, a, t ) =>
		{
			double[] v1 = X( a[0] ), v2 = X( a[1] );
			return V4( Max( v1[0], v2[0] ), Max( v1[1], v2[1] ), Max( v1[2], v2[2] ), Max( v1[3], v2[3] ) );
		} );
		r.RegisterFunction( "minVec", "xv4xv4", "xv4", ( s, a, t ) =>
		{
			double[] v1 = X( a[0] ), v2 = X( a[1] );
			return V4( Min( v1[0], v2[0] ), Min( v1[1], v2[1] ), Min( v1[2], v2[2] ), Min( v1[3], v2[3] ) );
		} );
		r.RegisterFunction( "mod", "xv4n", "xv4", ( s, a, t ) => { double d = N( a[1] ); return Map4( X( a[0] ), x => ModSigned( x, d ) ); } );
		// w is taken modulo the z divisor (rv2[3]) upstream
		r.RegisterFunction( "mod", "xv4xv4", "xv4", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), d = X( a[1] );
			return V4( ModSigned( v[0], d[0] ), ModSigned( v[1], d[1] ), ModSigned( v[2], d[2] ), ModSigned( v[3], d[2] ) );
		} );
		r.RegisterFunction( "clamp", "xv4xv4xv4", "xv4", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), lo = X( a[1] ), hi = X( a[2] );
			return V4( Clamp( v[0], lo[0], hi[0] ), Clamp( v[1], lo[1], hi[1] ), Clamp( v[2], lo[2], hi[2] ), Clamp( v[3], lo[3], hi[3] ) );
		} );
		r.Def( "vector4 clamp(vector4 Input, Min, Max)", ( s, a, t ) =>
		{
			var input = X( a[0] );
			double min = N( a[1] ), max = N( a[2] );
			if ( min < 0 ) min = 0;
			double x = input[0], y = input[1], z = input[2], w = input[3];
			double length = x * x + y * y + z * z + w * w;
			if ( length < min * min ) length = min * Math.Pow( length, -0.5 );
			else if ( length > max * max ) length = max * Math.Pow( length, -0.5 );
			else return input;
			return V4( x * length, y * length, z * length, w * length );
		} );
		r.Def( "vector4 mix(vector4 vec1, vector4 vec2, ratio)", ( s, a, t ) =>
		{
			double[] v1 = X( a[0] ), v2 = X( a[1] );
			double f = N( a[2] );
			return V4( v1[0] * f + v2[0] * (1 - f), v1[1] * f + v2[1] * (1 - f), v1[2] * f + v2[2] * (1 - f), v1[3] * f + v2[3] * (1 - f) );
		} );

		r.SetCost( 4 );

		r.RegisterFunction( "shiftR", "xv4", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( v[3], v[0], v[1], v[2] ); } );
		r.RegisterFunction( "shiftL", "xv4", "xv4", ( s, a, t ) => { var v = X( a[0] ); return V4( v[1], v[2], v[3], v[0] ); } );
		r.RegisterFunction( "inrange", "xv4xv4xv4", "n", ( s, a, t ) =>
		{
			double[] v = X( a[0] ), lo = X( a[1] ), hi = X( a[2] );
			for ( int i = 0; i < 4; i++ ) if ( v[i] < lo[i] ) return 0.0;
			for ( int i = 0; i < 4; i++ ) if ( v[i] > hi[i] ) return 0.0;
			return 1.0;
		} );

		r.SetCost( 5 );

		r.Def( "vector4 toRad(vector4 xv4)", ( s, a, t ) => Map4( X( a[0] ), x => x * Math.PI / 180 ) );
		r.Def( "vector4 toDeg(vector4 xv4)", ( s, a, t ) => Map4( X( a[0] ), x => x * 180 / Math.PI ) );

		r.SetCost( 7 );

		r.Def( "vector4 randvec4()", ( s, a, t ) =>
		{
			var v = V4( NumberLib.Random() * 2 - 1, NumberLib.Random() * 2 - 1, NumberLib.Random() * 2 - 1, NumberLib.Random() * 2 - 1 );
			double length = Math.Pow( Math.Pow( v[0], 2 ) + Math.Pow( v[1], 2 ) + Math.Pow( v[2], 2 ) + Math.Pow( v[3], 2 ), 0.5 );
			return V4( v[0] / length, v[1] / length, v[2] / length, v[3] / length );
		} );
		r.Def( "vector4 randvec4(min,max)", ( s, a, t ) =>
		{
			double min = N( a[0] ), max = N( a[1] );
			return V4( min + NumberLib.Random() * (max - min), min + NumberLib.Random() * (max - min), min + NumberLib.Random() * (max - min), min + NumberLib.Random() * (max - min) );
		} );
		// z and w use max's y component upstream (max[2])
		r.Def( "vector4 randvec4( vector4 min, vector4 max )", ( s, a, t ) =>
		{
			double[] min = X( a[0] ), max = X( a[1] );
			return V4( min[0] + NumberLib.Random() * (max[0] - min[0]), min[1] + NumberLib.Random() * (max[1] - min[1]),
				min[2] + NumberLib.Random() * (max[1] - min[2]), min[3] + NumberLib.Random() * (max[1] - min[3]) );
		} );

		r.Def( "string toString(vector4 v)", ( s, a, t ) => Format( X( a[0] ) ) );
		r.Def( "string vector4:toString() = e2function string toString(vector4 v)", ( s, a, t ) => Format( X( a[0] ) ) );
	}

	static double Len4( double[] v ) => Math.Pow( v[0] * v[0] + v[1] * v[1] + v[2] * v[2] + v[3] * v[3], 0.5 );
	static double[] Map4( double[] v, Func<double, double> f ) => V4( f( v[0] ), f( v[1] ), f( v[2] ), f( v[3] ) );
}

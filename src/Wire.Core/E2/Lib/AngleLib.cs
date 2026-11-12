using System;
using Wire.Gates;
using static Wire.SourceMath;

namespace Wire.E2.Lib;

/// <summary>
/// core/angle.lua. Angles are GMod Angle userdata: float components (see <see cref="SourceMath"/>); arithmetic
/// written in Lua upstream runs on doubles and is rounded when the Angle is built.
/// </summary>
public static class AngleLib
{
	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;
	static Vec3 Vv( object? v ) => v is Vec3 x ? x : throw new E2InternalException( "attempt to index a nil value" );
	static Ang Aa( object? v ) => v is Ang x ? x : throw new E2InternalException( "attempt to index a nil value" );
	static double B( bool b ) => b ? 1.0 : 0.0;

	const double Deg2Rad = Math.PI / 180;
	const double Rad2Deg = 180 / Math.PI;

	/// <summary>string.format("ang(%g,%g,%g)", a:Unpack())</summary>
	public static string Format( Ang a ) => G.Fmt( "ang(%g,%g,%g)", a.P, a.Y, a.R );

	public static double Get( Ang a, int i ) => i == 1 ? a.P : i == 2 ? a.Y : a.R;

	public static Ang With( Ang a, int i, double value ) => i switch
	{
		1 => a with { P = F( value ) },
		2 => a with { Y = F( value ) },
		_ => a with { R = F( value ) },
	};

	static double Clamp( double v, double lo, double hi ) => v < lo ? lo : v > hi ? hi : v;

	public static void Register( E2Registry r )
	{
		r.SetCost( 1 );

		r.Def( "angle ang()", ( s, a, t ) => SourceMath.Ang( 0, 0, 0 ) );

		r.SetCost( 2 );

		r.Def( "angle ang(rv1)", ( s, a, t ) => { var x = N( a[0] ); return SourceMath.Ang( x, x, x ); } );
		r.Def( "angle ang(rv1, rv2, rv3)", ( s, a, t ) => SourceMath.Ang( N( a[0] ), N( a[1] ), N( a[2] ) ) );
		r.Def( "angle ang(vector vec)", ( s, a, t ) => { var v = Vv( a[0] ); return SourceMath.Ang( v.X, v.Y, v.Z ); } );
		r.Def( "number operator_is(angle this)", ( s, a, t ) => { var g = Aa( a[0] ); return IsZero( g.P, g.Y, g.R ) ? 0.0 : 1.0; } );

		r.SetCost( 1 );

		r.Def( "number operator>=(angle lhs, angle rhs)", ( s, a, t ) => { Ang l = Aa( a[0] ), g = Aa( a[1] ); return B( l.P >= g.P && l.Y >= g.Y && l.R >= g.R ); } );
		r.Def( "number operator<=(angle lhs, angle rhs)", ( s, a, t ) => { Ang l = Aa( a[0] ), g = Aa( a[1] ); return B( l.P <= g.P && l.Y <= g.Y && l.R <= g.R ); } );
		r.Def( "number operator>(angle lhs, angle rhs)", ( s, a, t ) => { Ang l = Aa( a[0] ), g = Aa( a[1] ); return B( l.P > g.P && l.Y > g.Y && l.R > g.R ); } );
		r.Def( "number operator<(angle lhs, angle rhs)", ( s, a, t ) => { Ang l = Aa( a[0] ), g = Aa( a[1] ); return B( l.P < g.P && l.Y < g.Y && l.R < g.R ); } );

		r.SetCost( 2 );

		r.Def( "angle operator_neg(angle rv1)", ( s, a, t ) => Neg( Aa( a[0] ) ) );
		r.Def( "angle operator+(rv1, angle rv2)", ( s, a, t ) => { double n = N( a[0] ); var g = Aa( a[1] ); return SourceMath.Ang( n + g.P, n + g.Y, n + g.R ); } );
		r.Def( "angle operator+(angle rv1, rv2)", ( s, a, t ) => { var g = Aa( a[0] ); double n = N( a[1] ); return SourceMath.Ang( g.P + n, g.Y + n, g.R + n ); } );
		r.Def( "angle operator+(angle rv1, angle rv2)", ( s, a, t ) => Add( Aa( a[0] ), Aa( a[1] ) ) );
		r.Def( "angle operator-(rv1, angle rv2)", ( s, a, t ) => { double n = N( a[0] ); var g = Aa( a[1] ); return SourceMath.Ang( n - g.P, n - g.Y, n - g.R ); } );
		r.Def( "angle operator-(angle rv1, rv2)", ( s, a, t ) => { var g = Aa( a[0] ); double n = N( a[1] ); return SourceMath.Ang( g.P - n, g.Y - n, g.R - n ); } );
		r.Def( "angle operator-(angle rv1, angle rv2)", ( s, a, t ) => Sub( Aa( a[0] ), Aa( a[1] ) ) );
		r.Def( "angle operator*(angle rv1, angle rv2)", ( s, a, t ) => { Ang l = Aa( a[0] ), g = Aa( a[1] ); return SourceMath.Ang( l.P * g.P, l.Y * g.Y, l.R * g.R ); } );
		r.Def( "angle operator*(rv1, angle rv2)", ( s, a, t ) => Mul( Aa( a[1] ), N( a[0] ) ) );
		r.Def( "angle operator*(angle rv1, rv2)", ( s, a, t ) => Mul( Aa( a[0] ), N( a[1] ) ) );
		r.Def( "angle operator/(rv1, angle rv2)", ( s, a, t ) => { double n = N( a[0] ); var g = Aa( a[1] ); return SourceMath.Ang( n / g.P, n / g.Y, n / g.R ); } );
		r.Def( "angle operator/(angle rv1, rv2)", ( s, a, t ) => Div( Aa( a[0] ), N( a[1] ) ) );
		r.Def( "angle operator/(angle rv1, angle rv2)", ( s, a, t ) => { Ang l = Aa( a[0] ), g = Aa( a[1] ); return SourceMath.Ang( l.P / g.P, l.Y / g.Y, l.R / g.R ); } );

		r.RegisterOperator( "indexget", "an", "n", ( s, a, t ) => Get( Aa( a[0] ), VectorLib.Component( N( a[1] ) ) ) );
		// Returns the changed angle: the compiler stores it back (see E2Compiler.ValueTypeContainers).
		r.RegisterOperator( "indexset", "ann", "", ( s, a, t ) => With( Aa( a[0] ), VectorLib.Component( N( a[1] ) ), N( a[2] ) ) );

		r.Def( "string operator+(string lhs, angle rhs)", ( s, a, t ) =>
		{
			var lhs = S( a[0] );
			s.Prf += lhs.Length * 0.01;
			return lhs + Format( Aa( a[1] ) );
		} );
		r.Def( "string operator+(angle lhs, string rhs)", ( s, a, t ) =>
		{
			var rhs = S( a[1] );
			s.Prf += rhs.Length * 0.01;
			return Format( Aa( a[0] ) ) + rhs;
		} );

		r.SetCost( 5 );

		r.Def( "angle angnorm(angle rv1)", ( s, a, t ) => Normalize( Aa( a[0] ) ) );
		r.Def( "number angnorm(rv1)", ( s, a, t ) => Lua.Mod( N( a[0] ) + 180, 360 ) - 180 );

		r.SetCost( 1 );

		r.Def( "number angle:pitch()", ( s, a, t ) => Aa( a[0] ).P );
		r.Def( "number angle:yaw()", ( s, a, t ) => Aa( a[0] ).Y );
		r.Def( "number angle:roll()", ( s, a, t ) => Aa( a[0] ).R );

		r.SetCost( 2 );

		r.Def( "angle angle:setPitch(rv2)", ( s, a, t ) => Aa( a[0] ) with { P = F( N( a[1] ) ) } );
		r.Def( "angle angle:setYaw(rv2)", ( s, a, t ) => Aa( a[0] ) with { Y = F( N( a[1] ) ) } );
		r.Def( "angle angle:setRoll(rv2)", ( s, a, t ) => Aa( a[0] ) with { R = F( N( a[1] ) ) } );

		r.SetCost( 5 );

		r.Def( "angle round(angle rv1)", ( s, a, t ) =>
		{
			var g = Aa( a[0] );
			return SourceMath.Ang( Math.Floor( g.P + 0.5 ), Math.Floor( g.Y + 0.5 ), Math.Floor( g.R + 0.5 ) );
		} );
		r.Def( "angle round(angle rv1, decimals)", ( s, a, t ) =>
		{
			double shf = Math.Pow( 10, N( a[1] ) );
			var g = Aa( a[0] );
			return SourceMath.Ang( Math.Floor( g.P * shf + 0.5 ) / shf, Math.Floor( g.Y * shf + 0.5 ) / shf, Math.Floor( g.R * shf + 0.5 ) / shf );
		} );
		r.Def( "angle ceil(angle rv1)", ( s, a, t ) => { var g = Aa( a[0] ); return SourceMath.Ang( Math.Ceiling( g.P ), Math.Ceiling( g.Y ), Math.Ceiling( g.R ) ); } );
		r.Def( "angle ceil(angle rv1, decimals)", ( s, a, t ) =>
		{
			double shf = Math.Pow( 10, N( a[1] ) );
			var g = Aa( a[0] );
			return SourceMath.Ang( Math.Ceiling( g.P * shf ) / shf, Math.Ceiling( g.Y * shf ) / shf, Math.Ceiling( g.R * shf ) / shf );
		} );
		r.Def( "angle floor(angle rv1)", ( s, a, t ) => { var g = Aa( a[0] ); return SourceMath.Ang( Math.Floor( g.P ), Math.Floor( g.Y ), Math.Floor( g.R ) ); } );
		r.Def( "angle floor(angle rv1, decimals)", ( s, a, t ) =>
		{
			double shf = Math.Pow( 10, N( a[1] ) );
			var g = Aa( a[0] );
			return SourceMath.Ang( Math.Floor( g.P * shf ) / shf, Math.Floor( g.Y * shf ) / shf, Math.Floor( g.R * shf ) / shf );
		} );
		r.Def( "angle mod(angle rv1, rv2)", ( s, a, t ) =>
		{
			var g = Aa( a[0] );
			double d = N( a[1] );
			return SourceMath.Ang( Lua.Mod( g.P, g.P >= 0 ? d : -d ), Lua.Mod( g.Y, g.Y >= 0 ? d : -d ), Lua.Mod( g.R, g.R >= 0 ? d : -d ) );
		} );
		r.Def( "angle mod(angle rv1, angle rv2)", ( s, a, t ) =>
		{
			Ang g = Aa( a[0] ), d = Aa( a[1] );
			return SourceMath.Ang( Lua.Mod( g.P, g.P >= 0 ? d.P : -d.P ), Lua.Mod( g.Y, g.Y >= 0 ? d.Y : -d.Y ), Lua.Mod( g.R, g.R >= 0 ? d.R : -d.R ) );
		} );
		r.Def( "angle clamp(angle rv1, rv2, rv3)", ( s, a, t ) =>
		{
			var g = Aa( a[0] );
			double lo = N( a[1] ), hi = N( a[2] );
			return SourceMath.Ang( Clamp( g.P, lo, hi ), Clamp( g.Y, lo, hi ), Clamp( g.R, lo, hi ) );
		} );
		r.Def( "angle clamp(angle rv1, angle rv2, angle rv3)", ( s, a, t ) =>
		{
			Ang g = Aa( a[0] ), lo = Aa( a[1] ), hi = Aa( a[2] );
			return SourceMath.Ang( Clamp( g.P, lo.P, hi.P ), Clamp( g.Y, lo.Y, hi.Y ), Clamp( g.R, lo.R, hi.R ) );
		} );
		r.Def( "angle mix(angle rv1, angle rv2, rv3)", ( s, a, t ) =>
		{
			Ang g1 = Aa( a[0] ), g2 = Aa( a[1] );
			double f = N( a[2] );
			return SourceMath.Ang( g1.P * f + g2.P * (1 - f), g1.Y * f + g2.Y * (1 - f), g1.R * f + g2.R * (1 - f) );
		} );

		r.SetCost( 2 );

		r.Def( "angle shiftR(angle rv1)", ( s, a, t ) => { var g = Aa( a[0] ); return new Ang( g.R, g.P, g.Y ); } );
		r.Def( "angle shiftL(angle rv1)", ( s, a, t ) => { var g = Aa( a[0] ); return new Ang( g.Y, g.R, g.P ); } );

		r.SetCost( 5 );

		r.Def( "normal inrange(angle rv1, angle rv2, angle rv3)", ( s, a, t ) =>
		{
			Ang g = Aa( a[0] ), lo = Aa( a[1] ), hi = Aa( a[2] );
			if ( g.P < lo.P || g.Y < lo.Y || g.R < lo.R ) return 0.0;
			if ( g.P > hi.P || g.Y > hi.Y || g.R > hi.R ) return 0.0;
			return 1.0;
		} );
		r.Def( "angle angle:rotateAroundAxis(vector axis, degrees)", ( s, a, t ) => RotateAroundAxis( Aa( a[0] ), Normalized( Vv( a[1] ) ), N( a[2] ) ) );
		r.Def( "angle toRad(angle rv1)", ( s, a, t ) => Mul( Aa( a[0] ), Deg2Rad ) );
		r.Def( "angle toDeg(angle rv1)", ( s, a, t ) => Mul( Aa( a[0] ), Rad2Deg ) );

		r.Def( "vector angle:forward()", ( s, a, t ) => AngleVectors( Aa( a[0] ) ).Forward );
		r.Def( "vector angle:right()", ( s, a, t ) => AngleVectors( Aa( a[0] ) ).Right );
		r.Def( "vector angle:up()", ( s, a, t ) => AngleVectors( Aa( a[0] ) ).Up );
		r.Def( "string toString(angle ang)", ( s, a, t ) => Format( Aa( a[0] ) ) );
		r.Def( "string angle:toString() = e2function string toString(angle ang)", ( s, a, t ) => Format( Aa( a[0] ) ) );
	}
}

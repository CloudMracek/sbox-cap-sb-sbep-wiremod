using System;
using Wire.Gates;

namespace Wire.E2.Lib;

/// <summary>
/// core/complex.lua. Complex numbers are { re, im } tables (double[2]). Lua errors of the upstream code are kept:
/// log(complex, complex), log(number, complex), log2 and log10 call clog with the table itself, which errors.
/// </summary>
public static class ComplexLib
{
	static double N( object? v ) => (double)v!;
	static double[] C( object? v ) => (double[])v!;
	static double[] Z( double re, double im ) => new[] { re, im };
	static double B( bool b ) => b ? 1.0 : 0.0;

	/// <summary>The debugger format (also toString): components rounded to 3 decimals; nil when im is NaN and re is not 0.</summary>
	public static string? Format( double[] value )
	{
		static string R( double x ) => Lua.Num( G.Round( x * 1000 ) / 1000 );
		if ( Math.Abs( value[0] ) <= 0 )
			return Math.Abs( value[1] ) <= 0 ? "0" : R( value[1] ) + "i";
		if ( value[1] > 0 ) return R( value[0] ) + "+" + R( value[1] ) + "i";
		if ( Math.Abs( value[1] ) <= 0 ) return R( value[0] );
		if ( value[1] < 0 ) return R( value[0] ) + R( value[1] ) + "i";
		return null;
	}

	static double[] Cexp( double x, double y ) => Z( Math.Exp( x ) * Math.Cos( y ), Math.Exp( x ) * Math.Sin( y ) );

	static double[] Clog( double x, double y )
	{
		double l = x * x + y * y;
		if ( l < 0 ) return Z( -1e+100, 0 );
		double r = Math.Log( Math.Sqrt( l ) );
		double c = x / Math.Sqrt( l );
		double i = Math.Acos( c );
		if ( y < 0 ) i = -i;
		return Z( r, i );
	}

	/// <summary>clog(z) with the table as x (and y nil): `x*x` errors.</summary>
	static double[] ClogTable() => throw new E2InternalException( "attempt to perform arithmetic on local 'x' (a table value)" );

	static double[] Cdiv( double[] a, double[] b )
	{
		double l = b[0] * b[0] + b[1] * b[1];
		return Z( (a[0] * b[0] + a[1] * b[1]) / l, (a[1] * b[0] - a[0] * b[1]) / l );
	}

	static double[] Sin( double[] z ) => Z( Math.Sin( z[0] ) * Math.Cosh( z[1] ), Math.Sinh( z[1] ) * Math.Cos( z[0] ) );
	static double[] Cos( double[] z ) => Z( Math.Cos( z[0] ) * Math.Cosh( z[1] ), -Math.Sin( z[0] ) * Math.Sinh( z[1] ) );
	static double[] Sinh( double[] z ) => Z( Math.Sinh( z[0] ) * Math.Cos( z[1] ), Math.Sin( z[1] ) * Math.Cosh( z[0] ) );
	static double[] Cosh( double[] z ) => Z( Math.Cosh( z[0] ) * Math.Cos( z[1] ), Math.Sinh( z[0] ) * Math.Sin( z[1] ) );

	public static void Register( E2Registry r )
	{
		r.SetCost( 2 );
		// registerType("complex", "c", { 0, 0 }, input copies { input[1], input[2] }, nil, nil, not istable or #v ~= 2)
		r.RegisterType( "complex", "c", () => new double[2],
			inputSerialize: ( s, input ) => input is double[] a ? new[] { a[0], a[1] } : input,
			typeCheck: v => v is not double[] a || a.Length != 2 );

		r.SetCost( 2 );
		r.Def( "number operator_is(complex this)", ( s, a, t ) => B( C( a[0] )[0] != 0 || C( a[0] )[1] != 0 ) );
		r.Def( "number operator==(complex lhs, complex rhs)", ( s, a, t ) => { var x = C( a[0] ); var y = C( a[1] ); return B( x[0] == y[0] && x[1] == y[1] ); } );
		r.Def( "number operator==(complex lhs, number rhs)", ( s, a, t ) => { var x = C( a[0] ); return B( x[0] == N( a[1] ) && x[1] == 0 ); } );
		r.Def( "number operator==(number lhs, complex rhs)", ( s, a, t ) => { var y = C( a[1] ); return B( N( a[0] ) == y[0] && y[1] == 0 ); } );

		r.Def( "complex operator_neg(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Z( -z[0], -z[1] ); } );
		r.Def( "complex operator+(complex lhs, complex rhs)", ( s, a, t ) => { var x = C( a[0] ); var y = C( a[1] ); return Z( x[0] + y[0], x[1] + y[1] ); } );
		r.Def( "complex operator+(number lhs, complex rhs)", ( s, a, t ) => { var y = C( a[1] ); return Z( N( a[0] ) + y[0], y[1] ); } );
		r.Def( "complex operator+(complex lhs, number rhs)", ( s, a, t ) => { var x = C( a[0] ); return Z( x[0] + N( a[1] ), x[1] ); } );
		r.Def( "complex operator-(complex lhs, complex rhs)", ( s, a, t ) => { var x = C( a[0] ); var y = C( a[1] ); return Z( x[0] - y[0], x[1] - y[1] ); } );
		r.Def( "complex operator-(number lhs, complex rhs)", ( s, a, t ) => { var y = C( a[1] ); return Z( N( a[0] ) - y[0], -y[1] ); } );
		r.Def( "complex operator-(complex lhs, number rhs)", ( s, a, t ) => { var x = C( a[0] ); return Z( x[0] - N( a[1] ), x[1] ); } );
		r.Def( "complex operator*(complex lhs, complex rhs)", ( s, a, t ) =>
		{
			var x = C( a[0] ); var y = C( a[1] );
			return Z( x[0] * y[0] - x[1] * y[1], x[1] * y[0] + x[0] * y[1] );
		} );
		r.Def( "complex operator*(number lhs, complex rhs)", ( s, a, t ) => { var n = N( a[0] ); var y = C( a[1] ); return Z( n * y[0], n * y[1] ); } );
		r.Def( "complex operator*(complex lhs, number rhs)", ( s, a, t ) => { var x = C( a[0] ); var n = N( a[1] ); return Z( x[0] * n, x[1] * n ); } );
		r.Def( "complex operator/(complex lhs, complex rhs)", ( s, a, t ) =>
		{
			var x = C( a[0] ); var y = C( a[1] );
			double z = y[0] * y[0] + y[1] * y[1];
			return Z( (x[0] * y[0] + x[1] * y[1]) / z, (x[1] * y[0] - x[0] * y[1]) / z );
		} );
		r.Def( "complex operator/(number lhs, complex rhs)", ( s, a, t ) =>
		{
			var n = N( a[0] ); var y = C( a[1] );
			double z = y[0] * y[0] + y[1] * y[1];
			return Z( n * y[0] / z, -n * y[1] / z );
		} );
		r.Def( "complex operator/(complex lhs, number rhs)", ( s, a, t ) => { var x = C( a[0] ); var n = N( a[1] ); return Z( x[0] / n, x[1] / n ); } );
		r.Def( "complex operator^(complex lhs, complex rhs)", ( s, a, t ) =>
		{
			var x = C( a[0] ); var y = C( a[1] );
			var l = Clog( x[0], x[1] );
			return Cexp( y[0] * l[0] - y[1] * l[1], y[0] * l[1] + y[1] * l[0] );
		} );
		r.Def( "complex operator^(complex lhs, number rhs)", ( s, a, t ) =>
		{
			var x = C( a[0] ); var n = N( a[1] );
			var l = Clog( x[0], x[1] );
			return Cexp( n * l[0], n * l[1] );
		} );

		// constructors
		r.Def( "complex comp()", ( s, a, t ) => Z( 0, 0 ) );
		r.Def( "complex comp(a)", ( s, a, t ) => Z( N( a[0] ), 0 ) );
		r.Def( "complex comp(a, b)", ( s, a, t ) => Z( N( a[0] ), N( a[1] ) ) );
		r.Def( "complex i()", ( s, a, t ) => Z( 0, 1 ) );
		r.Def( "complex i(b)", ( s, a, t ) => Z( 0, N( a[0] ) ) );

		// helpers
		r.Def( "number abs(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Math.Sqrt( z[0] * z[0] + z[1] * z[1] ); } );
		r.Def( "number arg(complex z)", ( s, a, t ) =>
		{
			var z = C( a[0] );
			double l = z[0] * z[0] + z[1] * z[1];
			if ( l == 0 ) return 0.0;
			double c = z[0] / Math.Sqrt( l );
			double p = Math.Acos( c );
			if ( z[1] < 0 ) p = -p;
			return p;
		} );
		r.Def( "complex conj(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Z( z[0], -z[1] ); } );
		r.Def( "number real(complex z)", ( s, a, t ) => C( a[0] )[0] );
		r.Def( "number imag(complex z)", ( s, a, t ) => C( a[0] )[1] );

		// exp and logarithms
		r.Def( "complex exp(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Cexp( z[0], z[1] ); } );
		r.Def( "complex log(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Clog( z[0], z[1] ); } );
		r.Def( "complex log(complex base, complex z)", ( s, a, t ) => ClogTable() );
		r.Def( "complex log(number base, complex z)", ( s, a, t ) => ClogTable() );
		r.Def( "complex log2(complex z)", ( s, a, t ) => ClogTable() );
		r.Def( "complex log10(complex z)", ( s, a, t ) => ClogTable() );

		r.Def( "complex sqrt(complex z)", ( s, a, t ) =>
		{
			var z = C( a[0] );
			var l = Clog( z[0], z[1] );
			return Cexp( 0.5 * l[0], 0.5 * l[1] );
		} );
		r.Def( "complex csqrt(n)", ( s, a, t ) =>
		{
			double n = N( a[0] );
			return n < 0 ? Z( 0, Math.Sqrt( -n ) ) : Z( Math.Sqrt( n ), 0 );
		} );

		// trigonometric and hyperbolic functions
		r.SetCost( 3 );
		r.Def( "complex sin(complex z)", ( s, a, t ) => Sin( C( a[0] ) ) );
		r.Def( "complex cos(complex z)", ( s, a, t ) => Cos( C( a[0] ) ) );
		r.Def( "complex sinh(complex z)", ( s, a, t ) => Sinh( C( a[0] ) ) );
		r.Def( "complex cosh(complex z)", ( s, a, t ) => Cosh( C( a[0] ) ) );
		r.Def( "complex tan(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Cdiv( Sin( z ), Cos( z ) ); } );
		r.Def( "complex cot(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Cdiv( Cos( z ), Sin( z ) ); } );

		r.SetCost( 5 );
		r.Def( "complex asin(complex z)", ( s, a, t ) =>
		{
			var z = C( a[0] );
			var log1mz2 = Clog( 1 - z[0] * z[0] + z[1] * z[1], 2 * z[0] * z[1] );
			var rt = Cexp( log1mz2[0] * 0.5, log1mz2[1] * 0.5 );
			var flog = Clog( rt[0] - z[1], z[0] + rt[1] );
			return Z( flog[1], -flog[0] );
		} );
		r.Def( "complex acos(complex z)", ( s, a, t ) =>
		{
			var z = C( a[0] );
			var logz2m1 = Clog( z[0] * z[0] - z[1] * z[1] - 1, 2 * z[0] * z[1] );
			var rt = Cexp( logz2m1[0] * 0.5, logz2m1[1] * 0.5 );
			var flog = Clog( z[0] + rt[0], z[1] + rt[1] );
			return Z( flog[1], -flog[0] );
		} );
		r.Def( "complex atan(complex z)", ( s, a, t ) =>
		{
			var z = C( a[0] );
			var frac = Cdiv( Z( -z[0], 1 - z[1] ), Z( z[0], 1 + z[1] ) );
			var logfrac = Clog( frac[0], frac[1] );
			var rt = Cexp( logfrac[0] * 0.5, logfrac[1] * 0.5 );
			var flog = Clog( rt[0], rt[1] );
			return Z( flog[1], -flog[0] );
		} );

		r.SetCost( 2 );
		r.Def( "number atan2(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Math.Atan2( z[1], z[0] ); } );

		r.SetCost( 4 );
		r.Def( "complex tanh(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Cdiv( Sinh( z ), Cosh( z ) ); } );
		r.Def( "complex coth(complex z)", ( s, a, t ) => { var z = C( a[0] ); return Cdiv( Cosh( z ), Sinh( z ) ); } );

		r.SetCost( 3 );
		r.Def( "complex sec(complex z)", ( s, a, t ) => Cdiv( Z( 1, 0 ), Cos( C( a[0] ) ) ) );
		r.Def( "complex csc(complex z)", ( s, a, t ) => Cdiv( Z( 1, 0 ), Sin( C( a[0] ) ) ) );
		r.Def( "complex sech(complex z)", ( s, a, t ) => Cdiv( Z( 1, 0 ), Cosh( C( a[0] ) ) ) );
		r.Def( "complex csch(complex z)", ( s, a, t ) => Cdiv( Z( 1, 0 ), Sinh( C( a[0] ) ) ) );

		r.SetCost( 15 );
		r.Def( "string toString(complex z)", ( s, a, t ) => Format( C( a[0] ) ) );
		r.Def( "string complex:toString()", ( s, a, t ) => Format( C( a[0] ) ) );
	}
}

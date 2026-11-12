using System;
using System.Collections.Generic;
using System.Text;
using Wire.Gates;

namespace Wire.E2.Lib;

/// <summary>core/number.lua: numeric operators and math functions, with LuaJIT's math semantics.</summary>
public static class NumberLib
{
	static double N( object? v ) => (double)v!;
	static double B( bool b ) => b ? 1.0 : 0.0;

	const double Inf = double.PositiveInfinity;
	static readonly double Nan = double.NaN;

	/// <summary>math.deg / math.rad as LuaJIT (multiplication by a constant).</summary>
	static double Deg( double r ) => r * (180.0 / Math.PI);
	static double Rad( double d ) => d * (Math.PI / 180.0);

	/// <summary>GMod's Lerp(delta, from, to): clamps delta to [0, 1].</summary>
	public static double Lerp( double delta, double from, double to )
	{
		if ( delta > 1 ) return to;
		if ( delta < 0 ) return from;
		return from + (to - from) * delta;
	}

	/// <summary>math.frexp(x): m * 2^e = x with 0.5 &lt;= |m| &lt; 1; zero, infinities and NaN give (x, 0).</summary>
	public static (double M, int E) Frexp( double x )
	{
		if ( x == 0 || double.IsNaN( x ) || double.IsInfinity( x ) ) return (x, 0);
		long bits = BitConverter.DoubleToInt64Bits( x );
		int exp = (int)((bits >> 52) & 0x7FF);
		if ( exp == 0 )
		{
			// subnormal: scale up by 2^54 first
			var (m, e) = Frexp( x * 18014398509481984.0 );
			return (m, e - 54);
		}
		long mbits = (bits & unchecked( (long)0x800FFFFFFFFFFFFFUL )) | (1022L << 52);
		return (BitConverter.Int64BitsToDouble( mbits ), exp - 1022);
	}

	/// <summary>math.random() / math.random(m) / math.random(m, n) as LuaJIT 2.1 (no argument checks).</summary>
	public static double Random() => G.Rng.NextDouble();
	public static double Random( double m ) => Math.Floor( Random() * m ) + 1.0;
	public static double Random( double m, double n ) => Math.Floor( Random() * (n - m + 1.0) ) + m;

	const string Chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

	/// <summary>tobase(number, base, self)</summary>
	public static string ToBase( double number, double @base, E2Context self )
	{
		if ( number < 0 ) return "-" + ToBase( -number, @base, self );

		@base = Math.Floor( @base );
		if ( @base == 10 ) return Lua.Num( number );
		if ( double.IsNaN( @base ) || @base < 2 || @base > 36 ) return "0";

		number = Math.Floor( number );
		if ( double.IsNaN( number ) || number == 0 ) return "0";

		double loops = Math.Floor( Math.Log( number ) / Math.Log( @base ) ) + 1;
		if ( loops == Inf ) return "inf";

		int n = (int)loops;
		var outc = new char[n];
		for ( int i = n; i >= 1; i-- )
		{
			double d = Lua.Mod( number, @base ) + 1;
			number = Math.Floor( number / @base );
			outc[i - 1] = Chars[(int)d - 1];
		}

		self.Prf += loops * 4;

		return new string( outc );
	}

	public static void Register( E2Registry r )
	{
		r.RegisterConstant( "PI", Math.PI );
		r.RegisterConstant( "INF", Inf );
		r.RegisterConstant( "E", Math.Exp( 1 ) );
		r.RegisterConstant( "PHI", (1 + Math.Sqrt( 5 )) / 2 );
		r.RegisterConstant( "TAU", Math.PI * 2 );

		r.SetCost( 1.5 );

		r.Def( "number operator>=(number lhs, number rhs)", ( s, a, t ) => B( N( a[0] ) >= N( a[1] ) ) );
		r.Def( "number operator<=(number lhs, number rhs)", ( s, a, t ) => B( N( a[0] ) <= N( a[1] ) ) );
		r.Def( "number operator>(number lhs, number rhs)", ( s, a, t ) => B( N( a[0] ) > N( a[1] ) ) );
		r.Def( "number operator<(number lhs, number rhs)", ( s, a, t ) => B( N( a[0] ) < N( a[1] ) ) );

		r.SetCost( 0.5 );

		r.Def( "number operator_neg(number n)", ( s, a, t ) => -N( a[0] ) );

		r.SetCost( 1 );

		r.Def( "number operator+(number lhs, number rhs)", ( s, a, t ) => N( a[0] ) + N( a[1] ) );
		r.Def( "number operator-(number lhs, number rhs)", ( s, a, t ) => N( a[0] ) - N( a[1] ) );
		r.Def( "number operator*(number lhs, number rhs)", ( s, a, t ) => N( a[0] ) * N( a[1] ) );
		r.Def( "number operator/(number lhs, number rhs)", ( s, a, t ) => N( a[0] ) / N( a[1] ) );
		r.Def( "number operator^(number lhs, number rhs)", ( s, a, t ) => Math.Pow( N( a[0] ), N( a[1] ) ) );
		r.Def( "number operator%(number lhs, number rhs)", ( s, a, t ) => Lua.Mod( N( a[0] ), N( a[1] ) ) );

		r.SetCost( 1 );

		r.Def( "number min(number a, number b)", ( s, a, t ) => Lua.Min( N( a[0] ), N( a[1] ) ), "[nodiscard]" );
		r.Def( "number min(number a, number b, number c)", ( s, a, t ) => Lua.Min( N( a[0] ), N( a[1] ), N( a[2] ) ), "[nodiscard]" );
		r.Def( "number min(number a, number b, number c, number d)", ( s, a, t ) => Lua.Min( N( a[0] ), N( a[1] ), N( a[2] ), N( a[3] ) ), "[nodiscard]" );
		r.Def( "number max(number a, number b)", ( s, a, t ) => Lua.Max( N( a[0] ), N( a[1] ) ), "[nodiscard]" );
		r.Def( "number max(number a, number b, number c)", ( s, a, t ) => Lua.Max( N( a[0] ), N( a[1] ), N( a[2] ) ), "[nodiscard]" );
		r.Def( "number max(number a, number b, number c, number d)", ( s, a, t ) => Lua.Max( N( a[0] ), N( a[1] ), N( a[2] ), N( a[3] ) ), "[nodiscard]" );

		r.SetCost( 2 );

		r.Def( "number isfinite(number value)", ( s, a, t ) => { var v = N( a[0] ); return B( v > -Inf && v < Inf ); }, "[nodiscard]" );
		r.Def( "number isinf(number value)", ( s, a, t ) =>
		{
			var v = N( a[0] );
			if ( v == Inf ) return 1.0;
			if ( v == -Inf ) return -1.0;
			return 0.0;
		}, "[nodiscard]" );
		r.Def( "number isnan(number value)", ( s, a, t ) => B( double.IsNaN( N( a[0] ) ) ), "[nodiscard]" );

		r.SetCost( 2 );

		r.Def( "number remap(number value, number in_min, number in_max, number out_min, number out_max)", ( s, a, t ) =>
		{
			double value = N( a[0] ), inMin = N( a[1] ), inMax = N( a[2] ), outMin = N( a[3] ), outMax = N( a[4] );
			return (value - inMin) * (outMax - outMin) / (inMax - inMin) + outMin;
		}, "[nodiscard]" );

		r.SetCost( 2 );

		r.Def( "number abs(number n)", ( s, a, t ) => Math.Abs( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number ceil(number n)", ( s, a, t ) => Math.Ceiling( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number ceil(number value, number decimals)", ( s, a, t ) =>
		{
			var shf = Math.Pow( 10, Math.Floor( N( a[1] ) + 0.5 ) );
			return Math.Ceiling( N( a[0] ) * shf ) / shf;
		}, "[nodiscard]" );
		r.Def( "number floor(number n)", ( s, a, t ) => Math.Floor( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number floor(number value, number decimals)", ( s, a, t ) =>
		{
			var shf = Math.Pow( 10, Math.Floor( N( a[1] ) + 0.5 ) );
			return Math.Floor( N( a[0] ) * shf ) / shf;
		}, "[nodiscard]" );
		r.Def( "number round(number n)", ( s, a, t ) => Math.Floor( N( a[0] ) + 0.5 ), "[nodiscard]" );
		r.Def( "number round(number value, number decimals)", ( s, a, t ) =>
		{
			var shf = Math.Pow( 10, Math.Floor( N( a[1] ) + 0.5 ) );
			return Math.Floor( N( a[0] ) * shf + 0.5 ) / shf;
		}, "[nodiscard]" );
		r.Def( "number int(number n)", ( s, a, t ) => { var n = N( a[0] ); return n >= 0 ? Math.Floor( n ) : Math.Ceiling( n ); }, "[nodiscard]" );
		r.Def( "number frac(number n)", ( s, a, t ) => { var n = N( a[0] ); return n >= 0 ? Lua.Mod( n, 1 ) : Lua.Mod( n, -1 ); }, "[nodiscard]" );
		r.Def( "number mod(number lhs, number rhs)", ( s, a, t ) =>
		{
			double lhs = N( a[0] ), rhs = N( a[1] );
			return lhs >= 0 ? Lua.Mod( lhs, rhs ) : Lua.Mod( lhs, -rhs );
		}, "[nodiscard]" );
		r.Def( "number wrap(number lhs, number rhs)", ( s, a, t ) =>
		{
			double lhs = N( a[0] ), rhs = N( a[1] );
			return Lua.Mod( lhs + rhs, rhs * 2 ) - rhs;
		}, "[nodiscard]" );
		r.Def( "number clamp(number n, number low, number high)", ( s, a, t ) => Lua.Min( Lua.Max( N( a[0] ), N( a[1] ) ), N( a[2] ) ), "[nodiscard]" );
		r.Def( "number inrange(number value, number min, number max)", ( s, a, t ) =>
		{
			double value = N( a[0] ), min = N( a[1] ), max = N( a[2] );
			return B( min <= value && value <= max );
		}, "[nodiscard]" );
		r.Def( "number lerp(number from, number to, number fraction)", ( s, a, t ) => Lerp( N( a[2] ), N( a[0] ), N( a[1] ) ), "[nodiscard]" );
		r.Def( "number sign(number n)", ( s, a, t ) => { var n = N( a[0] ); return n > 0 ? 1.0 : n < 0 ? -1.0 : 0.0; }, "[nodiscard]" );

		r.SetCost( 2 );

		r.Def( "number random()", ( s, a, t ) => Random(), "[nodiscard]" );
		r.Def( "number random(number n)", ( s, a, t ) => Random() * N( a[0] ), "[nodiscard]" );
		r.Def( "number random(number low, number high)", ( s, a, t ) => { double low = N( a[0] ), high = N( a[1] ); return low + Random() * (high - low); }, "[nodiscard]" );
		r.Def( "number randint(number n)", ( s, a, t ) => Random( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number randint(number a, number b)", ( s, a, t ) =>
		{
			double x = N( a[0] ), y = N( a[1] );
			return x > y ? Random( y, x ) : Random( x, y );
		}, "[nodiscard]" );

		r.SetCost( 10 );

		r.Def( "number factorial(number n)", ( s, a, t ) =>
		{
			var n = N( a[0] );
			if ( n < 0 ) return Nan;
			if ( n > 170 ) return Inf;
			double res = 1;
			for ( double i = 2; i <= n; i++ ) res *= i;
			return res;
		}, "[nodiscard]" );

		r.SetCost( 2 );

		r.Def( "number sqrt(number n)", ( s, a, t ) => Math.Sqrt( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number cbrt(number n)", ( s, a, t ) => Math.Pow( N( a[0] ), 1.0 / 3 ), "[nodiscard]" );
		r.Def( "number root(number n, number pow)", ( s, a, t ) => Math.Pow( N( a[0] ), 1 / N( a[1] ) ), "[nodiscard]" );
		double constE = Math.Exp( 1 );
		r.Def( "number e()", ( s, a, t ) => constE, "[nodiscard, deprecated = \"Use the constant E instead\"]" );
		r.Def( "number exp(number n)", ( s, a, t ) => Math.Exp( N( a[0] ) ), "[nodiscard]" );
		r.Def( "vector2 frexp(number n)", ( s, a, t ) => { var (m, e) = Frexp( N( a[0] ) ); return new double[] { m, e }; }, "[nodiscard]" );
		r.Def( "number ln(number n)", ( s, a, t ) => Math.Log( N( a[0] ) ), "[nodiscard]" );
		double constLog2 = Math.Log( 2 );
		r.Def( "number log2(number n)", ( s, a, t ) => Math.Log( N( a[0] ) ) / constLog2, "[nodiscard]" );
		r.Def( "number log10(number n)", ( s, a, t ) => Math.Log10( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number log(number a, number b)", ( s, a, t ) => Math.Log( N( a[0] ) ) / Math.Log( N( a[1] ) ), "[nodiscard]" );

		r.SetCost( 1 );

		r.Def( "number inf()", ( s, a, t ) => Inf, "[nodiscard, deprecated = \"Use the constant INF instead\"]" );
		r.Def( "number pi()", ( s, a, t ) => Math.PI, "[nodiscard, deprecated = \"Use the constant PI instead\"]" );
		r.Def( "number toRad(number n)", ( s, a, t ) => Rad( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number toDeg(number n)", ( s, a, t ) => Deg( N( a[0] ) ), "[nodiscard]" );

		r.SetCost( 2 );

		r.Def( "number acos(number n)", ( s, a, t ) => Deg( Math.Acos( N( a[0] ) ) ), "[nodiscard]" );
		r.Def( "number asin(number n)", ( s, a, t ) => Deg( Math.Asin( N( a[0] ) ) ), "[nodiscard]" );
		r.Def( "number atan(number n)", ( s, a, t ) => Deg( Math.Atan( N( a[0] ) ) ), "[nodiscard]" );
		r.Def( "number atan(number x, number y)", ( s, a, t ) => Deg( Math.Atan2( N( a[0] ), N( a[1] ) ) ), "[nodiscard, deprecated = \"Use atan2 instead which returns radians\"]" );
		r.Def( "number atan2(number x, number y)", ( s, a, t ) => Math.Atan2( N( a[0] ), N( a[1] ) ), "[nodiscard]" );
		r.Def( "number cos(number n)", ( s, a, t ) => Math.Cos( Rad( N( a[0] ) ) ), "[nodiscard]" );
		r.Def( "number sec(number n)", ( s, a, t ) => 1 / Math.Cos( Rad( N( a[0] ) ) ), "[nodiscard]" );
		r.Def( "number sin(number n)", ( s, a, t ) => Math.Sin( Rad( N( a[0] ) ) ), "[nodiscard]" );
		r.Def( "number csc(number n)", ( s, a, t ) => 1 / Math.Sin( Rad( N( a[0] ) ) ), "[nodiscard]" );
		r.Def( "number tan(number n)", ( s, a, t ) => Math.Tan( Rad( N( a[0] ) ) ), "[nodiscard]" );
		r.Def( "number cot(number n)", ( s, a, t ) => 1 / Math.Tan( Rad( N( a[0] ) ) ), "[nodiscard]" );

		r.SetCost( 1.5 );

		r.Def( "number cosh(number n)", ( s, a, t ) => Math.Cosh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number sech(number n)", ( s, a, t ) => 1 / Math.Cosh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number sinh(number n)", ( s, a, t ) => Math.Sinh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number csch(number n)", ( s, a, t ) => 1 / Math.Sinh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number tanh(number n)", ( s, a, t ) => Math.Tanh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number coth(number n)", ( s, a, t ) => 1 / Math.Tanh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number acosr(number n)", ( s, a, t ) => Math.Acos( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number asinr(number n)", ( s, a, t ) => Math.Asin( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number atanr(number n)", ( s, a, t ) => Math.Atan( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number cosr(number n)", ( s, a, t ) => Math.Cos( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number secr(number n)", ( s, a, t ) => 1 / Math.Cos( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number sinr(number n)", ( s, a, t ) => Math.Sin( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number cscr(number n)", ( s, a, t ) => 1 / Math.Sin( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number tanr(number n)", ( s, a, t ) => Math.Tan( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number cotr(number n)", ( s, a, t ) => 1 / Math.Tan( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number coshr(number n)", ( s, a, t ) => Math.Cosh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number sechr(number n)", ( s, a, t ) => 1 / Math.Cosh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number sinhr(number n)", ( s, a, t ) => Math.Sinh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number cschr(number n)", ( s, a, t ) => 1 / Math.Sinh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number tanhr(number n)", ( s, a, t ) => Math.Tanh( N( a[0] ) ), "[nodiscard]" );
		r.Def( "number cothr(number n)", ( s, a, t ) => 1 / Math.Tanh( N( a[0] ) ), "[nodiscard]" );

		r.SetCost( 5 );

		r.Def( "string toString(number number)", ( s, a, t ) => Lua.Num( N( a[0] ) ), "[nodiscard]" );
		r.Def( "string number:toString()", ( s, a, t ) => Lua.Num( N( a[0] ) ), "[nodiscard]" );

		r.SetCost( 10 );

		r.Def( "string toString(number number, number base)", ( s, a, t ) => ToBase( N( a[0] ), N( a[1] ), s ), "[nodiscard]" );
		r.Def( "string number:toString(number base)", ( s, a, t ) => ToBase( N( a[0] ), N( a[1] ), s ), "[nodiscard]" );
	}
}

using System;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/number.lua, run as E2 code. Expectations are worked out by hand from the Lua source with LuaJIT semantics
/// (floored %, IEEE inf/nan, tostring = "%.14g").
/// </summary>
public class NumberLibTests
{
	const double Inf = double.PositiveInfinity;
	const double Nan = double.NaN;

	public static readonly TheoryData<string, string, double> Cases = new()
	{
		{ "number operator>=(number lhs, number rhs)", "2 >= 2", 1 },
		{ "number operator<=(number lhs, number rhs)", "1 <= 0", 0 },
		{ "number operator>(number lhs, number rhs)", "3 > 2", 1 },
		{ "number operator<(number lhs, number rhs)", "3 < 2", 0 },
		{ "number operator_neg(number n)", "-A", -5 },
		{ "number operator+(number lhs, number rhs)", "A + 0.5", 5.5 },
		{ "number operator-(number lhs, number rhs)", "A - 7", -2 },
		{ "number operator*(number lhs, number rhs)", "A * 3", 15 },
		{ "number operator/(number lhs, number rhs)", "A / 2", 2.5 },
		{ "number operator/(number lhs, number rhs)", "A / 0", Inf },
		{ "number operator/(number lhs, number rhs)", "-A / 0", -Inf },
		{ "number operator^(number lhs, number rhs)", "2 ^ 10", 1024 },
		{ "number operator^(number lhs, number rhs)", "(-8) ^ (1 / 3)", Nan },
		// Lua's % is floored: the result takes the sign of the divisor.
		{ "number operator%(number lhs, number rhs)", "-A % 3", 1 },
		{ "number operator%(number lhs, number rhs)", "A % -3", -1 },
		{ "number operator%(number lhs, number rhs)", "5.5 % 2", 1.5 },
		{ "number operator%(number lhs, number rhs)", "A % 0", Nan },
		{ "number operator_is(number this)", "A ? 7 : 8", 7 },
		{ "number operator_is(number this)", "Z ? 7 : 8", 8 },

		{ "number min(number a, number b)", "min(3, 1)", 1 },
		{ "number min(number a, number b, number c)", "min(3, 1, 2)", 1 },
		{ "number min(number a, number b, number c, number d)", "min(4, 3, -2, 1)", -2 },
		{ "number max(number a, number b)", "max(3, 1)", 3 },
		{ "number max(number a, number b, number c)", "max(3, 1, 9)", 9 },
		{ "number max(number a, number b, number c, number d)", "max(4, 3, 2, 10)", 10 },

		{ "number isfinite(number value)", "isfinite(1)", 1 },
		{ "number isfinite(number value)", "isfinite(_INF)", 0 },
		{ "number isfinite(number value)", "isfinite(0 / 0)", 0 },
		{ "number isinf(number value)", "isinf(_INF)", 1 },
		{ "number isinf(number value)", "isinf(-_INF)", -1 },
		{ "number isinf(number value)", "isinf(1)", 0 },
		{ "number isnan(number value)", "isnan(0 / 0)", 1 },
		{ "number isnan(number value)", "isnan(_INF)", 0 },
		{ "number remap(number value, number in_min, number in_max, number out_min, number out_max)", "remap(5, 0, 10, 0, 100)", 50 },

		{ "number abs(number n)", "abs(-3)", 3 },
		{ "number ceil(number n)", "ceil(1.2)", 2 },
		{ "number ceil(number n)", "ceil(-1.2)", -1 },
		{ "number ceil(number value, number decimals)", "ceil(1.231, 2)", 1.24 },
		{ "number floor(number n)", "floor(-1.5)", -2 },
		{ "number floor(number value, number decimals)", "floor(1.239, 2)", 1.23 },
		{ "number round(number n)", "round(2.5)", 3 },
		{ "number round(number n)", "round(-2.5)", -2 },
		{ "number round(number value, number decimals)", "round(3.14159, 2)", 3.14 },
		// decimals is rounded too: 10 ^ floor(1.6 + 0.5) = 100
		{ "number round(number value, number decimals)", "round(3.14159, 1.6)", 3.14 },
		{ "number int(number n)", "int(-1.7)", -1 },
		{ "number int(number n)", "int(1.7)", 1 },
		// The doc comment claims frac(-1.5) == 0.5; the code computes -1.5 % -1 = -0.5.
		{ "number frac(number n)", "frac(-1.5)", -0.5 },
		{ "number frac(number n)", "frac(3.25)", 0.25 },
		{ "number mod(number lhs, number rhs)", "mod(-5, 3)", -2 },
		{ "number mod(number lhs, number rhs)", "mod(5, -3)", -1 },
		{ "number mod(number lhs, number rhs)", "mod(7, 3)", 1 },
		{ "number wrap(number lhs, number rhs)", "wrap(190, 180)", -170 },
		{ "number wrap(number lhs, number rhs)", "wrap(-190, 180)", 170 },
		{ "number clamp(number n, number low, number high)", "clamp(5, 0, 3)", 3 },
		{ "number clamp(number n, number low, number high)", "clamp(-5, 0, 3)", 0 },
		{ "number inrange(number value, number min, number max)", "inrange(2, 1, 3)", 1 },
		{ "number inrange(number value, number min, number max)", "inrange(4, 1, 3)", 0 },
		{ "number lerp(number from, number to, number fraction)", "lerp(0, 10, 0.5)", 5 },
		// GMod's Lerp clamps the fraction.
		{ "number lerp(number from, number to, number fraction)", "lerp(0, 10, 2)", 10 },
		{ "number lerp(number from, number to, number fraction)", "lerp(0, 10, -1)", 0 },
		{ "number sign(number n)", "sign(-3)", -1 },
		{ "number sign(number n)", "sign(0)", 0 },
		{ "number sign(number n)", "sign(0.1)", 1 },

		{ "number factorial(number n)", "factorial(5)", 120 },
		{ "number factorial(number n)", "factorial(0)", 1 },
		{ "number factorial(number n)", "factorial(4.5)", 24 },
		{ "number factorial(number n)", "factorial(-1)", Nan },
		{ "number factorial(number n)", "factorial(171)", Inf },
		{ "number sqrt(number n)", "sqrt(16)", 4 },
		{ "number sqrt(number n)", "sqrt(-1)", Nan },
		{ "number cbrt(number n)", "cbrt(27)", 3 },
		// n ^ (1 / 3) of a negative number is nan in Lua.
		{ "number cbrt(number n)", "cbrt(-27)", Nan },
		{ "number root(number n, number pow)", "root(16, 4)", 2 },
		{ "number e()", "e()", Math.E },
		{ "number exp(number n)", "exp(1)", Math.E },
		{ "number ln(number n)", "ln(1)", 0 },
		{ "number ln(number n)", "ln(0)", -Inf },
		{ "number log2(number n)", "log2(8)", 3 },
		{ "number log10(number n)", "log10(1000)", 3 },
		{ "number log(number a, number b)", "log(8, 2)", 3 },
		{ "number inf()", "inf()", Inf },
		{ "number pi()", "pi()", Math.PI },
		{ "number toRad(number n)", "toRad(180)", Math.PI },
		{ "number toDeg(number n)", "toDeg(_PI)", 180 },

		{ "number acos(number n)", "acos(0)", 90 },
		{ "number asin(number n)", "asin(1)", 90 },
		{ "number atan(number n)", "atan(1)", 45 },
		{ "number atan(number x, number y)", "atan(1, 0)", 90 },
		{ "number atan2(number x, number y)", "atan2(1, 1)", Math.PI / 4 },
		{ "number cos(number n)", "cos(180)", -1 },
		{ "number sec(number n)", "sec(0)", 1 },
		{ "number sin(number n)", "sin(90)", 1 },
		{ "number csc(number n)", "csc(90)", 1 },
		{ "number tan(number n)", "tan(45)", 1 },
		{ "number cot(number n)", "cot(45)", 1 },
		{ "number cosh(number n)", "cosh(0)", 1 },
		{ "number sech(number n)", "sech(0)", 1 },
		{ "number sinh(number n)", "sinh(0)", 0 },
		{ "number csch(number n)", "csch(0)", Inf },
		{ "number tanh(number n)", "tanh(0)", 0 },
		{ "number coth(number n)", "coth(0)", Inf },
		{ "number acosr(number n)", "acosr(1)", 0 },
		{ "number asinr(number n)", "asinr(1)", Math.PI / 2 },
		{ "number atanr(number n)", "atanr(1)", Math.PI / 4 },
		{ "number cosr(number n)", "cosr(_PI)", -1 },
		{ "number secr(number n)", "secr(0)", 1 },
		{ "number sinr(number n)", "sinr(_PI / 2)", 1 },
		{ "number cscr(number n)", "cscr(0)", Inf },
		{ "number tanr(number n)", "tanr(0)", 0 },
		{ "number cotr(number n)", "cotr(0)", Inf },
		{ "number coshr(number n)", "coshr(0)", 1 },
		{ "number sechr(number n)", "sechr(0)", 1 },
		{ "number sinhr(number n)", "sinhr(0)", 0 },
		{ "number cschr(number n)", "cschr(0)", Inf },
		{ "number tanhr(number n)", "tanhr(0)", 0 },
		{ "number cothr(number n)", "cothr(0)", Inf },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Evaluates( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr, "A = 5\nZ = 0" ), 10 );
	}

	public static readonly TheoryData<string, string, string> StringCases = new()
	{
		{ "string toString(number number)", "toString(42)", "42" },
		{ "string toString(number number)", "toString(0.1)", "0.1" },
		{ "string toString(number number)", "toString(1 / 3)", "0.33333333333333" },
		{ "string toString(number number)", "toString(-1.5)", "-1.5" },
		// %.14g switches to exponent notation from 1e14 on (and below 1e-4).
		{ "string toString(number number)", "toString(1e13)", "10000000000000" },
		{ "string toString(number number)", "toString(1e14)", "1e+14" },
		{ "string toString(number number)", "toString(123456789012345)", "1.2345678901234e+14" },
		{ "string toString(number number)", "toString(2 ^ 53)", "9.007199254741e+15" },
		{ "string toString(number number)", "toString(0.0001)", "0.0001" },
		{ "string toString(number number)", "toString(0.00001)", "1e-05" },
		{ "string toString(number number)", "toString(_INF)", "inf" },
		{ "string toString(number number)", "toString(-_INF)", "-inf" },
		{ "string number:toString()", "(255):toString()", "255" },
		{ "string number:toString()", "A:toString()", "5" },
		{ "string toString(number number, number base)", "toString(255, 16)", "FF" },
		{ "string toString(number number, number base)", "toString(-10, 2)", "-1010" },
		{ "string toString(number number, number base)", "toString(10.7, 2)", "1010" },
		{ "string toString(number number, number base)", "toString(35, 36)", "Z" },
		{ "string toString(number number, number base)", "toString(5, 1)", "0" },
		{ "string toString(number number, number base)", "toString(5, 37)", "0" },
		{ "string toString(number number, number base)", "toString(0, 2)", "0" },
		{ "string toString(number number, number base)", "toString(2.5, 10)", "2.5" },
		{ "string toString(number number, number base)", "toString(_INF, 2)", "inf" },
		// log(243) / log(3) is 4.999..., so upstream's digit count is one short and the leading digit is lost.
		{ "string toString(number number, number base)", "toString(243, 3)", "00000" },
		{ "string number:toString(number base)", "A:toString(2)", "101" },
		{ "string number:toString(number base)", "(4095):toString(16.9)", "FFF" },
	};

	[Theory]
	[MemberData( nameof( StringCases ) )]
	public void Formats( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr, "A = 5" ) );
	}

	[Fact]
	public void NegativeZeroAndNan()
	{
		Assert.Equal( "-0", Str( "toString(-Z)", "Z = 0" ) );
		// 0/0 is the x86 default NaN (sign bit set): glibc prints "-nan".
		Assert.Equal( "-nan", Str( "toString(0 / Z)", "Z = 0" ) );
	}

	[Fact]
	public void Constants()
	{
		Assert.Equal( Math.PI, Num( "_PI" ) );
		Assert.Equal( Math.E, Num( "_E" ) );
		Assert.Equal( (1 + Math.Sqrt( 5 )) / 2, Num( "_PHI" ) );
		Assert.Equal( Math.PI * 2, Num( "_TAU" ) );
		Assert.Equal( Inf, Num( "_INF" ) );
	}

	[Fact]
	public void Frexp()
	{
		var v = (double[])Persist( "vector2", "frexp(8)" )!;
		Assert.Equal( new[] { 0.5, 4.0 }, v );
		v = (double[])Persist( "vector2", "frexp(-3)" )!;
		Assert.Equal( new[] { -0.75, 2.0 }, v );
		v = (double[])Persist( "vector2", "frexp(0)" )!;
		Assert.Equal( new[] { 0.0, 0.0 }, v );
		Assert.Equal( "vector2 frexp(number n)", Wire.E2.E2Registry.Standard.Funcs["frexp(n)"].Header );
	}

	[Theory]
	[InlineData( "number random()", "random()", 0, 1 )]
	[InlineData( "number random(number n)", "random(10)", 0, 10 )]
	[InlineData( "number random(number low, number high)", "random(-5, -2)", -5, -2 )]
	public void Random( string signature, string expr, double lo, double hi )
	{
		Assert.NotNull( signature );
		for ( int i = 0; i < 20; i++ )
		{
			var v = Num( expr );
			Assert.InRange( v, lo, hi );
			Assert.True( v < hi );
		}
	}

	[Theory]
	[InlineData( "number randint(number n)", "randint(6)", 1, 6 )]
	[InlineData( "number randint(number a, number b)", "randint(3, 5)", 3, 5 )]
	[InlineData( "number randint(number a, number b)", "randint(5, 3)", 3, 5 )]
	public void RandInt( string signature, string expr, double lo, double hi )
	{
		Assert.NotNull( signature );
		for ( int i = 0; i < 30; i++ )
		{
			var v = Num( expr );
			Assert.InRange( v, lo, hi );
			Assert.Equal( Math.Floor( v ), v );
		}
	}
}

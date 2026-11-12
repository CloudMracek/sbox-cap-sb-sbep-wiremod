using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/complex.lua; expectations derived by hand. Complex results are compared through toString (format():
/// components rounded to 3 decimals, so e.g. sin(pi) residues print as "+0i").
/// </summary>
public class ComplexLibTests
{
	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "number operator_is(complex this)", "toString(comp() ? 1 : 2)", "2" },
		{ "number operator_is(complex this)", "toString(i() ? 1 : 2)", "1" },
		{ "number operator==(complex lhs, complex rhs)", "toString(comp(1, 2) == comp(1, 2))", "1" },
		{ "number operator==(complex lhs, complex rhs)", "toString(comp(1, 2) == comp(1, 3))", "0" },
		{ "number operator==(complex lhs, complex rhs)", "toString(comp(1, 2) != comp(1, 2))", "0" },

		{ "complex operator_neg(complex z)", "toString(-comp(1, -2))", "-1+2i" },
		{ "complex operator+(complex lhs, complex rhs)", "toString(comp(1, 2) + comp(3, 4))", "4+6i" },
		{ "complex operator+(number lhs, complex rhs)", "toString(1 + comp(1, 2))", "2+2i" },
		{ "complex operator+(complex lhs, number rhs)", "toString(comp(1, 2) + 1)", "2+2i" },
		{ "complex operator-(complex lhs, complex rhs)", "toString(comp(1, 2) - comp(3, 5))", "-2-3i" },
		{ "complex operator-(number lhs, complex rhs)", "toString(1 - comp(1, 2))", "-2i" },
		{ "complex operator-(complex lhs, number rhs)", "toString(comp(1, 2) - 1)", "2i" },
		{ "complex operator*(complex lhs, complex rhs)", "toString(comp(1, 2) * comp(3, 4))", "-5+10i" },
		{ "complex operator*(number lhs, complex rhs)", "toString(2 * comp(1, 2))", "2+4i" },
		{ "complex operator*(complex lhs, number rhs)", "toString(comp(1, 2) * 2)", "2+4i" },
		{ "complex operator/(complex lhs, complex rhs)", "toString(comp(1, 2) / comp(3, 4))", "0.44+0.08i" },
		{ "complex operator/(number lhs, complex rhs)", "toString(1 / comp(0, 1))", "-1i" },
		{ "complex operator/(complex lhs, number rhs)", "toString(comp(2, 4) / 2)", "1+2i" },
		// clog(i) = {0, pi/2}; exp({0, pi}) = {-1, 1.2e-16}: the imaginary residue rounds to +0
		{ "complex operator^(complex lhs, complex rhs)", "toString(comp(0, 1) ^ comp(2, 0))", "-1+0i" },
		{ "complex operator^(complex lhs, number rhs)", "toString(comp(0, 1) ^ 2)", "-1+0i" },

		{ "complex comp()", "toString(comp())", "0" },
		{ "complex comp(a)", "toString(comp(5))", "5" },
		{ "complex comp(a, b)", "toString(comp(1, -1))", "1-1i" },
		{ "complex i()", "toString(i())", "1i" },
		{ "complex i(b)", "toString(i(-2.5))", "-2.5i" },

		{ "complex conj(complex z)", "toString(conj(comp(1, 2)))", "1-2i" },
		{ "complex exp(complex z)", "toString(exp(comp(0, pi())))", "-1+0i" },
		{ "complex exp(complex z)", "toString(exp(comp(1, 0)))", "2.718" },
		// l = 1, acos(-1) = pi
		{ "complex log(complex z)", "toString(log(comp(-1, 0)))", "3.142i" },
		// clog(-4, 0) = {log 4, pi}; exp of half: {2 cos(pi/2), 2}
		{ "complex sqrt(complex z)", "toString(sqrt(comp(-4, 0)))", "0+2i" },
		{ "complex csqrt(n)", "toString(csqrt(-9))", "3i" },
		{ "complex csqrt(n)", "toString(csqrt(4))", "2" },

		{ "complex sin(complex z)", "toString(sin(comp(0, 1)))", "1.175i" },
		// {cosh 1, -0}
		{ "complex cos(complex z)", "toString(cos(comp(0, 1)))", "1.543" },
		{ "complex sinh(complex z)", "toString(sinh(comp(1, 0)))", "1.175" },
		{ "complex cosh(complex z)", "toString(cosh(comp(0, pi())))", "-1" },
		{ "complex tan(complex z)", "toString(tan(comp(0, 1)))", "0.762i" },
		{ "complex cot(complex z)", "toString(cot(comp(1, 0)))", "0.642" },
		// sqrt(1 - z^2) = 0.866, clog(0.866, 0.5) = {0, pi/6}
		{ "complex asin(complex z)", "toString(asin(comp(0.5, 0)))", "0.524" },
		{ "complex tanh(complex z)", "toString(tanh(comp(1, 0)))", "0.762" },
		{ "complex coth(complex z)", "toString(coth(comp(1, 0)))", "1.313" },
		{ "complex sec(complex z)", "toString(sec(comp(0, 0)))", "1" },
		{ "complex csc(complex z)", "toString(csc(comp(pi() / 2, 0)))", "1" },
		{ "complex sech(complex z)", "toString(sech(comp(0, 0)))", "1" },
		{ "complex csch(complex z)", "toString(csch(comp(1, 0)))", "0.851" },

		{ "string toString(complex z)", "toString(comp(1.23456, -2))", "1.235-2i" },
		{ "string toString(complex z)", "toString(comp(-0, 0.0005))", "0.001i" },
		{ "string toString(complex z)", "toString(comp(2, -0))", "2" },
		{ "string complex:toString()", "comp(1, 2):toString()", "1+2i" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Strings( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr ) );
	}

	public static readonly TheoryData<string, string, double> Cases = new()
	{
		{ "number abs(complex z)", "abs(comp(3, 4))", 5 },
		{ "number arg(complex z)", "arg(comp(0, -1))", -System.Math.PI / 2 },
		{ "number arg(complex z)", "arg(comp())", 0 },
		{ "number arg(complex z)", "arg(comp(-1, 0))", System.Math.PI },
		{ "number real(complex z)", "real(comp(1, 2))", 1 },
		{ "number imag(complex z)", "imag(comp(1, 2))", 2 },
		{ "complex log(complex z)", "real(log(comp()))", double.NegativeInfinity },
		{ "complex acos(complex z)", "real(acos(comp(0.5, 0)))", System.Math.PI / 3 },
		{ "complex atan(complex z)", "real(atan(comp(1, 0)))", System.Math.PI / 4 },
		{ "number atan2(complex z)", "atan2(comp(0, -1))", -System.Math.PI / 2 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Numbers( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr ), 12 );
	}

	/// <summary>These call clog(z) with the table as x: `x*x` is a Lua error.</summary>
	[Theory]
	[InlineData( "complex log(complex base, complex z)", "log(comp(2), comp(4))" )]
	[InlineData( "complex log(number base, complex z)", "log(2, comp(4))" )]
	[InlineData( "complex log2(complex z)", "log2(comp(4))" )]
	[InlineData( "complex log10(complex z)", "log10(comp(4))" )]
	public void BrokenLogarithmsAreLuaErrors( string signature, string expr )
	{
		Assert.NotNull( signature );
		Assert.Contains( "attempt to perform arithmetic on local 'x' (a table value)", Run( "C = " + expr ) );
	}

	/// <summary>The compiler refuses == between differing types, so the mixed operators are only reachable directly.</summary>
	[Theory]
	[InlineData( "number operator==(complex lhs, number rhs)", "op:eq(cn)", true, 3.0, 0.0, 3.0, 1.0 )]
	[InlineData( "number operator==(complex lhs, number rhs)", "op:eq(cn)", true, 3.0, 1.0, 3.0, 0.0 )]
	[InlineData( "number operator==(number lhs, complex rhs)", "op:eq(nc)", false, 3.0, 0.0, 3.0, 1.0 )]
	[InlineData( "number operator==(number lhs, complex rhs)", "op:eq(nc)", false, 3.0, 0.0, 4.0, 0.0 )]
	public void MixedEquality( string header, string sig, bool complexFirst, double re, double im, double n, double expected )
	{
		var f = Wire.E2.E2Registry.Standard.GetFunction( sig )!;
		Assert.Equal( header, f.Header );
		var ctx = new Wire.E2.E2Context( Wire.E2.E2Registry.Standard );
		var z = new[] { re, im };
		var args = complexFirst ? new object?[] { z, n } : new object?[] { n, z };
		Assert.Equal( expected, f.Op!( ctx, args, complexFirst ? new[] { "c", "n" } : new[] { "n", "c" } ) );
		Assert.Contains( "differing types", CompileError( "C = comp()\nX = C == 1" ) );
	}

	[Fact]
	public void PersistedComplexKeepsItsValue() => Assert.Equal( new[] { 1.0, 2.0 }, Persist( "complex", "comp(1, 2)" ) );
}

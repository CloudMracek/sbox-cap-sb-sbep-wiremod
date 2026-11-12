using System;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/angle.lua, run as E2 code. Angles are GMod Angle userdata: float components, so every value is
/// rounded to float; arithmetic upstream writes in Lua runs on doubles before that rounding.
/// </summary>
public class AngleLibTests
{
	static double F( double x ) => (float)x;

	public static readonly TheoryData<string, string, double> Cases = new()
	{
		// IsZero tolerance 0.01
		{ "number operator_is(angle this)", "ang(0.001) ? 5 : 7", 7 },
		{ "number operator_is(angle this)", "ang(0,0,1) ? 5 : 7", 5 },
		// every component must satisfy the comparison
		{ "number operator>=(angle lhs, angle rhs)", "ang(1,2,3) >= ang(1,2,3)", 1 },
		{ "number operator>=(angle lhs, angle rhs)", "ang(1,2,3) >= ang(1,2,4)", 0 },
		{ "number operator<=(angle lhs, angle rhs)", "ang(1,2,3) <= ang(1,2,3)", 1 },
		{ "number operator<=(angle lhs, angle rhs)", "ang(1,2,3) <= ang(0,5,5)", 0 },
		{ "number operator>(angle lhs, angle rhs)", "ang(2,3,4) > ang(1,2,3)", 1 },
		{ "number operator>(angle lhs, angle rhs)", "ang(2,3,4) > ang(1,3,3)", 0 },
		{ "number operator<(angle lhs, angle rhs)", "ang(1,2,3) < ang(2,3,4)", 1 },
		{ "number operator<(angle lhs, angle rhs)", "ang(1,2,3) < ang(2,3,3)", 0 },
		{ "number angnorm(rv1)", "angnorm(190)", -170 },
		{ "number angnorm(rv1)", "angnorm(180)", -180 },
		{ "number angnorm(rv1)", "angnorm(-180)", -180 },
		{ "number angnorm(rv1)", "angnorm(-541)", 179 },
		// plain Lua arithmetic: not rounded to float
		{ "number angnorm(rv1)", "angnorm(0.1)", 0.1 + 180 - 360 + 180 },
		{ "number angle:pitch()", "ang(1,2,3):pitch()", 1 },
		{ "number angle:yaw()", "ang(1,2,3):yaw()", 2 },
		{ "number angle:roll()", "ang(1,2,0.1):roll()", F( 0.1 ) },
		{ "indexget(an)", "ang(1,2,3)[3]", 3 },
		{ "indexget(an)", "ang(1,2,3)[-5]", 1 },
		{ "indexget(an)", "ang(1,2,3)[1.5]", 2 },
		{ "normal inrange(angle rv1, angle rv2, angle rv3)", "inrange(ang(1,2,3), ang(0), ang(3))", 1 },
		{ "normal inrange(angle rv1, angle rv2, angle rv3)", "inrange(ang(1,2,4), ang(0), ang(3))", 0 },
		{ "normal inrange(angle rv1, angle rv2, angle rv3)", "inrange(ang(-1,2,3), ang(0), ang(3))", 0 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Evaluates( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr ) );
	}

	public static readonly TheoryData<string, string, double, double, double> AngCases = new()
	{
		{ "angle ang()", "ang()", 0, 0, 0 },
		{ "angle ang(rv1)", "ang(0.1)", F( 0.1 ), F( 0.1 ), F( 0.1 ) },
		{ "angle ang(rv1, rv2, rv3)", "ang(1,2,3)", 1, 2, 3 },
		{ "angle ang(vector vec)", "ang(vec(1,2,0.3))", 1, 2, F( 0.3 ) },
		{ "angle operator_neg(angle rv1)", "-ang(1,2,3)", -1, -2, -3 },
		// number + angle in Lua doubles, rounded once
		{ "angle operator+(rv1, angle rv2)", "0.1 + ang(1,2,3)", F( 1.1 ), F( 2.1 ), F( 3.1 ) },
		{ "angle operator+(angle rv1, rv2)", "ang(1,2,3) + 0.1", F( 1.1 ), F( 2.1 ), F( 3.1 ) },
		// angle + angle in floats
		{ "angle operator+(angle rv1, angle rv2)", "ang(0.1) + ang(0.2)", 0.1f + 0.2f, 0.1f + 0.2f, 0.1f + 0.2f },
		{ "angle operator-(rv1, angle rv2)", "10 - ang(1,2,3)", 9, 8, 7 },
		{ "angle operator-(angle rv1, rv2)", "ang(1,2,3) - 0.5", 0.5, 1.5, 2.5 },
		{ "angle operator-(angle rv1, angle rv2)", "ang(5) - ang(1,2,3)", 4, 3, 2 },
		{ "angle operator*(angle rv1, angle rv2)", "ang(1,2,3) * ang(4,5,6)", 4, 10, 18 },
		{ "angle operator*(rv1, angle rv2)", "0.1 * ang(3)", 0.1f * 3f, 0.1f * 3f, 0.1f * 3f },
		{ "angle operator*(angle rv1, rv2)", "ang(1,2,3) * 2", 2, 4, 6 },
		{ "angle operator/(rv1, angle rv2)", "1 / ang(2,4,8)", 0.5, 0.25, 0.125 },
		{ "angle operator/(angle rv1, rv2)", "ang(1,2,3) / 4", 0.25, 0.5, 0.75 },
		{ "angle operator/(angle rv1, angle rv2)", "ang(1,2,3) / ang(2,4,8)", 0.5, 0.5, 0.375 },
		{ "angle angnorm(angle rv1)", "angnorm(ang(190,-190,540))", -170, 170, -180 },
		{ "angle angle:setPitch(rv2)", "ang(1,2,3):setPitch(9)", 9, 2, 3 },
		{ "angle angle:setYaw(rv2)", "ang(1,2,3):setYaw(0.1)", 1, F( 0.1 ), 3 },
		{ "angle angle:setRoll(rv2)", "ang(1,2,3):setRoll(9)", 1, 2, 9 },
		{ "angle round(angle rv1)", "round(ang(1.5,-1.5,2.4))", 2, -1, 2 },
		// computed on the float components: 1.35f is 1.35000002
		{ "angle round(angle rv1, decimals)", "round(ang(1.25,1.35,-1.25), 1)", F( 1.3 ), F( 1.4 ), F( -1.2 ) },
		{ "angle ceil(angle rv1)", "ceil(ang(1.1,-1.1,2))", 2, -1, 2 },
		{ "angle ceil(angle rv1, decimals)", "ceil(ang(1.21,-1.29,0), 1)", F( 1.3 ), F( -1.2 ), 0 },
		{ "angle floor(angle rv1)", "floor(ang(1.9,-1.1,2))", 1, -2, 2 },
		{ "angle floor(angle rv1, decimals)", "floor(ang(1.29,-1.21,0), 1)", F( 1.2 ), F( -1.3 ), 0 },
		// the divisor takes the dividend's sign
		{ "angle mod(angle rv1, rv2)", "mod(ang(5,-5,7.5), 3)", 2, -2, 1.5 },
		{ "angle mod(angle rv1, angle rv2)", "mod(ang(5,-5,7), ang(3,3,-4))", 2, -2, -1 },
		{ "angle clamp(angle rv1, rv2, rv3)", "clamp(ang(-1,5,10), 0, 6)", 0, 5, 6 },
		{ "angle clamp(angle rv1, angle rv2, angle rv3)", "clamp(ang(-1,5,10), ang(0), ang(6,4,20))", 0, 4, 10 },
		// rv1 * fraction + rv2 * (1 - fraction)
		{ "angle mix(angle rv1, angle rv2, rv3)", "mix(ang(10,20,30), ang(0), 0.25)", 2.5, 5, 7.5 },
		{ "angle shiftR(angle rv1)", "shiftR(ang(1,2,3))", 3, 1, 2 },
		{ "angle shiftL(angle rv1)", "shiftL(ang(1,2,3))", 2, 3, 1 },
	};

	[Theory]
	[MemberData( nameof( AngCases ) )]
	public void EvaluatesAngle( string signature, string expr, double p, double y, double r )
	{
		Assert.NotNull( signature );
		var a = (Ang)Eval( "angle", expr )!;
		Assert.Equal( (p, y, r), (a.P, a.Y, a.R) );
	}

	public static readonly TheoryData<string, string, double, double, double> AngApproxCases = new()
	{
		{ "angle toRad(angle rv1)", "toRad(ang(180,90,-45))", Math.PI, Math.PI / 2, -Math.PI / 4 },
		{ "angle toDeg(angle rv1)", "toDeg(ang(pi(), 1, 0))", 180, 57.29577951308232, 0 },
		// the axis is normalised
		{ "angle angle:rotateAroundAxis(vector axis, degrees)", "ang():rotateAroundAxis(vec(0,0,2), 90)", 0, 90, 0 },
		{ "angle angle:rotateAroundAxis(vector axis, degrees)", "ang():rotateAroundAxis(vec(0,1,0), 45)", 45, 0, 0 },
		{ "angle angle:rotateAroundAxis(vector axis, degrees)", "ang(0,90,0):rotateAroundAxis(vec(1,0,0), 30)", -30, 90, 0 },
	};

	[Theory]
	[MemberData( nameof( AngApproxCases ) )]
	public void EvaluatesAngleApprox( string signature, string expr, double p, double y, double r )
	{
		Assert.NotNull( signature );
		var a = (Ang)Eval( "angle", expr )!;
		Assert.Equal( p, a.P, 1e-4 );
		Assert.Equal( y, a.Y, 1e-4 );
		Assert.Equal( r, a.R, 1e-4 );
	}

	public static readonly TheoryData<string, string, double, double, double> VecCases = new()
	{
		{ "vector angle:forward()", "ang(0,90,0):forward()", 0, 1, 0 },
		{ "vector angle:forward()", "ang(45,0,0):forward()", Math.Sqrt( 0.5 ), 0, -Math.Sqrt( 0.5 ) },
		{ "vector angle:right()", "ang(0,90,0):right()", 1, 0, 0 },
		{ "vector angle:right()", "ang(0,0,90):right()", 0, 0, -1 },
		{ "vector angle:up()", "ang():up()", 0, 0, 1 },
		{ "vector angle:up()", "ang(90,0,0):up()", 1, 0, 0 },
	};

	[Theory]
	[MemberData( nameof( VecCases ) )]
	public void EvaluatesVector( string signature, string expr, double x, double y, double z )
	{
		Assert.NotNull( signature );
		var v = (Vec3)Eval( "vector", expr )!;
		Assert.Equal( x, v.X, 1e-6 );
		Assert.Equal( y, v.Y, 1e-6 );
		Assert.Equal( z, v.Z, 1e-6 );
	}

	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "string toString(angle ang)", "toString(ang(1,2.5,-3))", "ang(1,2.5,-3)" },
		{ "string angle:toString() = e2function string toString(angle ang)", "ang(0.1,1234567,1e-5):toString()", "ang(0.1,1.23457e+06,1e-05)" },
		{ "string operator+(string lhs, angle rhs)", "\"a\" + ang(1,2,3)", "aang(1,2,3)" },
		{ "string operator+(angle lhs, string rhs)", "ang(1,2,3) + \"b\"", "ang(1,2,3)b" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void EvaluatesString( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr ) );
	}

	[Fact]
	public void IndexSetChangesTheVariable()
	{
		var a = (Ang)Eval( "angle", "A", "A = ang(1,2,3)\nA[2] = 0.1\nA[7] = 9\nA[0.4] = -1" )!;
		Assert.Equal( (-1.0, F( 0.1 ), 9.0), (a.P, a.Y, a.R) );
	}

	[Fact]
	public void EqualityIsComponentWise()
	{
		Assert.Equal( 1.0, Num( "ang(0.1,2,3) == ang(0.1,2,3)" ) );
		Assert.Equal( 0.0, Num( "ang(1,2,3) == ang(1,2,4)" ) );
	}
}

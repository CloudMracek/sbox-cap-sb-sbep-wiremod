using System;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/vector2.lua (vector2 and vector4), run as E2 code. Both are Lua tables of doubles upstream: no float
/// rounding, and shared by reference. The vector4 rows marked "legacy" are registerFunction / registerOperator
/// calls without an e2function header.
/// </summary>
public class Vector2LibTests
{
	static double F( double x ) => (float)x;

	public static readonly TheoryData<string, string, double> Cases = new()
	{
		// both components must be non-zero (sic)
		{ "number operator_is(vector2 this)", "vec2(1,0) ? 5 : 7", 7 },
		{ "number operator_is(vector2 this)", "vec2(1,2) ? 5 : 7", 5 },
		{ "number operator==(vector2 lhs, vector2 rhs)", "vec2(1,2) == vec2(1,2)", 1 },
		{ "number operator==(vector2 lhs, vector2 rhs)", "vec2(1,2) == vec2(1,3)", 0 },
		{ "number operator==(vector2 lhs, vector2 rhs)", "vec2(1,2) != vec2(1,3)", 1 },
		{ "number vector2:length()", "vec2(3,4):length()", 5 },
		{ "number vector2:length2()", "vec2(3,4):length2()", 25 },
		{ "number vector2:distance(vector2 other)", "vec2(1,1):distance(vec2(4,5))", 5 },
		{ "number vector2:distance2(vector2 other)", "vec2(1,1):distance2(vec2(4,5))", 25 },
		{ "number vector2:dot(vector2 other)", "vec2(1,2):dot(vec2(3,4))", 11 },
		{ "number vector2:cross(vector2 other)", "vec2(1,2):cross(vec2(3,4))", -2 },
		// doubles: not rounded to float
		{ "number vector2:x()", "vec2(0.1,2):x()", 0.1 },
		{ "number vector2:y()", "vec2(1,0.2):y()", 0.2 },
		{ "indexget(xv2n)", "vec2(1,2)[2]", 2 },
		{ "indexget(xv2n)", "vec2(1,2)[5]", 2 },
		{ "indexget(xv2n)", "vec2(1,2)[-1]", 1 },
		{ "indexget(xv2n)", "vec2(1,2)[1.5]", 2 },
		{ "number inrange(vector2 rv1, vector2 rv2, vector2 rv3)", "inrange(vec2(1,2), vec2(0), vec2(2))", 1 },
		{ "number inrange(vector2 rv1, vector2 rv2, vector2 rv3)", "inrange(vec2(1,3), vec2(0), vec2(2))", 0 },
		{ "number inrange(vector2 rv1, vector2 rv2, vector2 rv3)", "inrange(vec2(-1,1), vec2(0), vec2(2))", 0 },
		{ "number vector2:toAngle()", "vec2(-1,0):toAngle()", Math.PI * 180 / Math.PI },
		{ "number vector2:toAngle()", "vec2(0,-1):toAngle()", -(Math.PI / 2) * 180 / Math.PI },
		{ "vector2 randvec2()", "abs(randvec2():length() - 1) < 1e-12", 1 },
		{ "vector2 randvec2(min,max)", "inrange(randvec2(2, 3), vec2(2), vec2(3))", 1 },
		{ "vector2 randvec2( vector2 min, vector2 max )", "inrange(randvec2(vec2(1,2), vec2(1,3)), vec2(1,2), vec2(1,3))", 1 },

		// vector4 (legacy unless an e2function header is given)
		{ "legacy is(xv4)", "vec4(0,0,0,1) ? 5 : 7", 5 },
		{ "legacy is(xv4)", "vec4() ? 5 : 7", 7 },
		{ "legacy eq(xv4xv4)", "vec4(1,2,3,4) == vec4(1,2,3,4)", 1 },
		{ "legacy eq(xv4xv4)", "vec4(1,2,3,4) == vec4(1,2,3,5)", 0 },
		{ "legacy length(xv4:)", "vec4(1,1,1,1):length()", 2 },
		{ "legacy length2(xv4:)", "vec4(1,2,3,4):length2()", 30 },
		{ "legacy distance(xv4:xv4)", "vec4(1,2,3,4):distance(vec4(2,3,4,5))", 2 },
		{ "legacy dot(xv4:xv4)", "vec4(1,2,3,4):dot(vec4(1,1,1,1))", 10 },
		{ "legacy x(xv4:)", "vec4(1,2,3,4):x()", 1 },
		{ "legacy y(xv4:)", "vec4(1,2,3,4):y()", 2 },
		{ "legacy z(xv4:)", "vec4(1,2,3,4):z()", 3 },
		{ "legacy w(xv4:)", "vec4(1,2,3,0.4):w()", 0.4 },
		{ "indexget(xv4n)", "vec4(1,2,3,4)[4]", 4 },
		{ "indexget(xv4n)", "vec4(1,2,3,4)[9]", 4 },
		{ "indexget(xv4n)", "vec4(1,2,3,4)[2.4]", 2 },
		{ "legacy inrange(xv4xv4xv4)", "inrange(vec4(1,2,3,4), vec4(0), vec4(4))", 1 },
		{ "legacy inrange(xv4xv4xv4)", "inrange(vec4(1,2,3,5), vec4(0), vec4(4))", 0 },
		{ "vector4 randvec4()", "abs(randvec4():length() - 1) < 1e-12", 1 },
		{ "vector4 randvec4(min,max)", "inrange(randvec4(2, 3), vec4(2), vec4(3))", 1 },
		// z and w are drawn up to max's y component (max[2]) upstream
		{ "vector4 randvec4( vector4 min, vector4 max )", "inrange(randvec4(vec4(0), vec4(1,1,50,50)), vec4(0), vec4(1))", 1 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Evaluates( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr ) );
	}

	public static readonly TheoryData<string, string, double, double> V2Cases = new()
	{
		{ "vector2 vec2()", "vec2()", 0, 0 },
		{ "vector2 vec2(number x,  number y)", "vec2(1,0.2)", 1, 0.2 },
		{ "vector2 vec2(number xy)", "vec2(0.1)", 0.1, 0.1 },
		// a vector's components are floats
		{ "vector2 vec2(vector v)", "vec2(vec(0.1,2,3))", F( 0.1 ), 2 },
		{ "vector2 vec2(vector4 v4)", "vec2(vec4(1,2,3,4))", 1, 2 },
		{ "vector2 operator_neg(vector2 v2)", "-vec2(1,-2)", -1, 2 },
		{ "vector2 operator+(vector2 lhs, vector2 rhs)", "vec2(1,2) + vec2(0.1,0.2)", 1.1, 2.2 },
		{ "vector2 operator-(vector2 lhs, vector2 rhs)", "vec2(1,2) - vec2(3,5)", -2, -3 },
		{ "vector2 operator+(vector2 lhs, number rhs)", "vec2(1,2) + 0.5", 1.5, 2.5 },
		{ "vector2 operator-(vector2 lhs, number rhs)", "vec2(1,2) - 0.5", 0.5, 1.5 },
		{ "vector2 operator*(number lhs, vector2 rhs)", "2 * vec2(1,2)", 2, 4 },
		{ "vector2 operator*(vector2 lhs, number rhs)", "vec2(1,2) * 3", 3, 6 },
		{ "vector2 operator*(vector2 lhs, vector2 rhs)", "vec2(1,2) * vec2(3,4)", 3, 8 },
		{ "vector2 operator/(number lhs, vector2 rhs)", "1 / vec2(2,4)", 0.5, 0.25 },
		{ "vector2 operator/(vector2 lhs, number rhs)", "vec2(1,2) / 4", 0.25, 0.5 },
		{ "vector2 operator/(vector2 lhs, vector2 rhs)", "vec2(1,2) / vec2(4,8)", 0.25, 0.25 },
		{ "vector2 vector2:normalized()", "vec2(3,4):normalized()", 0.6, 0.8 },
		{ "vector2 vector2:normalized()", "vec2():normalized()", 0, 0 },
		{ "vector2 positive(vector2 rv1)", "positive(vec2(-1,2))", 1, 2 },
		{ "vector2 toRad(vector2 xv2)", "toRad(vec2(180,90))", 180 * Math.PI / 180, 90 * Math.PI / 180 },
		{ "vector2 toDeg(vector2 xv2)", "toDeg(vec2(1,-2))", 180 / Math.PI, -2 * 180 / Math.PI },
		{ "vector2 clamp(vector2 Input, Min, Max)", "clamp(vec2(3,4), 0, 2.5)", 1.5, 2 },
		{ "vector2 clamp(vector2 Input, Min, Max)", "clamp(vec2(3,4), 1, 10)", 3, 4 },
		{ "vector2 clamp(vector2 Input, Min, Max)", "clamp(vec2(0.3,0.4), -1, 10)", 0.3, 0.4 },
		{ "vector2 vector2:setX(number x)", "vec2(1,2):setX(9)", 9, 2 },
		{ "vector2 vector2:setY(number y)", "vec2(1,2):setY(9)", 1, 9 },
		{ "vector2 round(vector2 rv1)", "round(vec2(1.5,-1.5))", 2, -1 },
		{ "vector2 round(vector2 rv1, decimals)", "round(vec2(1.25,1.35), 1)", 1.3, 1.4 },
		{ "vector2 ceil( vector2 rv1 )", "ceil(vec2(1.1,-1.1))", 2, -1 },
		{ "vector2 ceil(vector2 rv1, decimals)", "ceil(vec2(1.21,-1.29), 1)", 1.3, -1.2 },
		{ "vector2 floor(vector2 rv1)", "floor(vec2(1.9,-1.1))", 1, -2 },
		{ "vector2 floor(vector2 rv1, decimals)", "floor(vec2(1.29,-1.21), 1)", 1.2, -1.3 },
		{ "vector2 min(vector2 rv1, vector2 rv2)", "min(vec2(1,0), vec2(0,2))", 1, 0 },
		{ "vector2 min(vector2 rv1, vector2 rv2)", "min(vec2(1,0), vec2(0,1))", 0, 1 },
		{ "vector2 max(vector2 rv1, vector2 rv2)", "max(vec2(1,0), vec2(0,2))", 0, 2 },
		{ "vector2 max(vector2 rv1, vector2 rv2)", "max(vec2(1,0), vec2(0,1))", 0, 1 },
		{ "vector2 maxVec(vector2 rv1, vector2 rv2)", "maxVec(vec2(1,5), vec2(4,2))", 4, 5 },
		{ "vector2 minVec(vector2 rv1, vector2 rv2)", "minVec(vec2(1,5), vec2(4,2))", 1, 2 },
		{ "vector2 mod(vector2 rv1, number rv2)", "mod(vec2(5,-5), 3)", 2, -2 },
		{ "vector2 mod(vector2 rv1, vector2 rv2)", "mod(vec2(5,-5), vec2(3,-4))", 2, 3 },
		{ "vector2 clamp(vector2 rv1, vector2 rv2, vector2 rv3)", "clamp(vec2(-1,5), vec2(0), vec2(4))", 0, 4 },
		{ "vector2 mix(vector2 vec1, vector2 vec2, ratio)", "mix(vec2(10,20), vec2(0), 0.25)", 2.5, 5 },
		{ "vector2 bezier(vector2 startVec, vector2 control, vector2 endVec, ratio)", "bezier(vec2(0), vec2(2), vec2(4,0), 0.5)", 2, 1 },
		{ "vector2 bezier(vector2 startVec, vector2 control, vector2 endVec, ratio)", "bezier(vec2(0), vec2(2), vec2(4,0), 0)", 0, 0 },
		{ "vector2 shift(vector2 rv1)", "shift(vec2(1,2))", 2, 1 },
	};

	[Theory]
	[MemberData( nameof( V2Cases ) )]
	public void EvaluatesVector2( string signature, string expr, double x, double y )
	{
		Assert.NotNull( signature );
		Assert.Equal( new[] { x, y }, (double[])Persist( "vector2", expr )! );
	}

	[Fact]
	public void Rotate()
	{
		var v = (double[])Persist( "vector2", "vec2(2,0):rotate(90)" )!;
		Assert.Equal( 2 * Math.Cos( 90 * Math.PI / 180 ), v[0] );
		Assert.Equal( 2.0, v[1] );
		Assert.Equal( new[] { -1.0, 1.2246467991473532E-16 }, (double[])Persist( "vector2", "vec2(1,0):rotate(180)" )! );
		Assert.Equal( "vector2 vector2:rotate(number rot)", RotateSignature );
	}

	public const string RotateSignature = "vector2 vector2:rotate(number rot)";

	public static readonly TheoryData<string, string, double, double, double, double> V4Cases = new()
	{
		{ "legacy vec4()", "vec4()", 0, 0, 0, 0 },
		{ "legacy vec4(n)", "vec4(0.1)", 0.1, 0.1, 0.1, 0.1 },
		{ "legacy vec4(nnnn)", "vec4(1,2,3,4)", 1, 2, 3, 4 },
		{ "legacy vec4(xv2)", "vec4(vec2(1,2))", 1, 2, 0, 0 },
		{ "legacy vec4(xv2nn)", "vec4(vec2(1,2), 3, 4)", 1, 2, 3, 4 },
		{ "legacy vec4(xv2xv2)", "vec4(vec2(1,2), vec2(3,4))", 1, 2, 3, 4 },
		{ "legacy vec4(v)", "vec4(vec(1,2,0.3))", 1, 2, F( 0.3 ), 0 },
		{ "legacy vec4(vn)", "vec4(vec(1,2,3), 0.4)", 1, 2, 3, 0.4 },
		{ "legacy neg(xv4)", "-vec4(1,-2,3,-4)", -1, 2, -3, 4 },
		{ "legacy add(xv4xv4)", "vec4(1,2,3,4) + vec4(0.1,0.2,0.3,0.4)", 1.1, 2.2, 3.3, 4.4 },
		{ "legacy sub(xv4xv4)", "vec4(1,2,3,4) - vec4(4,3,2,1)", -3, -1, 1, 3 },
		{ "legacy add(xv4n)", "vec4(1,2,3,4) + 0.5", 1.5, 2.5, 3.5, 4.5 },
		{ "legacy sub(xv4n)", "vec4(1,2,3,4) - 0.5", 0.5, 1.5, 2.5, 3.5 },
		{ "legacy mul(nxv4)", "2 * vec4(1,2,3,4)", 2, 4, 6, 8 },
		{ "legacy mul(xv4n)", "vec4(1,2,3,4) * 2", 2, 4, 6, 8 },
		{ "legacy mul(xv4xv4)", "vec4(1,2,3,4) * vec4(2,3,4,5)", 2, 6, 12, 20 },
		{ "legacy div(nxv4)", "1 / vec4(1,2,4,8)", 1, 0.5, 0.25, 0.125 },
		{ "legacy div(xv4n)", "vec4(1,2,3,4) / 4", 0.25, 0.5, 0.75, 1 },
		{ "legacy div(xv4xv4)", "vec4(1,2,3,4) / vec4(2,2,2,2)", 0.5, 1, 1.5, 2 },
		{ "legacy normalized(xv4:)", "vec4(1,1,1,1):normalized()", 0.5, 0.5, 0.5, 0.5 },
		{ "legacy normalized(xv4:)", "vec4():normalized()", 0, 0, 0, 0 },
		{ "legacy positive(xv4)", "positive(vec4(-1,2,-3,4))", 1, 2, 3, 4 },
		{ "legacy setX(xv4:n)", "vec4(1,2,3,4):setX(9)", 9, 2, 3, 4 },
		{ "legacy setY(xv4:n)", "vec4(1,2,3,4):setY(9)", 1, 9, 3, 4 },
		{ "legacy setZ(xv4:n)", "vec4(1,2,3,4):setZ(9)", 1, 2, 9, 4 },
		{ "legacy setW(xv4:n)", "vec4(1,2,3,4):setW(9)", 1, 2, 3, 9 },
		{ "vector4 round(vector4 rv1)", "round(vec4(1.5,-1.5,2.4,0))", 2, -1, 2, 0 },
		{ "vector4 round(vector4 rv1, decimals)", "round(vec4(1.25,1.35,-1.25,0), 1)", 1.3, 1.4, -1.2, 0 },
		{ "vector4 ceil( vector4 rv1 )", "ceil(vec4(1.1,-1.1,2,0))", 2, -1, 2, 0 },
		{ "vector4 ceil(vector4 rv1, decimals)", "ceil(vec4(1.21,-1.29,0,1), 1)", 1.3, -1.2, 0, 1 },
		{ "vector4 floor(vector4 rv1)", "floor(vec4(1.9,-1.1,2,0))", 1, -2, 2, 0 },
		{ "vector4 floor(vector4 rv1, decimals)", "floor(vec4(1.29,-1.21,0,1), 1)", 1.2, -1.3, 0, 1 },
		{ "legacy min(xv4xv4)", "min(vec4(1,0,0,0), vec4(0,2,0,0))", 1, 0, 0, 0 },
		{ "legacy max(xv4xv4)", "max(vec4(1,0,0,0), vec4(0,2,0,0))", 0, 2, 0, 0 },
		{ "legacy maxVec(xv4xv4)", "maxVec(vec4(1,5,3,8), vec4(4,2,6,7))", 4, 5, 6, 8 },
		{ "legacy minVec(xv4xv4)", "minVec(vec4(1,5,3,8), vec4(4,2,6,7))", 1, 2, 3, 7 },
		{ "legacy mod(xv4n)", "mod(vec4(5,-5,7,9), 3)", 2, -2, 1, 0 },
		// w is taken modulo the z divisor (rv2[3]) upstream: 9 % 4, not 9 % 5
		{ "legacy mod(xv4xv4)", "mod(vec4(5,-5,7,9), vec4(3,3,4,5))", 2, -2, 3, 1 },
		{ "legacy clamp(xv4xv4xv4)", "clamp(vec4(-1,5,10,3), vec4(0), vec4(6))", 0, 5, 6, 3 },
		{ "vector4 clamp(vector4 Input, Min, Max)", "clamp(vec4(1,1,1,1), 0, 1)", 0.5, 0.5, 0.5, 0.5 },
		{ "vector4 clamp(vector4 Input, Min, Max)", "clamp(vec4(1,1,1,1), 0, 5)", 1, 1, 1, 1 },
		{ "vector4 mix(vector4 vec1, vector4 vec2, ratio)", "mix(vec4(10,20,30,40), vec4(0), 0.25)", 2.5, 5, 7.5, 10 },
		{ "legacy shiftR(xv4)", "shiftR(vec4(1,2,3,4))", 4, 1, 2, 3 },
		{ "legacy shiftL(xv4)", "shiftL(vec4(1,2,3,4))", 2, 3, 4, 1 },
		{ "vector4 toRad(vector4 xv4)", "toRad(vec4(180,90,0,-45))", 180 * Math.PI / 180, 90 * Math.PI / 180, 0, -45 * Math.PI / 180 },
		{ "vector4 toDeg(vector4 xv4)", "toDeg(vec4(1,0,-1,2))", 180 / Math.PI, 0, -180 / Math.PI, 2 * 180 / Math.PI },
	};

	[Theory]
	[MemberData( nameof( V4Cases ) )]
	public void EvaluatesVector4( string signature, string expr, double x, double y, double z, double w )
	{
		Assert.NotNull( signature );
		Assert.Equal( new[] { x, y, z, w }, (double[])Persist( "vector4", expr )! );
	}

	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		// %s: tostring, %.14g
		{ "string toString(vector2 v)", "toString(vec2(1,2.5))", "[1,2.5]" },
		{ "string vector2:toString() = e2function string toString(vector2 v)", "vec2(0.1,1e20):toString()", "[0.1,1e+20]" },
		{ "string toString(vector4 v)", "toString(vec4(1,2,3,-4.5))", "[1,2,3,-4.5]" },
		{ "string vector4:toString() = e2function string toString(vector4 v)", "vec4(0.1,0,1/3,-0):toString()", "[0.1,0,0.33333333333333,-0]" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void EvaluatesString( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr ) );
	}

	public static readonly TheoryData<string> OtherSignatures = new()
	{
		"matrix2 vector2:outerProduct(vector2 other)",
		RotateSignature,
	};

	[Fact]
	public void OuterProducts()
	{
		Assert.Equal( new[] { 3.0, 4, 6, 8 }, (double[])Persist( "matrix2", "vec2(1,2):outerProduct(vec2(3,4))" )! );
		Assert.Equal( new[] { 1.0, 0, 0, 1, 2, 0, 0, 2, 3, 0, 0, 3, 4, 0, 0, 4 }, (double[])Persist( "matrix4", "vec4(1,2,3,4):outerProduct(vec4(1,0,0,1))" )! );
	}

	[Fact]
	public void Dehomogenized()
	{
		Assert.Equal( new Vec3( 1, 2, 3 ), (Vec3)Eval( "vector", "vec4(2,4,6,2):dehomogenized()" )! );
		Assert.Equal( new Vec3( 1, 2, F( 0.3 ) ), (Vec3)Eval( "vector", "vec4(1,2,0.3,0):dehomogenized()" )! );
	}

	[Fact]
	public void Vector4Distance2AlwaysErrors()
	{
		// local rvd1, rvd2, rvd3 = ... leaves rvd4 a nil global
		Assert.Contains( "attempt to perform arithmetic on global 'rvd4' (a nil value)", Run( "vec4():distance2(vec4())" ) );
	}

	[Fact]
	public void IndexSetChangesTheSharedTable()
	{
		// tables are shared by reference: W sees the change made through V
		Assert.Equal( new[] { 1.0, 9.0 }, (double[])Persist( "vector2", "W", "V = vec2(1,2)\nW = V\nV[2] = 9\nV[-3] = 1" )! );
		Assert.Equal( new[] { 1.0, 2, 3, 0.5 }, (double[])Persist( "vector4", "V", "V = vec4(1,2,3,4)\nV[4] = 0.5" )! );
	}

	[Fact]
	public void MinReturnsTheArgumentItself()
	{
		Assert.Equal( new[] { 5.0, 0.0 }, (double[])Persist( "vector2", "M", "A = vec2(1,0)\nM = min(A, vec2(3,3))\nA[1] = 5" )! );
	}
}

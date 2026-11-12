using System;
using System.Collections.Generic;
using Wire.E2;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/vector.lua, run as E2 code. Vectors are GMod Vector userdata: float components, so every value
/// is rounded to float; arithmetic upstream writes in Lua runs on doubles before that rounding.
/// </summary>
public class VectorLibTests
{
	static double F( double x ) => (float)x;

	// Angles without angle.lua: vec(1,0,0):toAngle() is ang(0,0,0), vec(0,1,0):toAngle() is ang(0,90,0).
	const string Angs = "A0 = vec(1,0,0):toAngle()\nA90 = vec(0,1,0):toAngle()";

	public static readonly TheoryData<string, string, double> Cases = new()
	{
		{ "number vector:length()", "vec(3,4,0):length()", 5 },
		{ "number vector:length2()", "vec(1,2,3):length2()", 14 },
		{ "number vector:distance(vector other)", "vec(1,1,1):distance(vec(4,5,1))", 5 },
		{ "number vector:distance2(vector other)", "vec(1,1,1):distance2(vec(4,5,1))", 25 },
		{ "number vector:dot(vector other)", "vec(1,2,3):dot(vec(4,5,6))", 32 },
		{ "number vector:x()", "vec(1,2,3):x()", 1 },
		{ "number vector:y()", "vec(1,2,3):y()", 2 },
		{ "number vector:z()", "vec(1,2,3):z()", 3 },
		{ "number vector:x()", "vec(0.1,0,0):x()", F( 0.1 ) },
		// indexget: this[floor(clamp(index, 1, 3) + 0.5)]
		{ "indexget(vn)", "vec(1,2,3)[2]", 2 },
		{ "indexget(vn)", "vec(1,2,3)[0]", 1 },
		{ "indexget(vn)", "vec(1,2,3)[2.6]", 3 },
		{ "indexget(vn)", "vec(1,2,3)[9]", 3 },
		// IsZero tolerance 0.01
		{ "number operator_is(vector this)", "vec(0.001) ? 5 : 7", 7 },
		{ "number operator_is(vector this)", "vec(0,0,1) ? 5 : 7", 5 },
		{ "number operator_is(vector this)", "vec(0,0,-0.02) ? 5 : 7", 5 },
		{ "number inrange(vector vec, vector min, vector max)", "inrange(vec(1,2,3), vec(0), vec(3))", 1 },
		{ "number inrange(vector vec, vector min, vector max)", "inrange(vec(1,2,4), vec(0), vec(3))", 0 },
		{ "number inrange(vector vec, vector min, vector max)", "inrange(vec(1,-1,3), vec(0), vec(3))", 0 },
		// without a game world util.PointContents is CONTENTS_EMPTY
		{ "number pointHasContent(vector point, string has)", "pointHasContent(vec(), \"empty\")", 1 },
		{ "number pointHasContent(vector point, string has)", "pointHasContent(vec(), \"solid\")", 0 },
		{ "number pointHasContent(vector point, string has)", "pointHasContent(vec(), \"solid,EMPTY\")", 1 },
		{ "number vector:isInWorld()", "vec():isInWorld()", 1 },
		{ "vector randvec()", "randvec():length() <= 1.000001", 1 },
		{ "vector randvec(number min, number max)", "inrange(randvec(2, 3), vec(2), vec(3))", 1 },
		{ "vector randvec(vector min, vector max)", "inrange(randvec(vec(1,2,3), vec(1,2,4)), vec(1,2,3), vec(1,2,4))", 1 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Evaluates( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr ) );
	}

	public static readonly TheoryData<string, string, double> ApproxCases = new()
	{
		{ "number bearing(vector originpos, angle originangle, vector pos)", "bearing(vec(0), A0, vec(1,1,0))", -45 },
		{ "number bearing(vector originpos, angle originangle, vector pos)", "bearing(vec(0), A90, vec(1,1,0))", 45 },
		{ "number elevation(vector originpos, angle originangle, vector pos)", "elevation(vec(0), A0, vec(1,0,1))", 45 },
		{ "number elevation(vector originpos, angle originangle, vector pos)", "elevation(vec(5), A0, vec(5))", double.NaN },
	};

	[Theory]
	[MemberData( nameof( ApproxCases ) )]
	public void EvaluatesApprox( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		var v = Num( expr, Angs );
		if ( double.IsNaN( expected ) ) Assert.True( double.IsNaN( v ), v.ToString() );
		else Assert.Equal( expected, v, 1e-4 );
	}

	public static readonly TheoryData<string, string, double, double, double> VecCases = new()
	{
		{ "vector vec()", "vec()", 0, 0, 0 },
		{ "vector vec(x)", "vec(0.1)", F( 0.1 ), F( 0.1 ), F( 0.1 ) },
		{ "vector vec(x, y, z)", "vec(1,2,3)", 1, 2, 3 },
		{ "vector vec(x, y, z)", "vec(1e40,-1e-50,0.3)", double.PositiveInfinity, -0.0, F( 0.3 ) },
		// frexp(8) = vec2(0.5, 4)
		{ "vector vec(vector2 v2)", "vec(frexp(8))", 0.5, 4, 0 },
		{ "vector vec(vector2 v2, z)", "vec(frexp(8), 3)", 0.5, 4, 3 },
		{ "vector vec(vector4 v4)", "vec(V4)", 0, 0, 0 },
		// straight down: pitch 90
		{ "vector vec(angle ang)", "vec(vec(0,0,-1):toAngle())", 90, 0, 0 },
		{ "vector operator_neg(vector v)", "-vec(1,2,3)", -1, -2, -3 },
		// number + vector in Lua doubles, rounded once
		{ "vector operator+(lhs, vector rhs)", "0.1 + vec(1,2,3)", F( 1.1 ), F( 2.1 ), F( 3.1 ) },
		{ "vector operator+(vector lhs, rhs)", "vec(1,2,3) + 0.1", F( 1.1 ), F( 2.1 ), F( 3.1 ) },
		// vector + vector in floats
		{ "vector operator+(vector lhs, vector rhs)", "vec(0.1) + vec(0.2)", 0.1f + 0.2f, 0.1f + 0.2f, 0.1f + 0.2f },
		{ "vector operator-(lhs, vector rhs)", "10 - vec(1,2,3)", 9, 8, 7 },
		{ "vector operator-(vector lhs, rhs)", "vec(1,2,3) - 0.5", 0.5, 1.5, 2.5 },
		{ "vector operator-(vector lhs, vector rhs)", "vec(5) - vec(1,2,3)", 4, 3, 2 },
		{ "vector operator*(lhs, vector rhs)", "2 * vec(1,2,3)", 2, 4, 6 },
		// the number goes to float before the float multiply
		{ "vector operator*(lhs, vector rhs)", "0.1 * vec(3)", 0.1f * 3f, 0.1f * 3f, 0.1f * 3f },
		{ "vector operator*(vector lhs, rhs)", "vec(1,2,3) * 2", 2, 4, 6 },
		{ "vector operator*(vector lhs, vector rhs)", "vec(1,2,3) * vec(4,5,6)", 4, 10, 18 },
		{ "vector operator/(lhs, vector rhs)", "1 / vec(2,4,8)", 0.5, 0.25, 0.125 },
		{ "vector operator/(lhs, vector rhs)", "1 / vec(0,-0,1)", double.PositiveInfinity, double.NegativeInfinity, 1 },
		{ "vector operator/(vector lhs, rhs)", "vec(1,2,3) / 4", 0.25, 0.5, 0.75 },
		{ "vector operator/(vector lhs, vector rhs)", "vec(1,2,3) / vec(2,4,8)", 0.5, 0.5, 0.375 },
		{ "vector vector:cross(vector other)", "vec(1,0,0):cross(vec(0,1,0))", 0, 0, 1 },
		{ "vector vector:normalized()", "vec():normalized()", 0, 0, 0 },
		{ "vector positive(vector rv1)", "positive(vec(-1,2,-3))", 1, 2, 3 },
		{ "vector clamp(vector vec, min, max)", "clamp(vec(3,4,0), 1, 10)", 3, 4, 0 },
		{ "vector clamp(vector vec, min, max)", "clamp(vec(3,4,0), 0, 2.5)", 1.5, 2, 0 },
		{ "vector clamp(vector vec, min, max)", "clamp(vec(0.75,1,0), 2.5, 10)", 1.5, 2, 0 },
		// a negative min counts as 0
		{ "vector clamp(vector vec, min, max)", "clamp(vec(3,4,0), -10, 10)", 3, 4, 0 },
		{ "vector vector:setX(x)", "vec(1,2,3):setX(9)", 9, 2, 3 },
		{ "vector vector:setY(y)", "vec(1,2,3):setY(0.1)", 1, F( 0.1 ), 3 },
		{ "vector vector:setZ(z)", "vec(1,2,3):setZ(9)", 1, 2, 9 },
		{ "vector round(vector rv1)", "round(vec(1.5,-1.5,2.4))", 2, -1, 2 },
		// computed on the float components: 1.35f is 1.35000002
		{ "vector round(vector rv1, decimals)", "round(vec(1.25,1.35,-1.25), 1)", F( 1.3 ), F( 1.4 ), F( -1.2 ) },
		{ "vector ceil(vector rv1)", "ceil(vec(1.1,-1.1,2))", 2, -1, 2 },
		// 1.21f is 1.21000004, -1.29f is -1.28999996
		{ "vector ceil(vector rv1, decimals)", "ceil(vec(1.21,-1.29,0), 1)", F( 1.3 ), F( -1.2 ), 0 },
		{ "vector floor(vector rv1)", "floor(vec(1.9,-1.1,2))", 1, -2, 2 },
		{ "vector floor(vector rv1, decimals)", "floor(vec(1.29,-1.21,0), 1)", F( 1.2 ), F( -1.3 ), 0 },
		{ "vector min(vector vec1, vector vec2)", "min(vec(1,0,0), vec(0,2,0))", 1, 0, 0 },
		// equal lengths: the second
		{ "vector min(vector vec1, vector vec2)", "min(vec(1,0,0), vec(0,1,0))", 0, 1, 0 },
		{ "vector max(vector vec1, vector vec2)", "max(vec(1,0,0), vec(0,2,0))", 0, 2, 0 },
		{ "vector max(vector vec1, vector vec2)", "max(vec(1,0,0), vec(0,1,0))", 0, 1, 0 },
		{ "vector maxVec(vector rv1, vector rv2)", "maxVec(vec(1,5,3), vec(4,2,6))", 4, 5, 6 },
		{ "vector minVec(vector rv1, vector rv2)", "minVec(vec(1,5,3), vec(4,2,6))", 1, 2, 3 },
		// the divisor takes the dividend's sign
		{ "vector mod(vector rv1, rv2)", "mod(vec(5,-5,7.5), 3)", 2, -2, 1.5 },
		{ "vector mod(vector rv1, vector rv2)", "mod(vec(5,-5,7), vec(3,3,-4))", 2, -2, -1 },
		{ "vector clamp(vector value, vector min, vector max)", "clamp(vec(-1,5,10), vec(0), vec(6))", 0, 5, 6 },
		{ "vector lerp(vector from, vector to, fraction)", "lerp(vec(0), vec(10,20,30), 0.25)", 2.5, 5, 7.5 },
		// LerpVector clamps the fraction
		{ "vector lerp(vector from, vector to, fraction)", "lerp(vec(0), vec(10,20,30), 2)", 10, 20, 30 },
		{ "vector lerp(vector from, vector to, fraction)", "lerp(vec(1), vec(10,20,30), -1)", 1, 1, 1 },
		{ "vector mix(vector to, vector from, fraction)", "mix(vec(10,20,30), vec(0), 0.25)", 2.5, 5, 7.5 },
		{ "vector bezier(vector startVec, vector tangent, vector endVec, ratio)", "bezier(vec(0), vec(2), vec(4,0,0), 0.5)", 2, 1, 1 },
		{ "vector bezier(vector startVec, vector tangent1, vector tangent2, vector endVec, ratio)", "bezier(vec(0), vec(0,4,0), vec(4,4,0), vec(4,0,0), 0.5)", 2, 3, 0 },
		{ "vector shiftR(vector vec)", "shiftR(vec(1,2,3))", 3, 1, 2 },
		{ "vector shiftL(vector vec)", "shiftL(vec(1,2,3))", 2, 3, 1 },
	};

	[Theory]
	[MemberData( nameof( VecCases ) )]
	public void EvaluatesVector( string signature, string expr, double x, double y, double z )
	{
		Assert.NotNull( signature );
		var v = (Vec3)Eval( "vector", expr, "@persist V4:vector4" )!;
		Assert.Equal( (x, y, z), (v.X, v.Y, v.Z) );
	}

	public static readonly TheoryData<string, string, double, double, double> VecApproxCases = new()
	{
		{ "vector vector:normalized()", "vec(3,4,0):normalized()", 0.6, 0.8, 0 },
		{ "vector vector:rotateAroundAxis(vector axis, degrees)", "vec(1,0,0):rotateAroundAxis(vec(0,0,1), 90)", 0, 1, 0 },
		// the axis is normalised
		{ "vector vector:rotateAroundAxis(vector axis, degrees)", "vec(0,2,0):rotateAroundAxis(vec(5,0,0), 90)", 0, 0, 2 },
		{ "vector vector:rotate(angle ang)", "vec(1,0,0):rotate(A90)", 0, 1, 0 },
		{ "vector vector:rotate(normal pitch, normal yaw, normal roll)", "vec(1,0,0):rotate(0, 90, 0)", 0, 1, 0 },
		// positive pitch looks down
		{ "vector vector:rotate(normal pitch, normal yaw, normal roll)", "vec(1,0,0):rotate(90, 0, 0)", 0, 0, -1 },
		{ "vector vector:rotate(normal pitch, normal yaw, normal roll)", "vec(0,1,0):rotate(0, 0, 90)", 0, 0, 1 },
		{ "vector toRad(vector rv1)", "toRad(vec(180,90,-45))", Math.PI, Math.PI / 2, -Math.PI / 4 },
		{ "vector toDeg(vector rv1)", "toDeg(vec(pi(), 1, 0))", 180, 57.29577951308232, 0 },
		{ "vector toWorld(vector localpos, angle localang, vector worldpos, angle worldang)", "toWorld(vec(1,0,0), A0, vec(10,0,0), A90)", 10, 1, 0 },
		{ "vector toLocal(vector localpos, angle localang, vector worldpos, angle worldang)", "toLocal(vec(10,1,0), A0, vec(10,0,0), A90)", 1, 0, 0 },
	};

	[Theory]
	[MemberData( nameof( VecApproxCases ) )]
	public void EvaluatesVectorApprox( string signature, string expr, double x, double y, double z )
	{
		Assert.NotNull( signature );
		var v = (Vec3)Eval( "vector", expr, Angs )!;
		Assert.Equal( x, v.X, 1e-5 );
		Assert.Equal( y, v.Y, 1e-5 );
		Assert.Equal( z, v.Z, 1e-5 );
	}

	public static readonly TheoryData<string, string, double, double, double> AngCases = new()
	{
		{ "angle vector:toAngle()", "vec(1,1,0):toAngle()", 0, 45, 0 },
		{ "angle vector:toAngle()", "vec(0,0,-1):toAngle()", 90, 0, 0 },
		{ "angle vector:toAngle()", "vec(0,0,1):toAngle()", 270, 0, 0 },
		// yaw is wrapped to [0, 360)
		{ "angle vector:toAngle()", "vec(0,-1,0):toAngle()", 0, 270, 0 },
		{ "angle vector:toAngle(vector up)", "vec(1,0,0):toAngle(vec(0,1,0))", 0, 0, -90 },
		{ "angle vector:toAngle(vector up)", "vec(1,0,0):toAngle(vec(0,0,1))", 0, 0, 0 },
		{ "angle toWorldAng(vector localpos, angle localang, vector worldpos, angle worldang)", "toWorldAng(vec(), A90, vec(), A0)", 0, 90, 0 },
		{ "angle toLocalAng(vector localpos, angle localang, vector worldpos, angle worldang)", "toLocalAng(vec(), A90, vec(), A90)", 0, 0, 0 },
		{ "angle heading(vector originpos,angle originangle, vector pos)", "heading(vec(0), A0, vec(1,1,1))", 35.264389682754654, -45, 0 },
		{ "angle heading(vector originpos,angle originangle, vector pos)", "heading(vec(0), A90, vec(-1,0,0))", 0, -90, 0 },
	};

	[Theory]
	[MemberData( nameof( AngCases ) )]
	public void EvaluatesAngle( string signature, string expr, double p, double y, double r )
	{
		Assert.NotNull( signature );
		var a = (Ang)Eval( "angle", expr, Angs )!;
		Assert.Equal( p, a.P, 1e-4 );
		Assert.Equal( y, a.Y, 1e-4 );
		Assert.Equal( r, a.R, 1e-4 );
	}

	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "string toString(vector vec)", "toString(vec(1,2.5,-3))", "vec(1,2.5,-3)" },
		// %g: six significant digits of the float
		{ "string vector:toString() = e2function string toString(vector vec)", "vec(0.1,1234567,1e-5):toString()", "vec(0.1,1.23457e+06,1e-05)" },
		{ "string operator+(string lhs, vector rhs)", "\"a\" + vec(1,2,3)", "avec(1,2,3)" },
		{ "string operator+(vector lhs, string rhs)", "vec(1,2,3) + \"b\"", "vec(1,2,3)b" },
		{ "string pointContents(vector point)", "pointContents(vec())", "empty" },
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
		"array pointContentsArray(vector point)",
		"array toWorldPosAng(vector localpos, angle localang, vector worldpos, angle worldang)",
		"array toLocalPosAng(vector localpos, angle localang, vector worldpos, angle worldang)",
		"vector2 vector:dehomogenized()",
		"matrix vector:outerProduct(vector other)",
		"number vector:isInWorld()",
	};

	[Fact]
	public void IndexSetChangesTheVariable()
	{
		var v = (Vec3)Eval( "vector", "V", "V = vec(1,2,3)\nV[2] = 0.1\nV[7] = 9\nV[0.4] = -1" )!;
		Assert.Equal( (-1.0, F( 0.1 ), 9.0), (v.X, v.Y, v.Z) );
	}

	[Fact]
	public void Constants()
	{
		Assert.Equal( new Vec3( 0, 0, 0 ), (Vec3)Eval( "vector", "_VECTOR_ORIGIN" )! );
		Assert.Equal( new Vec3( 0, 0, 1 ), (Vec3)Eval( "vector", "_VECTOR_UP" )! );
	}

	[Fact]
	public void PointContentsArray()
	{
		Assert.Empty( Arr( "pointContentsArray(vec())" ) );

		var game = new FakeWorld { PointContentsAt = p => p.Z < 0 ? 0x1 | 0x20 | 0x200 | 0x40000000 : 0 };
		var world = new WireWorld { Game = game };
		var chip = Ok( "@outputs S:string N:number M:number\n@persist A:array\nA = pointContentsArray(vec(0,0,-1))\n" +
			"S = pointContents(vec(0,0,-1))\nN = pointHasContent(vec(0,0,-1), \"foo,Team4\")\nM = pointHasContent(vec(0,0,-1), \"empty\")", world );
		Assert.Equal( "solid,water,team4,hitbox", chip.GetVar( "S" ) );
		Assert.Equal( 1.0, chip.GetVar( "N" ) );
		Assert.Equal( 0.0, chip.GetVar( "M" ) );
		Assert.Equal( new List<object?> { "solid", "water", "team4", "hitbox" }, (List<object?>)chip.GetVar( "A" )! );
	}

	[Fact]
	public void PosAngArrays()
	{
		var w = Arr( "toWorldPosAng(vec(1,0,0), A0, vec(10,0,0), A90)", Angs );
		Assert.Equal( 2, w.Count );
		var p = (Vec3)w[0]!;
		Assert.Equal( 10, p.X, 1e-5 );
		Assert.Equal( 1, p.Y, 1e-5 );
		Assert.Equal( 90, ((Ang)w[1]!).Y, 1e-4 );

		var l = Arr( "toLocalPosAng(vec(10,1,0), A90, vec(10,0,0), A90)", Angs );
		Assert.Equal( 2, l.Count );
		Assert.Equal( 1, ((Vec3)l[0]!).X, 1e-5 );
		Assert.Equal( 0, ((Ang)l[1]!).Y, 1e-4 );
	}

	[Fact]
	public void Dehomogenized()
	{
		Assert.Equal( new[] { 1.5, 2.0 }, (double[])Persist( "vector2", "vec(3,4,2):dehomogenized()" )! );
		Assert.Equal( new[] { 3.0, 4.0 }, (double[])Persist( "vector2", "vec(3,4,0):dehomogenized()" )! );
	}

	[Fact]
	public void OuterProduct()
	{
		Assert.Equal( new[] { 4.0, 5, 6, 8, 10, 12, 12, 15, 18 }, (double[])Persist( "matrix", "vec(1,2,3):outerProduct(vec(4,5,6))" )! );
	}

	[Fact]
	public void IsInWorldAsksTheWorld()
	{
		var world = new WireWorld();
		world.IsInWorld = v => v.Z < 100;
		var chip = Ok( "@outputs A B\nA = vec(0,0,50):isInWorld()\nB = vec(0,0,150):isInWorld()", world );
		Assert.Equal( 1.0, chip.GetVar( "A" ) );
		Assert.Equal( 0.0, chip.GetVar( "B" ) );
	}
}

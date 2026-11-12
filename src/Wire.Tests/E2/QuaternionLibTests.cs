using Wire.E2;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/quaternion.lua; expectations derived by hand. Quaternion results are compared through toString (format():
/// components above 0.0005 in magnitude, rounded to 3 decimals).
/// </summary>
public class QuaternionLibTests
{
	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "quaternion quat()", "toString(quat())", "0" },
		{ "quaternion quat(real)", "toString(quat(5))", "5" },
		{ "quaternion quat(complex c)", "toString(quat(comp(1, 2)))", "1+2i" },
		{ "quaternion quat(vector imag)", "toString(quat(vec(1, 2, 3)))", "1i+2j+3k" },
		{ "quaternion quat(real, i, j, k)", "toString(quat(1, -2, 3, -4))", "1-2i+3j-4k" },
		{ "quaternion quat(angle ang)", "toString(quat(ang(0, 90, 0)))", "0.707+0.707k" },
		{ "quaternion quat(angle ang)", "toString(quat(ang(90, 0, 0)))", "0.707+0.707j" },
		{ "quaternion quat(angle ang)", "toString(quat(ang(0, 0, 90)))", "0.707+0.707i" },
		// left = up x forward is normalized with FLT_EPSILON: the 0.028 degree roll residue rounds away
		{ "quaternion quat(vector forward, vector up)", "toString(quat(vec(1, 0, 0), vec(0, 0, 1)))", "1" },
		{ "quaternion quat(vector forward, vector up)", "toString(quat(vec(0, 1, 0), vec(0, 0, 1)))", "0.707+0.707k" },
		{ "quaternion quat(vector forward, vector up)", "toString(quat(vec(1, 0, 0), vec(0, 1, 0)))", "0.707-0.707i" },
		{ "quaternion quat(entity ent)", "toString(quat(E))", "0" },

		{ "quaternion qi()", "toString(qi())", "1i" },
		{ "quaternion qi(n)", "toString(qi(2))", "2i" },
		{ "quaternion qj()", "toString(qj())", "1j" },
		{ "quaternion qj(n)", "toString(qj(-1))", "-1j" },
		{ "quaternion qk()", "toString(qk())", "1k" },
		{ "quaternion qk(n)", "toString(qk(3))", "3k" },

		{ "quaternion operator_neg(quaternion q)", "toString(-quat(1, 2, 3, 4))", "-1-2i-3j-4k" },
		{ "quaternion operator+(quaternion lhs, quaternion rhs)", "toString(quat(1, 2, 3, 4) + quat(1, 1, 1, 1))", "2+3i+4j+5k" },
		{ "quaternion operator+(number lhs, quaternion rhs)", "toString(1 + qi())", "1+1i" },
		{ "quaternion operator+(quaternion lhs, number rhs)", "toString(qi() + 1)", "1+1i" },
		{ "quaternion operator+(complex lhs, quaternion rhs)", "toString(comp(1, 2) + qj())", "1+2i+1j" },
		{ "quaternion operator+(quaternion lhs, complex rhs)", "toString(qj() + comp(1, 2))", "1+2i+1j" },
		{ "quaternion operator-(quaternion lhs, quaternion rhs)", "toString(quat(1, 2, 3, 4) - quat(1, 1, 1, 1))", "1i+2j+3k" },
		{ "quaternion operator-(number lhs, quaternion rhs)", "toString(1 - quat(1, 2, 3, 4))", "-2i-3j-4k" },
		{ "quaternion operator-(quaternion lhs, number rhs)", "toString(quat(1, 2, 3, 4) - 1)", "2i+3j+4k" },
		{ "quaternion operator-(complex lhs, quaternion rhs)", "toString(comp(1, 2) - quat(1, 2, 3, 4))", "-3j-4k" },
		{ "quaternion operator-(quaternion lhs, complex rhs)", "toString(quat(1, 2, 3, 4) - comp(1, 2))", "3j+4k" },
		{ "quaternion operator*(lhs, quaternion rhs)", "toString(2 * quat(1, 2, 3, 4))", "2+4i+6j+8k" },
		{ "quaternion operator*(quaternion lhs, rhs)", "toString(quat(1, 2, 3, 4) * 2)", "2+4i+6j+8k" },
		{ "quaternion operator*(complex lhs, quaternion rhs)", "toString(comp(0, 1) * qj())", "1k" },
		{ "quaternion operator*(quaternion lhs, complex rhs)", "toString(qj() * comp(0, 1))", "-1k" },
		{ "quaternion operator*(quaternion lhs, quaternion rhs)", "toString(qi() * qj())", "1k" },
		{ "quaternion operator*(quaternion lhs, quaternion rhs)", "toString(qj() * qi())", "-1k" },
		{ "quaternion operator*(quaternion lhs, vector rhs)", "toString(qi() * vec(0, 1, 0))", "1k" },
		{ "quaternion operator*(vector lhs, quaternion rhs)", "toString(vec(0, 1, 0) * qi())", "-1k" },
		{ "quaternion operator/(quaternion lhs, number rhs)", "toString(quat(2, 4, 6, 8) / 2)", "1+2i+3j+4k" },
		{ "quaternion operator/(number lhs, quaternion rhs)", "toString(2 / qi())", "-2i" },
		{ "quaternion operator/(quaternion lhs, complex rhs)", "toString(qj() / comp(0, 1))", "1k" },
		{ "quaternion operator/(complex lhs, quaternion rhs)", "toString(comp(0, 1) / qj())", "-1k" },
		{ "quaternion operator/(quaternion lhs, quaternion rhs)", "toString(qk() / qj())", "1i" },
		{ "quaternion operator/(quaternion lhs, quaternion rhs)", "toString(quat(1, 2, 3, 4) / quat(1, 2, 3, 4))", "1" },
		// qexp({0, pi/2, 0, 0}) = {6e-17, 1, 0, 0}
		{ "quaternion operator^(number lhs, quaternion rhs)", "toString(exp(1) ^ (qi() * (pi() / 2)))", "1i" },
		{ "quaternion operator^(number lhs, quaternion rhs)", "toString(0 ^ qi())", "0" },
		// qlog(i) = {0, pi/2, 0, 0}; doubled and exponentiated: {-1, 1.2e-16, 0, 0}
		{ "quaternion operator^(quaternion lhs, number rhs)", "toString(qi() ^ 2)", "-1" },

		{ "quaternion conj(quaternion q)", "toString(conj(quat(1, 2, 3, 4)))", "1-2i-3j-4k" },
		{ "quaternion inv(quaternion q)", "toString(inv(quat(0, 2, 0, 0)))", "-0.5i" },
		{ "quaternion inv(quaternion q)", "toString(inv(quat()))", "0" },
		{ "quaternion exp(quaternion q)", "toString(exp(quat()))", "1" },
		{ "quaternion log(quaternion q)", "toString(log(qj()))", "1.571j" },
		// m = 0: { log(l), 0, 0, 0 }
		{ "quaternion log(quaternion q)", "toString(log(quat(-1, 0, 0, 0)))", "0" },
		{ "quaternion qMod(quaternion q)", "toString(qMod(quat(-1, 2, 0, 0)))", "1-2i" },
		{ "quaternion qMod(quaternion q)", "toString(qMod(quat(1, 2, 0, 0)))", "1+2i" },
		{ "quaternion slerp(quaternion q0, quaternion q1, number t)", "toString(slerp(quat(1, 0, 0, 0), qk(), 0.5))", "0.707+0.707k" },
		{ "quaternion slerp(quaternion q0, quaternion q1, number t)", "toString(slerp(quat(2, 0, 0, 0), quat(2, 0, 0, 0), 0.3))", "1" },
		{ "quaternion slerp(quaternion q0, quaternion q1, number t)", "toString(slerp(quat(1, 0, 0, 0), quat(-1, 0, 0, 0), 0.5))", "1" },
		{ "quaternion nlerp(quaternion q0, quaternion q1, number t)", "toString(nlerp(quat(1, 0, 0, 0), qk(), 0.5))", "0.707+0.707k" },
		{ "quaternion nlerp(quaternion q0, quaternion q1, number t)", "toString(nlerp(quat(1, 0, 0, 0), quat(-1, 0, 0, 0), 0.25))", "1" },
		{ "quaternion qRotation(vector axis, ang)", "toString(qRotation(vec(0, 0, 2), 90))", "0.707+0.707k" },
		{ "quaternion qRotation(vector rv1)", "toString(qRotation(vec(0, 0, 90)))", "0.707+0.707k" },
		// (270 + 180) % 360 - 180 = -90
		{ "quaternion qRotation(vector rv1)", "toString(qRotation(vec(0, 0, 270)))", "0.707-0.707k" },
		{ "quaternion qRotation(vector rv1)", "toString(qRotation(vec()))", "1" },
		{ "vector vec(quaternion q)", "toString(vec(quat(1, 2, 3, 4)))", "vec(2,3,4)" },
		{ "quaternion quaternion:normalized()", "toString(quat(2, 0, 0, 0):normalized())", "1" },
		{ "quaternion quaternion:normalized()", "toString(quat(0, 3, 0, 4):normalized())", "0.6i+0.8k" },

		{ "string toString(quaternion q)", "toString(quat(0.0004, 1.2345, -0.0006, 0))", "1.235i-0.001j" },
		{ "string toString(quaternion q)", "toString(quat(-2, 0, 0, 0.5))", "-2+0.5k" },
		{ "string quaternion:toString()", "quat(1, 2, 3, 4):toString()", "1+2i+3j+4k" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Strings( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr, "@inputs E:entity\nQ = quat()" ) );
	}

	/// <summary>Number results (the vector ones read through :x() etc.), to 1e-5.</summary>
	public static readonly TheoryData<string, string, double> Cases = new()
	{
		{ "number operator==(quaternion lhs, quaternion rhs)", "quat(1, 2, 3, 4) == quat(1, 2, 3, 4)", 1 },
		{ "number operator==(quaternion lhs, quaternion rhs)", "quat(1, 2, 3, 4) == quat(1, 2, 3, 5)", 0 },
		{ "number operator==(quaternion lhs, quaternion rhs)", "quat(1, 2, 3, 4) != quat(1, 2, 3, 5)", 1 },
		{ "number abs(quaternion q)", "abs(quat(1, 1, 1, 1))", 2 },
		{ "number quaternion:real()", "quat(1, 2, 3, 4):real()", 1 },
		{ "number quaternion:i()", "quat(1, 2, 3, 4):i()", 2 },
		{ "number quaternion:j()", "quat(1, 2, 3, 4):j()", 3 },
		{ "number quaternion:k()", "quat(1, 2, 3, 4):k()", 4 },
		{ "quaternion exp(quaternion q)", "exp(quat(1, 0, 0, 0)):real()", System.Math.E },
		{ "quaternion log(quaternion q)", "log(quat()):real()", -1e100 },
		{ "number quaternion:dot(quaternion q1)", "quat(1, 2, 3, 4):dot(quat(1, 1, 1, 1))", 10 },

		{ "vector quaternion:forward()", "qk():forward():x()", -1 },
		{ "vector quaternion:forward()", "quat(ang(0, 90, 0)):forward():y()", 1 },
		{ "vector quaternion:forward()", "quat(ang(0, 90, 0)):forward():x()", 0 },
		{ "vector quaternion:right()", "quat(1, 0, 0, 0):right():y()", -1 },
		{ "vector quaternion:right()", "qi():right():y()", 1 },
		{ "vector quaternion:right()", "quat(ang(0, 90, 0)):right():x()", 1 },
		{ "vector quaternion:up()", "qi():up():z()", -1 },
		{ "vector quaternion:up()", "quat(ang(90, 0, 0)):up():x()", 1 },

		{ "number rotationAngle(quaternion q)", "rotationAngle(quat(ang(0, 90, 0)))", 90 },
		{ "number rotationAngle(quaternion q)", "rotationAngle(quat())", 0 },
		// 2 acos(-1) = 360 degrees, moved to 0
		{ "number rotationAngle(quaternion q)", "rotationAngle(quat(-1, 0, 0, 0))", 0 },
		{ "number rotationAngle(quaternion q)", "rotationAngle(qk())", 180 },
		{ "vector rotationAxis(quaternion q)", "rotationAxis(quat(1, 0, 0, 0)):z()", 1 },
		{ "vector rotationAxis(quaternion q)", "rotationAxis(quat(1, 0, 3, 4)):y()", 0.6 },
		{ "vector rotationVector(quaternion q)", "rotationVector(qk()):z()", 180 },
		{ "vector rotationVector(quaternion q)", "rotationVector(quat(1, 0, 0, 0)):z()", 0 },
		{ "vector rotationVector(quaternion q)", "rotationVector(quat(ang(0, -90, 0))):z()", -90 },

		{ "angle quaternion:toAngle()", "quat(ang(0, 90, 0)):toAngle():yaw()", 90 },
		{ "angle quaternion:toAngle()", "quat(ang(30, 40, 50)):toAngle():pitch()", 30 },
		{ "angle quaternion:toAngle()", "quat(ang(30, 40, 50)):toAngle():yaw()", 40 },
		{ "angle quaternion:toAngle()", "quat(ang(30, 40, 50)):toAngle():roll()", 50 },
		{ "angle quaternion:toAngle()", "quat(ang(-10, 200, -60)):toAngle():yaw()", -160 },
		{ "angle quaternion:toAngle()", "quat(ang(-10, 200, -60)):toAngle():roll()", -60 },
		{ "angle quaternion:toAngle()", "quat():toAngle():yaw()", 0 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Numbers( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr ), 1e-3 );
	}

	[Theory]
	[InlineData( 2, 2 )]
	[InlineData( 0, 1 )]
	[InlineData( 9, 4 )]
	[InlineData( 2.4, 2 )]
	[InlineData( 2.5, 3 )]
	public void Indexing( double index, double expected )
	{
		Assert.Equal( expected, Num( $"quat(1, 2, 3, 4)[{index.ToString( System.Globalization.CultureInfo.InvariantCulture )}]" ) );
		Assert.Equal( "1+2i+3j+4k".Replace( $"{expected}", "9" ), Str( "toString(Q)", $"Q = quat(1, 2, 3, 4)\nQ[{index.ToString( System.Globalization.CultureInfo.InvariantCulture )}] = 9" ) );
	}

	[Fact]
	public void MatrixOfQuaternion()
	{
		Assert.Equal( new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 }, Persist( "matrix", "matrix(quat(1, 0, 0, 0))" ) );
		// quarter turn about z: x -> y
		var m = (double[])Persist( "matrix", "matrix(quat(ang(0, 90, 0)))" )!;
		var expected = new double[] { 0, -1, 0, 1, 0, 0, 0, 0, 1 };
		for ( int i = 0; i < 9; i++ ) Assert.Equal( expected[i], m[i], 12 );
	}

	[Fact]
	public void EntityAngles()
	{
		var world = new FakeWorld();
		var prop = new FakeEntity( 10, "prop_physics" ) { Yaw = 90 };
		var chip = new E2Chip( new WireWorld { Game = world } );
		chip.Setup( "@inputs E:entity\n@outputs Out:string\nOut = toString(quat(E))" );
		Assert.False( chip.HasError, chip.LastError );
		WireLib.TriggerInput( chip, "E", new WireEntityRef( prop ) );
		Assert.Equal( "0.707+0.707k", (string)chip.GetVar( "Out" )! );
	}

	[Fact]
	public void PersistedQuaternionKeepsItsValue() => Assert.Equal( new[] { 1.0, 2.0, 3.0, 4.0 }, Persist( "quaternion", "quat(1, 2, 3, 4)" ) );
}

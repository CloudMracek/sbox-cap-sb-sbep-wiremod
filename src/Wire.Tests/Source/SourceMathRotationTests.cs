using System;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Source;

/// <summary>
/// The angle and vector conversions every ported entity places itself with (docs/rotation.md), against values worked out by hand from
/// the Source conventions GMod uses: x forward, y left, z up; pitch positive down, yaw positive counter-clockwise seen from above,
/// roll positive right wing down. The expected numbers do not come from SourceMath itself.
/// </summary>
public class SourceMathRotationTests
{
	const double Eps = 1e-4;

	static void Near( Vec3 want, Vec3 got, double eps = Eps )
	{
		Assert.True( Math.Abs( want.X - got.X ) < eps && Math.Abs( want.Y - got.Y ) < eps && Math.Abs( want.Z - got.Z ) < eps, $"want {want} got {got}" );
	}

	static double Wrap( double d ) => ((d % 360) + 540) % 360 - 180;

	static void Near( Ang want, Ang got, double eps = Eps )
	{
		Assert.True( Math.Abs( Wrap( want.P - got.P ) ) < eps && Math.Abs( Wrap( want.Y - got.Y ) ) < eps && Math.Abs( Wrap( want.R - got.R ) ) < eps, $"want {want} got {got}" );
	}

	// Angle(0,90,0):Forward() = (0,1,0), :Right() = (1,0,0), :Up() = (0,0,1)
	[Fact]
	public void Yaw90_TurnsForwardToLeft()
	{
		var (f, r, u) = SourceMath.AngleVectors( new Ang( 0, 90, 0 ) );
		Near( new Vec3( 0, 1, 0 ), f );
		Near( new Vec3( 1, 0, 0 ), r );
		Near( new Vec3( 0, 0, 1 ), u );
	}

	// Angle(90,0,0):Forward() = (0,0,-1): positive pitch looks down; :Up() = (1,0,0)
	[Fact]
	public void Pitch90_LooksDown()
	{
		var (f, r, u) = SourceMath.AngleVectors( new Ang( 90, 0, 0 ) );
		Near( new Vec3( 0, 0, -1 ), f );
		Near( new Vec3( 0, -1, 0 ), r );
		Near( new Vec3( 1, 0, 0 ), u );
	}

	// Angle(0,0,90):Right() = (0,0,-1), :Up() = (0,-1,0): positive roll drops the right side
	[Fact]
	public void Roll90_DropsRightSide()
	{
		var (f, r, u) = SourceMath.AngleVectors( new Ang( 0, 0, 90 ) );
		Near( new Vec3( 1, 0, 0 ), f );
		Near( new Vec3( 0, 0, -1 ), r );
		Near( new Vec3( 0, -1, 0 ), u );
	}

	// Angle(30,45,60): forward = (cos30 cos45, cos30 sin45, -sin30)
	[Fact]
	public void CompoundAngle_Forward()
	{
		var (f, _, _) = SourceMath.AngleVectors( new Ang( 30, 45, 60 ) );
		var c = Math.Cos( Math.PI / 6 ) * Math.Sqrt( 0.5 );
		Near( new Vec3( c, c, -0.5 ), f );
	}

	// matrix3x4_t columns are forward, left (= -right) and up: the same basis S&box's Rotation.From(Angles) builds, which is why
	// SboxConvert.Rot is a plain Rotation.From with no axis swap.
	[Fact]
	public void AngleMatrix_ColumnsAreForwardLeftUp()
	{
		var a = new Ang( 10, 30, 5 );
		var m = SourceMath.AngleMatrix( a );
		var (f, r, u) = SourceMath.AngleVectors( a );
		Near( f, new Vec3( m[0, 0], m[1, 0], m[2, 0] ) );
		Near( new Vec3( -r.X, -r.Y, -r.Z ), new Vec3( m[0, 1], m[1, 1], m[2, 1] ) );
		Near( u, new Vec3( m[0, 2], m[1, 2], m[2, 2] ) );
	}

	// LocalToWorld(Vector(10,0,0), Angle(0,0,0), Vector(100,0,0), Angle(0,90,0)) = Vector(100,10,0), Angle(0,90,0)
	[Fact]
	public void LocalToWorld_YawedParent()
	{
		var (p, a) = SourceMath.LocalToWorld( new Vec3( 10, 0, 0 ), new Ang( 0, 0, 0 ), new Vec3( 100, 0, 0 ), new Ang( 0, 90, 0 ) );
		Near( new Vec3( 100, 10, 0 ), p );
		Near( new Ang( 0, 90, 0 ), a );
	}

	// LocalToWorld(Vector(0,0,10), Angle(0,0,0), vector_origin, Angle(0,0,90)) = Vector(0,-10,0), Angle(0,0,90)
	[Fact]
	public void LocalToWorld_RolledParent()
	{
		var (p, a) = SourceMath.LocalToWorld( new Vec3( 0, 0, 10 ), new Ang( 0, 0, 0 ), new Vec3( 0, 0, 0 ), new Ang( 0, 0, 90 ) );
		Near( new Vec3( 0, -10, 0 ), p );
		Near( new Ang( 0, 0, 90 ), a );
	}

	// A chevron of an upright gate turned to yaw 90: local roll -40 stays a roll about the gate's forward axis.
	[Fact]
	public void LocalToWorld_ChevronRollOnYawedGate()
	{
		var (p, a) = SourceMath.LocalToWorld( new Vec3( 0, 0, 100 ), new Ang( 0, 0, -40 ), new Vec3( 0, 0, 0 ), new Ang( 0, 90, 0 ) );
		Near( new Vec3( 0, 0, 100 ), p );
		Near( new Ang( 0, 90, -40 ), a );
	}

	// WorldToLocal undoes LocalToWorld for a compound parent angle
	[Fact]
	public void WorldToLocal_InvertsLocalToWorld()
	{
		var opos = new Vec3( 5, -7, 12 ); var oang = new Ang( 10, 30, 5 );
		var (wp, wa) = SourceMath.LocalToWorld( new Vec3( 1, 2, 3 ), new Ang( 20, -15, 40 ), opos, oang );
		var (lp, la) = SourceMath.WorldToLocal( wp, wa, opos, oang );
		Near( new Vec3( 1, 2, 3 ), lp, 1e-3 );
		Near( new Ang( 20, -15, 40 ), la, 1e-3 );
	}

	// WorldToLocal(Vector(100,10,0), Angle(0,90,0), Vector(100,0,0), Angle(0,90,0)) = Vector(10,0,0), Angle(0,0,0)
	[Fact]
	public void WorldToLocal_YawedParent()
	{
		var (p, a) = SourceMath.WorldToLocal( new Vec3( 100, 10, 0 ), new Ang( 0, 90, 0 ), new Vec3( 100, 0, 0 ), new Ang( 0, 90, 0 ) );
		Near( new Vec3( 10, 0, 0 ), p );
		Near( new Ang( 0, 0, 0 ), a );
	}

	// Angle(0,0,0):RotateAroundAxis(Vector(0,0,1), 90) = Angle(0,90,0); about Vector(0,1,0) the forward axis goes down: Angle(90,0,0)
	[Fact]
	public void RotateAroundAxis_RightHanded()
	{
		Near( new Ang( 0, 90, 0 ), SourceMath.RotateAroundAxis( new Ang( 0, 0, 0 ), new Vec3( 0, 0, 1 ), 90 ) );
		Near( new Ang( 90, 0, 0 ), SourceMath.RotateAroundAxis( new Ang( 0, 0, 0 ), new Vec3( 0, 1, 0 ), 90 ) );
		Near( new Ang( 0, 0, 90 ), SourceMath.RotateAroundAxis( new Ang( 0, 0, 0 ), new Vec3( 1, 0, 0 ), 90 ) );
	}

	// Vector:Angle(): pitch and yaw in [0, 360)
	[Fact]
	public void VectorAngles_GmodRange()
	{
		Near( new Ang( 90, 0, 0 ), SourceMath.VectorAngles( new Vec3( 0, 0, -1 ) ) );
		Near( new Ang( 0, 45, 0 ), SourceMath.VectorAngles( new Vec3( 1, 1, 0 ) ) );
		var back = SourceMath.VectorAngles( new Vec3( 0, -1, 0 ) );
		Assert.Equal( 270, back.Y, 3 );
		var up45 = SourceMath.VectorAngles( new Vec3( 1, 0, 1 ) );
		Assert.Equal( 315, up45.P, 3 );
	}

	// dhd_sg1 ENT:SpawnFunction: pos = tr.HitPos - Vector(0,0,7.8+7); ang = aim angle with p = 15, r = 0, y = (y+180) % 360
	[Fact]
	public void CapSpawn_DhdFacesThePlayer()
	{
		var rule = CapSpawn.RuleOf( "dhd_sg1" ) ?? throw new Exception( "no rule" );
		var (pos, ang) = CapSpawn.Place( rule, new Vec3( 100, 200, 0 ), new Vec3( 0, 0, 1 ), 30 );
		Near( new Vec3( 100, 200, -14.8 ), pos );
		Near( new Ang( 15, 210, 0 ), ang );
	}
}

using System.Linq;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/bone.lua (and ranger:bone()) on the shared <see cref="GameScene"/>. P (Bob's prop) is a ragdoll-like entity with
/// three physics objects; physics bone 1 is model bone 2 ("leg"), physics bone 2 is model bone 1 ("arm"). F has one
/// body and belongs to Eve. Physics object 0 of P: pos (1,2,3), vel (4,5,6), angular velocity (7,8,9), angles
/// (10,20,30), mass 5, mass centre (0,0,1), inertia (1,2,3); its local frame is only translated by its pos.
/// </summary>
public class BoneLibTests
{
	const string NotOwn = "error: You do not own this entity!";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number operator_is(bone this)", "local A = P:bone(0) local B = nobone() S = (A ? \"y\" : \"n\") + (B ? \"y\" : \"n\")", "yn" },
		{ "bone entity:bone(index)", "S = toString(P:bone(1)) + \"/\" + toString(P:bone(3))", "bone 1 [leg][Entity 21]/(null bone)" },
		{ "bone entity:bone(index)", "!S = toString(P:bone(-1))", "error: Invalid bone index -1" },
		{ "bone entity:bone(index)", "!S = toString(N:bone(0))", "error: Invalid entity!" },
		{ "array entity:bones()", "local R = P:bones() S = R:count() + \"/\" + R[1, bone]:index() + R[2, bone]:index()", "2/12" },
		{ "number entity:boneCount()", "S = \"\" + P:boneCount() + F:boneCount() + N:boneCount()", "310" },
		{ "bone nobone()", "S = toString(nobone())", "(null bone)" },
		{ "entity bone:entity()", "S = toString(P:bone(0):entity()) + toString(nobone():entity())", "Entity [21][prop_physics](null)" },
		{ "number bone:index()", "S = \"\" + P:bone(2):index() + \"/\" + nobone():index()", "2/-1" },
		{ "vector bone:pos()", "S = \"\" + P:bone(0):pos()", "vec(1,2,3)" },
		{ "vector bone:forward()", "S = \"\" + P:bone(0):forward()", "vec(1,0,0)" },
		{ "vector bone:right()", "S = \"\" + P:bone(0):right()", "vec(0,-1,0)" },
		{ "vector bone:up()", "S = \"\" + P:bone(0):up()", "vec(0,0,1)" },
		{ "vector bone:vel()", "S = \"\" + P:bone(0):vel()", "vec(4,5,6)" },
		{ "vector bone:velL()", "S = \"\" + P:bone(0):velL()", "vec(4,5,6)" },
		{ "vector bone:toWorld(vector pos)", "S = \"\" + P:bone(0):toWorld(vec(1,1,1))", "vec(2,3,4)" },
		{ "vector bone:toLocal(vector pos)", "S = \"\" + P:bone(0):toLocal(vec(2,3,4))", "vec(1,1,1)" },
		{ "angle bone:angVel()", "S = \"\" + P:bone(0):angVel()", "ang(8,9,7)" },
		{ "vector bone:angVelVector()", "S = \"\" + P:bone(0):angVelVector()", "vec(7,8,9)" },
		{ "angle bone:angles()", "S = \"\" + P:bone(0):angles()", "ang(10,20,30)" },
		{ "number bone:bearing(vector pos)", "S = \"\" + P:bone(0):bearing(vec(2,3,3))", "-45" },
		{ "number bone:elevation(vector pos)", "S = \"\" + P:bone(0):elevation(vec(1,2,4))", "90" },
		{ "angle bone:heading(vector pos)", "S = \"\" + P:bone(0):heading(vec(2,3,3))", "ang(0,-45,0)" },
		{ "number bone:mass()", "S = \"\" + P:bone(0):mass()", "5" },
		{ "vector bone:massCenter()", "S = \"\" + P:bone(0):massCenter()", "vec(1,2,4)" },
		{ "vector bone:massCenterL()", "S = \"\" + P:bone(0):massCenterL()", "vec(0,0,1)" },
		{ "void bone:setMass(mass)", "P:bone(0):setMass(100000) S = \"\" + P:bone(0):mass() + \"/\"", "50000/" },
		{ "void bone:setMass(mass)", "!F:bone(0):setMass(1)", NotOwn },
		{ "void bone:setMass(mass)", "!nobone():setMass(1)", "error: Invalid bone!" },
		{ "vector bone:inertia()", "S = \"\" + P:bone(0):inertia()", "vec(1,2,3)" },
		{ "void bone:applyForce(vector force)", "P:bone(0):applyForce(vec(1,2,3)) S = \"ok\"", "ok" },
		{ "void bone:applyForce(vector force)", "!F:bone(0):applyForce(vec(1,2,3))", NotOwn },
		{ "void bone:applyOffsetForce(vector force, vector pos)", "P:bone(0):applyOffsetForce(vec(1,2,3), vec(4,5,6)) S = \"ok\"", "ok" },
		{ "void bone:applyAngForce(angle angForce)", "P:bone(0):applyAngForce(ang(2,4,6)) S = \"ok\"", "ok" },
		{ "void bone:applyTorque(vector torque)", "P:bone(0):applyTorque(vec(0,0,3)) S = \"ok\"", "ok" },
		{ "number bone:isFrozen()", "S = \"\" + P:bone(0):isFrozen()", "0" },
		{ "void bone:boneGravity(gravity)", "P:bone(0):boneGravity(0) S = \"ok\"", "ok" },
		{ "string bone:getBoneName()", "S = P:bone(1):getBoneName() + P:bone(2):getBoneName()", "legarm" },
		{ "number bone:toModelBone()", "S = \"\" + P:bone(1):toModelBone() + P:bone(2):toModelBone()", "21" },
		{ "bone entity:fromModelBone(index)", "S = \"\" + P:fromModelBone(2):index() + P:fromModelBone(1):index() + P:fromModelBone(5):index()", "12-1" },
		{ "string toString(bone b)", "S = toString(P:bone(2))", "bone 2 [arm][Entity 21]" },
		{ "bone ranger:bone()", "S = toString(ranger(1):bone())", "bone 1 [leg][Entity 21]" },
	};

	static void Setup( GameScene sc )
	{
		var ps = new[] { new FakePhysics(), new FakePhysics(), new FakePhysics() };
		for ( int i = 0; i < 3; i++ ) { ps[i].Entity = sc.Prop; ps[i].Index = i; }
		ps[0].Pos = new Vec3( 1, 2, 3 ); ps[0].Velocity = new Vec3( 4, 5, 6 ); ps[0].AngleVelocity = new Vec3( 7, 8, 9 );
		ps[0].Angles = new Ang( 10, 20, 30 ); ps[0].Mass = 5; ps[0].MassCenter = new Vec3( 0, 0, 1 ); ps[0].Inertia = new Vec3( 1, 2, 3 );
		sc.Prop.PhysObjects.AddRange( ps );
		sc.Prop.Phys = ps[0];
		sc.Prop.Bones.AddRange( new[] { "root", "arm", "leg" } );
		sc.Prop.PhysToBone.AddRange( new[] { 0, 2, 1 } );
		var f = new FakePhysics { Entity = sc.EveProp };
		sc.EveProp.PhysObjects.Add( f ); sc.EveProp.Phys = f;
		sc.World.NextTrace = new TraceResult { Hit = true, Entity = sc.Prop, PhysicsBone = 1 };
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		var sc = new GameScene();
		Setup( sc );
		Assert.Equal( expected, sc.Run( code ) );
	}

	[Fact]
	public void ForcesAreAppliedToTheBody()
	{
		var sc = new GameScene();
		Setup( sc );
		sc.Run( "P:bone(0):applyForce(vec(1,2,3)) P:bone(0):applyOffsetForce(vec(4,5,6), vec(7,8,9))" );
		var p = sc.Prop.PhysObjects[0]!;
		Assert.Equal( new[] { new Vec3( 1, 2, 3 ) }, p.CenterForces );
		Assert.Equal( new[] { (new Vec3( 4, 5, 6 ), new Vec3( 7, 8, 9 )) }, p.OffsetForces );
	}

	[Fact]
	public void AngularForceIsPairsOfOffsetForces()
	{
		var sc = new GameScene();
		Setup( sc );
		sc.Run( "P:bone(0):applyAngForce(ang(2,4,6)) P:bone(0):applyAngForce(ang(0,0,0))" );
		// forward (1,0,0), left (0,1,0), up (0,0,1); pitch lever up*1, yaw lever forward*2, roll lever left*3
		Assert.Equal( new[]
		{
			(new Vec3( 1, 0, 0 ), new Vec3( 0, 0, 1 )), (new Vec3( -1, 0, 0 ), new Vec3( 0, 0, -1 )),
			(new Vec3( 0, 1, 0 ), new Vec3( 2, 0, 0 )), (new Vec3( 0, -1, 0 ), new Vec3( -2, 0, 0 )),
			(new Vec3( 0, 0, 1 ), new Vec3( 0, 3, 0 )), (new Vec3( 0, 0, -1 ), new Vec3( 0, -3, 0 )),
		}, sc.Prop.PhysObjects[0]!.OffsetForces );
	}

	[Fact]
	public void TorqueIsACoupleAroundTheAxis()
	{
		var sc = new GameScene();
		Setup( sc );
		sc.Run( "P:bone(0):applyTorque(vec(0,0,3)) P:bone(0):applyTorque(vec(0,0,0))" );
		// axis (0,0,3): lever (-3,0,0) normalised and halved to (-1.5,0,0); direction = normalise(axis x lever) = (0,-1,0)
		Assert.Equal( new[]
		{
			(new Vec3( 0, -1, 0 ), new Vec3( -1.5, 0, 0 )), (new Vec3( 0, 1, 0 ), new Vec3( 1.5, 0, 0 )),
		}, sc.Prop.PhysObjects[0]!.OffsetForces );
	}

	[Fact]
	public void GravityAndMassReachTheBody()
	{
		var sc = new GameScene();
		Setup( sc );
		sc.Run( "P:bone(0):boneGravity(0) P:bone(1):boneGravity(5) P:bone(0):setMass(0)" );
		Assert.Equal( new[] { false }, sc.Prop.PhysObjects[0]!.GravitySet );
		Assert.Equal( new[] { true }, sc.Prop.PhysObjects[1]!.GravitySet );
		Assert.Equal( 0.001, sc.Prop.PhysObjects[0]!.Mass );
	}

	[Fact]
	public void BonesAreCachedUntilTheEntityIsRemoved()
	{
		var sc = new GameScene();
		Setup( sc );
		sc.Run( "P:bone(1) P:bone(1) P:bone(2)" );
		Assert.Equal( 2, sc.Prop.PhysLookups );
		sc.Run( "P:bone(1)" );
		Assert.Equal( 2, sc.Prop.PhysLookups );
		Wire.E2.Lib.EntityLib.EntityRemoved( sc.Wire, sc.Prop );
		sc.Run( "P:bone(1)" );
		Assert.Equal( 3, sc.Prop.PhysLookups );
	}

	[Fact]
	public void AnInvalidBodyIsNotABone()
	{
		var sc = new GameScene();
		Setup( sc );
		Assert.Equal( "bone 1 [leg][Entity 21]", sc.Run( "S = toString(P:bone(1))" ) );
		sc.Prop.PhysObjects[1]!.IsValid = false;
		Assert.Equal( "(null bone)", sc.Run( "S = toString(P:bone(1))" ) );
	}
}

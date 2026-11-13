using System.Collections.Generic;
using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/compat.lua. The chip's entity (index 100) has a physics object at the origin and a yaw of 0 (forward +X, left +Y,
/// up +Z) unless the code starts with 'n' (no PhysObj). Bob is on team 1 (3 kills, 2 deaths, the only member), Eve on
/// team 1001 (1 kill, 5 deaths); team 1 scores 7. The result is S.
/// </summary>
public class CompatLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "string number:teamName()", "local A = 1 local B = 1001 local C = 1.5 S = A:teamName() + \",\" + B:teamName() + \",\" + C:teamName()", "Team 1,Unassigned," },
		{ "number number:teamScore()", "local A = 1 local B = 1.5 local C = 2 S = \"\" + A:teamScore() + B:teamScore() + C:teamScore()", "700" },
		{ "number number:teamPlayers()", "local A = 1 local B = 1001 local C = 7 local D = 1.5 S = \"\" + A:teamPlayers() + B:teamPlayers() + C:teamPlayers() + D:teamPlayers()", "1100" },
		{ "number number:teamDeaths()", "local A = 1 local B = 1001 S = \"\" + A:teamDeaths() + \",\" + B:teamDeaths()", "2,5" },
		{ "number number:teamFrags()", "local A = 1 local B = 1001 S = \"\" + A:teamFrags() + \",\" + B:teamFrags()", "3,1" },
		{ "void setColor(r, g, b)", "setColor(300, -5, 100.5) S = \"ok\"", "ok" },
		{ "void applyForce(vector force)", "applyForce(vec(1, 2, 3)) S = \"ok\"", "ok" },
		{ "void applyForce(vector force)", "nS = \"x\" applyForce(vec(1, 2, 3))", "error: Tried to use a NULL physics object!" },
		{ "void applyOffsetForce(vector force, vector position)", "applyOffsetForce(vec(1, 2, 3), vec(4, 5, 6)) S = \"ok\"", "ok" },
		{ "void applyAngForce(angle angForce)", "applyAngForce(ang(2, 4, 6)) applyAngForce(ang()) S = \"ok\"", "ok" },
		{ "void applyAngForce(angle angForce)", "napplyAngForce(ang()) S = \"zero is a no-op\"", "zero is a no-op" },
		{ "void applyTorque(vector torque)", "applyTorque(vec(0, 0, 4)) applyTorque(vec()) S = \"ok\"", "ok" },
		{ "void applyTorque(vector torque)", "napplyTorque(vec(0, 0, 4))", "error: Tried to use a NULL physics object!" },
		{ "number entity:height()", "S = \"\" + entity():height()", "8" },
		{ "number entity:height()", "S = \"\" + noentity():height()", "0" },
		{ "number entity:height()", "!S = \"\" + noentity():height()", "error: Invalid entity!" },
	};

	static (GameScene Sc, E2Chip Chip, FakeEntity Ent, string Result) Go( string code )
	{
		var sc = new GameScene();
		bool noPhys = code.StartsWith( "n" ) && !code.StartsWith( "noentity" );
		if ( noPhys ) code = code.Substring( 1 );
		bool strict = code.StartsWith( "!" );
		if ( strict ) code = code.Substring( 1 );
		sc.Bob.TeamIndex = 1; sc.Bob.Kills = 3; sc.Bob.DeathCount = 2;
		sc.Eve.Kills = 1; sc.Eve.DeathCount = 5;
		sc.World.TeamScores[1] = 7;
		var chip = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		var ent = (FakeEntity)sc.World.EntityOf( chip )!;
		ent.Phys = noPhys ? null : new FakePhysics();
		chip.Setup( (strict ? "@strict\n" : "") + "@inputs Q\n@outputs S:string\nif (inputClkName() == \"Q\") {\n" + code + "\n}" );
		Assert.False( chip.HasError, chip.LastError );
		WireLib.TriggerInput( chip, "Q", 1.0 );
		var result = chip.HasError ? "error: " + GameScene.Message( chip.LastError! ) : (string)chip.GetVar( "S" )!;
		return (sc, chip, ent, result);
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( code ).Result );
	}

	[Fact]
	public void SetColorClampsAndKeepsAlphaOpaque()
	{
		var (_, _, ent, _) = Go( "setColor(300, -5, 100.5)" );
		Assert.Equal( new WireColor( 255, 0, 100.5, 255 ), ent.Color );
	}

	[Fact]
	public void ApplyForceIsClampedAndAppliedAtTheCentre()
	{
		var (_, _, ent, _) = Go( "applyForce(vec(1, 2, 1e12))" );
		Assert.Equal( new[] { new Vec3( 1, 2, 4e8 ) }, ent.Phys!.CenterForces );
	}

	[Fact]
	public void ApplyOffsetForceClampsBoth()
	{
		var (_, _, ent, _) = Go( "applyOffsetForce(vec(1, 2, 3), vec(4, 5, -1e12))" );
		Assert.Equal( new[] { (new Vec3( 1, 2, 3 ), new Vec3( 4, 5, -4e8 )) }, ent.Phys!.OffsetForces );
	}

	[Fact]
	public void ApplyAngForceAppliesTwoOpposedForcesPerAxis()
	{
		var (_, _, ent, _) = Go( "applyAngForce(ang(2, 4, 6))" );
		var fwd = new Vec3( 1, 0, 0 ); var left = new Vec3( 0, 1, 0 ); var up = new Vec3( 0, 0, 1 );
		Assert.Equal( new[]
		{
			(fwd, new Vec3( 0, 0, 1 )), (fwd * -1, new Vec3( 0, 0, -1 )),
			(left, new Vec3( 2, 0, 0 )), (left * -1, new Vec3( -2, 0, 0 )),
			(up, new Vec3( 0, 3, 0 )), (up * -1, new Vec3( 0, -3, 0 )),
		}, ent.Phys!.OffsetForces );
	}

	[Fact]
	public void ApplyTorqueAppliesACouple()
	{
		var (_, _, ent, _) = Go( "applyTorque(vec(0, 0, 4))" );
		Assert.Equal( new[]
		{
			(new Vec3( 0, -1, 0 ), new Vec3( -2, 0, 0 )), (new Vec3( 0, 1, 0 ), new Vec3( 2, 0, 0 )),
		}, ent.Phys!.OffsetForces );
	}
}

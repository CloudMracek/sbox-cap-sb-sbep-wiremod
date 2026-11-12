using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/npc.lua; expectations derived by hand on the shared <see cref="GameScene"/>: V is Bob's NPC (the chip owner's), X is
/// Eve's. Engine calls land in FakeEntity.Log.
/// </summary>
public class NpcLibTests
{
	const string NotNpc = "error: Entity e: is not a valid NPC!", NotOwn = "error: You do not own this NPC!";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "void entity:npcGoWalk(vector rv2)", "!P:npcGoWalk(vec(1,2,3))", NotNpc },
		{ "void entity:npcGoWalk(vector rv2)", "!X:npcGoWalk(vec(1,2,3))", NotOwn },
		{ "void entity:npcGoRun(vector rv2)", "!N:npcGoRun(vec(1,2,3))", NotNpc },
		{ "void entity:npcGoRun(vector rv2)", "!X:npcGoRun(vec(1,2,3))", NotOwn },
		{ "void entity:npcAttack()", "!P:npcAttack()", NotNpc },
		{ "void entity:npcShoot()", "!X:npcShoot()", NotOwn },
		{ "void entity:npcFace(vector rv2)", "!B:npcFace(vec(1,2,3))", NotNpc },
		{ "void entity:npcGiveWeapon()", "!X:npcGiveWeapon()", NotOwn },
		{ "void entity:npcGiveWeapon(string rv2)", "!P:npcGiveWeapon(\"ar2\")", NotNpc },
		{ "void entity:npcStop()", "!X:npcStop()", NotOwn },
		{ "entity entity:npcGetTarget()", "!X:npcGetTarget()", NotOwn },
		{ "entity entity:npcGetTarget()", "S = toString(V:npcGetTarget()) + toString(P:npcGetTarget())", "(null)(null)" },
		{ "void entity:npcSetTarget(entity ent)", "V:npcSetTarget(B) X:npcSetTarget(B) P:npcSetTarget(B) V:npcSetTarget(P) V:npcSetTarget(N) S = toString(V:npcGetTarget())", "Player [1][Bob]" },
		{ "void entity:npcRelationship(entity rv2, string rv3, rv4)", "!X:npcRelationship(B, \"hate\", 1)", NotOwn },
		{ "void entity:npcRelationship(entity rv2, string rv3, rv4)", "!V:npcRelationship(N, \"hate\", 1)", "error: Invalid entity (arg 1)!" },
		{ "void entity:npcRelationship(string rv2, string rv3, rv4)", "!P:npcRelationship(\"player\", \"hate\", 1)", NotNpc },
		{ "number entity:npcRelationshipByOwner(entity rv2, string rv3, rv4)", "S = V:npcRelationshipByOwner(B, \"like\", 3) + \"/\" + V:npcRelationshipByOwner(B, \"bogus\", 3) + \"/\" + P:npcRelationshipByOwner(B, \"like\", 3)", "2/0/0" },
		{ "number entity:npcRelationshipByOwner(entity rv2, string rv3, rv4)", "!V:npcRelationshipByOwner(N, \"like\", 3)", "error: Invalid entity!" },
		{ "string entity:npcDisp(entity rv2)", "!V:npcDisp(N)", "error: Invalid entity!" },
		{ "string entity:npcDisp(entity rv2)", "S = V:npcDisp(B) + \"/\" + V:npcDisp(E) + \"/\" + V:npcDisp(P) + \"/\" + V:npcDisp(F) + \"/\" + X:npcDisp(B)", "hate/fear/like/neutral/" },
	};

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		var sc = new GameScene();
		sc.Npc.Dispositions[sc.Bob] = 1; sc.Npc.Dispositions[sc.Eve] = 2; sc.Npc.Dispositions[sc.Prop] = 3; sc.Npc.Dispositions[sc.EveProp] = 4;
		Assert.Equal( expected, sc.Run( code ) );
	}

	[Fact]
	public void SchedulesAndMovement()
	{
		var sc = new GameScene();
		sc.Run( "V:npcGoWalk(vec(1,2,3)) V:npcGoRun(vec(4,5,6)) V:npcAttack() V:npcShoot() V:npcStop() V:npcGoWalk(vec(0,0,0))" );
		Assert.Equal( new[]
		{
			"lastpos 1 2 3", "sched SCHED_FORCED_GO", "lastpos 4 5 6", "sched SCHED_FORCED_GO_RUN", "sched SCHED_MELEE_ATTACK1",
			"sched SCHED_RANGE_ATTACK1", "sched SCHED_NONE", "lastpos 0 0 0", "sched SCHED_FORCED_GO",
		}, sc.Npc.Log );
		Assert.Empty( sc.EveNpc.Log );
	}

	[Fact]
	public void FaceTurnsToTheYawFromTheChip()
	{
		var sc = new GameScene();
		sc.Run( "V:npcFace(vec(0,10,5))" );
		Assert.Equal( 0, sc.Npc.AnglesSet.P );
		Assert.Equal( 90, sc.Npc.AnglesSet.Y, 4 );
		Assert.Equal( 0, sc.Npc.AnglesSet.R );
		sc.Npc.Log.Clear();
		sc.Run( "V:npcFace(vec(-5,0,0))" ); // yaw 180
		Assert.Equal( 180, sc.Npc.AnglesSet.Y, 4 );
	}

	[Fact]
	public void GiveWeaponReplacesOtherWeapons()
	{
		var sc = new GameScene();
		sc.Run( "V:npcGiveWeapon()" );
		Assert.Equal( new[] { "give ai_weapon_smg1" }, sc.Npc.Log );
		sc.Npc.Log.Clear();
		var smg = new FakeEntity( 50, "weapon_smg1" ) { Weapon = true };
		sc.Npc.ActiveWeapon = smg;
		sc.Run( "V:npcGiveWeapon() V:npcGiveWeapon(\"smg1\")" ); // already carried: nothing
		Assert.Empty( sc.Npc.Log );
		Assert.Equal( 0, smg.Removed );
		sc.Run( "V:npcGiveWeapon(\"ar2\")" );
		Assert.Equal( 1, smg.Removed );
		Assert.Equal( new[] { "give ai_weapon_ar2" }, sc.Npc.Log );
	}

	[Fact]
	public void RelationshipsReachTheNpc()
	{
		var sc = new GameScene();
		sc.Run( "V:npcRelationship(B, \"hate\", 7) V:npcRelationship(E, \"bogus\", 7) V:npcRelationship(\"npc_zombie\", \"fear\", 35.7) V:npcRelationship(\"player\", \"nope\", 1) V:npcRelationship(\"player\", \"like\", -5)" );
		Assert.Equal( new[] { "rel 1 1 7", "rel npc_zombie D_FR 3", "rel player D_LI -1" }, sc.Npc.Log );
		sc.Npc.Log.Clear();
		// every npc_* of the chip owner gets it, on V: V itself (25); X is Eve's
		sc.Run( "V:npcRelationshipByOwner(B, \"neutral\", 2)" );
		Assert.Equal( new[] { "rel 25 4 2" }, sc.Npc.Log );
	}

	[Fact]
	public void TargetIsSetOnlyForNpcsAndPlayers()
	{
		var sc = new GameScene();
		sc.Run( "V:npcSetTarget(B) V:npcSetTarget(P) V:npcSetTarget(X) X:npcSetTarget(B)" );
		Assert.Equal( new[] { "enemy 1", "enemy 26" }, sc.Npc.Log );
		Assert.Empty( sc.EveNpc.Log );
	}
}

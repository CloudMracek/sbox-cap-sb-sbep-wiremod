using System.Collections.Generic;
using System.Linq;
using Wire.E2;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/hologram.lua. Bob owns the chip and prop P (21, bones "a" and "b"); the fake world makes holograms with index
/// 200 + n, bones "root" and "arm" (arm at (7,8,9), yaw 45), a 10 unit box, sequences ref/idle/walk and the pose
/// parameters move_x (-1..1) and aim (0..90). The result is S.
/// </summary>
public class HologramLibTests
{
	const string One = "holoCreate(1) ";
	const string Two = "holoCreate(1) holoCreate(2) ";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "entity holoCreate(index, vector position, vector scale, angle ang, vector color, string model)", "holoCreate(1, vec(1,2,3), vec(2,2,2), ang(0,90,0), vec(10,20,30), \"sphere\") S = \"\" + holoPos(1):x() + \",\" + holoAng(1):yaw() + \",\" + holoScale(1):x() + \",\" + holoEntity(1):model()", "1,90,2,models/holograms/sphere.mdl" },
		{ "entity holoCreate(index, vector position, vector scale, angle ang, vector4 color, string model)", "holoCreate(1, vec(1,2,3), vec(2,2,2), ang(0,90,0), vec4(10,20,30,40), \"nope\") S = \"\" + holoEntity(1):getAlpha() + holoEntity(1):model()", "40models/holograms/cube.mdl" },
		{ "entity holoCreate(index, vector position, vector scale, angle ang, vector color)", "holoCreate(1, vec(1,2,3), vec(2,2,2), ang(0,90,0), vec(10,20,30)) S = \"\" + holoEntity(1):getColor():z() + holoEntity(1):model()", "30models/holograms/cube.mdl" },
		{ "entity holoCreate(index, vector position, vector scale, angle ang, vector4 color)", "holoCreate(1, vec(1,2,3), vec(2,2,2), ang(0,90,0), vec4(10,20,30,40)) S = \"\" + holoEntity(1):getAlpha()", "40" },
		{ "entity holoCreate(index, vector position, vector scale, angle ang)", "holoCreate(1, vec(1,2,3), vec(2,2,2), ang(0,90,0)) S = \"\" + holoAng(1):yaw() + holoScale(1):z()", "902" },
		{ "entity holoCreate(index, vector position, vector scale)", "holoCreate(1, vec(1,2,3), vec(2,3,4)) S = \"\" + holoScale(1):z() + holoAng(1):yaw()", "40" },
		{ "entity holoCreate(index, vector position)", "holoCreate(1, vec(1,2,3)) S = \"\" + holoPos(1):y() + holoScale(1):x()", "21" },
		{ "entity holoCreate(index)", "S = \"\" + holoCreate(5):id() + \",\" + holoEntity(5):id()", "200,200" },
		{ "entity holoCreate(index)", "holoCreate(-2) S = \"\" + holoEntity(-2):id() + \",\" + holoAmount()", "200,1" },
		{ "void holoDelete(index)", One + "holoDelete(1) S = \"\" + holoEntity(1):isValid()", "0" },
		{ "void holoDelete(index)", "!holoDelete(4)", "error: Holo at index 4 does not exist!" },
		{ "void holoDelete(index)", "!holoDelete(0/0)", "error: holo index is NaN!" },
		{ "void holoDeleteAll()", Two + "holoDeleteAll() S = \"\" + holoEntity(1):isValid() + holoEntity(2):isValid()", "00" },
		{ "void holoDeleteAll( all )", Two + "holoDeleteAll(1) S = \"\" + holoEntity(1):isValid() + holoAmount()", "00" },
		{ "void holoDeleteAll( all )", Two + "holoDeleteAll(0) S = \"\" + holoEntity(2):isValid() + holoAmount()", "02" },
		{ "void holoReset(index, string model, vector scale, vector color, string material)", One + "holoScale(1, vec(9,9,9)) holoReset(1, \"sphere\", vec(3,3,3), vec(5,6,7), \"\") S = \"\" + holoScale(1):x() + holoEntity(1):getColor():y() + holoEntity(1):model()", "36models/holograms/sphere.mdl" },
		{ "number holoCanCreate()", "S = \"\" + holoCanCreate()", "1" },
		{ "number holoRemainingSpawns()", One + "S = \"\" + holoRemainingSpawns()", "79" },
		{ "number holoAmount()", Two + "S = \"\" + holoAmount()", "2" },
		{ "number holoMaxAmount()", "S = \"\" + holoMaxAmount()", "250" },
		{ "void holoScale(index, vector scale)", One + "holoScale(1, vec(2,3,4)) holoScale(2, vec(1,1,1)) S = \"\" + holoScale(1):y()", "3" },
		{ "void holoScale(index, vector scale)", One + "holoScale(1, vec(200,-200,4)) S = \"\" + holoScale(1):x() + \",\" + holoScale(1):y()", "50,-50" },
		{ "vector holoScale(index)", One + "S = \"\" + holoScale(1):z()", "1" },
		{ "void holoScaleUnits(index, vector size)", One + "holoScaleUnits(1, vec(20,30,40)) S = \"\" + holoScale(1):x() + holoScale(1):z()", "24" },
		{ "vector holoScaleUnits(index)", One + "holoScale(1, vec(2,3,4)) S = \"\" + holoScaleUnits(1):x() + \",\" + holoScaleUnits(1):z()", "20,40" },
		{ "void holoBoneScale(index, boneindex, vector scale)", One + "holoBoneScale(1, 1, vec(2,2,2)) S = \"\" + holoBoneScale(1, 1):x()", "2" },
		{ "void holoBoneScale(index, boneindex, vector scale)", "!" + One + "holoBoneScale(1, 5, vec(2,2,2))", "error: Holo at index 1 does not have a bone 5!" },
		{ "void holoBoneScale(index, string bone, vector scale)", One + "holoBoneScale(1, \"arm\", vec(3,3,3)) S = \"\" + holoBoneScale(1, \"arm\"):x()", "3" },
		{ "void holoBoneScale(index, string bone, vector scale)", "!" + One + "holoBoneScale(1, \"zz\", vec(3,3,3))", "error: Holo at index 1 does not have a bone ['zz']!" },
		{ "vector holoBoneScale(index, boneindex)", One + "S = \"\" + holoBoneScale(1, 0):x() + holoBoneScale(1, 7):x()", "10" },
		{ "vector holoBoneScale(index, string bone)", One + "S = \"\" + holoBoneScale(1, \"root\"):y() + holoBoneScale(1, \"zz\"):y()", "10" },
		{ "vector holoBonePos(index, boneindex)", One + "S = \"\" + holoBonePos(1, 1):x() + holoBonePos(1, 9):x()", "70" },
		{ "vector holoBonePos(index, string bone)", One + "S = \"\" + holoBonePos(1, \"arm\"):z()", "9" },
		{ "angle holoBoneAng(index, boneindex)", One + "S = \"\" + holoBoneAng(1, 1):yaw()", "45" },
		{ "angle holoBoneAng(index, string bone)", One + "S = \"\" + holoBoneAng(1, \"arm\"):yaw()", "45" },
		{ "number holoClipsAvailable()", "S = \"\" + holoClipsAvailable()", "5" },
		{ "void holoClipEnabled(index, enabled) -- Clip at first index", One + "holoClipEnabled(1, 1) S = \"ok\"", "ok" },
		{ "void holoClipEnabled(index, clipidx, enabled)", One + "holoClipEnabled(1, 2, 1) S = \"ok\"", "ok" },
		{ "void holoClip(index, vector origin, vector normal, isglobal) -- Clip at first index", One + "holoClip(1, vec(1,2,3), vec(0,0,1), 1) S = \"ok\"", "ok" },
		{ "void holoClip(index, clipidx, vector origin, vector normal, isglobal)", One + "holoClip(1, 3, vec(1,2,3), vec(0,0,1), 0) S = \"ok\"", "ok" },
		{ "void holoClip(index, vector origin, vector normal, entity localent) -- Clip at first index", One + "holoClip(1, vec(1,2,3), vec(0,0,1), P) S = \"ok\"", "ok" },
		{ "void holoClip(index, vector origin, vector normal, entity localent) -- Clip at first index", "!" + One + "holoClip(1, vec(1,2,3), vec(0,0,1), noentity())", "error: Invalid entity!" },
		{ "void holoClip(index, clipidx, vector origin, vector normal, entity localent)", One + "holoClip(1, 2, vec(1,2,3), vec(0,0,1), P) S = \"ok\"", "ok" },
		{ "void holoClip(index, clipidx, vector origin, vector normal, entity localent)", "!" + One + "holoClip(1, 2, vec(1,2,3), vec(0,0,1), noentity())", "error: Invalid entity!" },
		{ "void holoPos(index, vector position)", One + "holoPos(1, vec(5,6,7)) S = \"\" + holoPos(1):z()", "7" },
		{ "void holoPos(index, vector position)", One + "holoPos(1, vec(99999,0,0)) S = \"\" + holoPos(1):x()", "16384" },
		{ "void holoLocalPos(index, vector position)", One + "holoLocalPos(1, vec(5,6,7)) S = \"\" + holoPos(1):y()", "6" },
		{ "vector holoPos(index)", One + "S = \"\" + holoPos(1):x() + holoPos(9):x()", "00" },
		{ "void holoAng(index, angle ang)", One + "holoAng(1, ang(0,45,0)) S = \"\" + holoAng(1):yaw()", "45" },
		{ "void holoLocalAng(index, angle ang)", One + "holoLocalAng(1, ang(0,30,0)) S = \"\" + holoAng(1):yaw()", "30" },
		{ "angle holoAng(index)", One + "S = \"\" + holoAng(1):yaw() + holoAng(9):yaw()", "00" },
		{ "void holoColor(index, vector color)", One + "holoColor(1, vec(10,20,30)) S = \"\" + holoEntity(1):getColor():y() + \",\" + holoEntity(1):getAlpha()", "20,255" },
		{ "void holoColor(index, vector4 color)", One + "holoColor(1, vec4(10,20,30,40)) S = \"\" + holoEntity(1):getColor():x() + \",\" + holoEntity(1):getAlpha()", "10,40" },
		{ "void holoColor(index, vector color, alpha)", One + "holoColor(1, vec(10,20,30), 77) S = \"\" + holoEntity(1):getColor():z() + \",\" + holoEntity(1):getAlpha()", "30,77" },
		{ "void holoAlpha(index, alpha)", One + "holoColor(1, vec(10,20,30)) holoAlpha(1, 5) S = \"\" + holoEntity(1):getColor():x() + \",\" + holoEntity(1):getAlpha()", "10,5" },
		{ "void holoShadow(index, has_shadow)", One + "holoShadow(1, 0) S = \"ok\"", "ok" },
		{ "void holoDisableShading( index, disable )", One + "holoDisableShading(1, 1) S = \"ok\"", "ok" },
		{ "void holoInvertModel( index, enable )", One + "holoInvertModel(1, 1) S = \"ok\"", "ok" },
		{ "array holoModelList()", "S = \"\" + holoModelList():count()", "79" },
		{ "number holoModelAny()", "S = \"\" + holoModelAny()", "0" },
		{ "void holoModel(index, string model)", One + "holoModel(1, \"sphere\") S = holoEntity(1):model()", "models/holograms/sphere.mdl" },
		{ "void holoModel(index, string model)", One + "holoModel(1, \"models/props_c17/oildrum001.mdl\") S = holoEntity(1):model()", "models/holograms/cube.mdl" },
		{ "void holoModel(index, string model, skin)", One + "holoModel(1, \"hqsphere\", 2) S = holoEntity(1):model() + holoEntity(1):getSkin()", "models/holograms/hq_sphere.mdl2" },
		{ "void holoModel(index, string model, skin)", One + "holoModel(1, \"sphere\", 9) S = holoEntity(1):model() + holoEntity(1):getSkin()", "models/holograms/sphere.mdl0" },
		{ "void holoSkin(index, skin)", One + "holoSkin(1, 2.7) S = \"\" + holoEntity(1):getSkin()", "2" },
		{ "void holoMaterial(index, string material)", One + "holoMaterial(1, \"debug/white\") S = holoEntity(1):getMaterial()", "debug/white" },
		{ "void holoPlayerColor(index, vector color)", One + "holoPlayerColor(1, vec(255,0,51)) S = \"ok\"", "ok" },
		{ "void holoRenderFX(index, fx)", One + "holoRenderFX(1, 5) S = \"ok\"", "ok" },
		{ "void holoRenderFX(index, fx)", "!" + One + "holoRenderFX(1, 99)", "error: Cannot use that RenderFX!" },
		{ "void holoBodygroup(index, bgrp_id, bgrp_subid)", One + "holoBodygroup(1, 0, 2) S = \"ok\"", "ok" },
		{ "number holoBodygroups(index, bgrp_id)", One + "S = \"\" + holoBodygroups(1, 0) + holoBodygroups(1, 4)", "30" },
		{ "void holoVisible(index, entity ply, visible)", One + "holoVisible(1, E, 0) S = \"ok\"", "ok" },
		{ "void holoVisible(index, array players, visible)", One + "holoVisible(1, array(B, E, P), 0) S = \"ok\"", "ok" },
		{ "void holoParent(index, otherindex)", Two + "holoParent(1, 2) S = \"\" + holoEntity(1):parent():id()", "201" },
		{ "void holoParent(index, otherindex)", Two + "holoParent(1, 2) holoParent(2, 1) S = \"\" + holoEntity(2):parent():isValid()", "0" },
		{ "void holoParent(index, entity ent)", One + "holoParent(1, P) S = \"\" + holoEntity(1):parent():id()", "21" },
		{ "void holoParent(index, entity ent)", One + "holoParent(1, noentity()) S = \"\" + holoEntity(1):parent():isValid()", "0" },
		{ "void holoParentAttachment(index, entity ent, string attachmentName)", One + "holoParentAttachment(1, P, \"hand\") S = \"\" + holoEntity(1):parent():id()", "21" },
		{ "void holoParentAttachment(index, otherindex, string attachmentName)", Two + "holoParentAttachment(1, 2, \"hand\") S = \"\" + holoEntity(1):parent():id()", "201" },
		{ "void holoParentBone(index, entity ent, bone)", One + "holoParentBone(1, P, 1) S = \"\" + holoEntity(1):parent():id()", "21" },
		{ "void holoParentBone(index, otherindex, bone)", Two + "holoParentBone(1, 2, 1) S = \"\" + holoEntity(1):parent():id()", "201" },
		{ "void holoUnparent(index)", One + "holoParent(1, P) holoUnparent(1) S = \"\" + holoEntity(1):parent():isValid()", "0" },
		{ "void holoBonemerge(index, state)", One + "holoParent(1, P) holoBonemerge(1, 1) S = \"ok\"", "ok" },
		{ "entity holoEntity(index)", One + "S = \"\" + holoEntity(1):id()", "200" },
		{ "entity holoEntity(index)", "!holoEntity(3)", "error: Holo at index 3 does not exist!" },
		{ "number holoIndex(entity ent)", Two + "holoCreate(-3) S = \"\" + holoIndex(holoEntity(2)) + \",\" + holoIndex(holoEntity(-3)) + \",\" + holoIndex(P) + holoIndex(noentity())", "2,-3,00" },
		{ "void holoAnim(index, string animation)", One + "holoAnim(1, \"walk\") S = \"\" + holoAnimNum(1, \"walk\")", "2" },
		{ "void holoAnim(index, string animation)", "!" + One + "holoAnim(1, \"zz\")", "error: 'zz' does not exist on this model!" },
		{ "void holoAnim(index, string animation, frame)", One + "holoAnim(1, \"walk\", 0.5) S = \"\" + holoGetAnimFrame(1)", "0.5" },
		{ "void holoAnim(index, string animation, frame, rate)", One + "holoAnim(1, \"walk\", 3, 50) S = \"\" + holoGetAnimFrame(1)", "1" },
		{ "void holoAnim(index, animation)", One + "holoAnim(1, 1) S = \"ok\"", "ok" },
		{ "void holoAnim(index, animation, frame)", One + "holoAnim(1, 1, 0.25) S = \"\" + holoGetAnimFrame(1)", "0.25" },
		{ "number holoGetAnimFrame(index)", One + "S = \"\" + holoGetAnimFrame(1)", "0" },
		{ "void holoAnim(index, animation, frame, rate)", One + "holoAnim(1, 1, 0.75, 2) S = \"\" + holoGetAnimFrame(1)", "0.75" },
		{ "array holoGetAnims(index)", One + "S = \"\" + holoGetAnims(1):count() + holoGetAnims(1)[1, string]", "2idle" },
		{ "number holoAnimLength(index)", One + "S = \"\" + holoAnimLength(1)", "1.5" },
		{ "number holoAnimNum(index, string animation)", One + "S = \"\" + holoAnimNum(1, \"idle\") + holoAnimNum(1, \"zz\")", "1-1" },
		{ "number holoGetAnimGroundSpeed(index, string animation)", One + "S = \"\" + holoGetAnimGroundSpeed(1, \"walk\")", "20" },
		{ "number holoGetAnimGroundSpeed(index, string animation)", "!" + One + "holoGetAnimGroundSpeed(1, \"zz\")", "error: 'zz' does not exist on this model!" },
		{ "void holoSetAnimFrame(index, frame)", One + "holoSetAnimFrame(1, 0.4) S = \"\" + holoGetAnimFrame(1)", "0.4" },
		{ "void holoSetAnimSpeed(index, rate)", One + "holoSetAnimSpeed(1, 99) S = \"ok\"", "ok" },
		{ "number holoGetAnimGroundSpeed(index, animation)", One + "S = \"\" + holoGetAnimGroundSpeed(1, 2)", "20" },
		{ "void holoSetPose(index, string pose, value)", One + "holoSetPose(1, \"aim\", 45) S = \"\" + holoGetPose(1, \"aim\")", "45" },
		{ "number holoGetPose(index, string pose)", One + "S = \"\" + holoGetPose(1, \"aim\")", "0" },
		{ "number holoGetPose(index, string pose)", "!" + One + "holoGetPose(1, \"zz\")", "error: 'zz' pose parameter does not exist on this model!" },
		{ "array holoGetPoses(index)", One + "S = \"\" + holoGetPoses(1):count() + holoGetPoses(1)[2, string]", "2aim" },
		{ "vector2 holoGetPoseRange(index, string pose)", One + "S = \"\" + holoGetPoseRange(1, \"aim\"):y() + holoGetPoseRange(1, \"zz\"):y()", "900" },
		{ "vector2 holoGetPoseRange(index, string pose)", "!" + One + "holoGetPoseRange(1, \"zz\")", "error: 'zz' pose parameter doesn't exist on this model!" },
		{ "void holoClearPoses(index)", One + "holoSetPose(1, \"aim\", 45) holoClearPoses(1) S = \"\" + holoGetPose(1, \"aim\")", "0" },
	};

	static (GameScene Sc, string Result) Go( string code, System.Action<GameScene>? setup = null, System.Action<GameScene>? after = null )
	{
		var sc = new GameScene();
		sc.Prop.Bones.AddRange( new[] { "a", "b" } );
		setup?.Invoke( sc );
		bool strict = code.StartsWith( "!" );
		string c = strict ? code.Substring( 1 ) : code;
		// A strict row without S: its first statement sets S so a missing error shows.
		string r = sc.Run( (strict ? "!" : "") + c, after == null ? null : () => after( sc ) );
		return (sc, r);
	}

	/// <summary>The effect log of hologram 0 after the creation's own two entries (scale and bone-scale reset).</summary>
	static List<string> Fx( GameScene sc ) => sc.World.Holograms[0].Log.Skip( 2 ).ToList();

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( code ).Result );
	}

	[Fact]
	public void CreateSpawnsAtTheGivenPlaceWithTheModelAndResetsTheEffects()
	{
		var (sc, _) = Go( "holoCreate(1, vec(1,2,3), vec(2,2,2), ang(0,90,0), vec4(10,20,30,40), \"hq_sphere\") S = \"ok\"" );
		var h = sc.World.Holograms[0];
		Assert.Equal( "models/holograms/hq_sphere.mdl", h.Model );
		Assert.Equal( new Vec3( 1, 2, 3 ), h.Pos );
		Assert.Equal( 90, h.Yaw );
		Assert.Equal( new WireColor( 10, 20, 30, 40 ), h.Color );
		Assert.Equal( sc.Bob, h.Owner );
		Assert.Equal( new[] { "holoscale 2,2,2", "holobone -1 0,0,0" }, h.Log );
	}

	[Fact]
	public void CreatingAgainAtAnIndexReusesTheEntity()
	{
		var (sc, r) = Go( "holoCreate(1, vec(1,2,3)) holoCreate(1, vec(4,5,6), vec(1,1,1), ang(0,0,0), vec(0,0,0), \"cone\") S = \"\" + holoAmount()" );
		Assert.Equal( "1", r );
		Assert.Single( sc.World.Holograms );
		Assert.Equal( new Vec3( 4, 5, 6 ), sc.World.Holograms[0].Pos );
		Assert.Equal( "models/holograms/cone.mdl", sc.World.Holograms[0].Model );
	}

	[Fact]
	public void AModelOutsideTheListNeedsModelAnyAndAValidModel()
	{
		var old = HologramLib.ModelAny;
		try
		{
			HologramLib.ModelAny = 1;
			var (sc, r) = Go( "holoCreate(1) holoModel(1, \"models/props_c17/oildrum001.mdl\") holoCreate(2, vec(0,0,0), vec(1,1,1), ang(0,0,0), vec(0,0,0), \"models/bad.mdl\") S = holoEntity(1):model() + holoEntity(2):model()", s => s.World.BadModels.Add( "models/bad.mdl" ) );
			Assert.Equal( "models/props_c17/oildrum001.mdlmodels/holograms/cube.mdl", r );
			Assert.Contains( ("models/props_c17/oildrum001.mdl", 0.0), sc.World.ModelChecks );
		}
		finally { HologramLib.ModelAny = old; }
	}

	[Fact]
	public void SpawnsAreLimitedByTheBurstAmount()
	{
		var (_, r) = Go( "for (I = 1, 82) { holoCreate(I) } S = \"\" + holoAmount() + \",\" + holoRemainingSpawns() + \",\" + holoCanCreate()" );
		Assert.Equal( "80,0,0", r );
	}

	[Fact]
	public void TheSpawnCounterRefillsOverTime()
	{
		var sc = new GameScene();
		sc.Run( "if (Q == 1) { for (I = 1, 80) { holoCreate(I) } } else { S = \"\" + holoRemainingSpawns() }" );
		sc.Wire.SetTime( sc.Wire.CurTime + 1.5 );
		WireLib.TriggerInput( sc.Chip, "Q", 2.0 );
		Assert.Equal( "15", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void TheMaximumAmountStopsCreationAndThrowsInStrictMode()
	{
		var old = HologramLib.MaxHolos;
		try
		{
			HologramLib.MaxHolos = 2;
			Assert.Equal( "2,0", Go( "holoCreate(1) holoCreate(2) holoCreate(3) holoCreate(4) S = \"\" + holoAmount() + \",\" + holoEntity(3):isValid()" ).Result );
			Assert.Equal( "error: You've hit the maximum amount of holograms!", Go( "!holoCreate(1) holoCreate(2) holoCreate(3, vec(0,0,0))" ).Result );
			Assert.Equal( "0", Go( "holoCreate(1) holoCreate(2) S = \"\" + holoCanCreate()" ).Result );
		}
		finally { HologramLib.MaxHolos = old; }
	}

	[Fact]
	public void ABlockedPlayerCannotCreate()
	{
		var (sc, r) = Go( "holoCreate(1) S = \"\" + holoAmount()", s => HologramLib.ConCommand( s.Wire, null, "wire_holograms_block_id", new[] { "STEAM_0:1:2345" } ) );
		Assert.Equal( "0", r );
		Assert.Empty( sc.World.Holograms );
	}

	[Fact]
	public void BlockingByNameRemovesTheHologramsAndUnblockingAllowsThemAgain()
	{
		var sc = new GameScene();
		Assert.Equal( "1", sc.Run( "holoCreate(1) S = \"\" + holoAmount()" ) );
		HologramLib.ConCommand( sc.Wire, null, "wire_holograms_block", new[] { "bo" } );
		Assert.False( sc.World.Holograms[0].IsValid );
		Assert.Equal( "0", sc.Run( "holoCreate(1) S = \"\" + holoAmount()" ) );
		HologramLib.ConCommand( sc.Wire, sc.Bob, "wire_holograms_unblock", new[] { "BOB" } );
		sc.Bob.Admin = true;
		HologramLib.ConCommand( sc.Wire, sc.Bob, "wire_holograms_unblock_id", new[] { "STEAM_0:1:2345" } );
		Assert.Equal( "1", sc.Run( "holoCreate(1) S = \"\" + holoAmount()" ) );
	}

	[Fact]
	public void RemoveAllClearsEveryonesHolograms()
	{
		var sc = new GameScene();
		sc.Run( "holoCreate(1) holoCreate(2) S = \"ok\"" );
		HologramLib.ConCommand( sc.Wire, sc.Eve, "wire_holograms_remove_all", new string[0] );
		Assert.True( sc.World.Holograms.All( h => h.IsValid ) ); // Eve is not an admin
		HologramLib.ConCommand( sc.Wire, null, "wire_holograms_remove_all", new string[0] );
		Assert.True( sc.World.Holograms.All( h => !h.IsValid ) );
		Assert.Equal( "0", sc.Run( "S = \"\" + holoAmount()" ) );
	}

	[Fact]
	public void ARemovedHologramGivesItsSlotBack()
	{
		var sc = new GameScene();
		sc.Run( "if (Q == 1) { holoCreate(1) holoCreate(2) holoDelete(1) } else { S = \"\" + holoAmount() + holoEntity(1):isValid() }" );
		Assert.False( sc.World.Holograms[0].IsValid );
		EntityLib.EntityRemoved( sc.Wire, sc.World.Holograms[0] );
		WireLib.TriggerInput( sc.Chip, "Q", 2.0 );
		Assert.Equal( "10", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void RemovingTheChipRemovesItsHolograms()
	{
		var sc = new GameScene();
		sc.Run( "holoCreate(1) holoCreate(-1) S = \"ok\"" );
		sc.Chip.Remove();
		Assert.All( sc.World.Holograms, h => Assert.False( h.IsValid ) );
	}

	[Fact]
	public void GlobalHologramsAreSharedBetweenChipsOfOnePlayer()
	{
		var sc = new GameScene();
		sc.Run( "holoCreate(-1) S = \"ok\"" );
		var second = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		second.Setup( "@outputs S:string\nS = holoEntity(-1):id():toString() + \",\" + holoIndex(holoEntity(-1))" );
		Assert.False( second.HasError, second.LastError );
		Assert.Equal( "200,-1", (string)second.GetVar( "S" )! );
	}

	[Fact]
	public void ScaleAndBoneScaleReachTheEntityOnlyWhenTheyChange()
	{
		var (sc, _) = Go( One + "holoScale(1, vec(2,3,4)) holoScale(1, vec(2,3,4)) holoBoneScale(1, 1, vec(5,6,7)) holoBoneScale(1, 1, vec(500,6,7)) S = \"ok\"" );
		Assert.Equal( new[] { "holoscale 2,3,4", "holobone 1 5,6,7", "holobone 1 50,6,7" }, Fx( sc ) );
	}

	[Fact]
	public void ClipsAreSentWhenEnabledOrMoved()
	{
		var (sc, _) = Go( One + "holoClipEnabled(1, 1) holoClipEnabled(1, 1) holoClipEnabled(1, 2, 1) holoClipEnabled(1, 2, 0) holoClipEnabled(1, 9, 1) holoClip(1, vec(1,2,3), vec(0,0,1), 1) holoClip(1, vec(1,2,3), vec(0,0,1), 1) holoClip(1, 2, vec(4,5,6), vec(1,0,0), 0) holoClip(1, vec(7,8,9), vec(0,1,0), P) S = \"ok\"" );
		Assert.Equal( new[]
		{
			"holoclip 1 True", "holoclip 2 True", "holoclip 2 False",
			"holoclip 1 1,2,3 0,0,1 0", "holoclip 2 4,5,6 1,0,0 200", "holoclip 1 7,8,9 0,1,0 21",
		}, Fx( sc ) );
	}

	[Fact]
	public void ClipsAreCutOffAtTheClipAmountAndAnOptionalEnabledValueIsIgnored()
	{
		var (sc, _) = Go( One + "holoClipEnabled(1, 5, 1) holoClipEnabled(1, 6, 1) holoClipEnabled(1, 1, 7) S = \"ok\"" );
		Assert.Equal( new[] { "holoclip 5 True" }, Fx( sc ) );
	}

	[Fact]
	public void RecreatingAHologramTurnsOffItsClipsAndShowsItAgain()
	{
		var (sc, _) = Go( One + "holoClipEnabled(1, 1) holoVisible(1, E, 0) holoCreate(1) S = \"ok\"" );
		Assert.Equal( new[] { "holoclip 1 True", "holovis 2 False", "pos 0,0,0", "angles 0 0 0", "model models/holograms/cube.mdl", "holoclip 1 False", "holobone -1 0,0,0", "holovis 2 True" }, Fx( sc ) );
	}

	[Fact]
	public void VisibilityIsPerPlayerAndOnlyPlayersCount()
	{
		var (sc, _) = Go( One + "holoVisible(1, E, 0) holoVisible(1, E, 0) holoVisible(1, array(B, E, P), 1) holoVisible(1, P, 0) S = \"ok\"" );
		Assert.Equal( new[] { "holovis 2 False", "holovis 1 True", "holovis 2 True" }, Fx( sc ) );
	}

	[Fact]
	public void PlayerColorIsAFractionOf255()
	{
		var (sc, _) = Go( One + "holoPlayerColor(1, vec(255,0,51)) S = \"ok\"" );
		Assert.Equal( new[] { "holopcolor 1,0,0.2" }, Fx( sc ) );
	}

	[Fact]
	public void PositionAndAngleSettersSkipNaNAndClampPositions()
	{
		var (sc, _) = Go( One + "holoPos(1, vec(1,2,3)) holoPos(1, vec(0/0,0,0)) holoPos(1, vec(-99999,0,20000)) holoLocalPos(1, vec(4,5,6)) holoAng(1, ang(0/0,0,0)) holoAng(1, ang(1,2,3)) holoLocalAng(1, ang(4,5,6)) S = \"ok\"" );
		Assert.Equal( new[] { "pos 1,2,3", "pos -16384,0,16384", "localpos 4,5,6", "angles 1 2 3", "localang 4,5,6" }, Fx( sc ) );
	}

	[Fact]
	public void ShadowShadingAndInvertReachTheEntity()
	{
		var (sc, _) = Go( One + "holoShadow(1, 0) holoShadow(1, 2) holoDisableShading(1, 1) holoDisableShading(1, 2) holoInvertModel(1, 5) holoInvertModel(1, 0) S = \"ok\"" );
		Assert.Equal( new[] { "shadow False", "shadow True", "noshade True", "noshade False", "invert True", "invert False" }, Fx( sc ) );
	}

	[Fact]
	public void RenderFxAndBodygroupAreSet()
	{
		var (sc, _) = Go( One + "holoRenderFX(1, 24) holoBodygroup(1, 0, 2) S = \"ok\"" );
		Assert.Equal( 24, sc.World.Holograms[0].RenderFX );
		Assert.Equal( 2, sc.World.Holograms[0].Bodygroups[0] );
	}

	[Fact]
	public void ParentingUsesTheBoneOnlyWhenItExists()
	{
		var (sc, _) = Go( Two + "holoParentBone(1, P, 1) holoParentBone(2, P, 5) holoParentBone(2, P, -1) S = \"ok\"" );
		var h = sc.World.Holograms;
		Assert.Equal( new[] { "follow 21 1" }, h[0].Log.Skip( 2 ) );
		Assert.Equal( new[] { "parent 21" }, h[1].Log.Skip( 2 ).Take( 1 ) );
	}

	[Fact]
	public void AttachmentsAreSetAfterTheParent()
	{
		var (sc, _) = Go( One + "holoParentAttachment(1, P, \"hand\") holoParent(1, P) S = \"ok\"" );
		Assert.Equal( new[] { "parent 21", "attach hand", "parent 21" }, Fx( sc ) );
	}

	[Fact]
	public void UnparentClearsBonemergeAndBonemergeNeedsAParent()
	{
		var (sc, _) = Go( One + "holoBonemerge(1, 1) holoParent(1, P) holoBonemerge(1, 1) holoBonemerge(1, 0) holoUnparent(1) S = \"ok\"" );
		Assert.Equal( new[] { "parent 21", "addfx 129", "rmfx 129", "rmfx 129", "follow nil 0" }, Fx( sc ) );
	}

	[Fact]
	public void AnimationSetsSequenceCycleAndRate()
	{
		var (sc, _) = Go( One + "holoAnim(1, \"idle\") holoAnim(1, \"walk\", 0.5, 50) holoAnim(1, 2, -1, -50) holoSetAnimFrame(1, 7) holoSetAnimSpeed(1, 99) S = \"ok\"" );
		Assert.Equal( new[]
		{
			"seq idle", "cycle 0", "rate 1", "seq walk", "cycle 0.5", "rate 12", "seq 2", "cycle 0", "rate -12", "cycle 1", "rate 12",
		}, Fx( sc ) );
	}

	[Fact]
	public void ModelAndSkinGoThroughTheModelCheck()
	{
		var (sc, _) = Go( One + "holoModel(1, \"cube\", 2) holoSkin(1, 9) S = \"\" + holoEntity(1):getSkin()" );
		Assert.Equal( new[] { "model models/holograms/cube.mdl" }, Fx( sc ) );
		Assert.Equal( 0, sc.World.Holograms[0].Skin );
	}

	[Fact]
	public void ANonHologramHasNoIndexAndInvalidHolosGiveDefaults()
	{
		Assert.Equal( "0,0,0", Go( "S = \"\" + holoScale(1):x() + holoPos(1):x() + holoBodygroups(1, 0)".Replace( "+ holoPos", "+ \",\" + holoPos" ).Replace( "+ holoBodygroups", "+ \",\" + holoBodygroups" ) ).Result );
	}
}

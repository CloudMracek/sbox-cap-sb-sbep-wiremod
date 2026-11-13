using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>The Carter Addon Pack stools: the plain spawners as a theory, the ramps, generators, screens, controller and fading doors one by one.</summary>
public class CapToolTests
{
	static FakeToolEnv Mk( string name ) => new( ToolRegistry.Create( name )! );
	static readonly Vec3 Up = new( 0, 0, 1 );
	static int idx = 1400;

	static FakeEntity Prop( FakeToolEnv env, string cls, bool phys = true )
	{
		var p = new FakePhysics();
		return new FakeEntity( idx++, cls ) { Phys = phys ? p : null, PhysObjects = new List<FakePhysics?> { p }, Owner = env.Player };
	}

	[Fact]
	public void AllFortyCapToolsAreRegistered()
	{
		var names = new[] { "anim_ramps", "ashen_weapon", "asuran_zpm_hub", "atlantis_light", "atlantis_zpm_hub", "bearing", "braziers", "cap_creator", "capdoors", "capdoors_contr", "cappanel", "controlpanel", "drones", "floorchevron", "goauld_iris", "gravitycontroller", "jamming", "janus_door", "naq_bottle", "naq_gen_mks", "naqbomb", "non_anim_ramps", "ring_ramps", "sgc_screen", "sgc_zpm_hub", "shield_door", "staff_weapon", "stargate_cloaking", "stargate_dhd", "stargate_iris", "stargate_shield", "stargate_shield_identifier", "supergate_dhd", "tampered_zpm", "tokra_shield_emmiter", "tokra_shield_key", "tollan_disabler", "wraith_bomb", "wraith_harvester", "zpm_mk3" };
		Assert.Equal( 40, names.Length );
		foreach ( var n in names )
		{
			var t = ToolRegistry.Create( n );
			Assert.NotNull( t );
			Assert.Equal( n, t!.Mode );
			Assert.StartsWith( "CAP ", t.Category );
		}
	}

	[Theory]
	[InlineData( "ashen_weapon", "ashen_defence", "models/Madman07/ashen_defence/ashen_defence.mdl" )]
	[InlineData( "asuran_zpm_hub", "asuran_zpm_hub", "models/pg_props/pg_stargate/pg_asuran_hub.mdl" )]
	[InlineData( "atlantis_light", "atlantis_light", "models/Madman07/wall_decoration/decoration1.mdl" )]
	[InlineData( "atlantis_zpm_hub", "zpmhub", "models/pg_props/pg_zpm/pg_zpm_hub.mdl" )]
	[InlineData( "bearing", "bearing", "models/Iziraider/gatebearing/bearing.mdl" )]
	[InlineData( "braziers", "brazier", "models/Boba_Fett/props/brazier.mdl" )]
	[InlineData( "capdoors", "cap_doors_frame", "models/cryptalchemy_models/destiny/bridge_door/bridge_door.mdl" )]
	[InlineData( "capdoors_contr", "cap_doors_contr", "models/iziraider/destinybutton/destinybutton.mdl" )]
	[InlineData( "cappanel", "cap_console", "models/MarkJaw/ancient_console/console.mdl" )]
	[InlineData( "controlpanel", "control_panel", "models/madman07/ring_panel/goauld_panel.mdl" )]
	[InlineData( "drones", "drone_launcher", "models/props_trainstation/trashcan_indoor001b.mdl" )]
	[InlineData( "floorchevron", "floorchevron", "models/The_Sniper_9/Universe/Stargate/floorchevron.mdl" )]
	[InlineData( "goauld_iris", "goauld_iris", "" )]
	[InlineData( "jamming", "jamming_device", "models/micropro/shield_gen.mdl" )]
	[InlineData( "naq_bottle", "naquadah_bottle", "models/sandeno/naquadah_bottle.mdl" )]
	[InlineData( "naqbomb", "naquadah_bomb", "models/MarkJaw/gate_buster.mdl" )]
	[InlineData( "sgc_zpm_hub", "sgc_zpm_hub", "models/micropro/zpmslot/zpm_slot.mdl" )]
	[InlineData( "staff_weapon", "staff_weapon_glider", "models/votekick/s_turret.mdl" )]
	[InlineData( "stargate_cloaking", "cloaking_generator", "models/props_c17/clock01.mdl" )]
	[InlineData( "stargate_dhd", "mobile_dhd", "models/props_c17/clock01.mdl" )]
	[InlineData( "stargate_iris", "stargate_iris", "models/zup/Stargate/iris.mdl" )]
	[InlineData( "stargate_shield", "shield_generator", "models/micropro/shield_gen.mdl" )]
	[InlineData( "stargate_shield_identifier", "shield_identifier", "models/props_lab/reciever01b.mdl" )]
	[InlineData( "supergate_dhd", "supergate_dhd", "models/Madman07/supergate_dhd/supergate_dhd.mdl" )]
	[InlineData( "tampered_zpm", "tampered_zpm", "models/pg_props/pg_zpm/pg_zpm.mdl" )]
	[InlineData( "tokra_shield_emmiter", "tokra_emmiter", "models/Madman07/tokra_shield/generator.mdl" )]
	[InlineData( "tokra_shield_key", "tokra_key", "models/Madman07/tokra_shield/controller.mdl" )]
	[InlineData( "tollan_disabler", "tollan_disabler", "models/Iziraider/disabler/disabler.mdl" )]
	[InlineData( "wraith_bomb", "wraith_bomb", "models/Assassin21/wraith_bomb/stunner_bomb.mdl" )]
	[InlineData( "wraith_harvester", "wraith_harvester", "models/props_c17/lampshade001a.mdl" )]
	[InlineData( "zpm_mk3", "zpm_mk3", "models/pg_props/pg_zpm/pg_zpm.mdl" )]
	public void SpawnerLeftClickMakesTheEntityPlacedOnTheSurface( string tool, string cls, string model )
	{
		var env = Mk( tool );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 10, 20, 30 ), Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( cls, e.ClassName );
		Assert.Equal( model, e.Model );
		Assert.Equal( new Vec3( 10, 20, 33 ), e.Pos ); // hitpos - normal * OBBMins.z
		Assert.Contains( "limit " + cls, env.Log );
		Assert.Single( env.Undos );
		Assert.Contains( "cleanup " + cls, env.Log );
		Assert.False( ((FakePhysics)e.Phys!).MotionEnabled ); // nothing to weld to: frozen
	}

	[Theory]
	[InlineData( "ashen_weapon" )]
	[InlineData( "asuran_zpm_hub" )]
	[InlineData( "atlantis_light" )]
	[InlineData( "atlantis_zpm_hub" )]
	[InlineData( "bearing" )]
	[InlineData( "braziers" )]
	[InlineData( "capdoors" )]
	[InlineData( "capdoors_contr" )]
	[InlineData( "cappanel" )]
	[InlineData( "controlpanel" )]
	[InlineData( "drones" )]
	[InlineData( "floorchevron" )]
	[InlineData( "goauld_iris" )]
	[InlineData( "jamming" )]
	[InlineData( "naq_bottle" )]
	[InlineData( "naqbomb" )]
	[InlineData( "sgc_zpm_hub" )]
	[InlineData( "staff_weapon" )]
	[InlineData( "stargate_cloaking" )]
	[InlineData( "stargate_dhd" )]
	[InlineData( "stargate_iris" )]
	[InlineData( "stargate_shield_identifier" )]
	[InlineData( "supergate_dhd" )]
	[InlineData( "tampered_zpm" )]
	[InlineData( "tollan_disabler" )]
	[InlineData( "wraith_bomb" )]
	[InlineData( "wraith_harvester" )]
	[InlineData( "zpm_mk3" )]
	public void SpawnerRefusesPlayersItsOwnClassAndTheLimit( string tool )
	{
		var env = Mk( tool );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakePlayer( 9, "x" ), Up, Up ) ) );
		env.LimitReached = true;
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		env.LimitReached = false;
		Assert.Empty( env.Made );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
	}

	[Fact]
	public void AutoweldWeldsToTheHitEntityOtherwiseFreezes()
	{
		var env = Mk( "zpm_mk3" );
		var target = Prop( env, "prop_physics" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( target, Vec3.Zero, Up ) ) );
		Assert.Contains( "weld bone=0 world=False", env.Log );
		Assert.Equal( ("zpm_mk3", 2), env.Undos.Single() ); // entity + weld
		env.ConVars.Set( "autoweld", "0" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( target, Vec3.Zero, Up ) ) );
		Assert.False( ((FakePhysics)env.Made[1].Phys!).MotionEnabled );
		Assert.Equal( 1, env.Log.Count( l => l.StartsWith( "weld" ) ) );
	}

	[Fact]
	public void EntityDataIsTheNumericConvars()
	{
		var env = Mk( "stargate_shield" );
		env.ConVars.Set( "size", "250" );
		env.ConVars.Set( "immunity", "1" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		var s = env.Tool.GetConVars();
		Assert.Equal( 250.0, s["size"] );
		Assert.Equal( 39.0, s["toggle"] );
		Assert.False( s.ContainsKey( "model" ) );
		Assert.False( s.ContainsKey( "autoweld" ) );
	}

	[Fact]
	public void StargateShieldRefusesPlayersAndTheLimitButUpdatesItsOwnClass()
	{
		// stargate_shield.lua: a hit on a shield_generator updates it (return true), no second one is spawned
		var env = Mk( "stargate_shield" );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakePlayer( 9, "x" ), Up, Up ) ) );
		env.LimitReached = true;
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		env.LimitReached = false;
		Assert.Empty( env.Made );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
	}

	[Theory]
	[InlineData( "tokra_shield_emmiter" )]
	[InlineData( "tokra_shield_key" )]
	public void TokraShieldToolsRefusePlayersAndTheLimitOnlyLikeTheLua( string tool )
	{
		// tokra_shield_emmiter.lua / tokra_shield_key.lua have no own-class refusal
		var env = Mk( tool );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakePlayer( 9, "x" ), Up, Up ) ) );
		env.LimitReached = true;
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		env.LimitReached = false;
		Assert.Empty( env.Made );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
	}

	[Fact]
	public void GroundPlacementTurnsTowardsThePlayer()
	{
		var env = Mk( "zpm_mk3" );
		env.Player.Aim = new Vec3( 0, 1, 0 ); // looking along +y: yaw 90
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Contains( "ang=", env.Log.First( l => l.StartsWith( "make" ) ) );
		Assert.Equal( 270, env.Made[0].Yaw, 3 );
	}

	// ---- ramps ----

	[Theory]
	[InlineData( "models/markjaw/2010_ramp.mdl", "future_ramp", 145 )]
	[InlineData( "models/iziraider/ramp2/ramp2.mdl", "ramp_2", -5 )]
	[InlineData( "models/zup/ramps/sgc_ramp.mdl", "sgc_ramp", 148 )]
	[InlineData( "models/boba_fett/ramps/ramp8.mdl", "goauld_ramp", 0 )]
	[InlineData( "models/not/listed.mdl", "future_ramp", 145 )]
	public void AnimRampsChooseTheClassAndHeightByModel( string model, string cls, double z )
	{
		var env = Mk( "anim_ramps" );
		env.ConVars.Set( "model", model );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 1, 2, 3 ), Up ) ) );
		Assert.Equal( cls, env.Made.Single().ClassName );
		Assert.Equal( new Vec3( 1, 2, 3 + z ), env.Made[0].Pos );
		Assert.Contains( "limit anim_ramps", env.Log );
	}

	[Theory]
	[InlineData( "non_anim_ramps", "models/iziraider/ramp1/ramp1.mdl" )]
	[InlineData( "ring_ramps", "models/madman07/spawn_ramp/spawn_ring.mdl" )]
	public void StaticRampsSpawnTheRampClassAtTheHitPosition( string tool, string model )
	{
		var env = Mk( tool );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 5, 6, 7 ), Up ) ) );
		Assert.Equal( "ramp", env.Made.Single().ClassName );
		Assert.Equal( model, env.Made[0].Model );
		Assert.Equal( new Vec3( 5, 6, 7 ), env.Made[0].Pos );
		Assert.Equal( 180, env.Made[0].Yaw, 3 ); // faces back along the aim
	}

	// ---- naquadah generators ----

	[Theory]
	[InlineData( "models/naquada-reactor.mdl", "naquadah_generator" )]
	[InlineData( "models/MarkJaw/naquadah_generator.mdl", "naq_gen_mk2" )]
	public void NaqGenToolPicksTheGeneratorByModel( string model, string cls )
	{
		var env = Mk( "naq_gen_mks" );
		env.ConVars.Set( "model", model );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Equal( cls, env.Made.Single().ClassName );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, Up ) ) );
	}

	[Fact]
	public void NaqGenRightClickRefillsAQuarterEveryThirtySeconds()
	{
		var env = Mk( "naq_gen_mks" );
		var tool = (NaqGenMksTool)env.Tool;
		env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		var gen = env.Made[0];
		var dev = (CapEntityDevice)env.Devices[gen];
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( new FakePlayer( 9, "p" ), Vec3.Zero, Up ) ) );
		tool.Now = 100;
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( gen, Vec3.Zero, Up ) ) );
		Assert.Equal( 2500, dev.Energy );
		tool.Now = 110;
		env.Tool.RightClick( FakeToolEnv.Hit( gen, Vec3.Zero, Up ) );
		Assert.Equal( 2500, dev.Energy ); // too soon
		tool.Now = 131;
		env.Tool.RightClick( FakeToolEnv.Hit( gen, Vec3.Zero, Up ) );
		Assert.Equal( 5000, dev.Energy );
	}

	// ---- sgc screen ----

	[Fact]
	public void SgcScreenLeftMakesAMonitorRightAServer()
	{
		var env = Mk( "sgc_screen" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Equal( new[] { "sgc_monitor", "sgc_server" }, env.Made.Select( m => m.ClassName ).ToArray() );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, Up ) ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( env.Made[1], Vec3.Zero, Up ) ) );
		env.LimitReached = true;
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
	}

	// ---- gravity controller ----

	[Fact]
	public void GravityControllerSpawnsWeldedAndNoCollided()
	{
		var env = Mk( "gravitycontroller" );
		var target = Prop( env, "prop_physics" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( target, Vec3.Zero, Up ) ) );
		Assert.Equal( "gravitycontroller", env.Made.Single().ClassName );
		Assert.Contains( "nocollide", env.Log );
		Assert.Equal( ("gravitycontroller", 3), env.Undos.Single() );
	}

	[Fact]
	public void GravityControllerLeftClickOnAControllerUpdatesIt()
	{
		var env = Mk( "gravitycontroller" );
		env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		env.ConVars.Set( "fWeight", "9999" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
		Assert.Contains( "setup gravitycontroller", env.Log );
		Assert.Equal( 500, ((FakePhysics)env.Made[0].Phys!).Mass );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakePlayer( 9, "x" ), Up, Up ) ) );
	}

	[Fact]
	public void GravityControllerSgaPowerNodeOffsetsAreThreeSlots()
	{
		Assert.Equal( 3, GravityControllerTool.PowerNodes.Length );
		Assert.Equal( (-135.0, 0.0, 180.0), GravityControllerTool.PowerNodes[0] );
	}

	// ---- fading doors ----

	[Fact]
	public void JanusDoorStoresTheFadingDoorOnAProp()
	{
		var env = Mk( "janus_door" );
		var p = Prop( env, "prop_physics" );
		env.ConVars.Set( "toggle", "1" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( p, Vec3.Zero, Up ) ) );
		var (name, data) = env.Modifiers.Single();
		Assert.Equal( "FadingDoor", name );
		Assert.Equal( 5.0, data["key"] );
		Assert.Equal( true, data["toggle"] );
		Assert.Equal( false, data["reversed"] );
		Assert.Equal( ("fading_door", 1), env.Undos.Single() );
		Assert.Contains( "Janus Door has been created!", env.Notes );
	}

	[Fact]
	public void ShieldDoorAlsoStoresItsColour()
	{
		var env = Mk( "shield_door" );
		env.ConVars.Set( "r", "51" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( Prop( env, "prop_physics" ), Vec3.Zero, Up ) ) );
		var data = env.Modifiers.Single().Data;
		Assert.Equal( 0.2, (double)data["r"], 6 );
		Assert.Equal( 1.0, data["g"] );
	}

	[Theory]
	[InlineData( "janus_door" )]
	[InlineData( "shield_door" )]
	public void FadingDoorsRefuseThePlayerWorldAndNothing( string tool )
	{
		var env = Mk( tool );
		Assert.False( env.Tool.LeftClick( new TraceResult() ) );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakePlayer( 9, "x" ), Vec3.Zero, Up ) ) );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakeEntity( idx++, "worldspawn" ) { World = true }, Vec3.Zero, Up ) ) );
		Assert.Empty( env.Modifiers );
	}

	// ---- cap_creator ----

	[Fact]
	public void CapCreatorSpawnsTheNamedEntity()
	{
		var env = Mk( "cap_creator" );
		env.ConVars.Set( "name", "stargate_sg1" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 1, 1, 1 ), Up ) ) );
		Assert.Equal( "stargate_sg1", env.Made.Single().ClassName );
		env.ConVars.Set( "type", "1" ); // vehicles are not entities here
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
	}
}

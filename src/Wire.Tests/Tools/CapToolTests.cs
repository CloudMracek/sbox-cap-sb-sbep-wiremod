using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Tools;
using Wire.Tools.CapStools;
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
	[InlineData( "ashen_weapon", "ashen_defence", "models/Madman07/ashen_defence/ashen_defence.mdl", 33 )]
	[InlineData( "asuran_zpm_hub", "asuran_zpm_hub", "models/pg_props/pg_stargate/pg_asuran_hub.mdl", 30 )]
	[InlineData( "atlantis_light", "atlantis_light", "models/Madman07/wall_decoration/decoration1.mdl", 33 )]
	[InlineData( "atlantis_zpm_hub", "zpmhub", "models/pg_props/pg_zpm/pg_zpm_hub.mdl", 30 )]
	[InlineData( "braziers", "brazier", "models/Boba_Fett/props/brazier.mdl", 33 )]
	[InlineData( "capdoors", "cap_doors_frame", "models/cryptalchemy_models/destiny/bridge_door/bridge_door_frame.mdl", 33 )]
	[InlineData( "capdoors_contr", "cap_doors_contr", "models/iziraider/destinybutton/destinybutton.mdl", 33 )]
	[InlineData( "cappanel", "cap_console", "models/MarkJaw/ancient_console/console.mdl", 33 )]
	[InlineData( "controlpanel", "control_panel", "models/madman07/ring_panel/goauld_panel.mdl", 21 )]
	[InlineData( "drones", "drone_launcher", "models/props_trainstation/trashcan_indoor001b.mdl", 33 )]
	[InlineData( "jamming", "jamming_device", "models/micropro/shield_gen.mdl", 33 )]
	[InlineData( "naq_bottle", "naquadah_bottle", "models/sandeno/naquadah_bottle.mdl", 33 )]
	[InlineData( "naqbomb", "naquadah_bomb", "models/MarkJaw/gate_buster.mdl", 33 )]
	[InlineData( "sgc_zpm_hub", "sgc_zpm_hub", "models/micropro/zpmslot/zpm_slot.mdl", 30 )]
	[InlineData( "staff_weapon", "staff_weapon_glider", "models/votekick/s_turret.mdl", 33 )]
	[InlineData( "stargate_cloaking", "cloaking_generator", "models/props_c17/clock01.mdl", 33 )]
	[InlineData( "stargate_dhd", "mobile_dhd", "models/props_c17/clock01.mdl", 33 )]
	[InlineData( "stargate_shield", "shield_generator", "models/micropro/shield_gen.mdl", 33 )]
	[InlineData( "stargate_shield_identifier", "shield_identifier", "models/props_lab/reciever01b.mdl", 33 )]
	[InlineData( "tampered_zpm", "tampered_zpm", "models/pg_props/pg_zpm/pg_zpm.mdl", 33 )]
	[InlineData( "tokra_shield_emmiter", "tokra_emmiter", "models/Madman07/tokra_shield/generator.mdl", 33 )]
	[InlineData( "tokra_shield_key", "tokra_key", "models/Madman07/tokra_shield/controller.mdl", 33 )]
	[InlineData( "tollan_disabler", "tollan_disabler", "models/Iziraider/disabler/disabler.mdl", 33 )]
	[InlineData( "wraith_bomb", "wraith_bomb", "models/Assassin21/wraith_bomb/stunner_bomb.mdl", 33 )]
	[InlineData( "wraith_harvester", "wraith_harvester", "models/props_c17/lampshade001a.mdl", 33 )]
	[InlineData( "zpm_mk3", "zpm_mk3", "models/pg_props/pg_zpm/pg_zpm.mdl", 33 )]
	public void SpawnerLeftClickMakesTheEntityPlacedOnTheSurface( string tool, string cls, string model, double z )
	{
		var env = Mk( tool );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 10, 20, 30 ), Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( cls, e.ClassName );
		Assert.Equal( model, e.Model );
		Assert.Equal( new Vec3( 10, 20, z ), e.Pos ); // hitpos - normal * OBBMins.z, or the stool's own offset (SpawnSENT / list Position / SetPos)
		Assert.Contains( "limit " + cls, env.Log );
		Assert.Single( env.Undos );
		Assert.Contains( "cleanup " + cls, env.Log );
		Assert.False( ((FakePhysics)e.Phys!).MotionEnabled ); // nothing to weld to: frozen
	}

	static readonly (string Tool, string How)[] OwnClass =
	{
		("ashen_weapon", "refuse"),
		("asuran_zpm_hub", "refuse"),
		("atlantis_zpm_hub", "refuse"),
		("sgc_zpm_hub", "refuse"),
		("controlpanel", "refuse"),
		("drones", "refuse"),
		("naq_bottle", "refuse"),
		("tampered_zpm", "refuse"),
		("zpm_mk3", "refuse"),
		("stargate_shield", "refuse"),
		("stargate_shield_identifier", "refuse"),
		("tokra_shield_emmiter", "refuse"),
		("tokra_shield_key", "refuse"),
		("atlantis_light", "update"),
		("jamming", "update"),
		("tollan_disabler", "update"),
		("staff_weapon", "update"),
		("stargate_cloaking", "update"),
		("wraith_harvester", "update"),
		("stargate_dhd", "update"),
		("braziers", "spawn"),
		("capdoors", "spawn"),
		("capdoors_contr", "spawn"),
		("cappanel", "spawn"),
		("naqbomb", "spawn"),
		("wraith_bomb", "spawn"),
	};

	[Theory]
	[InlineData( "ashen_weapon" )]
	[InlineData( "asuran_zpm_hub" )]
	[InlineData( "atlantis_light" )]
	[InlineData( "atlantis_zpm_hub" )]
	[InlineData( "braziers" )]
	[InlineData( "capdoors" )]
	[InlineData( "capdoors_contr" )]
	[InlineData( "cappanel" )]
	[InlineData( "controlpanel" )]
	[InlineData( "drones" )]
	[InlineData( "jamming" )]
	[InlineData( "naq_bottle" )]
	[InlineData( "naqbomb" )]
	[InlineData( "sgc_zpm_hub" )]
	[InlineData( "staff_weapon" )]
	[InlineData( "stargate_cloaking" )]
	[InlineData( "stargate_dhd" )]
	[InlineData( "stargate_shield_identifier" )]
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
		// what the Lua does on an entity of its own class: refuse, update it, answer true, or (no check at all) spawn again
		var own = Assert.Single( OwnClass.Where( o => o.Tool == tool ) ).How;
		var again = env.Tool.LeftClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, Up ) );
		Assert.Equal( own != "refuse", again );
		Assert.Equal( own == "spawn" ? 2 : 1, env.Made.Count );
	}

	/// <summary>These four need a gate under the crosshair: the Lua refuses players and a click on nothing (it answers nil).</summary>
	[Theory]
	[InlineData( "floorchevron" )]
	[InlineData( "goauld_iris" )]
	[InlineData( "stargate_iris" )]
	[InlineData( "supergate_dhd" )]
	public void GateBoundSpawnersRefusePlayersAndAClickOnNothing( string tool )
	{
		var env = Mk( tool );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakePlayer( 9, "x" ), Up, Up ) ) );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Empty( env.Made );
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
		Assert.Equal( 270, (env.Made[0].Yaw % 360 + 360) % 360, 3 ); // the Lua angle is normalised to -180..180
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
	[InlineData( "non_anim_ramps", "models/iziraider/ramp1/ramp1.mdl", 10 )] // no list Position: SpawnSENT puts it at hitpos - normal * OBBMins.z
	[InlineData( "ring_ramps", "models/madman07/spawn_ramp/spawn_ring.mdl", 10 )] // the Ring list entries are {}: no Position either
	public void StaticRampsSpawnTheRampClassAtTheHitPosition( string tool, string model, double z )
	{
		var env = Mk( tool );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 5, 6, 7 ), Up ) ) );
		Assert.Equal( "ramp", env.Made.Single().ClassName );
		Assert.Equal( model, env.Made[0].Model );
		Assert.Equal( new Vec3( 5, 6, z ), env.Made[0].Pos );
		Assert.Equal( 180, System.Math.Abs( env.Made[0].Yaw ), 3 ); // faces back along the aim (the Lua angle is normalised to -180..180)
	}

	// ---- bearing (bearing.lua: only on a stargate_universe, one bearing per gate) ----

	[Fact]
	public void BearingNeedsAUniverseGateAndSpawnsAboveIt()
	{
		var env = Mk( "bearing" );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 10, 20, 30 ), Up ) ) ); // the world: stool_bearing_err
		var other = new FakeEntity( 90, "stargate_sg1" ) { Pos = new Vec3( 1, 2, 3 ) };
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( other, other.Pos, Up ) ) );
		Assert.Empty( env.Made );
		var gate = new FakeEntity( 91, "stargate_universe" ) { Pos = new Vec3( 100, 200, 300 ) };
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( gate, gate.Pos, Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "bearing", e.ClassName );
		Assert.Equal( "models/Iziraider/gatebearing/bearing.mdl", e.Model );
		Assert.Equal( gate.LocalToWorld( new Vec3( 2, 0, 136 ) ), e.Pos );
		Assert.Contains( "limit bearing", env.Log );
		Assert.Single( env.Undos );
		// on a bearing itself the Lua answers true without spawning
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( e, e.Pos, Up ) ) );
		Assert.Single( env.Made );
	}

	// ---- naquadah generators ----

	[Theory]
	[InlineData( "models/naquada-reactor.mdl", "naquadah_generator" )]
	[InlineData( "models/markjaw/naquadah_generator.mdl", "naq_gen_mk2" )]
	// the tool's own default model is spelt "MarkJaw", the Lua compares case sensitively with "markjaw": it makes the first generator
	[InlineData( "models/MarkJaw/naquadah_generator.mdl", "naquadah_generator" )]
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
		env.World.TickInterval = 1;
		env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		var gen = env.Made[0];
		// ent.Energy / ent.MaxEnergy belong to the entity class; the stool's field table stands in for them here.
		BatchC.Fields.Set( gen, "Energy", 0.0 );
		BatchC.Fields.Set( gen, "MaxEnergy", 10000.0 );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( new FakePlayer( 9, "p" ), Vec3.Zero, Up ) ) );
		env.World.Tick();
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( gen, Vec3.Zero, Up ) ) );
		Assert.Equal( 2500, BatchC.Fields.Number( gen, "Energy" ) );
		for ( int i = 0; i < 10; i++ ) env.World.Tick();
		env.Tool.RightClick( FakeToolEnv.Hit( gen, Vec3.Zero, Up ) );
		Assert.Equal( 2500, BatchC.Fields.Number( gen, "Energy" ) ); // too soon
		for ( int i = 0; i < 21; i++ ) env.World.Tick();
		env.Tool.RightClick( FakeToolEnv.Hit( gen, Vec3.Zero, Up ) );
		Assert.Equal( 5000, BatchC.Fields.Number( gen, "Energy" ) );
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
		var phys = (FakePhysics)env.Made[0].Phys!;
		var mass = phys.Mass;
		env.ConVars.Set( "fWeight", "9999" ); // the Lua reads convtable (kept up to date by the client panel), not the convar: fWeight stays 0 and nothing is set
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
		Assert.Equal( mass, phys.Mass );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakePlayer( 9, "x" ), Up, Up ) ) );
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
		Assert.Equal( "Fading Door", name );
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
		var worldEnt = new FakeEntity( idx++, "worldspawn" ) { World = true };
		Assert.False( env.Tool.LeftClick( new TraceResult { Hit = true, Entity = worldEnt, HitWorld = true, HitNormal = Up } ) );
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

using System;
using System.Linq;
using Wire.Cap;
using Wire.Cap.Dhd;
using Wire.Cap.Rings;
using Wire.Cap.Stargate;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tests.Tools;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>cap_creator (CAP_Spawn_SENT) runs the translated ENT:SpawnFunction of the class: its position, angle and snapping, on the stool's engine entity.</summary>
public class CapCreatorSpawnFunctionTests
{
	static readonly Vec3 Up = new( 0, 0, 1 );

	static FakeToolEnv Mk( string cls, Vec3 aim )
	{
		var env = new FakeToolEnv( ToolRegistry.Create( "cap_creator" )! );
		env.World.TickInterval = 0.05;
		env.ConVars.Set( "name", cls );
		env.Player.Aim = aim;
		return env;
	}

	static void Run( FakeToolEnv env, double seconds ) { for ( int i = 0; i < seconds / env.World.TickInterval; i++ ) env.World.Tick(); }

	/// <summary>The classes whose lua/entities file defines ENT:SpawnFunction and that are translated (sources/RafaelDeJongh_cap).</summary>
	public static readonly string[] Translated =
	{
		"atlantis_transporter", "destiny_console", "dhd_atlantis", "dhd_city", "dhd_concept", "dhd_infinity", "dhd_sg1", "dhd_universe", "event_horizon",
		"future_ramp", "gate_overloader", "goauld_ramp", "icarus_ramp", "iris_computer", "kino_dispenser", "malp", "puddle_jumper", "ramp", "ramp_2",
		"ring_base_ancient", "ring_base_goauld", "ring_base_ori", "ring_panel_ancient", "ring_panel_goauld", "ring_panel_ori", "sgc_monitor", "sgc_ramp",
		"sgc_server", "sgu_ramp", "shield_core", "shield_identifier", "stargate_asuran", "stargate_atlantis", "stargate_infinity", "stargate_movie",
		"stargate_orlin", "stargate_sg1", "stargate_supergate", "stargate_tollan", "stargate_universe", "stationary_railgun", "transporter",
	};

	[Fact]
	public void EveryTranslatedSpawnFunctionIsStoredWithItsClass()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		CapSentClasses.Load( w );
		var missing = Translated.Where( c => scripted_ents.GetStored( c )?.SpawnFunction == null ).ToList();
		Assert.Empty( missing );
	}

	[Fact]
	public void TheDhdIsPlacedByItsSpawnFunction()
	{
		var env = Mk( "dhd_sg1", new Vec3( 0, 1, 0 ) ); // aim yaw 90
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 100, 200, 0 ), Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "dhd_sg1", e.ClassName );
		Assert.Equal( 100, e.Pos.X, 6 ); Assert.Equal( 200, e.Pos.Y, 6 ); Assert.Equal( -14.8, e.Pos.Z, 6 ); // tr.HitPos - Vector(0,0,7.8+7)
		Assert.Equal( new Ang( 15, 270, 0 ), e.AnglesSet ); // ang.p = 15; ang.r = 0; ang.y = (ang.y+180) % 360
		Run( env, 0.2 );
		// the gate host books the DHD the SpawnFunction made: no second scripted entity on the engine entity
		var d = (CapEntityDevice)env.Devices[e];
		var dhd = Assert.IsType<DhdSg1>( GateHost.For( env.World ).DhdOf( d ) );
		Assert.Same( e, dhd.Backing );
		Assert.Single( ents.FindByClass( "dhd_sg1" ) );
		Assert.Contains( env.Undos, u => u.Name == "SENT" );
	}

	[Fact]
	public void TheDhdSnapsOntoTheRampItIsSpawnedOn()
	{
		var env = Mk( "dhd_sg1", new Vec3( 1, 0, 0 ) );
		var ramp = new FakeEntity( 900, "prop_physics" ) { Model = "models/iziraider/ramp1/ramp1.mdl", Pos = new Vec3( 100, 0, 0 ), Yaw = 30, Phys = new FakePhysics() };
		env.Game.All.Add( ramp );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( ramp, new Vec3( 120, 5, 10 ), Up ) ) );
		var e = Assert.Single( env.Made );
		// CartersRampsDHD: SetPos( e:LocalToWorld( Vector(300,0,5) ) ); SetAngles( e:GetAngles() + Angle(15,0,0) )
		var rad = 30 * Math.PI / 180;
		Assert.Equal( 100 + 300 * Math.Cos( rad ), e.Pos.X, 4 );
		Assert.Equal( 300 * Math.Sin( rad ), e.Pos.Y, 4 );
		Assert.Equal( 5, e.Pos.Z, 4 );
		Assert.Equal( new Ang( 15, 30, 0 ), e.AnglesSet );
		Assert.False( ramp.Phys!.MotionEnabled ); // Freeze ramp
	}

	[Fact]
	public void TheGateIsMadeOnceAndGetsItsAddress()
	{
		var env = Mk( "stargate_sg1", new Vec3( -1, 0, 0 ) ); // aim yaw 180
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 0, 0, 0 ), Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( 90, e.Pos.Z, 6 ); // t.HitPos + Vector(0,0,90)
		Assert.Equal( new Ang( 0, 0, 0 ), e.AnglesSet );
		Run( env, 0.2 );
		var gate = Assert.IsType<Wire.Cap.Sg1.StargateSg1>( GateHost.For( env.World ).GateOf( (CapEntityDevice)env.Devices[e] ) );
		Assert.Single( ents.FindByClass( "stargate_sg1" ) );
		Assert.Equal( "M@", gate.GetGateGroup() );
		Assert.NotEqual( "", gate.GetGateAddress() ); // PlayerSpawnedSENT: cap.lua RandomGateName
	}

	[Fact]
	public void TheRingsStandWhereTheirSpawnFunctionPutsThem()
	{
		var env = Mk( "ring_base_ancient", new Vec3( 1, 0, 0 ) );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 10, 20, 30 ), Up ) ) );
		var e = Assert.Single( env.Made );
		Run( env, 0.2 );
		var ring = ents.FindByClass( "ring_base_ancient" ).OfType<RingBase>().Single();
		Assert.Same( e, ring.Backing );
	}

	[Fact]
	public void AClassWithoutATranslatedEntKeepsTheRuleTable()
	{
		var env = Mk( "zpm_mk3", new Vec3( 1, 0, 0 ) );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 1, 2, 3 ), Up ) ) );
		Assert.Equal( "zpm_mk3", Assert.Single( env.Made ).ClassName );
	}
}

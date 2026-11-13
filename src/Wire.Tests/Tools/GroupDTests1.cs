using System.Collections.Generic;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupDTests1
{
	static readonly Vec3 Up = new( 0, 0, 1 );
	static FakeEntity WorldEnt() => new( 0, "worldspawn" ) { World = true };

	[Fact]
	public void SoundEmitterSpawnsWithTheSoundConvar()
	{
		var env = new DEnv( "soundemitter" );
		Assert.Equal( "soundemitter", env.Tool.ToolName );
		Assert.Equal( "synth/square.wav", env.Tool.GetConVars()["sound"] );
		env.ConVars.Set( "sound", "ambient/alarms/klaxon1.wav" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_soundemitter", e.ClassName );
		Assert.Equal( "models/cheeze/wires/speaker.mdl", e.Model );
		Assert.Equal( "ambient/alarms/klaxon1.wav", env.DeviceOf( e ).Settings["sound"] );
		// the right click only opens the client's sound browser
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, Up ) ) );
		Assert.Equal( "Open Sound Browser", env.Tool.RightHelp );
	}

	[Fact]
	public void SpawnerTurnsAPropIntoASpawnerWithClampedDelay()
	{
		var env = new DEnv( "spawner" );
		Assert.Equal( "spawner", env.Tool.ToolName );
		var prop = new FakeEntity( 5, "prop_physics" )
		{
			Pos = new Vec3( 1, 2, 3 ), Yaw = 30, Model = "models/props_c17/oildrum001.mdl", Material = "models/shiny", Skin = 2,
			Color = new WireColor( 10, 20, 30, 40 ), Phys = new FakePhysics { Moveable = false },
		};
		env.ConVars.Set( "undo_delay", "7" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( prop, Vec3.Zero, Up ) ) );
		Assert.Equal( 1, prop.Removed );
		var s = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_spawner", s.ClassName );
		Assert.Equal( "models/props_c17/oildrum001.mdl", s.Model );
		Assert.Equal( new Vec3( 1, 2, 3 ), s.Pos );
		Assert.Equal( 30, s.Yaw );
		Assert.Contains( "limit wire_spawners", env.Log );
		var set = env.DeviceOf( s ).Settings;
		Assert.Equal( 0.1, set["delay"] ); // multiplayer: delay < 0.1 becomes 0.1
		Assert.Equal( 7.0, set["undo_delay"] );
		Assert.Equal( "models/shiny", set["mat"] );
		Assert.Equal( 40.0, set["a"] );
		Assert.Equal( 2.0, set["skin"] );
		Assert.False( s.Phys!.MotionEnabled ); // the prop was frozen
		Assert.Equal( ("gmod_wire_spawner", 1), env.Inner.Undos[0] );
	}

	[Fact]
	public void SpawnerUpdatesExistingSpawnersAndRefusesOtherEntities()
	{
		var env = new DEnv( "spawner" );
		var prop = new FakeEntity( 5, "prop_physics" ) { Model = "m.mdl", Phys = new FakePhysics() };
		env.Tool.LeftClick( FakeToolEnv.Hit( prop, Vec3.Zero, Up ) );
		var s = env.Made[0];
		env.ConVars.Set( "delay", "5" );
		env.ConVars.Set( "spawn_effect", "1" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( s, Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
		Assert.Equal( 5.0, env.DeviceOf( s ).Settings["delay"] );
		Assert.Equal( 1.0, env.DeviceOf( s ).Settings["spawn_effect"] );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakeEntity( 6, "prop_dynamic" ) { Phys = new FakePhysics() }, Vec3.Zero, Up ) ) );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		Assert.Null( env.Tool.UpdateGhost( new FakeEntity( 9, "ghost" ), FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
	}

	[Fact]
	public void SpawnerKeepsZeroDelayInSinglePlayer()
	{
		var env = new DEnv( "spawner" );
		env.Game.SingleP = true;
		var prop = new FakeEntity( 5, "prop_physics" ) { Model = "m.mdl", Phys = new FakePhysics() };
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( prop, Vec3.Zero, Up ) ) );
		Assert.Equal( 0.0, env.DeviceOf( env.Made[0] ).Settings["delay"] );
		Assert.True( env.Made[0].Phys!.MotionEnabled );
		Assert.Contains( "limit wire_spawners", env.Log );
	}

	[Fact]
	public void SpeedometerReadsTheModeConvars()
	{
		var env = new DEnv( "speedometer" );
		Assert.Equal( "speedometer", env.Tool.ToolName );
		var d = env.Tool.GetConVars();
		Assert.Equal( false, d["xyz_mode"] );
		Assert.Equal( false, d["ang_vel"] );
		env.ConVars.Set( "xyz_mode", "1" );
		env.ConVars.Set( "angvel", "1" );
		d = env.Tool.GetConVars();
		Assert.Equal( true, d["xyz_mode"] );
		Assert.Equal( true, d["ang_vel"] );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "models/jaanus/wiretool/wiretool_speed.mdl", e.Model );
		Assert.Equal( true, env.DeviceOf( e ).Settings["xyz_mode"] );
	}

	[Fact]
	public void TargetFinderConvarsAndReloadSetsTheEntityFilter()
	{
		var env = new DEnv( "target_finder" );
		Assert.Equal( "target_finder", env.Tool.ToolName );
		env.ConVars.Set( "maxrange", "500" );
		env.ConVars.Set( "players", "1" );
		env.ConVars.Set( "entityfil", "prop_physics" );
		env.ConVars.Set( "pcolR", "10" );
		var d = env.Tool.GetConVars();
		Assert.Equal( 500.0, d["range"] );
		Assert.Equal( 1.0, d["minrange"] );
		Assert.Equal( true, d["players"] );
		Assert.Equal( true, d["npcs"] ); // default 1
		Assert.Equal( false, d["beacons"] );
		Assert.Equal( "prop_physics", d["entity"] );
		Assert.Equal( 10.0, d["pcolR"] );
		Assert.Equal( 255.0, d["pcolA"] );

		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( new FakeEntity( 3, "gmod_wire_button" ), Vec3.Zero, Up ) ) );
		Assert.Contains( "convar wire_target_finder_entityfil=gmod_wire_button", env.Log );
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Contains( "convar wire_target_finder_entityfil=", env.Log );
	}

	[Fact]
	public void TeleporterSettingsAndReloadCopyModel()
	{
		var env = new DEnv( "teleporter" );
		Assert.Equal( "teleporter", env.Tool.ToolName );
		Assert.Equal( 3, env.Tool.MaxDefault );
		env.ConVars.Set( "effects", "0" );
		var d = env.Tool.GetConVars();
		Assert.Equal( true, d["UseSounds"] );
		Assert.Equal( false, d["UseEffects"] );
		var prop = new FakeEntity( 4, "prop_physics" ) { Model = "models/props_c17/oildrum001.mdl" };
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( prop, Vec3.Zero, Up ) ) );
		Assert.Contains( "Teleporter model set to: models/props_c17/oildrum001.mdl", env.Player.Chat );
		Assert.False( env.Tool.Reload( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Equal( "Copy model", env.Tool.ReloadHelp );
	}
}

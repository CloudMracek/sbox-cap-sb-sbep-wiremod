using System.Linq;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupATests2
{
	static FakeToolEnv Mk( string name ) => GroupAT.Mk( name );

	[Fact]
	public void CamSettingsAndPodLinking()
	{
		var env = Mk( "cam" );
		Assert.Equal( "cam", env.Tool.ToolName );
		Assert.Equal( "pod", env.Tool.LinkedName );
		env.ConVars.Set( "parentlocal", "1" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var cam = Assert.IsType<GmodWireCameracontroller>( ((WireEntDevice)env.DeviceOf( env.Made[0] )).Scripted );
		Assert.True( cam.ParentLocal );
		Assert.False( cam.AutoMove );
		Assert.True( cam.DrawPlayer ); // convar default 1
		Assert.True( cam.DrawParent );
		// a prop is not a pod: the controller refuses with its message
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, GroupAT.Up ) ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( GroupAT.Prop(), Vec3.Zero, GroupAT.Up ) ) );
		Assert.Contains( "Must link to a vehicle", env.Notes );
		var pod = new FakeEntity( 9, "prop_vehicle_prisoner_pod" ) { Vehicle = true, Phys = new FakePhysics() };
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( pod, Vec3.Zero, GroupAT.Up ) ) );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.Single( cam.Vehicles );
	}

	[Fact]
	public void CdDiskSettingsAndRightClickCopiesModel()
	{
		var env = Mk( "cd_disk" );
		Assert.Equal( "cd_disk", env.Tool.ToolName );
		env.ConVars.Set( "precision", "8" );
		env.ConVars.Set( "skin", "2" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var disk = env.DeviceOf( env.Made[0] );
		Assert.Equal( 8.0, disk.Settings["Precision"] );
		Assert.Equal( 10.0, disk.Settings["IRadius"] );
		Assert.Equal( 2.0, disk.Settings["Skin"] );
		env.Log.Clear();
		var prop = new FakeEntity( 5, "prop_physics" ) { Model = "models/a.mdl", Skin = 3, Phys = new FakePhysics() };
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( prop, Vec3.Zero, GroupAT.Up ) ) );
		Assert.Contains( "convar wire_cd_disk_model=models/a.mdl", env.Log );
		Assert.Contains( "convar wire_cd_disk_skin=3", env.Log );
		env.Log.Clear();
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, GroupAT.Up ) ) ); // not a prop_physics: nothing copied
		Assert.Empty( env.Log );
	}

	[Fact]
	public void CdRayLeftSettingsAndRightClickMakesLock()
	{
		var env = Mk( "cd_ray" );
		Assert.Equal( "cd_ray", env.Tool.ToolName );
		env.ConVars.Set( "Range", "100" );
		env.ConVars.Set( "DefaultZero", "1" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		Assert.Contains( "limit wire_cd_rays", env.Log );
		var ray = Assert.IsType<GmodWireCdRay>( ((WireEntDevice)env.DeviceOf( env.Made[0] )).Scripted );
		Assert.Equal( 100, ray.GetBeamLength() );
		Assert.True( Lua.Truthy( ray.DefaultZero ) );
		env.Log.Clear();
		Assert.True( env.Tool.RightClick( GroupAT.OnWorld() ) );
		Assert.Equal( "gmod_wire_cd_lock", env.Made[1].ClassName );
		Assert.Equal( "models/venompapa/wirecdlock.mdl", env.Made[1].Model );
		Assert.Equal( "limit wire_cd_locks", env.Log[0] );
		// angle of an up normal is pitch 270, +90; placed by -OBBMins.z (mins.z = -3) along the normal
		Assert.Contains( "make gmod_wire_cd_lock models/venompapa/wirecdlock.mdl pos=10 20 30 ang=360 0 0", env.Log );
		Assert.Equal( new Vec3( 10, 20, 33 ), env.Made[1].Pos );
		Assert.Equal( ("Wire Data CD Locky", 2), env.Undos[^1] );
		// right click on an existing lock does nothing more
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( env.Made[1], Vec3.Zero, GroupAT.Up ) ) );
		Assert.Equal( 2, env.Made.Count );
		env.LimitReached = true;
		Assert.False( env.Tool.RightClick( GroupAT.OnWorld() ) );
	}

	[Fact]
	public void CharacterLcdClampsColours()
	{
		var env = Mk( "characterlcd" );
		Assert.Equal( "characterlcd", env.Tool.ToolName );
		env.ConVars.Set( "width", "20" );
		env.ConVars.Set( "height", "4" );
		env.ConVars.Set( "bgred", "300" );
		env.ConVars.Set( "fgblue", "-5" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var s = env.DeviceOf( env.Made[0] ).Settings;
		Assert.Equal( 20.0, s["ScreenWidth"] );
		Assert.Equal( 4.0, s["ScreenHeight"] );
		Assert.Equal( 255.0, s["bgred"] );
		Assert.Equal( 178.0, s["bggreen"] );
		Assert.Equal( 0.0, s["fgblue"] );
	}

	[Fact]
	public void ColorerSettingsAndCaseInsensitiveModelConVar()
	{
		var env = Mk( "colorer" );
		Assert.Equal( "colorer", env.Tool.ToolName );
		env.ConVars.Set( "outColor", "1" );
		env.ConVars.Set( "range", "500" );
		env.ConVars.Set( "model", "models/other.mdl" ); // the Lua default key is spelled "Model"
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var c = (WireColorer)env.DeviceOf( env.Made[0] );
		Assert.True( c.OutColor );
		Assert.Equal( 500, c.BeamLength );
		Assert.Equal( "models/other.mdl", env.Made[0].Model );
	}

	[Fact]
	public void ConsoleScreenCreateFlatPlacement()
	{
		var env = Mk( "consolescreen" );
		Assert.Equal( "consolescreen", env.Tool.ToolName );
		Assert.Equal( "Create Console Screen", env.Tool.LeftHelp );
		Assert.Equal( 1.0, env.Tool.GetConVars()["IsInteractive"] );
		env.ConVars.Set( "interactive", "0" );
		Assert.Equal( 0.0, env.Tool.GetConVars()["IsInteractive"] );
		// createflat 1 (non-PHX model): no extra pitch, the screen is placed by +OBBMaxs.x along the normal
		env.ConVars.Set( "createflat", "1" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		Assert.Contains( "make gmod_wire_consolescreen models/props_lab/monitor01b.mdl pos=10 20 30 ang=270 0 0", env.Log );
		Assert.Equal( new Vec3( 10, 20, 34 ), env.Made[0].Pos );
	}

	[Fact]
	public void DamageDetectorSettingsAndLinking()
	{
		var env = Mk( "damage_detector" );
		Assert.Equal( "damage_detector", env.Tool.ToolName );
		Assert.Equal( 10, env.Tool.MaxDefault );
		env.ConVars.Set( "includeconstrained", "1" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var d = (WireDamageDetector)env.DeviceOf( env.Made[0] );
		Assert.Equal( 1.0, d.Settings["includeconstrained"] );
		var prop = GroupAT.Prop();
		env.Tool.RightClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, GroupAT.Up ) );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( prop, Vec3.Zero, GroupAT.Up ) ) );
		Assert.Contains( prop, d.LinkedEntities );
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, GroupAT.Up ) ) );
		Assert.Empty( d.LinkedEntities );
	}
}

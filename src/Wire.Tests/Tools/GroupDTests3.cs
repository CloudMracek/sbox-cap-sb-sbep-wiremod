using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupDTests3
{
	static readonly Vec3 Up = new( 0, 0, 1 );
	static FakeEntity WorldEnt() => new( 0, "worldspawn" ) { World = true };

	[Fact]
	public void TriggerSettings()
	{
		var env = new DEnv( "trigger" );
		Assert.Equal( "trigger", env.Tool.ToolName );
		Assert.Equal( 64, env.Tool.MaxDefault );
		var d = env.Tool.GetConVars();
		Assert.Equal( "models/jaanus/wiretool/wiretool_siren.mdl", d["model"] );
		Assert.Equal( 64.0, d["sizex"] );
		Assert.Equal( 0.0, d["offsetz"] );
		Assert.Equal( 0.0, d["filter"] );
		env.ConVars.Set( "sizey", "10" );
		env.ConVars.Set( "offsetx", "-3" );
		env.ConVars.Set( "owneronly", "1" );
		d = env.Tool.GetConVars();
		Assert.Equal( 10.0, d["sizey"] );
		Assert.Equal( -3.0, d["offsetx"] );
		Assert.Equal( 1.0, d["owneronly"] );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_trigger", e.ClassName );
		// the right click copies settings on the client only
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, Up ) ) );
	}

	[Fact]
	public void TurretGhostAngleAndMinAndSettings()
	{
		var env = new DEnv( "turret" );
		Assert.Equal( "turret", env.Tool.ToolName );
		Assert.Equal( new Ang( -90, 0, 0 ), env.Tool.GhostAngle );
		var d = env.Tool.GetConVars();
		Assert.Equal( 0.05, d["delay"] );
		Assert.Equal( 10.0, d["damage"] );
		Assert.Equal( 1.0, d["numbullets"] );
		Assert.Equal( "Tracer", d["tracer"] );
		Assert.Equal( "", d["sound"] );
		env.ConVars.Set( "damage", "25" );
		env.ConVars.Set( "tracer", "AR2Tracer" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), new Vec3( 5, 6, 7 ), Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "models/weapons/w_smg1.mdl", e.Model );
		// up normal: pitch 270, plus the ghost angle (-90) plus 90 = 270; GhostMin -2 puts it 2 above the surface
		Assert.Contains( "make gmod_wire_turret models/weapons/w_smg1.mdl pos=5 6 7 ang=270 0 0", env.Log );
		Assert.Equal( new Vec3( 5, 6, 9 ), e.Pos );
		Assert.Equal( 25.0, env.DeviceOf( e ).Settings["damage"] );
		Assert.Equal( "AR2Tracer", env.DeviceOf( e ).Settings["tracer"] );
	}

	[Fact]
	public void TwoWayRadioPairsTwoRadios()
	{
		var env = new DEnv( "twoway_radio" );
		Assert.Equal( "twoway_radio", env.Tool.ToolName );
		Assert.Equal( true, env.Tool.SingleLink );
		Assert.Equal( "Select a Two-way Radio to link", env.Tool.RightHelp );
		env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) );
		env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), new Vec3( 50, 0, 0 ), Up ) );
		Assert.Equal( 2, env.Made.Count );
		var a = env.Made[0];
		var b = env.Made[1];
		var da = Assert.IsType<GmodWireTwowayRadio>( Assert.IsType<WireEntDevice>( env.DeviceOf( a ) ).Scripted );
		var db = Assert.IsType<GmodWireTwowayRadio>( Assert.IsType<WireEntDevice>( env.DeviceOf( b ) ).Scripted );
		Assert.Equal( "models/props_lab/binderblue.mdl", a.Model );

		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( a, Vec3.Zero, Up ) ) );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( b, Vec3.Zero, Up ) ) );
		Assert.Same( db, da.Other );
		Assert.Same( da, db.Other );
		Assert.Equal( 0, env.Tool.Stage );

		// reload on a radio unlinks it (ClearEntities does not exist, UnlinkEnt does)
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( a, Vec3.Zero, Up ) ) );
		Assert.Null( da.Other );
		Assert.Null( db.Other );
		Assert.Contains( "Unlinked Two-way Radio", env.Inner.Notes );
	}

	[Fact]
	public void UserRangeSetting()
	{
		var env = new DEnv( "user" );
		Assert.Equal( "user", env.Tool.ToolName );
		Assert.Equal( 200.0, env.Tool.GetConVars()["Range"] );
		env.ConVars.Set( "range", "50" );
		Assert.Equal( 50.0, env.Tool.GetConVars()["Range"] );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_user", e.ClassName );
		Assert.Equal( 50.0, env.DeviceOf( e ).Settings["Range"] );
		env.ConVars.Set( "range", "75" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( e, Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
		Assert.Equal( 75.0, env.DeviceOf( e ).Settings["Range"] );
	}

	[Fact]
	public void VehicleControllerLinksToAVehicle()
	{
		var env = new DEnv( "vehicle" );
		Assert.Equal( "vehicle", env.Tool.ToolName );
		Assert.Equal( "Select a Vehicle Controller to link", env.Tool.RightHelp );
		Assert.Equal( "Unlink everything from a Vehicle Controller", env.Tool.ReloadHelp );
		env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) );
		var ctrl = Assert.Single( env.Made );
		var dev = Assert.IsType<WireVehicle>( env.DeviceOf( ctrl ) );
		var car = new FakeEntity( 60, "prop_vehicle_jeep" ) { Vehicle = true };

		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( ctrl, Vec3.Zero, Up ) ) );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( car, Vec3.Zero, Up ) ) );
		Assert.Same( car, dev.Vehicle );
		Assert.Contains( "wire_vehicle", env.Game.ToolChecks );

		// ClearEntities does not exist on the controller, so reload calls UnlinkEnt()
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( ctrl, Vec3.Zero, Up ) ) );
		Assert.Null( dev.Vehicle );
		Assert.Contains( "Unlinked Vehicle Controller", env.Inner.Notes );

		// a non-vehicle is refused
		env.Tool.RightClick( FakeToolEnv.Hit( ctrl, Vec3.Zero, Up ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( new FakeEntity( 61, "prop_physics" ), Vec3.Zero, Up ) ) );
		Assert.Contains( "Must link to a vehicle", env.Inner.Notes );
	}
}

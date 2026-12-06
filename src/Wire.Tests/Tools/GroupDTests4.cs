using System.Collections.Generic;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupDTests4
{
	static readonly Vec3 Up = new( 0, 0, 1 );
	static FakeEntity WorldEnt() => new( 0, "worldspawn" ) { World = true };

	[Fact]
	public void WaterSensorUsesTheModelSizeVariant()
	{
		var env = new DEnv( "watersensor" );
		Assert.Equal( "watersensor", env.Tool.ToolName );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		Assert.Equal( "models/beer/wiremod/watersensor.mdl", env.Made[0].Model );
		env.ConVars.Set( "modelsize", "tiny" );
		Assert.Equal( "models/beer/wiremod/watersensor_tiny.mdl", env.Tool.GetModel() );
		// an invalid size variant falls back to the plain model
		env.Inner.BadModels.Add( "models/beer/wiremod/watersensor_tiny.mdl" );
		env.Inner.BadModels.Add( "models/beer/wiremod/tiny_watersensor.mdl" );
		var fresh = new DEnv( "watersensor" );
		fresh.ConVars.Set( "modelsize", "tiny" );
		fresh.Inner.BadModels.Add( "models/beer/wiremod/watersensor_tiny.mdl" );
		fresh.Inner.BadModels.Add( "models/beer/wiremod/tiny_watersensor.mdl" );
		Assert.Equal( "models/beer/wiremod/watersensor.mdl", fresh.Tool.GetModel() );
	}

	[Fact]
	public void WaypointLinksWithTheRightClickStageAndReloadRemoves()
	{
		var env = new DEnv( "waypoint" );
		Assert.Equal( "waypoint", env.Tool.ToolName );
		Assert.Equal( 30, env.Tool.MaxDefault );
		env.ConVars.Set( "range", "99" );
		Assert.Equal( 99.0, env.Tool.GetConVars()["range"] );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), new Vec3( 100, 0, 0 ), Up ) ) );
		Assert.Equal( 2, env.Made.Count );
		var a = env.Made[0];
		var b = env.Made[1];
		var wa = Assert.IsType<GmodWireWaypoint>( Assert.IsType<WireEntDevice>( env.DeviceOf( a ) ).Scripted );
		var wb = Assert.IsType<GmodWireWaypoint>( Assert.IsType<WireEntDevice>( env.DeviceOf( b ) ).Scripted );
		Assert.Equal( 99.0, wa.range );
		Assert.False( wa.GetNextWaypoint()?.IsValid() ?? false ); // alink is 0

		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( a, Vec3.Zero, Up ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( b, Vec3.Zero, Up ) ) );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.Same( wb, wa.GetNextWaypoint() );

		// reload at stage 0 on a waypoint clears the link; elsewhere it does nothing
		Assert.False( env.Tool.Reload( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( a, Vec3.Zero, Up ) ) );
		Assert.False( wa.GetNextWaypoint()?.IsValid() ?? false );

		// stage 1 and a click on something that is not a waypoint: back to stage 0, nothing linked
		env.Tool.RightClick( FakeToolEnv.Hit( a, Vec3.Zero, Up ) );
		Assert.False( env.Tool.Reload( FakeToolEnv.Hit( a, Vec3.Zero, Up ) ) ); // stage 1
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.False( wa.GetNextWaypoint()?.IsValid() ?? false );
	}

	[Fact]
	public void WaypointAutoLinksThePreviousOne()
	{
		var env = new DEnv( "waypoint" );
		env.ConVars.Set( "alink", "1" );
		env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) );
		env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), new Vec3( 100, 0, 0 ), Up ) );
		env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), new Vec3( 200, 0, 0 ), Up ) );
		var w0 = (GmodWireWaypoint)((WireEntDevice)env.DeviceOf( env.Made[0] )).Scripted!;
		var w1 = (GmodWireWaypoint)((WireEntDevice)env.DeviceOf( env.Made[1] )).Scripted!;
		var w2 = (GmodWireWaypoint)((WireEntDevice)env.DeviceOf( env.Made[2] )).Scripted!;
		Assert.Same( w1, w0.GetNextWaypoint() );
		Assert.Same( w2, w1.GetNextWaypoint() );
		Assert.False( w2.GetNextWaypoint()?.IsValid() ?? false );
	}

	[Fact]
	public void WeightReloadCopiesTheModel()
	{
		var env = new DEnv( "weight" );
		Assert.Equal( "weight", env.Tool.ToolName );
		Assert.Empty( env.Tool.GetConVars() );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "models/props_interiors/pot01a.mdl", e.Model );
		var prop = new FakeEntity( 8, "prop_physics" ) { Model = "models/props_c17/oildrum001.mdl" };
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( prop, Vec3.Zero, Up ) ) );
		Assert.Contains( "convar wire_weight_model=models/props_c17/oildrum001.mdl", env.Log );
		Assert.Contains( (3, "Weight (Adjustable) model set to models/props_c17/oildrum001.mdl"), env.Player.Messages );
	}

	[Fact]
	public void WheelAttachesAMotorAndWheelAndFlipsNothingWhenGroupsClash()
	{
		var env = new DEnv( "wheel" );
		Assert.Equal( "wheel", env.Tool.ToolName );
		Assert.Equal( 30, env.Tool.MaxDefault );
		env.Player.Infos["wheel_model"] = "models/props_wasteland/wheel01a.mdl";
		env.Player.InfoNums["wheel_rx"] = 90;
		env.Player.InfoNums["wheel_rz"] = 90;
		var targetPhys = new FakePhysics { Pos = new Vec3( 10, 0, 0 ) };
		var target = new FakeEntity( 9, "prop_physics" ) { Phys = targetPhys };
		target.PhysObjects.Add( targetPhys );
		var hit = FakeToolEnv.Hit( target, new Vec3( 1, 2, 3 ), Up );

		env.ConVars.Set( "friction", "4" );
		env.ConVars.Set( "forcelimit", "500" );
		env.ConVars.Set( "torque", "2500" );
		Assert.False( env.Tool.LeftClick( hit ) ); // the Lua returns nil: the motor is made in MakeEnt
		var w = Assert.Single( env.Made );
		var dev = Assert.IsType<WireWheel>( env.DeviceOf( w ) );
		Assert.Equal( "models/props_wasteland/wheel01a.mdl", w.Model );
		// surface angle of an up normal (270 0 0) plus the wheel rotation (90 0 90)
		Assert.Contains( "make gmod_wire_wheel models/props_wasteland/wheel01a.mdl pos=1 2 3 ang=360 0 90", env.Log );
		Assert.Equal( 2500.0, dev.BaseTorque );
		Assert.Equal( 1.0, dev.Fwd );
		Assert.Equal( -1.0, dev.Bck );
		// the wheel is first set to HitPos + (pos - NearestPoint(pos - normal*512) = (0,0,3)) + normal = (1,2,7), then the base class puts it at HitPos - normal * OBBMins.z
		Assert.Contains( "setpos 1 2 7", env.Log );
		Assert.Equal( new Vec3( 1, 2, 6 ), w.Pos );
		Assert.Equal( 1, w.Phys!.Wakes );

		var m = Assert.Single( env.Motors );
		Assert.Same( w, m.Wheel );
		Assert.Same( target, m.Target );
		Assert.Equal( new Vec3( 1, 2, 8 ), m.L1 ); // wheel pos (1,2,7) + normal, in the wheel's phys space
		Assert.Equal( new Vec3( -9, 2, 3 ), m.L2 ); // hit pos in the target phys space
		Assert.Equal( 4.0, m.Friction );
		Assert.Equal( 1000.0, m.Torque );
		Assert.Equal( 0.0, m.ForceTime );
		Assert.Equal( 1.0, m.NoCollide );
		Assert.Equal( 500.0, m.ForceLimit );
		Assert.Equal( ("gmod_wire_wheel", 3), env.Inner.Undos[0] ); // axis, constraint, wheel
		Assert.Equal( -1, dev.Direction );
		Assert.Same( env.LastMotor, dev.GetMotor() );
		Assert.Contains( (w.EntIndex, "wheel_indicator"), env.Game.EntityEffects.ConvertAll( x => (x.Ent, x.Name) ) );
		Assert.Contains( (target, w), env.Dependents );

		// two of the three input values equal: nothing is made
		env.ConVars.Set( "bck", "0" );
		Assert.False( env.Tool.LeftClick( hit ) );
		Assert.Single( env.Made );
	}

	[Fact]
	public void WheelModelFallsBackToTheOilDrum()
	{
		var env = new DEnv( "wheel" );
		Assert.Equal( "models/props_c17/oildrum001.mdl", env.Tool.GetModel() ); // wheel_model unset
		env.Player.Infos["wheel_model"] = "models/bad.mdl";
		env.Inner.BadModels.Add( "models/bad.mdl" );
		Assert.Equal( "models/props_c17/oildrum001.mdl", env.Tool.GetModel() );
		var d = env.Tool.GetConVars();
		Assert.Equal( 1.0, d["fwd"] );
		Assert.Equal( -1.0, d["bck"] );
		Assert.Equal( 0.0, d["stop"] );
		Assert.Equal( 3000.0, d["BaseTorque"] );
	}

	[Fact]
	public void ValueUsesTheValuesTheClientSent()
	{
		var env = new DEnv( "value" );
		Assert.Equal( "value", env.Tool.ToolName );
		Assert.Empty( (IReadOnlyList<ValueEntry>)env.Tool.GetConVars()["value"] );
		ValueTool.Receive( env.World, env.Player, new List<ValueEntry> { new( "NORMAL", "5" ), new( "STRING", "hi" ) } );
		var list = (IReadOnlyList<ValueEntry>)env.Tool.GetConVars()["value"];
		Assert.Equal( 2, list.Count );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		var dev = Assert.IsType<WireEntDevice>( env.DeviceOf( e ) );
		Assert.Equal( "STRING", ((IReadOnlyList<ValueEntry>)Assert.IsType<GmodWireValue>( dev.Scripted ).value!)[1].DataType );
		Assert.Equal( "models/kobilica/value.mdl", e.Model );
	}

	[Fact]
	public void ValueRightClickCopiesAndSendsTheValues()
	{
		var env = new DEnv( "value" );
		ValueTool.Receive( env.World, env.Player, new List<ValueEntry> { new( "NORMAL", "1" ), new( "STRING", new string( 'x', 3500 ) ) } );
		env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) );
		var e = env.Made[0];
		ValueTool.Receive( env.World, env.Player, new List<ValueEntry> { new( "NORMAL", "9" ) } );

		// not a value: refused and nothing sent
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		Assert.Empty( env.Sent );
		// the Lua right click returns nil after storing and sending the values
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, Up ) ) );
		Assert.Equal( 2, ValueTool.ValuesOf( env.World, env.Player )!.Count );
		var sent = Assert.Single( env.Sent );
		Assert.Equal( 2, sent.Count );
		Assert.Equal( "NORMAL", sent[0].DataType );
		Assert.Equal( 3000, sent[1].Value.Length ); // string.sub(value, 1, 3000)
		Assert.Equal( "Copy settings", env.Tool.RightHelp );
	}

	[Fact]
	public void HddSettings()
	{
		var env = new DEnv( "hdd" );
		Assert.Equal( "hdd", env.Tool.ToolName );
		Assert.Equal( "Create/Update flash memory", env.Tool.LeftHelp );
		var d = env.Tool.GetConVars();
		Assert.Equal( 0.0, d["DriveID"] );
		Assert.Equal( 128.0, d["DriveCap"] );
		env.ConVars.Set( "driveid", "3" );
		env.ConVars.Set( "drivecap", "256" );
		d = env.Tool.GetConVars();
		Assert.Equal( 3.0, d["DriveID"] );
		Assert.Equal( 256.0, d["DriveCap"] );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_hdd", e.ClassName );
		Assert.Equal( "models/jaanus/wiretool/wiretool_gate.mdl", e.Model );
	}
}

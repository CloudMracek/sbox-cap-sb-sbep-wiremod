using System.Collections.Generic;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>Group C stools with constraints, linking or several clicks: lamp light latch plug pod sensor rom.</summary>
public class GroupCDeviceToolsTests
{
	static FakeToolEnv Mk( string name ) => new( ToolRegistry.Create( name )! );
	static readonly Vec3 Up = new( 0, 0, 1 );
	static FakeEntity World() => new( 0, "worldspawn" ) { World = true };
	static TraceResult Floor() => FakeToolEnv.Hit( World(), new Vec3( 10, 20, 30 ), Up );

	static FakeEntity Prop( int index )
	{
		var p = new FakePhysics();
		return new FakeEntity( index, "prop_physics" ) { Phys = p, PhysObjects = new List<FakePhysics?> { p } };
	}

	[Fact]
	public void LampDefaultsHangFreeAndSitTenUnitsOff()
	{
		var env = Mk( "lamp" );
		Assert.Equal( "lamp", env.Tool.ToolName );
		var s = env.Tool.GetConVars();
		Assert.Equal( 255.0, s["r"] );
		Assert.Equal( "effects/flashlight001", s["Texture"] );
		Assert.Equal( 90.0, s["FOV"] );
		Assert.Equal( 1024.0, s["Dist"] );
		Assert.Equal( 4.0, s["Brightness"] );
		Assert.Equal( true, s["on"] );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var e = Assert.Single( env.Made );
		var lamp = Assert.IsType<GmodWireLamp>( Assert.IsType<WireEntDevice>( env.DeviceOf( e ) ).Scripted );
		Assert.Equal( 90.0, lamp.GetFOV() );
		Assert.True( lamp.GetOn() );
		// plain surface angle (no pitch fix), SetPos 10 along the normal
		Assert.Equal( new Vec3( 10, 20, 40 ), e.Pos );
		Assert.Contains( "ang=270 0 0", env.Log[1] );
		// const "none": frozen, only the lamp in the undo
		Assert.False( e.Phys!.MotionEnabled );
		Assert.Equal( ("gmod_wire_lamp", 1), env.Undos[0] );
		Assert.DoesNotContain( env.Log, l => l.StartsWith( "weld" ) );
	}

	[Fact]
	public void LampWeldRopeAndRightClick()
	{
		var w = Mk( "lamp" );
		w.ConVars.Set( "const", "weld" );
		Assert.True( w.Tool.LeftClick( Floor() ) );
		Assert.Contains( "weld bone=0 world=True", w.Log );
		Assert.Equal( ("gmod_wire_lamp", 2), w.Undos[0] );

		var r = Mk( "lamp" );
		r.ConVars.Set( "const", "rope" );
		r.ConVars.Set( "ropelength", "80" );
		Assert.True( r.Tool.LeftClick( Floor() ) );
		var rope = Assert.Single( r.Game.Made );
		Assert.Equal( "Rope", rope.Kind );
		Assert.Equal( 80, rope.ForceLimit ); // the fake keeps addLength there
		Assert.Equal( ("gmod_wire_lamp", 2), r.Undos[0] );

		// right click: unattached, never constrained, whatever the convar says
		var u = Mk( "lamp" );
		u.ConVars.Set( "const", "weld" );
		Assert.True( u.Tool.RightClick( Floor() ) );
		Assert.Single( u.Made );
		Assert.Empty( u.Game.Made );
		Assert.Equal( ("gmod_wire_lamp", 1), u.Undos[0] );
		Assert.Null( u.Made[0].Phys!.MotionEnabled );
	}

	[Fact]
	public void LightSettingsAndConstraints()
	{
		var env = Mk( "light" );
		Assert.Equal( "light", env.Tool.ToolName );
		env.ConVars.Set( "glow", "1" );
		env.ConVars.Set( "size", "300" );
		env.ConVars.Set( "starton", "1" );
		var s = env.Tool.GetConVars();
		Assert.Equal( true, s["glow"] );
		Assert.Equal( false, s["radiant"] );
		Assert.Equal( 300.0, s["size"] );
		Assert.Equal( true, s["startOn"] );
		Assert.Equal( 128.0, s["spritesize"] );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var light = Assert.IsType<GmodWireLight>( Assert.IsType<WireEntDevice>( env.DeviceOf( env.Made[0] ) ).Scripted );
		Assert.True( light.GetGlow() );
		Assert.Equal( 300.0, light.GetSize() );
		// default const is weld: WireLib.Weld( ent, trace.Entity, bone, true ), the true is DOR and AllowWorldWeld is nil
		Assert.Contains( "weld bone=0 world=False", env.Log );
		Assert.Equal( ("gmod_wire_light", 2), env.Undos[0] );

		var r = Mk( "light" );
		r.ConVars.Set( "const", "rope" );
		r.ConVars.Set( "ropelength", "5000" ); // clamped to 1024
		Assert.True( r.Tool.LeftClick( Floor() ) );
		Assert.Equal( 1024, Assert.Single( r.Game.Made ).ForceLimit );

		var f = Mk( "light" );
		f.ConVars.Set( "const", "none" );
		Assert.True( f.Tool.LeftClick( Floor() ) );
		Assert.False( f.Made[0].Phys!.MotionEnabled );
	}

	[Fact]
	public void LatchWeldsTwoEntitiesAndHandsThemToTheController()
	{
		var env = Mk( "latch" );
		Assert.Equal( "latch", env.Tool.ToolName );
		var a = Prop( 3 );
		var b = Prop( 4 );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( a, Vec3.Zero, Up ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( b, Vec3.Zero, Up ) ) );
		Assert.Equal( 2, env.Tool.Stage );
		Assert.Equal( "Weld", Assert.Single( env.Game.Made ).Kind );
		Assert.Empty( env.Made );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		Assert.Equal( 0, env.Tool.Stage );
		var latch = Assert.IsType<WireLatch>( env.DeviceOf( Assert.Single( env.Made ) ) );
		Assert.Same( a, latch.Ent1 );
		Assert.Same( b, latch.Ent2 );
		Assert.NotNull( latch.Constraint );
	}

	[Fact]
	public void LatchFailureNotifiesAndReloadCancels()
	{
		var env = Mk( "latch" );
		env.Game.RefuseConstraints = true;
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( Prop( 3 ), Vec3.Zero, Up ) ) );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( Prop( 4 ), Vec3.Zero, Up ) ) );
		Assert.Contains( "Weld latch invalid!", env.Notes );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.Empty( env.Made );

		var c = Mk( "latch" );
		Assert.True( c.Tool.LeftClick( FakeToolEnv.Hit( Prop( 3 ), Vec3.Zero, Up ) ) );
		Assert.True( c.Tool.LeftClick( FakeToolEnv.Hit( Prop( 4 ), Vec3.Zero, Up ) ) );
		var weld = Assert.Single( c.Game.Made );
		Assert.False( c.Tool.Reload( Floor() ) ); // Reload always returns false
		Assert.False( weld.IsValid );
		Assert.Equal( 0, c.Tool.Stage );
		// a player is never a latch target
		Assert.False( c.Tool.LeftClick( FakeToolEnv.Hit( c.Player, Vec3.Zero, Up ) ) );
	}

	[Fact]
	public void PlugSocketSettingsAndModelFallback()
	{
		var env = Mk( "plug" );
		Assert.Equal( "plug", env.Tool.ToolName );
		env.ConVars.Set( "array", "1" );
		env.ConVars.Set( "attachrange", "500" );
		var s = env.Tool.GetConVars();
		Assert.Equal( true, s["ArrayInput"] );
		Assert.Equal( 5000.0, s["WeldForce"] );
		Assert.Equal( 100.0, s["AttachRange"] ); // clamped 1..100
		env.ConVars.Set( "attachrange", "-4" );
		Assert.Equal( 1.0, env.Tool.GetConVars()["AttachRange"] );

		// a model that is not a socket model falls back to the default socket
		env.ConVars.Set( "model", "models/props_c17/oildrum001.mdl" );
		Assert.Equal( "models/props_lab/tpplugholder_single.mdl", env.Tool.GetModel() );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		Assert.Equal( "models/props_lab/tpplugholder_single.mdl", env.Made[0].Model );
		Assert.Equal( "gmod_wire_socket", env.Made[0].ClassName );
	}

	[Fact]
	public void PlugRightClickMakesOrUpdatesAPlug()
	{
		var env = Mk( "plug" );
		Assert.True( env.Tool.RightClick( Floor() ) );
		var plug = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_plug", plug.ClassName );
		Assert.Equal( ("wireplug", 1), env.Undos[0] );
		Assert.Contains( "cleanup wire_plugs", env.Log );
		// SetPos: HitPos - HitNormal * OBBMins.x (-1 in the fake)
		Assert.Equal( new Vec3( 10, 20, 31 ), plug.Pos );

		// right click on a plug only updates it
		env.ConVars.Set( "array", "1" );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( plug, Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
		Assert.Contains( "setup gmod_wire_plug", env.Log );
		Assert.True( Assert.IsType<GmodWirePlug>( ((WireEntDevice)env.DeviceOf( plug )).Scripted ).ArrayInput );

		// never a player
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( env.Player, Vec3.Zero, Up ) ) );
	}

	[Fact]
	public void PlugReloadAdds45DegreesModulo360()
	{
		var env = Mk( "plug" );
		Assert.False( env.Tool.Reload( Floor() ) );
		Assert.Contains( "convar wire_plug_angleoffset=45", env.Log );
		env.ConVars.Set( "angleoffset", "315" );
		Assert.False( env.Tool.Reload( Floor() ) );
		Assert.Contains( "convar wire_plug_angleoffset=0", env.Log );
	}

	[Fact]
	public void PodLinksToOneVehicle()
	{
		var env = Mk( "pod" );
		Assert.Equal( "pod", env.Tool.ToolName );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var ctl = env.Made[0];
		var pod = Assert.IsType<WirePod>( env.DeviceOf( ctl ) );
		// left click on its own class does nothing
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( ctl, Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );

		var car = Prop( 9 );
		car.Vehicle = true;
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( ctl, Vec3.Zero, Up ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( car, Vec3.Zero, Up ) ) );
		Assert.Same( car, pod.Pod );
		Assert.Equal( 0, env.Tool.Stage );

		// reload on the controller unlinks everything
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( ctl, Vec3.Zero, Up ) ) );
		Assert.Null( pod.Pod );
	}

	[Fact]
	public void SensorSettingsAndLinking()
	{
		var env = Mk( "sensor" );
		Assert.Equal( "sensor", env.Tool.ToolName );
		env.ConVars.Set( "xyz_mode", "1" );
		env.ConVars.Set( "outdist", "0" );
		var s = env.Tool.GetConVars();
		Assert.Equal( true, s["xyz_mode"] );
		Assert.Equal( false, s["outdist"] );
		Assert.Equal( false, s["gpscord"] );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var ctl = env.Made[0];
		var sensor = Assert.IsType<GmodWireSensor>( Assert.IsType<WireEntDevice>( env.DeviceOf( ctl ) ).Scripted );
		Assert.True( sensor.xyz_mode );
		Assert.False( sensor.outdist );

		// a beacon: any device that is an IBeacon (a pod controller here), made by the pod tool
		var podEnv = env.Devices;
		var beaconEnt = Prop( 11 );
		var beacon = new WirePod( env.World );
		env.Game.AttachWireNode( beacon, beaconEnt );
		podEnv[beaconEnt] = beacon;
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( ctl, Vec3.Zero, Up ) ) );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( beaconEnt, Vec3.Zero, Up ) ) );
		Assert.Same( beacon, Assert.IsType<TypedDeviceEntity>( sensor.ToSense ).Node );
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( ctl, Vec3.Zero, Up ) ) );
		Assert.Null( sensor.ToSense );
	}

	[Fact]
	public void RomMakesAFlaggedHardDrive()
	{
		var env = Mk( "rom" );
		Assert.Equal( "rom", env.Tool.ToolName );
		Assert.Equal( "gmod_wire_dhdd", env.Tool.WireClass );
		Assert.Equal( "wire_dhdds", env.Tool.MaxLimitName );
		Assert.True( env.Tool.LeftClick( Floor() ) );
		var dhdd = Assert.IsType<GmodWireDhdd>( Assert.IsType<WireEntDevice>( env.DeviceOf( env.Made[0] ) ).Scripted );
		Assert.True( dhdd.ROM );
		Assert.Contains( "limit wire_dhdds", env.Log );
		Assert.Null( env.Tool.FallbackModel ); // rom.lua has no fallback model
	}
}

using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class VehicleTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	static FakeEntity Veh( int i, string model = "models/buggy.mdl" ) => new( i, "prop_vehicle_jeep" ) { Vehicle = true, Model = model };

	[Fact]
	public void WaterSensorFollowsWaterLevelEvery125ms()
	{
		var (w, f) = Mk();
		var s = new WireWaterSensor( w );
		Assert.Equal( "gmod_wire_watersensor", s.ClassName );
		var e = (FakeEntity)f.EntityOf( s )!;
		Dev.Tick( w, 3 );
		Assert.Equal( 0.0, Dev.N( s ) );
		Assert.Equal( "Above Water", s.OverlayText );
		e.Water = 2;
		Dev.Tick( w, 5 ); // 0.075 s: not rethought yet
		Assert.Equal( 0.0, Dev.N( s ) );
		Dev.Tick( w, 10 );
		Assert.Equal( 1.0, Dev.N( s ) );
		Assert.Equal( "Submerged", s.OverlayText );
	}

	[Fact]
	public void VehicleControllerLinksChecksPermissionAndFires()
	{
		var (w, f) = Mk();
		var c = Dev.Own( new WireVehicle( w ), Dev.Player() );
		Assert.Equal( "gmod_wire_vehicle", c.ClassName );
		var v = Veh( 300 );
		f.AllowTool = false;
		Assert.Equal( (false, "You do not have permission to access this vehicle"), c.LinkEnt( v ) );
		Assert.Contains( "wire_vehicle", f.ToolChecks );
		f.AllowTool = true;
		Assert.Equal( (false, "Must link to a vehicle"), c.LinkEnt( new FakeEntity( 301, "prop_physics" ) ) );
		Assert.True( c.LinkEnt( v ).Ok );
		Assert.Same( v, ((WireEntityRef)Dev.Out( c, "Vehicle" )).Target );

		var h = Dev.Drive( c, "Handbrake" ); Dev.Set( h, 1.0 );
		var en = Dev.Drive( c, "Engine" ); Dev.Set( en, 1.0 );
		var lk = Dev.Drive( c, "Lock" ); Dev.Set( lk, 1.0 );
		Dev.Set( lk, 0.0 );
		Assert.Equal( new[] { "handbrakeoff", "handbrakeon", "turnoff", "turnon", "handbrakeoff", "unlock", "lock", "unlock" }, v.Fired.Select( x => x.Input ).ToArray() ); // linking a source fires each input with 0 first
		Assert.All( v.Fired, x => { Assert.Equal( "1", x.Param ); Assert.Equal( 0.0, x.Delay ); } );
	}

	[Fact]
	public void VehicleControllerStreamsSteeringAndThrottleEachTick()
	{
		var (w, f) = Mk();
		var c = Dev.Own( new WireVehicle( w ), Dev.Player() );
		var v = Veh( 300 );
		c.LinkEnt( v );
		Dev.Tick( w, 2 );
		Assert.Empty( v.Fired ); // nothing set yet
		Dev.Set( Dev.Drive( c, "Throttle" ), 1.0 );
		var before = v.Fired.Count;
		Dev.Tick( w, 3 );
		var thr = v.Fired.Skip( before ).Where( x => x.Input == "throttle" ).ToList();
		Assert.Equal( 3, thr.Count );
		Assert.All( thr, x => Assert.StartsWith( "1.0", x.Param ) ); // 1 + CurTime%1/1000 is just above 1
		Assert.DoesNotContain( v.Fired, x => x.Input == "steer" );
	}

	[Fact]
	public void UnlinkClearsOutput()
	{
		var (w, f) = Mk();
		var c = Dev.Own( new WireVehicle( w ), Dev.Player() );
		c.LinkEnt( Veh( 300 ) );
		c.UnlinkEnt();
		Assert.Null( ((WireEntityRef)Dev.Out( c, "Vehicle" )).Target );
		var h = Dev.Drive( c, "Handbrake" ); Dev.Set( h, 1.0 );
		Assert.Empty( ((FakeEntity)f.EntityOf( c )!).Fired );
	}

	static (WireEyePod E, FakeEntity V, FakePlayer P) Eye( WireWorld w, string model = "models/props_c17/furniturechair001a.mdl" )
	{
		var e = new WireEyePod( w );
		Assert.Equal( "gmod_wire_eyepod", e.ClassName );
		var v = Veh( 300, model );
		var p = Dev.Player();
		v.Driver = p;
		Assert.True( e.LinkEnt( v ).Ok );
		return (e, v, p);
	}

	[Fact]
	public void EyePodOverlayAndRotate90()
	{
		var (w, f) = Mk();
		var (e, v, p) = Eye( w );
		Assert.True( e.Rotate90 );
		Assert.Equal( new Ang( 0, 90, 0 ), e.EyeAng );
		e.Setup( 1, 0, -5, 5, -2, 2, 1, 1 );
		Assert.Equal( "Default to Zero: Yes\nCumulative: Yes\nMin: -5,-2\nMax: 5,2\nLinked to: models/props_c17/furniturechair001a.mdl\n\nActivated: No", e.OverlayText );
		var (e2, _, _) = Eye( w, "models/other.mdl" );
		Assert.False( e2.Rotate90 );
	}

	[Fact]
	public void EyePodAnglesAreNormalisedAndSentToDriver()
	{
		var (w, f) = Mk();
		var (e, v, p) = Eye( w, "models/other.mdl" );
		w.Hooks.PlayerEnteredVehicle( p, v );
		Dev.Set( Dev.Drive( e, "Enable" ), 1.0 );
		Dev.Set( Dev.Drive( e, "SetPitch" ), 100.0 ); // (100+90)%180-90 = -80
		Dev.Set( Dev.Drive( e, "SetYaw" ), 200.0 );   // (200+180)%360-180 = -160
		Assert.Equal( new Ang( -80, -160, 0 ), e.EyeAng );
		var last = p.EyePodStates.Last();
		Assert.Equal( (new Ang( -80, -160, 0 ), true, false, true, true), last );
		Dev.Set( Dev.Drive( e, "UnfreezePitch" ), 1.0 );
		Assert.False( p.EyePodStates.Last().FP );
		Assert.True( p.EyePodStates.Last().FY );
		Assert.Contains( "In use by: Bob", e.OverlayText );
	}

	[Fact]
	public void EyePodAccumulatesMouseClampsAndClearsIt()
	{
		var (w, f) = Mk();
		var (e, v, p) = Eye( w, "models/other.mdl" );
		e.Setup( 1, 0, 0, 0, -1, 1, 0, 1 ); // clamp Y to [-1,1]
		p.InVeh = true; p.Vehicle_ = v;
		w.Hooks.PlayerEnteredVehicle( p, v );
		var disabled = new GameUserCmd { MouseX = 50, MouseY = 0 };
		w.Hooks.SetupMove( p, disabled );
		Assert.Equal( 50.0, disabled.MouseX ); // not enabled: untouched
		Dev.Set( Dev.Drive( e, "Enable" ), 1.0 );
		var c1 = new GameUserCmd { MouseX = 30, MouseY = -40 };
		w.Hooks.SetupMove( p, c1 );
		Assert.Equal( 3.0, Dev.N( e, "X" ) );
		Assert.Equal( 1.0, Dev.N( e, "Y" ) ); // +4 clamped to 1
		Assert.Equal( new double[] { 3, 1 }, (double[])Dev.Out( e, "XY" ) );
		Assert.Equal( 0.0, c1.MouseX );
		Assert.Equal( 0.0, c1.MouseY );
		w.Hooks.SetupMove( p, new GameUserCmd { MouseX = 20 } );
		Assert.Equal( 5.0, Dev.N( e, "X" ) ); // cumulative
	}

	[Fact]
	public void EyePodRateOfChangeAndZeroOnLeave()
	{
		var (w, f) = Mk();
		var (e, v, p) = Eye( w, "models/other.mdl" );
		e.Setup( 1, 1, 0, 0, 0, 0, 0, 0 );
		p.InVeh = true; p.Vehicle_ = v;
		w.Hooks.PlayerEnteredVehicle( p, v );
		Dev.Set( Dev.Drive( e, "Enable" ), 1.0 );
		w.Hooks.SetupMove( p, new GameUserCmd { MouseX = 30 } );
		w.Hooks.SetupMove( p, new GameUserCmd { MouseX = 10 } );
		Assert.Equal( 1.0, Dev.N( e, "X" ) ); // not cumulative
		w.Hooks.PlayerLeaveVehicle( p, v );
		Assert.Equal( 0.0, Dev.N( e, "X" ) );
		Assert.Equal( new double[] { 0, 0 }, (double[])Dev.Out( e, "XY" ) );
		Assert.False( p.EyePodStates.Last().Enabled );
	}

	[Fact]
	public void EyePodUnlinksWhenVehicleIsRemoved()
	{
		var (w, f) = Mk();
		var (e, v, p) = Eye( w, "models/other.mdl" );
		w.Hooks.EntityRemoved( v );
		Assert.Null( e.Pod );
		Assert.Contains( "Not linked", e.OverlayText );
	}
}

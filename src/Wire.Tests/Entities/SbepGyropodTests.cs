using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class SbepGyropodTests
{
	static (WireWorld W, FakeWorld F, GyropodAdvanced G, FakeEntity Me, FakeEntity Prop) Mk()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var g = new GyropodAdvanced( w );
		Assert.Equal( "gyropod_advanced", g.ClassName );
		var me = (FakeEntity)f.EntityOf( g )!;
		me.Phys = new FakePhysics { Mass = 50 };
		var prop = new FakeEntity( 600, "prop_physics" ) { Pos = new Vec3( 100, 0, 0 ), Phys = new FakePhysics { Mass = 200, Pos = new Vec3( 100, 0, 0 ) } };
		f.Constraints.Add( new List<IGameEntity> { me, prop } );
		return (w, f, g, me, prop);
	}

	[Fact]
	public void PortsAreAsUpstream()
	{
		var (_, _, g, _, _) = Mk();
		Assert.Equal( 33, g.Inputs!.Count );
		Assert.Equal( "VECTOR", g.Inputs["AimVec"].Type );
		Assert.Equal( 9, g.Outputs!.Count );
		Assert.Equal( "ANGLE", g.Outputs["Angles"].Type );
	}

	[Fact]
	public void LimitsAndDefaultsOfTheMultipliers()
	{
		var (_, _, g, _, _) = Mk();
		g.TriggerInput( "MPH Limit", 5000.0, null );
		Assert.Equal( 999, g.SpdL );
		g.TriggerInput( "MPH Limit", 0.0, null );
		Assert.Equal( 250, g.SpdL );
		g.TriggerInput( "Damper", 100.0, null );
		Assert.Equal( 30, g.Damper );
		g.TriggerInput( "PitchMult", 0.0, null );
		Assert.Equal( 1, g.PMult );
		g.TriggerInput( "Level", 4.0, null );
		Assert.True( g.GyroLvl );
		Assert.Equal( 1, g.GyroLevelerOut );
		g.TriggerInput( "AimX", 7.0, null );
		g.TriggerInput( "AimVec", new Vec3( 1, 2, 3 ), null );
		g.TriggerInput( "AimZ", 9.0, null );
		Assert.Equal( new Vec3( 1, 2, 9 ), g.TarPos );
	}

	[Fact]
	public void SwitchingOnWeighsTheShipAndAcceleratesForward()
	{
		var (w, f, g, me, prop) = Mk();
		g.TriggerInput( "Activate", 1.0, null );
		g.TriggerInput( "Forward", 1.0, null );
		g.Think();
		Assert.Equal( 1, Dev.N( g, "On" ) );
		Assert.Equal( 250, g.GyroMass );
		Assert.Equal( 2, g.MoveTable.Count );
		Assert.False( ((FakePhysics)prop.Phys!).GravityEnabled );
		Assert.Equal( 12.5, g.GyroSpeed, 6 );
		Assert.Equal( 2, Dev.N( g, "Props Linked" ) );
		g.Think();
		Assert.Equal( 25, g.GyroSpeed, 6 );
		Assert.Equal( new Vec3( 25, 0, 0 ), ((FakePhysics)prop.Phys).Velocity );
		Assert.True( me.Log.Any( l => l.Contains( "buttons/button1.wav" ) ) );
	}

	[Fact]
	public void SwitchingOffGivesGravityBackAndDampsToTheCurrentSpeed()
	{
		var (w, f, g, me, prop) = Mk();
		g.TriggerInput( "Activate", 1.0, null );
		g.Think();
		g.TriggerInput( "Activate", 0.0, null );
		me.Velocity = new Vec3( 35.2, 0, 0 );
		g.Think();
		Assert.Equal( 0, Dev.N( g, "On" ) );
		Assert.Equal( 35.2, g.GyroSpeed, 6 );
		Assert.Equal( 2, Dev.N( g, "MPH" ) );
		Assert.Equal( 0, g.MoveTable.Count );
		Assert.True( me.Log.Any( l => l.Contains( "buttons/button18.wav" ) ) );
	}

	[Fact]
	public void FreezeFreezesTheWholeContraption()
	{
		var (w, f, g, me, prop) = Mk();
		g.TriggerInput( "Freeze", 1.0, null );
		g.Think();
		Assert.Equal( false, ((FakePhysics)prop.Phys!).MotionEnabled );
		Assert.Equal( 1, Dev.N( g, "Frozen" ) );
		g.TriggerInput( "Freeze", 0.0, null );
		g.Think();
		Assert.Equal( true, ((FakePhysics)prop.Phys).MotionEnabled );
		Assert.Equal( 0, Dev.N( g, "Frozen" ) );
	}

	[Fact]
	public void ThinkRunsEveryHundredthOfASecond()
	{
		var (w, _, g, _, _) = Mk();
		g.Think();
		Assert.Equal( w.CurTime + 0.01, g.NextThinkTime, 9 );
	}

	[Fact]
	public void PitchComesFromTheKeysWithoutADriver()
	{
		var (_, _, g, _, _) = Mk();
		g.TriggerInput( "Activate", 1.0, null );
		g.TriggerInput( "PitchDown", 1.0, null );
		g.TriggerInput( "YawLeft", 1.0, null );
		g.Think();
		Assert.Equal( 2, g.GyroPitch );
		Assert.Equal( 1, g.GyroYaw );
	}

	[Fact]
	public void OnPlanetInsideALogicCaseRadius()
	{
		var f = new FakeWorld();
		var logic = new FakeEntity( 700, "logic_case" ) { Pos = new Vec3( 0, 0, 0 ) };
		logic.KeyValues.Add( new KeyValuePair<string, object>( "Case01", "planet" ) );
		logic.KeyValues.Add( new KeyValuePair<string, object>( "Case02", "500" ) );
		f.All.Add( logic );
		var w = new WireWorld { Game = f };
		var g = new GyropodAdvanced( w );
		var me = (FakeEntity)f.EntityOf( g )!;
		me.Phys = new FakePhysics();
		me.Pos = new Vec3( 100, 0, 0 );
		me.Velocity = new Vec3( 200, 0, 0 );
		g.OnPlanet = false;
		g.Think();
		Assert.True( g.OnPlanet );
	}

	// ---- wireless_gyropod ----

	static (WireWorld W, FakeWorld F, WirelessGyropod G, FakeEntity Me, FakeEntity Prop, FakeEntity Pod, FakePlayer Ply) MkW()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var g = new WirelessGyropod( w );
		Assert.Equal( "wireless_gyropod", g.ClassName );
		var me = (FakeEntity)f.EntityOf( g )!;
		me.Phys = new FakePhysics { Mass = 50 };
		var prop = new FakeEntity( 600, "prop_physics" ) { Pos = new Vec3( 100, 0, 0 ), Phys = new FakePhysics { Mass = 200, Pos = new Vec3( 100, 0, 0 ) } };
		var ply = new FakePlayer( 3, "Pilot" );
		var pod = new FakeEntity( 601, "prop_vehicle_prisoner_pod" ) { Vehicle = true, Driver = ply, Model = "models/nova/airboat_seat.mdl" };
		f.Constraints.Add( new List<IGameEntity> { me, prop } );
		Assert.True( g.Link( pod ) );
		return (w, f, g, me, prop, pod, ply);
	}

	[Fact]
	public void WirelessHasNoWirePorts()
	{
		var (_, _, g, _, _, _, _) = MkW();
		Assert.Null( g.Inputs );
		Assert.False( g.Link( null ) );
	}

	[Fact]
	public void KeysOfTheDriverSteerThePod()
	{
		var (w, _, g, _, _, _, ply) = MkW();
		w.Hooks.Key( ply, 8, true );
		Assert.Equal( 1, g.AxialInput.X );
		w.Hooks.Key( ply, 8, false );
		Assert.Equal( 0, g.AxialInput.X );
		w.Hooks.Key( ply, 8192, true );
		Assert.True( g.SystemOn );
		w.Hooks.Key( ply, 8192, false );
		Assert.True( g.SystemOn );
		w.Hooks.Key( ply, 8192, true );
		Assert.False( g.SystemOn );
		w.Hooks.Key( ply, 99999, true );
		w.Hooks.Key( new FakePlayer( 9, "Other" ), 8, true );
		Assert.Equal( 0, g.AxialInput.X );
	}

	[Fact]
	public void AxialSpeedAddsTheMultiplierAndDampsWhenIdle()
	{
		var (w, _, g, _, _, _, _) = MkW();
		g.TriggerInput( "Activate", 1 );
		g.TriggerInput( "Forward", 1 );
		g.Think();
		Assert.Equal( 50, g.Velocity.X );
		g.TriggerInput( "Forward", 0 );
		Assert.Equal( 0, g.AxialInput.X );
		g.Think();
		Assert.Equal( 49.5, g.Velocity.X, 6 );
	}

	[Fact]
	public void SpeedIsLimited()
	{
		var (_, _, g, _, _, _, _) = MkW();
		g.TriggerInput( "Activate", 1 );
		g.SpdL = 60;
		g.TriggerInput( "Forward", 1 );
		g.Think(); g.Think();
		Assert.Equal( 60, g.Velocity.X );
	}

	[Fact]
	public void WeighingPicksTheEdgeProps()
	{
		var (_, _, g, _, prop, _, _) = MkW();
		g.TriggerInput( "Activate", 1 );
		g.Think();
		Assert.Equal( 250, g.GyroMass );
		Assert.Equal( 2, g.MoveTable.Count );
		Assert.False( ((FakePhysics)prop.Phys!).GravityEnabled );
		g.TriggerInput( "Activate", 1 );
		g.Think();
		Assert.Empty( g.MoveTable );
		Assert.True( ((FakePhysics)prop.Phys).GravityEnabled );
	}

	[Fact]
	public void FreezeAndSoundsOnSwitching()
	{
		var (_, _, g, me, prop, pod, _) = MkW();
		g.TriggerInput( "Freeze", 1 );
		g.Think();
		Assert.Equal( false, ((FakePhysics)prop.Phys!).MotionEnabled );
		Assert.Contains( "buttons/lever7.wav", g.Sounds );
		g.TriggerInput( "Freeze", 1 );
		g.Think();
		Assert.Equal( true, ((FakePhysics)prop.Phys).MotionEnabled );
		Assert.Contains( "buttons/lever6.wav", g.Sounds );
		g.TriggerInput( "Activate", 1 );
		g.Think();
		Assert.Contains( "buttons/button1.wav", g.Sounds );
		Assert.True( g.EngineSounds );
		g.TriggerInput( "Activate", 1 );
		g.Think();
		Assert.Contains( "buttons/button18.wav", g.Sounds );
		Assert.True( pod.Log.Any( l => l.Contains( "button18" ) ) );
	}

	[Fact]
	public void ForcesPushTheMovedPropsOnlyWhileOn()
	{
		var (_, _, g, _, prop, pod, _) = MkW();
		pod.Driver = null;
		g.TriggerInput( "Activate", 1 );
		g.TriggerInput( "Forward", 1 );
		g.Rotation = new Vec3( 1, 0, 0 );
		g.Think();
		var ph = (FakePhysics)prop.Phys!;
		Assert.Equal( new Vec3( 50, 0, 0 ), ph.Velocity );
		Assert.Equal( 6, ph.OffsetForces.Count );
		Assert.Equal( -125, ph.OffsetForces[0].Force.Z, 6 );
	}

	[Fact]
	public void RemovingRestoresGravity()
	{
		var (_, _, g, _, prop, _, _) = MkW();
		g.TriggerInput( "Activate", 1 );
		g.Think();
		g.Remove();
		Assert.True( ((FakePhysics)prop.Phys!).GravityEnabled );
	}
}

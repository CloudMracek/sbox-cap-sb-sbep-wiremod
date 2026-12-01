using Wire.Cap.Orlin;
using Wire.Entities;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>gate_overloader (Cap/Weapons/GateOverloader.cs) and the StarGate.JamRemoteGate / UnJamGate of server/cap.lua, on the shim without the engine.</summary>
public class GateOverloaderTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public GateOverloader Make() => (GateOverloader)Gw.Create( "gate_overloader" );
	}

	[Fact]
	public void EnergyUsageIsClampedAndTheCycleEnergyFollowsIt()
	{
		var o = new Rig().Make();
		o.SetEnergyUsage( 10 );
		Assert.Equal( 400, o.energyPerSecond );
		o.SetEnergyUsage( 99999 );
		Assert.Equal( 4000, o.energyPerSecond );
		Assert.Equal( 4000 * 0.2, o.energyPerCycle, 6 );
	}

	[Fact]
	public void FireWireInputArmsAndDisarms()
	{
		var o = new Rig().Make();
		o.TriggerInput( "Fire", 1.0 );
		Assert.True( o.isArmed );
		o.TriggerInput( "Fire", 0.0 );
		Assert.False( o.isArmed );
	}

	[Fact]
	public void UseTogglesArmedButNotWithinThreeSeconds()
	{
		var r = new Rig();
		var o = r.Make();
		o.Initialize();
		o.Use( null );
		Assert.False( o.isArmed ); // lastUseTime is 0 and the clock is not past 3 yet
		for ( var i = 0; i < 80; i++ ) r.W.Tick();
		o.Use( null );
		Assert.True( o.isArmed );
		o.Use( null );
		Assert.True( o.isArmed ); // lastUseTime + 3 >= CurTime()
	}

	[Fact]
	public void EnergyBeamAsksTheOverloaderWhetherItIsFiring()
	{
		var r = new Rig();
		var o = r.Make();
		var beam = (EnergyBeam)r.Gw.Create( "energy_beam" );
		beam.Setup( o, new EnergyBeamStart(), new EnergyBeamDamage(), 800, "255 0 0", null );
		Assert.False( beam.IsSourceValid() ); // IsFiring() is false
	}

	[Fact]
	public void DestructTakesTheOverloaderOutOnce()
	{
		var o = new Rig().Make();
		o.Initialize();
		o.Destruct();
		Assert.True( o.isDestructing );
		Assert.False( o.IsValid() );
	}

	[Fact]
	public void JamRemoteGateStubsBothGatesAndUnJamRestoresThem()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		OrlinClasses.Register( w );
		var a = OrlinHost.For( w ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		var b = Wire.Cap.Sg1.Sg1Host.For( w ).Create( new Vec3( 500, 0, 0 ), new Ang( 0, 0, 0 ) );
		a.Target = b; b.Target = a;
		b.IsOpen = true; b.Outbound = false; // the remote gate: open and inbound
		Assert.True( StarGate.JamRemoteGate( b ) );
		Assert.True( a.jammed && b.jammed );
		Assert.True( b.DummyClose && b.DummyOpen && b.DummyActivateStargate && b.DummyDeactivateStargate && b.DummyEmergencyShutdown );
		Assert.True( a.JamUnjamsOnActivate );
		Assert.True( StarGate.UnJamGate( b ) );
		Assert.False( a.jammed || b.jammed );
		Assert.False( b.DummyClose || b.DummyOpen || b.DummyActivateStargate || a.JamUnjamsOnActivate );
	}

	[Fact]
	public void JamRemoteGateRefusesAGateThatIsOutbound()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		OrlinClasses.Register( w );
		var a = OrlinHost.For( w ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		a.IsOpen = true; a.Outbound = true;
		Assert.False( StarGate.JamRemoteGate( a ) ); // server/cap.lua: IsStargateOutbound(gate) is the refusing branch
		Assert.False( a.jammed );
	}

	[Fact]
	public void HostStandsTheScriptedOverloaderOnTheDeviceAndRoutesTheFireInput()
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var t = (CapEntityDevice)EntityRegistry.Create( w, "gate_overloader" )!;
		var o = OverloaderHost.For( w ).Of( t )!;
		Assert.NotNull( o );
		Assert.False( o.isArmed );
		t.TriggerInput( "Fire", 1.0, null );
		Assert.True( o.isArmed );
		t.TriggerInput( "Fire", 0.0, null );
		Assert.False( o.isArmed );
	}
}

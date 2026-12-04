using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>sg_vehicle_teltac / teltak_button (Cap/Ships/SgVehicleTeltac*.cs, TeltakButton.cs), on the shim without the engine.</summary>
public class SgVehicleTeltacTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public T Make<T>( string cls ) where T : Entity { var e = (T)Gw.Create( cls ); e.Spawn(); return e; }
	}

	[Fact]
	public void TeltacSpawnsWithItsFlightVars()
	{
		var t = new Rig().Make<SgVehicleTeltac>( "sg_vehicle_teltac" );
		Assert.Equal( 20000, t.GetNetworkedInt( "health" ) );
		Assert.Equal( "Teltak", t.Vehicle );
		Assert.Equal( 1750, t.MaxSpeed );
		Assert.Equal( -1000, t.BackwardSpeed );
		Assert.True( t.Hover );
		Assert.True( t.HoverAlways );
		Assert.True( t.CanJump );
		Assert.True( t.CanFire );
		Assert.False( t.CanUse );
	}

	[Fact]
	public void DamageDisablesFireThenCloakThenJump()
	{
		var t = new Rig().Make<SgVehicleTeltac>( "sg_vehicle_teltac" );
		var d = new Wire.Gmod.DamageInfo();
		t.SetNetworkedInt( "health", 1600 ); d.SetDamage( 200 ); t.OnTakeDamage( d );
		Assert.Equal( 1400, t.GetNetworkedInt( "health" ) );
		Assert.False( t.CanFire ); Assert.True( t.CanCloak ); Assert.True( t.CanJump );
		d.SetDamage( 500 ); t.OnTakeDamage( d );
		Assert.False( t.CanCloak ); Assert.True( t.CanJump );
		d.SetDamage( 500 ); t.OnTakeDamage( d );
		Assert.False( t.CanJump );
	}

	[Fact]
	public void HyperspaceInputsSetTheDestination()
	{
		var t = new Rig().Make<SgVehicleTeltac>( "sg_vehicle_teltac" );
		t.TriggerInput( "Hyperspace", new Vec3( 1, 2, 3 ) );
		Assert.True( t.DestSet ); Assert.True( t.HyperVector );
		Assert.Equal( new Vec3( 1, 2, 3 ), t.HyperspaceVector );
		t.TriggerInput( "Hyperspace X", 50.0 );
		Assert.False( t.HyperVector );
		Assert.Equal( 50, SgVehicleTeltac.HyperspacePos["X"] );
	}

	[Fact]
	public void CloakTogglesAndLocksForTwoSeconds()
	{
		var t = new Rig().Make<SgVehicleTeltac>( "sg_vehicle_teltac" );
		t.ToggleCloak();
		Assert.True( t.Cloaked ); Assert.True( t.Enabled() ); Assert.False( t.CanDoCloak );
		t.ToggleCloak(); // locked: nothing happens
		Assert.True( t.Cloaked );
	}

	[Fact]
	public void SpawnFunctionPartsAndButtonsExist()
	{
		var t = new Rig().Make<SgVehicleTeltac>( "sg_vehicle_teltac" );
		t.SpawnRings( null ); t.SpawnRingPanel( null ); t.SpawnDoor( null ); t.SpawnButtons( null );
		Assert.NotNull( t.InRing ); Assert.NotNull( t.OutRing ); Assert.NotNull( t.RingPanel );
		Assert.NotNull( t.Door ); Assert.NotNull( t.Door2 ); Assert.NotNull( t.Door3 );
		Assert.Equal( 5, SgVehicleTeltac.Buttons.Count );
		Assert.True( ( (TeltakButton)SgVehicleTeltac.Buttons[3] ).RearDoor );
	}
}

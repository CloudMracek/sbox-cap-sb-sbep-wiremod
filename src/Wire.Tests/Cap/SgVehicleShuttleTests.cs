using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>sg_vehicle_shuttle (Cap/Ships/SgVehicleShuttle*.cs), on the shim without the engine.</summary>
public class SgVehicleShuttleTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public T Make<T>( string cls ) where T : Entity { var e = (T)Gw.Create( cls ); e.Spawn(); return e; }
	}

	[Fact]
	public void ShuttleSpawnsWithItsFlightVarsAndAShieldGenerator()
	{
		var s = new Rig().Make<SgVehicleShuttle>( "sg_vehicle_shuttle" );
		Assert.Equal( 2000, s.GetNetworkedInt( "health" ) );
		Assert.Equal( "Shuttle", s.Vehicle );
		Assert.Equal( 1750, s.MaxSpeed );
		Assert.Equal( -600, s.BackwardSpeed );
		Assert.True( s.Hover );
		Assert.NotNull( s.ShieldGen );
		Assert.Equal( new double[] { 0.1, 0.5, -5 }, s.ShieldGen!.StrengthMultiplier );
	}

	[Fact]
	public void DamageIsTakenAtOneTenthAndDisablesTurretsThenShield()
	{
		var s = new Rig().Make<SgVehicleShuttle>( "sg_vehicle_shuttle" );
		var d = new Wire.Gmod.DamageInfo(); d.SetDamage( 100 );
		s.OnTakeDamage( d );
		Assert.Equal( 1990, s.GetNetworkedInt( "health" ) );
		Assert.False( s.TurretDisabled );
		s.SetNetworkedInt( "health", 300 );
		d.SetDamage( 600 );
		s.OnTakeDamage( d );
		Assert.Equal( 240, s.GetNetworkedInt( "health" ) );
		Assert.True( s.TurretDisabled );
		Assert.False( s.ShieldOffline );
	}

	[Fact]
	public void BlastsStopAtTenUntilTheCountDrainsToZero()
	{
		var s = new Rig().Make<SgVehicleShuttle>( "sg_vehicle_shuttle" );
		for ( var i = 0; i < 10; i++ ) s.FireBlast( new Vec3( 0, 525, 0 ) );
		Assert.Equal( 10, ents.FindByClass( "energy_pulse" ).Count );
		s.FireBlast( new Vec3( 0, 525, 0 ) ); // blocked: count drops by 0.5, CanFire false
		Assert.Equal( 10, ents.FindByClass( "energy_pulse" ).Count );
		Assert.False( s.CanFire );
		Assert.Equal( 9.5, s.BlastCount );
		for ( var i = 0; i < 19; i++ ) s.FireBlast( new Vec3( 0, 525, 0 ) );
		Assert.Equal( 0, s.BlastCount );
		Assert.True( s.CanFire );
	}

	[Fact]
	public void ShieldWireInputToggles()
	{
		var s = new Rig().Make<SgVehicleShuttle>( "sg_vehicle_shuttle" );
		s.TriggerInput( "Shield", 1.0 );
		s.Think();
		Assert.Equal( 1.0, s.GetWire( "Shield Enabled", 0.0, true ) );
	}
}

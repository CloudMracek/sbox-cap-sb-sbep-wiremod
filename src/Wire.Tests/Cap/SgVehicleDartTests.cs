using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>sg_vehicle_dart and dart_harvester (Cap/Ships/SgVehicleDart*.cs, DartHarvester*.cs), on the shim without the engine.</summary>
public class SgVehicleDartTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public SgVehicleDart Make() { var d = (SgVehicleDart)Gw.Create( "sg_vehicle_dart" ); d.Spawn(); return d; }
	}

	[Fact]
	public void SpawnsWithItsHealthAndTheHarvesterOnTheSuckAttachment()
	{
		var d = new Rig().Make();
		Assert.Equal( 500, d.GetNetworkedInt( "health" ) );
		Assert.Equal( "Dart", d.Vehicle );
		Assert.NotNull( d.Harvester );
		Assert.Equal( 10, d.Harvester!.MaxEnts );
		var suck = d.GetAttachment( d.LookupAttachment( "Suck" ) );
		Assert.NotNull( suck );
		Assert.Equal( suck!.Pos.X, d.Harvester.GetPos().X, 3 );
	}

	[Fact]
	public void FireTurretsAlternatesTheTwoCannons()
	{
		var d = new Rig().Make();
		Assert.Equal( 1, d.ShootingCann );
		d.FireTurrets();
		Assert.Equal( 2, d.ShootingCann );
		d.FireTurrets();
		Assert.Equal( 1, d.ShootingCann );
	}

	[Fact]
	public void DamageTakesAwayHealth()
	{
		var d = new Rig().Make();
		d.OnTakeDamage( new DamageInfo { Damage = 100 } );
		Assert.Equal( 400, d.GetNetworkedInt( "health" ) );
	}

	[Fact]
	public void HarvesterTurnsOnAndSpitsNothingWhenEmpty()
	{
		var d = new Rig().Make();
		d.Harvester!.TurnOn( true );
		Assert.True( d.Harvester.GetNetworkedBool( "on" ) );
		d.Harvester.Spit();
		Assert.Empty( d.Harvester.Ents );
	}
}

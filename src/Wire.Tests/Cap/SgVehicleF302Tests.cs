using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>sg_vehicle_f302 (Cap/Ships/SgVehicleF302*.cs, Turret302, Missile302), on the shim without the engine.</summary>
public class SgVehicleF302Tests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public T Make<T>( string cls ) where T : Entity { var e = (T)Gw.Create( cls ); e.Spawn(); return e; }
	}

	[Fact]
	public void F302SpawnsWithItsFlightVars()
	{
		var s = new Rig().Make<SgVehicleF302>( "sg_vehicle_f302" );
		Assert.Equal( 500, s.GetNetworkedInt( "health" ) );
		Assert.Equal( 2500, s.MaxSpeed );
		Assert.Equal( 5, s.RollSpeed );
		Assert.False( s.Hover );
	}

	[Fact]
	public void DamageIsTakenAtOneFifth()
	{
		var s = new Rig().Make<SgVehicleF302>( "sg_vehicle_f302" );
		var d = new Wire.Gmod.DamageInfo(); d.SetDamage( 100 );
		s.OnTakeDamage( d );
		Assert.Equal( 480, s.GetNetworkedInt( "health" ) );
	}

	[Fact]
	public void WireTargetInputsSetThePosition()
	{
		var s = new Rig().Make<SgVehicleF302>( "sg_vehicle_f302" );
		s.TriggerInput( "X", 10.0 ); s.TriggerInput( "Y", 20.0 ); s.TriggerInput( "Z", 30.0 );
		Assert.True( s.PositionSet );
		Assert.Equal( new Vec3( 10, 20, 30 ), s.Target );
	}

	[Fact]
	public void LaunchingAMissileCountsIt()
	{
		var s = new Rig().Make<SgVehicleF302>( "sg_vehicle_f302" );
		s.FireMissile( new Vec3( 0, 0, 100 ) );
		Assert.Equal( 1, s.MissileCount );
		Assert.Single( s.Missiles );
		Assert.Single( ents.FindByClass( "302missile" ) );
	}
}

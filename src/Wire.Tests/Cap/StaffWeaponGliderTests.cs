using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>staff_weapon_glider (Cap/Ships/StaffWeaponGlider.cs), on the shim without the engine.</summary>
public class StaffWeaponGliderTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public StaffWeaponGlider Make() { var e = (StaffWeaponGlider)Gw.Create( "staff_weapon_glider" ); e.Spawn(); return e; }
	}

	[Fact]
	public void FireInputShootsAPulseAndStartsTheDelay()
	{
		var s = new Rig().Make();
		Assert.Equal( 0.3, s.Delay );
		s.TriggerInput( "Fire", 1.0 );
		Assert.Single( s.Shots );
		Assert.Single( ents.FindByClass( "energy_pulse" ) );
		Assert.True( s.NextFire > 0 );
		Assert.True( s.fire );
	}

	[Fact]
	public void DirectionAndTargetInputsFillTheVectors()
	{
		var s = new Rig().Make();
		s.TriggerInput( "Dir_X", 1.0 ); s.TriggerInput( "Dir_Z", 3.0 ); s.TriggerInput( "Y", 5.0 );
		Assert.Equal( new Vec3( 1, 0, 3 ), s.DirectionVector );
		Assert.Equal( new Vec3( 0, 5, 0 ), s.TargetVector );
	}

	[Fact]
	public void FireZeroStopsContinuousFire()
	{
		var s = new Rig().Make();
		s.TriggerInput( "Fire", 1.0 );
		s.TriggerInput( "Fire", 0.0 );
		Assert.False( s.fire );
	}
}

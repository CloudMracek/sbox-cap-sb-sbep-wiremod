using Wire.Cap.GateExtras;
using Wire.Cap.Weapons;
using Wire.Entities;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

public class AsuranGateWeaponTests
{
	[Fact]
	public void EnergyUsageIsClampedAndFireArmsAndDisarms()
	{
		var w = new WireWorld();
		var gw = GateExtrasClasses.Register( w );
		gw.Enter();
		var a = (AsuranGateWeapon)ents.Create( "asuran_gate_weapon" );
		a.Spawn();
		Assert.Equal( 1000, a.energyPerSecond );
		Assert.Equal( 250, a.energyPerCycle, 6 );
		a.SetEnergyUsage( 10 );
		Assert.Equal( 200, a.energyPerSecond );
		a.SetEnergyUsage( 99999 );
		Assert.Equal( 2000, a.energyPerSecond );
		a.TriggerInput( "Fire", 1.0 );
		Assert.True( a.isArmed );
		a.TriggerInput( "Fire", 0.0 );
		Assert.False( a.isArmed );
		var p = a.GetEmitterPos();
		Assert.Equal( -40.4496 + 10, p.X, 2 ); // emitter0 + forward*10 on an unrotated entity at the origin
	}
}

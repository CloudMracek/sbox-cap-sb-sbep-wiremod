using Wire.Cap.Ents;
using Wire.Cap.GateExtras;
using Wire.Entities;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

public class OriSatelliteTests
{
	[Fact]
	public void ChargesWhileTheShieldAndTheWeaponRunOnTheirTimers()
	{
		var w = new WireWorld();
		var gw = GateExtrasClasses.Register( w );
		Wire.Cap.Shield.Shield.Register( gw );
		Wire.Cap.Ents.EnergyBeam2.Register( gw );
		var s = (OriSatelliteEntity)ents.Create( "ori_satellite" );
		s.Spawn();
		Assert.NotNull( s.Light );
		Assert.NotNull( s.Light2 );
		Assert.Equal( 100, s.StrengthShield );
		Assert.Equal( 500, s.HealthWep );
		s.WepPower = 100;
		s.TriggerInput( "Active", 1.0 );
		s.TriggerInput( "Fire", 1.0 );
		s.TriggerInput( "Shield", 1.0 );
		s.LowProrityThink();
		Assert.Equal( 0, s.WepPower );
		Assert.NotNull( s.Shield );
	}
}

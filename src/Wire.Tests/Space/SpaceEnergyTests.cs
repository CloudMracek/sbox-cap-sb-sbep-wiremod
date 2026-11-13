using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SpaceEnergyTests
{
	[Fact]
	public void FusionReactorRunsOnWaterAndHeavyWater()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 200000, 0), ("water", 1000, 1000), ("steam", 1000, 0), ("heavy water", 100, 50) );
		var f = Sp.On( new GeneratorEnergyFusion( w ), n );
		Assert.Equal( "generator_energy_fusion", f.ClassName );
		f.SetActive( 1 );
		Assert.Equal( 1, Dev.N( f, "On" ) );
		f.Think();
		Assert.Equal( 5000, Sp.Net( n, "energy" ) );
		Assert.Equal( 959, Sp.Net( n, "water" ) );
		Assert.Equal( 42, Sp.Net( n, "steam" ) );
	}

	[Fact]
	public void FusionWithoutWaterOrHeavyWaterIsWeak()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 200000, 0), ("water", 1000, 0) );
		RdDevice.Rand = ( lo, hi ) => hi;
		var f = Sp.On( new GeneratorEnergyFusion( w ), n );
		f.SetActive( 1 );
		f.Think();
		Assert.True( Sp.Net( n, "energy" ) < 5000 );
		Assert.True( Sp.Net( n, "energy" ) > 0 );
	}

	[Fact]
	public void FusionGoesCriticalAndNukesAtFullEnergy()
	{
		var w = Sp.W();
		var f = new GeneratorEnergyFusion( w );
		var n = Sp.Grid( w, ("energy", 200000, 100000), ("water", 1000, 1000), ("heavy water", 100, 50) );
		Sp.On( f, n );
		f.Damage();
		RdDevice.Rand = ( lo, hi ) => 10;
		f.Think();
		Assert.Equal( 1, f.Critical );
		f.Destruct();
		Assert.True( f.Nuked );
		Assert.Equal( 0, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void FusionDestructBelowLimitIsOrdinary()
	{
		var w = Sp.W();
		var f = new GeneratorEnergyFusion( w );
		var n = Sp.Grid( w, ("energy", 200000, 10) );
		Sp.On( f, n );
		f.Destruct();
		Assert.False( f.Nuked );
		f.Repair();
		Assert.Equal( 0, f.Damaged );
	}

	[Fact]
	public void HydroNeedsWater()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 0) );
		var h = Sp.On( new GeneratorEnergyHydro( w ), n );
		Assert.Equal( "generator_energy_hydro", h.ClassName );
		for ( int i = 0; i < 10; i++ ) h.Think();
		Assert.Equal( 0, Sp.Net( n, "energy" ) );
		h.WaterOverride = 3;
		h.GenEnergy();
		Assert.Equal( 100, Sp.Net( n, "energy" ) );
		Assert.Equal( 1, h.Active );
		h.WaterOverride = 0;
		h.GenEnergy();
		Assert.Equal( 0, h.Active );
	}

	[Fact]
	public void SolarPanelNeedsLightAndAtmosphereThinsIt()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 1000, 0) );
		var s = Sp.On( new GeneratorEnergySolar( w ), n );
		Assert.Equal( "generator_energy_solar", s.ClassName );
		s.Think();
		Assert.Equal( 8, Sp.Net( n, "energy" ) );
		s.Sunlight = _ => 0;
		s.Think();
		Assert.Equal( 0, s.Active );
		Sp.Earth( w );
		s.Sunlight = _ => 1;
		s.Think();
		Assert.Equal( 8 + 4, Sp.Net( n, "energy" ) );
		s.Damage();
		s.Think();
		Assert.Equal( 12 + 2, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void WindTurbineNeedsAnAtmosphere()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 100000, 0) );
		var g = Sp.On( new GeneratorEnergyWind( w ), n );
		Assert.Equal( "generator_energy_wind", g.ClassName );
		for ( int i = 0; i < 10; i++ ) g.Think();
		Assert.Equal( 0, g.Active );
		Sp.Earth( w );
		RdDevice.Rand = ( lo, hi ) => 5;
		for ( int i = 0; i < 10; i++ ) g.Think();
		Assert.Equal( 1, g.Active );
		Assert.Equal( 500, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void RamScoopCollectsInSpaceBySpeed()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("hydrogen", 1000, 0) );
		var r = Sp.On( new GeneratorRamscoop( w ), n );
		Assert.Equal( "generator_ramscoop", r.ClassName );
		r.SpeedFn = () => 500;
		for ( int i = 0; i < 10; i++ ) r.Think();
		Assert.Equal( 50, Sp.Net( n, "hydrogen" ) );
		for ( int i = 0; i < 10; i++ ) r.Think();
		Assert.Equal( 100, Sp.Net( n, "hydrogen" ) );
		Sp.Earth( w );
		for ( int i = 0; i < 10; i++ ) r.Think();
		Assert.Equal( 0, r.Active );
	}

	[Fact]
	public void TerraformerOnlyOpensItsMenu()
	{
		var w = Sp.W();
		var t = new BaseTerraformer( w );
		Assert.Equal( "base_terraformer", t.ClassName );
		var p = Dev.Player();
		t.SetActive( 1, p );
		Assert.Same( p, t.MenuFor );
	}
}

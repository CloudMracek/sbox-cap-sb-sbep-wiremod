using Wire.Entities;
using Wire.Tests.Entities;
using Wire.Space;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SpaceGeneratorTests
{
	static (WireWorld W, ResourceNode N) Rig( params (string, double, double)[] stock )
	{
		var w = Sp.W();
		return (w, Sp.Grid( w, stock ));
	}

	[Fact]
	public void GasCompressorFillsTheNetworkOnAPlanet()
	{
		var (w, n) = Rig( ("energy", 1000, 1000), ("oxygen", 1000, 0) );
		Sp.Earth( w );
		var g = Sp.On( new GeneratorGas( w ), n );
		Assert.Equal( "generator_gas", g.ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 990, Sp.Net( n, "energy" ) );
		Assert.Equal( 80, Sp.Net( n, "oxygen" ) );
		Assert.Equal( 80, Dev.N( g, "GasProduction" ) );
		Assert.Equal( 10, Dev.N( g, "EnergyUsage" ) );
	}

	[Fact]
	public void GasCompressorMakesNothingInSpace()
	{
		var (w, n) = Rig( ("energy", 1000, 1000), ("oxygen", 1000, 0) );
		var g = Sp.On( new GeneratorGas( w ), n );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 0, Sp.Net( n, "oxygen" ) );
	}

	[Fact]
	public void GasCompressorTurnsOffWithoutEnergyAndSinksInWater()
	{
		var (w, n) = Rig( ("energy", 1000, 5), ("oxygen", 1000, 0) );
		Sp.Earth( w );
		var g = Sp.On( new GeneratorGas( w ), n );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 0, g.Active );
		var (w2, n2) = Rig( ("energy", 1000, 1000), ("oxygen", 1000, 0) );
		var g2 = Sp.On( new GeneratorGas( w2 ), n2 );
		g2.SetActive( 1 );
		g2.WaterOverride = 2;
		g2.Think();
		Assert.Equal( 0, g2.Active );
		Assert.True( g2.Exploded );
	}

	[Fact]
	public void WaterAirExtractorSplitsWater()
	{
		var (w, n) = Rig( ("energy", 1000, 1000), ("water", 2000, 2000), ("oxygen", 1000, 0), ("hydrogen", 2000, 0) );
		Sp.Earth( w );
		var g = Sp.On( new GeneratorGasO2hWater( w ), n );
		Assert.Equal( "generator_gas_o2h_water", g.ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 850, Sp.Net( n, "energy" ) );
		Assert.Equal( 1500, Sp.Net( n, "water" ) );
		Assert.Equal( 250, Sp.Net( n, "oxygen" ) );
		Assert.Equal( 1000, Sp.Net( n, "hydrogen" ) );
	}

	[Fact]
	public void WaterHeaterWarmsUpThenMakesSteam()
	{
		var (w, n) = Rig( ("energy", 5000, 5000), ("water", 1000, 1000), ("steam", 1000, 0) );
		var g = Sp.On( new GeneratorGasSteam( w ), n );
		Assert.Equal( "generator_gas_steam", g.ClassName );
		g.SetActive( 1 );
		for ( int i = 0; i < 6; i++ ) g.Think();
		Assert.Equal( 6, g.Time );
		Assert.Equal( 0, Sp.Net( n, "steam" ) );
		Assert.Equal( 4400, Sp.Net( n, "energy" ) );
		g.Think();
		Assert.Equal( 10, Sp.Net( n, "steam" ) );
		Assert.Equal( 4300, Sp.Net( n, "energy" ) );
		Assert.Equal( 930, Sp.Net( n, "water" ) );
	}

	[Fact]
	public void HeavyWaterElectrolyzer()
	{
		var (w, n) = Rig( ("energy", 5000, 5000), ("water", 1000, 1000), ("heavy water", 100, 0) );
		var g = Sp.On( new GeneratorLiquidHvywater( w ), n );
		Assert.Equal( "generator_liquid_hvywater", g.ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 4800, Sp.Net( n, "energy" ) );
		Assert.Equal( 600, Sp.Net( n, "water" ) );
		Assert.Equal( 4, Sp.Net( n, "heavy water" ) );
	}

	[Fact]
	public void LiquidNitrogenGenerator()
	{
		var (w, n) = Rig( ("energy", 5000, 5000), ("nitrogen", 1000, 1000), ("liquid nitrogen", 1000, 0) );
		var g = Sp.On( new GeneratorLiquidNitrogen( w ), n );
		Assert.Equal( "generator_liquid_nitrogen", g.ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 4550, Sp.Net( n, "energy" ) );
		Assert.Equal( 940, Sp.Net( n, "nitrogen" ) );
		Assert.Equal( 45, Sp.Net( n, "liquid nitrogen" ) );
	}

	[Fact]
	public void WaterPumpWorksEveryTenthThinkAndNeedsWater()
	{
		var (w, n) = Rig( ("energy", 1000, 1000), ("water", 1000, 0) );
		var g = Sp.On( new GeneratorLiquidWater( w ), n );
		Assert.Equal( "generator_liquid_water", g.ClassName );
		g.WaterOverride = 3;
		g.SetActive( 1 );
		for ( int i = 0; i < 9; i++ ) g.Think();
		Assert.Equal( 0, Sp.Net( n, "water" ) );
		g.Think();
		Assert.Equal( 80, Sp.Net( n, "water" ) );
		Assert.Equal( 990, Sp.Net( n, "energy" ) );
		g.WaterOverride = 0;
		for ( int i = 0; i < 10; i++ ) g.Think();
		Assert.Equal( 0, g.Active );
	}

	[Fact]
	public void HydrogenFuelCellMakesEnergyAndWater()
	{
		var (w, n) = Rig( ("energy", 1000, 0), ("water", 1000, 0), ("hydrogen", 2000, 2000), ("oxygen", 1000, 1000) );
		var g = Sp.On( new GeneratorLiquidWater2( w ), n );
		Assert.Equal( "generator_liquid_water2", g.ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 125, Sp.Net( n, "energy" ) );
		Assert.Equal( 200, Sp.Net( n, "water" ) );
		Assert.Equal( 1600, Sp.Net( n, "hydrogen" ) );
		Assert.Equal( 900, Sp.Net( n, "oxygen" ) );
	}

	[Fact]
	public void LiquidNitrogenRecycler()
	{
		var (w, n) = Rig( ("energy", 1000, 1000), ("water", 1000, 1000), ("nitrogen", 1000, 1000), ("hot liquid nitrogen", 1000, 1000), ("liquid nitrogen", 5000, 1000) );
		var g = Sp.On( new GeneratorRecyclerLiqNitrogen( w ), n );
		Assert.Equal( "generator_recycler_liq_nitrogen", g.ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 900, Sp.Net( n, "energy" ) );
		Assert.Equal( 920, Sp.Net( n, "hot liquid nitrogen" ) );
		Assert.Equal( 1070, Sp.Net( n, "liquid nitrogen" ) );
	}

	[Fact]
	public void NitrogenRecycler()
	{
		var (w, n) = Rig( ("energy", 1000, 1000), ("liquid nitrogen", 1000, 1000), ("nitrogen", 1000, 0), ("water", 1000, 0) );
		var g = Sp.On( new GeneratorRecyclerNitrogen( w ), n );
		Assert.Equal( "generator_recycler_nitrogen", g.ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 900, Sp.Net( n, "energy" ) );
		Assert.Equal( 920, Sp.Net( n, "liquid nitrogen" ) );
		Assert.Equal( 35, Sp.Net( n, "nitrogen" ) );
		Assert.Equal( 35, Sp.Net( n, "water" ) );
	}

	[Fact]
	public void SteamTurbine()
	{
		var (w, n) = Rig( ("energy", 1000, 0), ("steam", 1000, 100), ("water", 1000, 0) );
		var g = Sp.On( new GeneratorEnergySteamTurbine( w ), n );
		Assert.Equal( "generator_energy_steam_turbine", g.ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 90, Sp.Net( n, "steam" ) );
		Assert.Equal( 90, Sp.Net( n, "energy" ) );
		Assert.Equal( 10, Sp.Net( n, "water" ) );
	}

	[Fact]
	public void MultiplierAndOverdriveScaleTheWork()
	{
		var (w, n) = Rig( ("energy", 5000, 5000), ("nitrogen", 1000, 1000), ("liquid nitrogen", 1000, 0) );
		var g = Sp.On( new GeneratorLiquidNitrogen( w ), n );
		RdDevice.Rand = ( lo, hi ) => lo;
		g.SetActive( 1 );
		g.TriggerInput( "Multiplier", 2.0, null );
		g.Think();
		Assert.Equal( 4100, Sp.Net( n, "energy" ) );
		Assert.Equal( 90, Sp.Net( n, "liquid nitrogen" ) );
		g.TriggerInput( "Multiplier", 1.0, null );
		g.TriggerInput( "Overdrive", 1.0, null );
		Assert.Equal( 2, g.OOO );
		g.Think();
		Assert.Equal( 4100 - 900, Sp.Net( n, "energy" ) );
		Assert.Equal( 90 + 90, Sp.Net( n, "liquid nitrogen" ) );
		Assert.True( g.Health < g.MaxHealth );
	}

	[Fact]
	public void UseTogglesAndDoubleUseOverdrives()
	{
		var (w, n) = Rig( ("energy", 1000, 1000) );
		var g = Sp.On( new GeneratorLiquidNitrogen( w ), n );
		g.SetActive( null );
		Assert.Equal( 1, g.Active );
		g.SetActive( null );
		Assert.Equal( 1, g.Overdrive );
		g.SetActive( null );
		Assert.Equal( 0, g.Active );
		Assert.Equal( 0, g.Overdrive );
	}

	[Fact]
	public void DamageMayShutItDown()
	{
		var (w, n) = Rig( ("energy", 1000, 1000) );
		var g = Sp.On( new GeneratorLiquidNitrogen( w ), n );
		g.SetActive( 1 );
		RdDevice.Rand = ( lo, hi ) => 1;
		g.Damage();
		Assert.Equal( 0, g.Active );
		Assert.Equal( 1, g.Damaged );
		g.Repair();
		Assert.Equal( 0, g.Damaged );
	}
}

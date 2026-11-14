using Wire.Space.Ent;
using Wire.Gmod;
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
		var w = Sp.W( map: true );
		return (w, Sp.Grid( w, stock ));
	}

	[Fact]
	public void GasCompressorFillsTheNetworkOnAPlanet()
	{
		var (w, n) = Rig( ("energy", 1000, 1000), ("oxygen", 1000, 0) );
		Sp.Earth( w );
		var g = Sp.On( Sp.Make<GeneratorGas>( w, "generator_gas" ), n );
		Assert.Equal( "generator_gas", Sp.Dv( g ).ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 990, Sp.Net( n, "energy" ) );
		Assert.Equal( 80, Sp.Net( n, "oxygen" ) );
		Assert.Equal( 80, Dev.N( Sp.Dv( g ), "GasProduction" ) );
		Assert.Equal( 10, Dev.N( Sp.Dv( g ), "EnergyUsage" ) );
	}

	[Fact]
	public void GasCompressorMakesNothingInSpace()
	{
		var (w, n) = Rig( ("energy", 1000, 1000), ("oxygen", 1000, 0) );
		var g = Sp.On( Sp.Make<GeneratorGas>( w, "generator_gas" ), n );
		Sp.Check( g ); // SB think: ent.environment = sb_space
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 0, Sp.Net( n, "oxygen" ) );
	}

	[Fact]
	public void GasCompressorTurnsOffWithoutEnergyAndSinksInWater()
	{
		var (w, n) = Rig( ("energy", 1000, 5), ("oxygen", 1000, 0) );
		Sp.Earth( w );
		var g = Sp.On( Sp.Make<GeneratorGas>( w, "generator_gas" ), n );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 0, g.Active );
		var w2 = Sp.W( true );
		var n2 = Sp.Grid( w2, ("energy", 1000, 1000), ("oxygen", 1000, 0) );
		var g2 = Sp.On( Sp.Make<GeneratorGas>( w2, "generator_gas" ), n2 );
		g2.SetActive( 1 );
		Sp.Wet( g2, 2 );
		g2.Think();
		Assert.Equal( 0, g2.Active );
		Assert.False( g2.IsValid() ); // self.LS.Destruct(self, true): Explode2 removes it
	}

	[Fact]
	public void WaterAirExtractorSplitsWater()
	{
		var (w, n) = Rig( ("energy", 1000, 1000), ("water", 2000, 2000), ("oxygen", 1000, 0), ("hydrogen", 2000, 0) );
		Sp.Earth( w );
		var g = Sp.On( Sp.Make<GeneratorGasO2hWater>( w, "generator_gas_o2h_water" ), n );
		Assert.Equal( "generator_gas_o2h_water", Sp.Dv( g ).ClassName );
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
		var g = Sp.On( Sp.Make<GeneratorGasSteam>( w, "generator_gas_steam" ), n );
		Assert.Equal( "generator_gas_steam", Sp.Dv( g ).ClassName );
		g.SetActive( 1 );
		for ( int i = 0; i < 6; i++ ) g.Think();
		Assert.Equal( 6, g.time );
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
		var g = Sp.On( Sp.Make<GeneratorLiquidHvywater>( w, "generator_liquid_hvywater" ), n );
		Assert.Equal( "generator_liquid_hvywater", Sp.Dv( g ).ClassName );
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
		var g = Sp.On( Sp.Make<GeneratorLiquidNitrogen>( w, "generator_liquid_nitrogen" ), n );
		Assert.Equal( "generator_liquid_nitrogen", Sp.Dv( g ).ClassName );
		g.SetActive( 1 );
		g.Think();
		Assert.Equal( 4550, Sp.Net( n, "energy" ) );
		Assert.Equal( 940, Sp.Net( n, "nitrogen" ) );
		Assert.Equal( 45, Sp.Net( n, "liquid nitrogen" ) );
	}

	[Fact]
	public void WaterPumpWorksEveryTenthThinkAndNeedsWater()
	{
		var w = Sp.W( true );
		var n = Sp.Grid( w, ("energy", 1000, 1000), ("water", 1000, 0) );
		var g = Sp.On( Sp.Make<GeneratorLiquidWater>( w, "generator_liquid_water" ), n );
		Assert.Equal( "generator_liquid_water", Sp.Dv( g ).ClassName );
		Sp.Wet( g, 3 );
		g.SetActive( 1 );
		for ( int i = 0; i < 9; i++ ) g.Think();
		Assert.Equal( 0, Sp.Net( n, "water" ) );
		g.Think();
		Assert.Equal( 80, Sp.Net( n, "water" ) );
		Assert.Equal( 990, Sp.Net( n, "energy" ) );
		Sp.Wet( g, 0 );
		for ( int i = 0; i < 10; i++ ) g.Think();
		Assert.Equal( 0, g.Active );
	}

	[Fact]
	public void HydrogenFuelCellMakesEnergyAndWater()
	{
		var (w, n) = Rig( ("energy", 1000, 0), ("water", 1000, 0), ("hydrogen", 2000, 2000), ("oxygen", 1000, 1000) );
		var g = Sp.On( Sp.Make<GeneratorLiquidWater2>( w, "generator_liquid_water2" ), n );
		Assert.Equal( "generator_liquid_water2", Sp.Dv( g ).ClassName );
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
		var g = Sp.On( Sp.Make<GeneratorRecyclerLiqNitrogen>( w, "generator_recycler_liq_nitrogen" ), n );
		Assert.Equal( "generator_recycler_liq_nitrogen", Sp.Dv( g ).ClassName );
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
		var g = Sp.On( Sp.Make<GeneratorRecyclerNitrogen>( w, "generator_recycler_nitrogen" ), n );
		Assert.Equal( "generator_recycler_nitrogen", Sp.Dv( g ).ClassName );
		Sp.Dv( g ).TriggerInput( "Multiplier", 1.0, null ); // init.lua never sets self.Multiplier: only the wire input does, Think errors without it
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
		var g = Sp.On( Sp.Make<GeneratorEnergySteamTurbine>( w, "generator_energy_steam_turbine" ), n );
		Assert.Equal( "generator_energy_steam_turbine", Sp.Dv( g ).ClassName );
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
		var g = Sp.On( Sp.Make<GeneratorLiquidNitrogen>( w, "generator_liquid_nitrogen" ), n );
		g.SetMaxHealth( 100 ); g.SetHealth( 100 );
		g.SetActive( 1 );
		Sp.Dv( g ).TriggerInput( "Multiplier", 2.0, null );
		g.Think();
		Assert.Equal( 4100, Sp.Net( n, "energy" ) );
		Assert.Equal( 90, Sp.Net( n, "liquid nitrogen" ) );
		Sp.Dv( g ).TriggerInput( "Multiplier", 1.0, null );
		Sp.Dv( g ).TriggerInput( "Overdrive", 1.0, null );
		Assert.Equal( 2, g.GetNetworkedInt( "OOO" ) ); // TurnOnOverdrive: self:SetOOO(2)
		g.Think();
		Assert.Equal( 4100 - 900, Sp.Net( n, "energy" ) );
		Assert.Equal( 90 + 90, Sp.Net( n, "liquid nitrogen" ) );
		Assert.True( g.Health() < g.GetMaxHealth() ); // LS.DamageLS(self, math.random(2, 3))
	}

	[Fact]
	public void UseTogglesAndDoubleUseOverdrives()
	{
		var (w, n) = Rig( ("energy", 1000, 1000) );
		var g = Sp.On( Sp.Make<GeneratorLiquidNitrogen>( w, "generator_liquid_nitrogen" ), n );
		g.SetActive( null );
		Assert.Equal( 1, g.Active );
		g.SetActive( null );
		Assert.Equal( 2, g.GetNetworkedInt( "OOO" ) ); // TurnOnOverdrive (a second use within 2 seconds): self:SetOOO(2)
		g.SetActive( null );
		Assert.Equal( 0, g.Active );
		Assert.Equal( 0, g.overdrive );
	}

	[Fact]
	public void DamageMayShutItDown()
	{
		var (w, n) = Rig( ("energy", 1000, 1000) );
		var g = Sp.On( Sp.Make<GeneratorLiquidNitrogen>( w, "generator_liquid_nitrogen" ), n );
		g.SetActive( 1 );
		math.randomseed( 1 );
		// Damage: damaged = 1, and a math.random(1, 10) <= 4 shuts the active device down
		for ( int i = 0; i < 100 && g.Active == 1; i++ ) g.Damage();
		Assert.Equal( 0, g.Active );
		Assert.Equal( 1, g.damaged );
		g.Repair();
		Assert.Equal( 0, g.damaged );
	}
}

using System;
using Wire.Gmod;

namespace Wire.Space;

/// <summary>The scripted entity classes of the Spacebuild addon (lua/entities/*): the environments.</summary>
public static class SbEntities
{
	/// <summary>The entity folders of the addon, registered with the world (ents.Create(class)).</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "base_sb_environment", () => new BaseSbEnvironment() );
		w.Register( "base_sb_planet1", () => new BaseSbPlanet1() );
		w.Register( "base_sb_planet2", () => new BaseSbPlanet2() );
		w.Register( "base_sb_star1", () => new BaseSbStar1() );
		w.Register( "base_sb_star2", () => new BaseSbStar2() );
		w.Register( "base_cube_environment", () => new BaseCubeEnvironment() );
		w.Register( "base_air_exchanger", () => new Ent.BaseAirExchanger() );
		w.Register( "base_climate_control", () => new Ent.BaseClimateControl() );
		w.Register( "base_gravity_control", () => new Ent.BaseGravityControl() );
		w.Register( "base_rd3_entity", () => new Ent.BaseRd3Entity() );
		w.Register( "base_temperature_exchanger", () => new Ent.BaseTemperatureExchanger() );
		w.Register( "base_terraformer", () => new Ent.BaseTerraformer() );
		w.Register( "generator_energy_fusion", () => new Ent.GeneratorEnergyFusion() );
		w.Register( "generator_energy_hydro", () => new Ent.GeneratorEnergyHydro() );
		w.Register( "generator_energy_solar", () => new Ent.GeneratorEnergySolar() );
		w.Register( "generator_energy_steam_turbine", () => new Ent.GeneratorEnergySteamTurbine() );
		w.Register( "generator_energy_wind", () => new Ent.GeneratorEnergyWind() );
		w.Register( "generator_gas", () => new Ent.GeneratorGas() );
		w.Register( "generator_gas_o2h_water", () => new Ent.GeneratorGasO2hWater() );
		w.Register( "generator_gas_steam", () => new Ent.GeneratorGasSteam() );
		w.Register( "generator_liquid_hvywater", () => new Ent.GeneratorLiquidHvywater() );
		w.Register( "generator_liquid_nitrogen", () => new Ent.GeneratorLiquidNitrogen() );
		w.Register( "generator_liquid_water", () => new Ent.GeneratorLiquidWater() );
		w.Register( "generator_liquid_water2", () => new Ent.GeneratorLiquidWater2() );
		w.Register( "generator_ramscoop", () => new Ent.GeneratorRamscoop() );
		w.Register( "generator_recycler_liq_nitrogen", () => new Ent.GeneratorRecyclerLiqNitrogen() );
		w.Register( "generator_recycler_nitrogen", () => new Ent.GeneratorRecyclerNitrogen() );
		w.Register( "nature_dev_tree", () => new Ent.NatureDevTree() );
		w.Register( "nature_plant", () => new Ent.NaturePlant() );
		w.Register( "other_dispenser", () => new Ent.OtherDispenser() );
		w.Register( "other_lamp", () => new Ent.OtherLamp() );
		w.Register( "other_probe", () => new Ent.OtherProbe() );
		w.Register( "other_screen", () => new Ent.OtherScreen() );
		w.Register( "other_spotlight", () => new Ent.OtherSpotlight() );
		w.Register( "rd_ent_valve", () => new Ent.RdEntValve() );
		w.Register( "rd_node_valve", () => new Ent.RdNodeValve() );
		w.Register( "rd_one_way_valve", () => new Ent.RdOneWayValve() );
		w.Register( "rd_pump", () => new Ent.RdPump() );
		w.Register( "resource_node", () => new Ent.ResourceNode() );
		w.Register( "storage_cache", () => new Ent.StorageCache() );
		w.Register( "storage_energy", () => new Ent.StorageEnergy() );
		w.Register( "storage_gas", () => new Ent.StorageGas() );
		w.Register( "storage_gas_steam", () => new Ent.StorageGasSteam() );
		w.Register( "storage_hot_liquid_nitrogen", () => new Ent.StorageHotLiquidNitrogen() );
		w.Register( "storage_liquid_hvywater", () => new Ent.StorageLiquidHvywater() );
		w.Register( "storage_liquid_nitrogen", () => new Ent.StorageLiquidNitrogen() );
		w.Register( "storage_liquid_water", () => new Ent.StorageLiquidWater() );
		// The file level of the init.lua files (concommand.Add, hook.Add, duplicator.RegisterEntityModifier)
		Ent.BaseTerraformer.Load();
		Ent.OtherScreen.Load();
		Ent.RdPump.Load();
	}
}

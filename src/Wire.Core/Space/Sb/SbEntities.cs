using System;
using Wire.Gmod;

namespace Wire.Space;

/// <summary>The scripted entity classes of the Spacebuild addon (lua/entities/*): the environments.</summary>
public static class SbEntities
{
	/// <summary>The classes of the addon the engine spawns as devices (SpaceDevice).</summary>
	public static readonly string[] ClassNames =
	{
		"base_sb_environment",
		"base_sb_planet1",
		"base_sb_planet2",
		"base_sb_star1",
		"base_sb_star2",
		"base_cube_environment",
		"base_air_exchanger",
		"base_climate_control",
		"base_gravity_control",
		"base_rd3_entity",
		"base_temperature_exchanger",
		"base_terraformer",
		"generator_energy_fusion",
		"generator_energy_hydro",
		"generator_energy_solar",
		"generator_energy_steam_turbine",
		"generator_energy_wind",
		"generator_gas",
		"generator_gas_o2h_water",
		"generator_gas_steam",
		"generator_liquid_hvywater",
		"generator_liquid_nitrogen",
		"generator_liquid_water",
		"generator_liquid_water2",
		"generator_ramscoop",
		"generator_recycler_liq_nitrogen",
		"generator_recycler_nitrogen",
		"livable_module",
		"nature_dev_tree",
		"nature_plant",
		"other_dispenser",
		"other_lamp",
		"other_probe",
		"other_screen",
		"other_spotlight",
		"rd_ent_valve",
		"rd_node_valve",
		"rd_one_way_valve",
		"rd_pump",
		"resource_node",
		"sbep_base_door",
		"sbep_base_door_controller",
		"sbep_base_docking_clamp",
		"sbep_elev_housing",
		"sbep_elev_system",
		"gyropod_advanced",
		"wireless_gyropod",
		"sbep_base_sprite",
		"storage_cache",
		"storage_energy",
		"storage_gas",
		"storage_gas_steam",
		"storage_hot_liquid_nitrogen",
		"storage_liquid_hvywater",
		"storage_liquid_nitrogen",
		"storage_liquid_water",
	};

	/// <summary>The entity folders of the addon, registered with the world (ents.Create(class)).</summary>
	public static void Register( GmodWorld w )
	{
		// The file level of the Lua files fills tables that are locals of the file (static here, one per process like the one Lua state): worlds that
		// start at the same time (parallel tests) must not run them at once, Dictionary and HashSet are corrupted by two writers.
		lock ( FileLevel ) Register_( w );
	}
	static readonly object FileLevel = new();

	static void Register_( GmodWorld w )
	{
		WireLoad.Load(); // autorun/wire_load.lua of the wiremod addon (the files translated so far)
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
		w.Register( "livable_module", () => new Ent.LivableModule() );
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
		w.Register( "sbep_base_door", () => new Sbep.SbepBaseDoor() );
		w.Register( "sbep_base_door_controller", () => new Sbep.SbepBaseDoorController() );
		w.Register( "sbep_base_docking_clamp", () => new Sbep.SbepBaseDockingClamp() );
		w.Register( "sbep_elev_housing", () => new Sbep.SbepElevHousing() );
		w.Register( "sbep_elev_system", () => new Sbep.SbepElevSystem() );
		w.Register( "gyropod_advanced", () => new Sbep.GyropodAdvanced() );
		w.Register( "wireless_gyropod", () => new Sbep.WirelessGyropod() );
		w.Register( "sbep_base_sprite", () => new Sbep.SbepBaseSprite() );
		w.Register( "storage_cache", () => new Ent.StorageCache() );
		w.Register( "storage_energy", () => new Ent.StorageEnergy() );
		w.Register( "storage_gas", () => new Ent.StorageGas() );
		w.Register( "storage_gas_steam", () => new Ent.StorageGasSteam() );
		w.Register( "storage_hot_liquid_nitrogen", () => new Ent.StorageHotLiquidNitrogen() );
		w.Register( "storage_liquid_hvywater", () => new Ent.StorageLiquidHvywater() );
		w.Register( "storage_liquid_nitrogen", () => new Ent.StorageLiquidNitrogen() );
		w.Register( "storage_liquid_water", () => new Ent.StorageLiquidWater() );
		// The file level of the init.lua files (concommand.Add, hook.Add, duplicator.RegisterEntityModifier)
		Caf.inputs.Load(); // autorun/inputs.lua
		Sbep.SBEP.Load(); // sources/spacebuild_sbep autorun/sbep_global.lua
		Sbep.SvSbepMenu.Load(); // autorun/server/sv_sbep_menu.lua
		Sbep.SbepModelLists.Load(); // autorun/sbep_model_lists.lua
		Sbep.SbepPartData.Load(); // autorun/sbep_part_data.lua
		Sbep.SbepSmallbridgeLists.Load(); // autorun/sbep_smallbridge_lists.lua
		Sbep.ShSbepVehicles.Load(); // autorun/sh_sbep_vehicles.lua
		Sbep.SbepBaseDoor.Load(); // entities/sbep_base_door/init.lua
		Sbep.SbepBaseDoorController.Load(); // entities/sbep_base_door_controller/init.lua
		Sbep.SbepBaseDockingClamp.Load(); // entities/sbep_base_docking_clamp/init.lua
		Sbep.SbepElevHousing.Load(); // entities/sbep_elev_housing/init.lua
		Sbep.SbepElevSystem.Load(); // entities/sbep_elev_system/init.lua
		Sbep.GyropodAdvanced.Load(); // entities/gyropod_advanced/init.lua
		Sbep.WirelessGyropod.Load(); // entities/wireless_gyropod/init.lua
		Sbep.SbepSmallbridgeFilenameChanges.Load(); // data/sbep/smallbridge_filename_changes.lua (read by SBEP_LoadReplaceTable)
		Sbep.ClSpawnlistGen.Load(); // autorun/client/cl_spawnlist_gen.lua
		Sbep.SbepDupeFix.Load(); // autorun/client/sbep_dupe_fix.lua
		Ent.BaseTerraformer.Load();
		Ent.BaseTerraformer.LoadClient();
		Ent.BaseRd3Entity.LoadClientRd3();
		Ent.NaturePlant.LoadClient();
		Ent.OtherProbe.LoadClient();
		Ent.OtherScreen.LoadClient();
		Ent.RdPump.LoadClient();
		Ent.ResourceNode.LoadClient();
		Effects.WarpcoreBreach.Load( w ); // lua/effects/warpcore_breach/init.lua
		Ent.OtherScreen.Load();
		Ent.RdPump.Load();
	}
}

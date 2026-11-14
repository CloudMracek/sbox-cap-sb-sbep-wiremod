# Spacebuild parity (sources/spacebuild_spacebuild, then sources/spacebuild_sbep)

Rule (CLAUDE.md, docs/PORTING.md): every Lua file gets one C# file with the Lua names, order, constants, comments, on the GMod shim
(src/Wire.Core/Gmod). Status words: **translated 1:1**, **written-by-reading** (existing C#, not a translation, a candidate for replacement),
**missing** (nothing yet), n/a (empty or comment only file).

## Inventory (step 1)

Existing C# of the Spacebuild side (all written by reading, WireDevice based, none runs on the shim):
Space/RdSystem.cs (293), Space/SbSystem.cs (371), Space/LifeSupport.cs (252), Entities/RdDevice.cs, SpaceNetwork.cs, SpaceStorage.cs, SpaceGenerators.cs,
SpaceEnergy.cs, SpaceEnvironment.cs, SpaceLife.cs, SbepSpace.cs (SBEP, step later), Tools/CafTool.cs, CafData.cs, CafExtras.cs, RdLinkTools.cs.

Lines: 29k Lua; written-by-reading 18.1k, missing 10.8k (CAF framework, client side, vgui, Lua helper modules), n/a 0.1k.
Entity keys: the Lua keys its tables by `ent:EntIndex()`; the existing devices are `WireDevice`s (EntIndex from WireNode), not shim `Entity`s, so
the translated cores take `object` entities and resolve EntIndex / IsValid through helpers until the entities themselves are on the shim.

Plan (dependency order):
1. RD core (caf/addons/server/resourcedistribution.lua + shared + RD helper modules) -> Space/Rd/*.
2. CAF core (caf/core/server module_loader, sv_caf_autostart, sh_general_caf) the addons register with.
3. Life support core (server/lifesupport.lua, lsents.lua), Spacebuild core (server/spacebuild.lua), base_sb_environment and planets/stars/cube.
4. base_rd3_entity and the entities (resource_node, pumps, valves, storage, generators, exchangers, terraformer ...), each with a host that stands the
   engine device on the scripted entity (GateHost/IrisHost pattern).
5. Tools (stools, rd3_dev_link*), then client side (overlays, screens, probes), then sources/spacebuild_sbep (44 Lua files, not yet inventoried line by line).

## Per file

| Lua file | lines | C# | note | status |
|---|---:|---|---|---|
| autorun/client/cl_caf_autostart.lua | 820 | - | client / vgui / effect | missing |
| autorun/inputs.lua | 183 | - | CAF framework / API | missing |
| autorun/resources_api.lua | 210 | - | CAF framework / API | missing |
| autorun/server/sv_caf_autostart.lua | 572 | Space/Caf/SvCafAutostart.cs | CAF2 partial class; file.Find/include loops are the `CAF2.Includes` registry | translated 1:1 |
| caf/addons/client/lifesupport.lua | 502 | - | client / vgui / effect | missing |
| caf/addons/client/lifesupport1.lua | 90 | - | client / vgui / effect | missing |
| caf/addons/client/lifesupport2.lua | 90 | - | client / vgui / effect | missing |
| caf/addons/client/lsents.lua | 143 | - | client / vgui / effect | missing |
| caf/addons/client/resdistrib1.lua | 90 | - | client / vgui / effect | missing |
| caf/addons/client/resdistrib2.lua | 90 | - | client / vgui / effect | missing |
| caf/addons/client/resourcedistribution.lua | 753 | - | client / vgui / effect | missing |
| caf/addons/client/spacebuild.lua | 345 | - | client / vgui / effect | missing |
| caf/addons/server/lifesupport.lua | 692 | Space/Ls/LifeSupport.cs (LS, LsPly) | old Space/LifeSupport.cs (by-reading Check) stays until the exchanger/environment entities are translated | translated 1:1 |
| caf/addons/server/lsents.lua | 59 | Space/Ls/LsEnts.cs |  | translated 1:1 |
| caf/addons/server/resourcedistribution.lua | 1542 | Space/Rd/ResourceDistributionServer.cs (RD) | RdSystem.cs deleted; entities/tools/tests use the Lua names | translated 1:1 |
| caf/addons/server/spacebuild.lua | 1297 | Space/Sb/Spacebuild.cs (SB, SbSpace) | old Space/SbSystem.cs (SbEnv ...) still serves the by-reading entities until base_sb_environment is translated | translated 1:1 |
| caf/addons/shared/resourcedistribution.lua | 54 | - | comment block only | n/a |
| caf/core/client/cl_tab.lua | 25 | - | client / vgui / effect | missing |
| caf/core/client/module_loader.lua | 6 | - | client / vgui / effect | missing |
| caf/core/server/module_loader.lua | 175 | Space/Caf/ModuleLoader.cs | CAF framework / API | translated 1:1 |
| caf/core/server/tool_ents.lua | 172 | - | CAF framework / API | missing |
| caf/core/shared/caf_tools.lua | 295 | - | CAF framework / API | missing |
| caf/core/shared/sh_general_caf.lua | 273 | Space/Caf/ShGeneralCaf.cs | CAF2 partial class | translated 1:1 |
| caf/core/shared/tool_helpers.lua | 521 | - | CAF framework / API | missing |
| caf/core/shared/tool_manifest.lua | 41 | - | CAF framework / API | missing |
| caf/languagevars/defaults.lua | 410 | Space/Caf/LanguageVarsDefaults.cs | CAF.LANGUAGE en/nl/de/pt-BR | translated 1:1 |
| caf/stools/ls3_energysystems.lua | 491 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_co2_gens.lua | 25 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_fusion_gens.lua | 41 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_h_gens.lua | 25 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_ln_gens.lua | 30 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_n_gens.lua | 25 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_o2_gens.lua | 25 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_solar_panels.lua | 55 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_water_air_extractors.lua | 15 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_water_heaters.lua | 15 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_energysystems/extra_water_pumps.lua | 19 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_environmental_control.lua | 224 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_other.lua | 91 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_other/extra_ls_screens.lua | 46 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_other_lights.lua | 90 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles.lua | 689 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles/extra_co2_storage.lua | 37 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles/extra_energy_storage.lua | 40 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles/extra_h_storage.lua | 37 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles/extra_heavy_water_storage.lua | 30 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles/extra_ln_storage.lua | 25 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles/extra_n_storage.lua | 37 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles/extra_o2_storage.lua | 37 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles/extra_steam_storage.lua | 37 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/ls3_receptacles/extra_water_storage.lua | 30 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/pumps.lua | 68 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/resourcenodes.lua | 201 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/sb_dev_plants.lua | 78 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/sb_terraformer.lua | 70 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| caf/stools/valves.lua | 100 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| effects/warpcore_breach/init.lua | 173 | - | client / vgui / effect | missing |
| entities/base_air_exchanger/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_air_exchanger/init.lua | 213 | AirExchanger/ExchangerBase (Entities/SpaceLife.cs) |  | written-by-reading |
| entities/base_air_exchanger/shared.lua | 5 | AirExchanger/ExchangerBase (Entities/SpaceLife.cs) | folded into the class (fields only) | written-by-reading |
| entities/base_climate_control/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_climate_control/init.lua | 430 | ClimateControl/ClimateEnv (Entities/SpaceEnvironment.cs) |  | written-by-reading |
| entities/base_climate_control/shared.lua | 5 | ClimateControl/ClimateEnv (Entities/SpaceEnvironment.cs) | folded into the class (fields only) | written-by-reading |
| entities/base_cube_environment/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_cube_environment/init.lua | 370 | Space/Sb/BaseCubeEnvironment.cs | Lua quirks (nil globals) reproduced as thrown errors | translated 1:1 |
| entities/base_cube_environment/shared.lua | 3 | Space/Sb/BaseCubeEnvironment.cs | shared.lua folded into the same class; old SbPlanet/SbStar/SbEnv by-reading classes still serve old consumers until step 7 | translated 1:1 |
| entities/base_gravity_control/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_gravity_control/init.lua | 257 | GravityControl/GravityEnv (Entities/SpaceEnvironment.cs) |  | written-by-reading |
| entities/base_gravity_control/shared.lua | 5 | GravityControl/GravityEnv (Entities/SpaceEnvironment.cs) | folded into the class (fields only) | written-by-reading |
| entities/base_rd3_entity/cl_init.lua | 290 | client part of RdDevice | overlay/draw not translated | missing |
| entities/base_rd3_entity/init.lua | 217 | RdDevice (Entities/RdDevice.cs), Rd3Entity |  | written-by-reading |
| entities/base_rd3_entity/shared.lua | 13 | RdDevice (Entities/RdDevice.cs), Rd3Entity | folded into the class (fields only) | written-by-reading |
| entities/base_sb_environment/cl_init.lua | 229 | client part of SbEnvironmentEntity/EnvDevice, | overlay/draw not translated | missing |
| entities/base_sb_environment/init.lua | 989 | Space/Sb/BaseSbEnvironment.cs | Lua quirks (nil globals) reproduced as thrown errors | translated 1:1 |
| entities/base_sb_environment/shared.lua | 13 | Space/Sb/BaseSbEnvironment.cs | shared.lua folded into the same class; old SbPlanet/SbStar/SbEnv by-reading classes still serve old consumers until step 7 | translated 1:1 |
| entities/base_sb_planet1/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_sb_planet1/init.lua | 334 | Space/Sb/BaseSbPlanet1.cs | Lua quirks (nil globals) reproduced as thrown errors | translated 1:1 |
| entities/base_sb_planet1/shared.lua | 3 | Space/Sb/BaseSbPlanet1.cs | shared.lua folded into the same class; old SbPlanet/SbStar/SbEnv by-reading classes still serve old consumers until step 7 | translated 1:1 |
| entities/base_sb_planet2/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_sb_planet2/init.lua | 310 | Space/Sb/BaseSbPlanet2.cs | Lua quirks (nil globals) reproduced as thrown errors | translated 1:1 |
| entities/base_sb_planet2/shared.lua | 3 | Space/Sb/BaseSbPlanet2.cs | shared.lua folded into the same class; old SbPlanet/SbStar/SbEnv by-reading classes still serve old consumers until step 7 | translated 1:1 |
| entities/base_sb_star1/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_sb_star1/init.lua | 108 | Space/Sb/BaseSbStar1.cs | Lua quirks (nil globals) reproduced as thrown errors | translated 1:1 |
| entities/base_sb_star1/shared.lua | 3 | Space/Sb/BaseSbStar1.cs | shared.lua folded into the same class; old SbPlanet/SbStar/SbEnv by-reading classes still serve old consumers until step 7 | translated 1:1 |
| entities/base_sb_star2/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_sb_star2/init.lua | 131 | Space/Sb/BaseSbStar2.cs | Lua quirks (nil globals) reproduced as thrown errors | translated 1:1 |
| entities/base_sb_star2/shared.lua | 3 | Space/Sb/BaseSbStar2.cs | shared.lua folded into the same class; old SbPlanet/SbStar/SbEnv by-reading classes still serve old consumers until step 7 | translated 1:1 |
| entities/base_temperature_exchanger/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_temperature_exchanger/init.lua | 233 | TemperatureExchanger (Entities/SpaceLife.cs) |  | written-by-reading |
| entities/base_temperature_exchanger/shared.lua | 5 | TemperatureExchanger (Entities/SpaceLife.cs) | folded into the class (fields only) | written-by-reading |
| entities/base_terraformer/cl_init.lua | 60 | client part of BaseTerraformer | overlay/draw not translated | missing |
| entities/base_terraformer/init.lua | 168 | BaseTerraformer (Entities/SpaceEnergy.cs) |  | written-by-reading |
| entities/base_terraformer/shared.lua | 9 | BaseTerraformer (Entities/SpaceEnergy.cs) | folded into the class (fields only) | written-by-reading |
| entities/generator_energy_fusion/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_fusion/init.lua | 348 | GeneratorEnergyFusion |  | written-by-reading |
| entities/generator_energy_fusion/shared.lua | 5 | GeneratorEnergyFusion | folded into the class (fields only) | written-by-reading |
| entities/generator_energy_hydro/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_hydro/init.lua | 105 | GeneratorEnergyHydro |  | written-by-reading |
| entities/generator_energy_hydro/shared.lua | 5 | GeneratorEnergyHydro | folded into the class (fields only) | written-by-reading |
| entities/generator_energy_solar/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_solar/init.lua | 181 | GeneratorEnergySolar |  | written-by-reading |
| entities/generator_energy_solar/shared.lua | 5 | GeneratorEnergySolar | folded into the class (fields only) | written-by-reading |
| entities/generator_energy_steam_turbine/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_steam_turbine/init.lua | 186 | GeneratorEnergySteamTurbine |  | written-by-reading |
| entities/generator_energy_steam_turbine/shared.lua | 5 | GeneratorEnergySteamTurbine | folded into the class (fields only) | written-by-reading |
| entities/generator_energy_wind/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_wind/init.lua | 134 | GeneratorEnergyWind |  | written-by-reading |
| entities/generator_energy_wind/shared.lua | 6 | GeneratorEnergyWind | folded into the class (fields only) | written-by-reading |
| entities/generator_gas/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_gas/init.lua | 239 | GeneratorGas |  | written-by-reading |
| entities/generator_gas/shared.lua | 5 | GeneratorGas | folded into the class (fields only) | written-by-reading |
| entities/generator_gas_o2h_water/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_gas_o2h_water/init.lua | 207 | GeneratorGasO2hWater |  | written-by-reading |
| entities/generator_gas_o2h_water/shared.lua | 5 | GeneratorGasO2hWater | folded into the class (fields only) | written-by-reading |
| entities/generator_gas_steam/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_gas_steam/init.lua | 218 | GeneratorGasSteam |  | written-by-reading |
| entities/generator_gas_steam/shared.lua | 5 | GeneratorGasSteam | folded into the class (fields only) | written-by-reading |
| entities/generator_liquid_hvywater/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_liquid_hvywater/init.lua | 196 | GeneratorLiquidHvywater |  | written-by-reading |
| entities/generator_liquid_hvywater/shared.lua | 5 | GeneratorLiquidHvywater | folded into the class (fields only) | written-by-reading |
| entities/generator_liquid_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_liquid_nitrogen/init.lua | 193 | GeneratorLiquidNitrogen |  | written-by-reading |
| entities/generator_liquid_nitrogen/shared.lua | 6 | GeneratorLiquidNitrogen | folded into the class (fields only) | written-by-reading |
| entities/generator_liquid_water/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_liquid_water/init.lua | 224 | GeneratorLiquidWater |  | written-by-reading |
| entities/generator_liquid_water/shared.lua | 6 | GeneratorLiquidWater | folded into the class (fields only) | written-by-reading |
| entities/generator_liquid_water2/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_liquid_water2/init.lua | 205 | GeneratorLiquidWater2 |  | written-by-reading |
| entities/generator_liquid_water2/shared.lua | 5 | GeneratorLiquidWater2 | folded into the class (fields only) | written-by-reading |
| entities/generator_ramscoop/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_ramscoop/init.lua | 133 | GeneratorRamscoop (Entities/SpaceEnergy.cs) |  | written-by-reading |
| entities/generator_ramscoop/shared.lua | 5 | GeneratorRamscoop (Entities/SpaceEnergy.cs) | folded into the class (fields only) | written-by-reading |
| entities/generator_recycler_liq_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_recycler_liq_nitrogen/init.lua | 195 | GeneratorRecyclerLiqNitrogen |  | written-by-reading |
| entities/generator_recycler_liq_nitrogen/shared.lua | 6 | GeneratorRecyclerLiqNitrogen | folded into the class (fields only) | written-by-reading |
| entities/generator_recycler_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_recycler_nitrogen/init.lua | 193 | GeneratorRecyclerNitrogen (Entities/SpaceGenerators.cs, base OdGenerator) |  | written-by-reading |
| entities/generator_recycler_nitrogen/shared.lua | 6 | GeneratorRecyclerNitrogen (Entities/SpaceGenerators.cs, base OdGenerator) | folded into the class (fields only) | written-by-reading |
| entities/nature_dev_tree/cl_init.lua | 17 | client part of NatureDevTree | overlay/draw not translated | missing |
| entities/nature_dev_tree/init.lua | 58 | NatureDevTree |  | written-by-reading |
| entities/nature_dev_tree/shared.lua | 13 | NatureDevTree | folded into the class (fields only) | written-by-reading |
| entities/nature_plant/cl_init.lua | 108 | client part of NaturePlant | overlay/draw not translated | missing |
| entities/nature_plant/init.lua | 119 | NaturePlant |  | written-by-reading |
| entities/nature_plant/shared.lua | 3 | NaturePlant | folded into the class (fields only) | written-by-reading |
| entities/other_dispenser/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/other_dispenser/init.lua | 88 | OtherDispenser |  | written-by-reading |
| entities/other_dispenser/shared.lua | 5 | OtherDispenser | folded into the class (fields only) | written-by-reading |
| entities/other_lamp/cl_init.lua | 2 | - | empty / include only | n/a |
| entities/other_lamp/init.lua | 111 | OtherLamp |  | written-by-reading |
| entities/other_lamp/shared.lua | 5 | OtherLamp | folded into the class (fields only) | written-by-reading |
| entities/other_probe/cl_init.lua | 186 | client part of OtherProbe | overlay/draw not translated | missing |
| entities/other_probe/init.lua | 125 | OtherProbe |  | written-by-reading |
| entities/other_probe/shared.lua | 5 | OtherProbe | folded into the class (fields only) | written-by-reading |
| entities/other_screen/cl_init.lua | 276 | client part of OtherScreen | overlay/draw not translated | missing |
| entities/other_screen/init.lua | 233 | OtherScreen (Entities/SpaceLife.cs) |  | written-by-reading |
| entities/other_screen/shared.lua | 4 | OtherScreen (Entities/SpaceLife.cs) | folded into the class (fields only) | written-by-reading |
| entities/other_spotlight/cl_init.lua | 2 | - | empty / include only | n/a |
| entities/other_spotlight/init.lua | 111 | OtherSpotlight |  | written-by-reading |
| entities/other_spotlight/shared.lua | 5 | OtherSpotlight | folded into the class (fields only) | written-by-reading |
| entities/rd_ent_valve/cl_init.lua | 164 | client part of RdEntValve | overlay/draw not translated | missing |
| entities/rd_ent_valve/init.lua | 193 | RdEntValve |  | written-by-reading |
| entities/rd_ent_valve/shared.lua | 14 | RdEntValve | folded into the class (fields only) | written-by-reading |
| entities/rd_node_valve/cl_init.lua | 164 | client part of RdNodeValve | overlay/draw not translated | missing |
| entities/rd_node_valve/init.lua | 202 | RdNodeValve |  | written-by-reading |
| entities/rd_node_valve/shared.lua | 14 | RdNodeValve | folded into the class (fields only) | written-by-reading |
| entities/rd_one_way_valve/cl_init.lua | 164 | client part of RdOneWayValve | overlay/draw not translated | missing |
| entities/rd_one_way_valve/init.lua | 224 | RdOneWayValve |  | written-by-reading |
| entities/rd_one_way_valve/shared.lua | 14 | RdOneWayValve | folded into the class (fields only) | written-by-reading |
| entities/rd_pump/cl_init.lua | 399 | client part of RdPump | overlay/draw not translated | missing |
| entities/rd_pump/init.lua | 374 | RdPump |  | written-by-reading |
| entities/rd_pump/shared.lua | 16 | RdPump | folded into the class (fields only) | written-by-reading |
| entities/resource_node/cl_init.lua | 239 | client part of ResourceNode | overlay/draw not translated | missing |
| entities/resource_node/init.lua | 123 | ResourceNode (Entities/SpaceNetwork.cs) |  | written-by-reading |
| entities/resource_node/shared.lua | 13 | ResourceNode (Entities/SpaceNetwork.cs) | folded into the class (fields only) | written-by-reading |
| entities/storage_cache/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_cache/init.lua | 340 | StorageCache |  | written-by-reading |
| entities/storage_cache/shared.lua | 5 | StorageCache | folded into the class (fields only) | written-by-reading |
| entities/storage_energy/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_energy/init.lua | 103 | StorageEnergy |  | written-by-reading |
| entities/storage_energy/shared.lua | 5 | StorageEnergy | folded into the class (fields only) | written-by-reading |
| entities/storage_gas/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_gas/init.lua | 142 | StorageGas |  | written-by-reading |
| entities/storage_gas/shared.lua | 5 | StorageGas | folded into the class (fields only) | written-by-reading |
| entities/storage_gas_steam/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_gas_steam/init.lua | 136 | StorageGasSteam |  | written-by-reading |
| entities/storage_gas_steam/shared.lua | 5 | StorageGasSteam | folded into the class (fields only) | written-by-reading |
| entities/storage_hot_liquid_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_hot_liquid_nitrogen/init.lua | 96 | StorageHotLiquidNitrogen |  | written-by-reading |
| entities/storage_hot_liquid_nitrogen/shared.lua | 5 | StorageHotLiquidNitrogen | folded into the class (fields only) | written-by-reading |
| entities/storage_liquid_hvywater/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_liquid_hvywater/init.lua | 97 | StorageLiquidHvywater |  | written-by-reading |
| entities/storage_liquid_hvywater/shared.lua | 5 | StorageLiquidHvywater | folded into the class (fields only) | written-by-reading |
| entities/storage_liquid_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_liquid_nitrogen/init.lua | 97 | StorageLiquidNitrogen |  | written-by-reading |
| entities/storage_liquid_nitrogen/shared.lua | 5 | StorageLiquidNitrogen | folded into the class (fields only) | written-by-reading |
| entities/storage_liquid_water/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_liquid_water/init.lua | 98 | StorageLiquidWater (Entities/SpaceStorage.cs) |  | written-by-reading |
| entities/storage_liquid_water/shared.lua | 5 | StorageLiquidWater (Entities/SpaceStorage.cs) | folded into the class (fields only) | written-by-reading |
| includes/modules/arraylist.lua | 379 | Space/Caf/ArrayList.cs | Lua helper module | translated 1:1 |
| includes/modules/cache.lua | 116 | Space/Caf/Cache.cs | | translated 1:1 |
| includes/modules/caf_util.lua | 22 | Space/Caf/CafUtil.cs | Lua helper module | translated 1:1 |
| includes/modules/customarmor.lua | 67 | Space/Caf/CustomArmor.cs | Lua helper module | translated 1:1 |
| includes/modules/customattack.lua | 89 | Space/Caf/CustomAttack.cs | Lua helper module | translated 1:1 |
| includes/modules/hashmap.lua | 353 | Space/Caf/HashMap.cs | Lua helper module | translated 1:1 |
| includes/modules/json.lua | 501 | Space/Caf/Json.cs | Lua helper module | translated 1:1 |
| includes/modules/rdentitydata.lua | 54 | Space/Rd/RdEntityData.cs | Lua helper module | translated 1:1 |
| includes/modules/rdnetwork.lua | 54 | Space/Rd/RdNetwork.cs | Lua helper module | translated 1:1 |
| includes/modules/rdresource.lua | 55 | Space/Rd/RdResource.cs | RDNetwork/RDResource object | translated 1:1 |
| vgui/caf_gui.lua | 106 | - | client / vgui / effect | missing |
| vgui/caf_gui_button.lua | 66 | - | client / vgui / effect | missing |
| vgui/dcaf_collapsablecategory.lua | 315 | - | client / vgui / effect | missing |
| vgui/dverticalpropertysheet.lua | 211 | - | client / vgui / effect | missing |
| vgui/dverticalscroller.lua | 123 | - | client / vgui / effect | missing |
| weapons/gmod_tool/stools/grav_plate.lua | 72 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| weapons/gmod_tool/stools/rd3_dev_link.lua | 325 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| weapons/gmod_tool/stools/rd3_dev_link2.lua | 151 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| weapons/gmod_tool/stools/rd3_dev_link3.lua | 291 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| weapons/gmod_tool/stools/rd3_dev_link_adv.lua | 238 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| weapons/gmod_tool/stools/rd3_dev_link_en_valve.lua | 287 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| weapons/gmod_tool/stools/rd3_dev_link_valve.lua | 239 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| weapons/gmod_tool/stools/rd3_resdebug.lua | 35 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |
| weapons/gmod_tool/stools/startup_tool.lua | 38 | Tools/CafTool.cs + CafData.cs / CafExtras.cs / RdLinkTools.cs | device menus as data | written-by-reading |


## Done log

- step 1 inventory written.
- CAF core: cache.lua, sh_general_caf.lua, sv_caf_autostart.lua translated (Space/Caf), shim gained sql, file, saverestore, RunConsoleCommand, ents.Create hook, Entity.Call.
- RD core: resourcedistribution.lua translated as `RD` (Space/Rd/ResourceDistributionServer.cs); RdSystem.cs removed; RdDevice, ResourceNode, valves, link tools, CafTool and tests moved to it. `CAF2.Of(world)` includes the addons and fires InitPostEntity (CAF.Start).
  - Interim in the entity layer (to be replaced when the entity files are translated): RdDevice constructor calls RegisterNonStorageDevice (base_rd3_entity does in Initialize); the one-way valve edits `GetNetTable(..).cons` as rd_one_way_valve does.
  - Gaps: ClearEntities only removes shim entities (ents.GetByIndex); RD.Beam_* / BuildDupeInfo / ApplyDupeInfo work on shim `Entity` only (the WireNode devices have no EntityMods/NW vars yet); saverestore is an in-memory buffer; the umsg/ClearNets and UpdateNetworksAndEntities are as in the Lua (commented out / nil).
- RD helper modules: rdentitydata, rdnetwork, rdresource translated (Space/Rd). rdresource.lua declares module("RDNetwork"), so it shares the partial class RDNetwork; its Create(resource) is told from Create() by argument. Not referenced by any entity yet.
- CAF module loader: module_loader.lua translated (Space/Caf/ModuleLoader.cs; Entity metatable methods getCustomArmor/setCustomArmor/WaterLevel2 as extension methods) with the modules it requires: ArrayList, HashMap, caf_util, Json, CustomArmor, CustomAttack. Shim gained `type`, `Truthy` and the `table` library (Gmod/ShimLua.cs). `CAF2.Includes` now runs in the Lua loop order (core/server, languagevars, addons/server). Quirks kept: HashMap custom key check never works (self.func vs self.keyfunc), ArrayList.AddAll without an index errors, `tmp` globals.
- languagevars/defaults.lua translated (Space/Caf/LanguageVarsDefaults.cs, all four language tables in file order); registered in CAF2.Includes, GetLangVar now answers from it.
- spacebuild.lua translated (Space/Sb/Spacebuild.cs, `SB : CafAddon`, registered in CAF2.Includes; `sb_space.Get()` is `SbSpace`). Environments are `object?` called by name (`SB.Call` / `SB.Has`: Entity.Call / Entity.HasMethod or SbSpace); the planet/star/cube entities that ents.Create makes will implement them with base_sb_environment. Shim gained player_manager, gamemode.Call, game.CleanUpMap (function value, original = GmodWorld.CleanUpMapEngine), game.GetMap, ents.FindByName, table.Add, CreateConVar with flags, Entity.GetKeyValues/SilentKill/IsSuperAdmin/HasMethod, PhysObj.EnableDrag (GAP: kept, no engine drag), resource.AddFile, umsg.Vector (Gmod/ShimSpacebuildServer.cs).
  - Quirks kept: `Vector:Normalize()` returns nothing so SunAngle is nil when env_sun has a target; `pos` of FindVolume is a global; ipairs/pairs + table.remove skip the shifted entry; the `v.IsPlanet()` dot calls without self.
  - Interim: Space/SbSystem.cs (SbSystem, SbEnv...) stays for the old entities/LifeSupport.cs/tests until step 6/4; SbSystem.Enabled is not the addon status yet.
- lifesupport.lua and lsents.lua translated (Space/Ls/LifeSupport.cs: `LS : CafAddon` plus the Player metatable methods Ls_Init/LsResetSuit/LsCheck/UpdateLSClient as extensions on Entity in `LsPly`; Space/Ls/LsEnts.cs), registered in CAF2.Includes. Players keep `suit` and `caf.custom.ls` as Lua tables in Entity fields. Environments and exchangers are called by name (SB.Call, Entity.Call). Shim gained Entity.GetMaxHealth/SetMaxHealth, SafeRemoveEntity, constraint.RemoveAll (GAP: only shim relations).
  - Quirks kept: AddAirRegulator/AddTemperatureRegulator insert but always return false (table.insert returns nothing); `RD.ConsumeResource(pod, "nitorgen", ...)` typo; globals `dam`, `zap`, LS_Core_Override_Heat; TakeDamage's second argument 0 is a comment (the shim has no such parameter).
  - Interim: Space/LifeSupport.cs (by-reading) still serves SpaceLife.cs and its tests; LS now starts with CAF in the test worlds and adds one SB player override.

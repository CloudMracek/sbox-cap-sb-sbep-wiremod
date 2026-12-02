# Spacebuild parity (sources/spacebuild_spacebuild, then sources/spacebuild_sbep)

Rule (CLAUDE.md, docs/PORTING.md): every Lua file gets one C# file with the Lua names, order, constants, comments, on the GMod shim
(src/Wire.Core/Gmod). Status words: **translated 1:1**, **written-by-reading** (existing C#, not a translation, a candidate for replacement),
**missing** (nothing yet), n/a (empty or comment only file).

## Inventory (step 1)

Existing C# of the Spacebuild side (all written by reading, WireDevice based, none runs on the shim):
Space/RdSystem.cs (293), Space/SbSystem.cs (371), Space/LifeSupport.cs (252), Entities/RdDevice.cs, SpaceNetwork.cs, SpaceStorage.cs, SpaceGenerators.cs,
SpaceEnergy.cs, SpaceEnvironment.cs, SpaceLife.cs, SbepSpace.cs (SBEP, step later), Tools/CafTool.cs, CafData.cs, CafExtras.cs, RdLinkTools.cs.

Lines (sources/spacebuild_spacebuild, 222 files, counted from the per-file table below): 29.0k Lua; translated 1:1 28.9k (186 files), written-by-reading 0, missing 0, n/a 0.1k (36 files).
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
| autorun/client/cl_caf_autostart.lua | 820 | Space/Caf/ClCafAutostart.cs | client side, translated whole | translated 1:1 |
| autorun/inputs.lua | 183 | Space/Caf/Inputs.cs | client side, translated whole | translated 1:1 |
| autorun/resources_api.lua | 210 | Space/Caf/ResourcesApi.cs | client side, translated whole | translated 1:1 |
| autorun/server/sv_caf_autostart.lua | 572 | Space/Caf/SvCafAutostart.cs | CAF2 partial class; file.Find/include loops are the `CAF2.Includes` registry | translated 1:1 |
| caf/addons/client/lifesupport.lua | 502 | Space/Ls/LifeSupportClient.cs | client side, translated whole | translated 1:1 |
| caf/addons/client/lifesupport1.lua | 90 | Space/Ls/LifeSupport1Client.cs | client side, translated whole | translated 1:1 |
| caf/addons/client/lifesupport2.lua | 90 | Space/Ls/LifeSupport2Client.cs | client side, translated whole | translated 1:1 |
| caf/addons/client/lsents.lua | 143 | Space/Ls/LsEntsClient.cs | client side, translated whole | translated 1:1 |
| caf/addons/client/resdistrib1.lua | 90 | Space/Rd/ResDistrib1Client.cs | client side, translated whole | translated 1:1 |
| caf/addons/client/resdistrib2.lua | 90 | Space/Rd/ResDistrib2Client.cs | client side, translated whole | translated 1:1 |
| caf/addons/client/resourcedistribution.lua | 753 | Space/Rd/ResourceDistributionClient.cs | client side, translated whole | translated 1:1 |
| caf/addons/client/spacebuild.lua | 345 | Space/Sb/SpacebuildClient.cs | client side, translated whole | translated 1:1 |
| caf/addons/server/lifesupport.lua | 692 | Space/Ls/LifeSupport.cs (LS, LsPly) | old Space/LifeSupport.cs (by-reading Check) stays until the exchanger/environment entities are translated | translated 1:1 |
| caf/addons/server/lsents.lua | 59 | Space/Ls/LsEnts.cs |  | translated 1:1 |
| caf/addons/server/resourcedistribution.lua | 1542 | Space/Rd/ResourceDistributionServer.cs (RD) | RdSystem.cs deleted; entities/tools/tests use the Lua names | translated 1:1 |
| caf/addons/server/spacebuild.lua | 1297 | Space/Sb/Spacebuild.cs (SB, SbSpace) | old Space/SbSystem.cs (SbEnv ...) still serves the by-reading entities until base_sb_environment is translated | translated 1:1 |
| caf/addons/shared/resourcedistribution.lua | 54 | - | comment block only | n/a |
| caf/core/client/cl_tab.lua | 25 | Space/Caf/ClTab.cs | client side, translated whole | translated 1:1 |
| caf/core/client/module_loader.lua | 6 | Space/Caf/ClModuleLoader.cs | client side, translated whole | translated 1:1 |
| caf/core/server/module_loader.lua | 175 | Space/Caf/ModuleLoader.cs | CAF framework / API | translated 1:1 |
| caf/core/server/tool_ents.lua | 172 | Space/Caf/ToolEnts.cs (CAFEnts) | CAFEnts.MakeEnt and the sizing helpers; cleanup/undo through Gmod/ShimToolgun.cs | translated 1:1 |
| caf/core/shared/caf_tools.lua | 295 | Space/Caf/CafTools.cs (CafTools, CafLegacyTool) | legacy CAF_* helpers; CheckLimit, AddFrozenPhysicsObject, AddCleanup, undo, cleanup, PrintMessage and the ghost entity are Gmod/ShimToolgun.cs; CAF_BuildCPanel is cl_tab.lua (client) | translated 1:1 |
| caf/core/shared/sh_general_caf.lua | 273 | Space/Caf/ShGeneralCaf.cs | CAF2 partial class | translated 1:1 |
| caf/core/shared/tool_helpers.lua | 521 | Space/Caf/ToolHelpers.cs (CAFToolSetup, CAFTool) | TOOL is CafToolObj (Tools/CafToolObj.cs); cleanup.Register and the ghost entity are Gmod/ShimToolgun.cs; CreateConVars and DTree/panels are host gaps | translated 1:1 |
| caf/core/shared/tool_manifest.lua | 41 | Space/Caf/ToolManifest.cs | the setup calls of the stool files, run through ToolsGroupSpace | translated 1:1 |
| caf/languagevars/defaults.lua | 410 | Space/Caf/LanguageVarsDefaults.cs | CAF.LANGUAGE en/nl/de/pt-BR | translated 1:1 |
| caf/stools/ls3_energysystems.lua | 491 | Space/Caf/Stools/Ls3Energysystems.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_co2_gens.lua | 25 | Space/Caf/Stools/Ls3EnergysystemsExtraCo2Gens.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_fusion_gens.lua | 41 | Space/Caf/Stools/Ls3EnergysystemsExtraFusionGens.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_h_gens.lua | 25 | Space/Caf/Stools/Ls3EnergysystemsExtraHGens.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_ln_gens.lua | 30 | Space/Caf/Stools/Ls3EnergysystemsExtraLnGens.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_n_gens.lua | 25 | Space/Caf/Stools/Ls3EnergysystemsExtraNGens.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_o2_gens.lua | 25 | Space/Caf/Stools/Ls3EnergysystemsExtraO2Gens.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_solar_panels.lua | 55 | Space/Caf/Stools/Ls3EnergysystemsExtraSolarPanels.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_water_air_extractors.lua | 15 | Space/Caf/Stools/Ls3EnergysystemsExtraWaterAirExtractors.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_water_heaters.lua | 15 | Space/Caf/Stools/Ls3EnergysystemsExtraWaterHeaters.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_energysystems/extra_water_pumps.lua | 19 | Space/Caf/Stools/Ls3EnergysystemsExtraWaterPumps.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_environmental_control.lua | 224 | Space/Caf/Stools/Ls3EnvironmentalControl.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_other.lua | 91 | Space/Caf/Stools/Ls3Other.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_other/extra_ls_screens.lua | 46 | Space/Caf/Stools/Ls3OtherExtraLsScreens.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_other_lights.lua | 90 | Space/Caf/Stools/Ls3OtherLights.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles.lua | 689 | Space/Caf/Stools/Ls3Receptacles.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles/extra_co2_storage.lua | 37 | Space/Caf/Stools/Ls3ReceptaclesExtraCo2Storage.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles/extra_energy_storage.lua | 40 | Space/Caf/Stools/Ls3ReceptaclesExtraEnergyStorage.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles/extra_h_storage.lua | 37 | Space/Caf/Stools/Ls3ReceptaclesExtraHStorage.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles/extra_heavy_water_storage.lua | 30 | Space/Caf/Stools/Ls3ReceptaclesExtraHeavyWaterStorage.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles/extra_ln_storage.lua | 25 | Space/Caf/Stools/Ls3ReceptaclesExtraLnStorage.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles/extra_n_storage.lua | 37 | Space/Caf/Stools/Ls3ReceptaclesExtraNStorage.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles/extra_o2_storage.lua | 37 | Space/Caf/Stools/Ls3ReceptaclesExtraO2Storage.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles/extra_steam_storage.lua | 37 | Space/Caf/Stools/Ls3ReceptaclesExtraSteamStorage.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/ls3_receptacles/extra_water_storage.lua | 30 | Space/Caf/Stools/Ls3ReceptaclesExtraWaterStorage.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/pumps.lua | 68 | Space/Caf/Stools/Pumps.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/resourcenodes.lua | 201 | Space/Caf/Stools/Resourcenodes.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/sb_dev_plants.lua | 78 | Space/Caf/Stools/SbDevPlants.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/sb_terraformer.lua | 70 | Space/Caf/Stools/SbTerraformer.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| caf/stools/valves.lua | 100 | Space/Caf/Stools/Valves.cs | CafToolSetup stool file, CafToolObj; gaps: see the tools group notes | translated 1:1 |
| effects/warpcore_breach/init.lua | 173 | Space/Effects/WarpcoreBreach.cs | client side, translated whole | translated 1:1 |
| entities/base_air_exchanger/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_air_exchanger/init.lua | 213 | Space/Ent/BaseAirExchanger.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_air_exchanger/shared.lua | 5 | Space/Ent/BaseAirExchanger.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_climate_control/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_climate_control/init.lua | 430 | Space/Ent/BaseClimateControl.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_climate_control/shared.lua | 5 | Space/Ent/BaseClimateControl.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_cube_environment/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_cube_environment/init.lua | 370 | Space/Sb/BaseCubeEnvironment.cs | Lua quirks (nil globals) reproduced as thrown errors | translated 1:1 |
| entities/base_cube_environment/shared.lua | 3 | Space/Sb/BaseCubeEnvironment.cs | shared.lua folded into the same class; old SbPlanet/SbStar/SbEnv by-reading classes still serve old consumers until step 7 | translated 1:1 |
| entities/base_gravity_control/cl_init.lua | 1 | - | empty / include only | n/a |
| entities/base_gravity_control/init.lua | 257 | Space/Ent/BaseGravityControl.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_gravity_control/shared.lua | 5 | Space/Ent/BaseGravityControl.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_rd3_entity/cl_init.lua | 290 | Space/Ent/BaseRd3EntityClInit.cs | client side, translated whole | translated 1:1 |
| entities/base_rd3_entity/init.lua | 217 | Space/Ent/BaseRd3Entity.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_rd3_entity/shared.lua | 13 | Space/Ent/BaseRd3Entity.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_sb_environment/cl_init.lua | 229 | Space/Sb/BaseSbEnvironmentClInit.cs | client side, translated whole | translated 1:1 |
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
| entities/base_temperature_exchanger/init.lua | 233 | Space/Ent/BaseTemperatureExchanger.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_temperature_exchanger/shared.lua | 5 | Space/Ent/BaseTemperatureExchanger.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_terraformer/cl_init.lua | 60 | Space/Ent/BaseTerraformerClInit.cs | client side, translated whole | translated 1:1 |
| entities/base_terraformer/init.lua | 168 | Space/Ent/BaseTerraformer.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/base_terraformer/shared.lua | 9 | Space/Ent/BaseTerraformer.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_fusion/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_fusion/init.lua | 348 | Space/Ent/GeneratorEnergyFusion.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_fusion/shared.lua | 5 | Space/Ent/GeneratorEnergyFusion.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_hydro/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_hydro/init.lua | 105 | Space/Ent/GeneratorEnergyHydro.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_hydro/shared.lua | 5 | Space/Ent/GeneratorEnergyHydro.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_solar/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_solar/init.lua | 181 | Space/Ent/GeneratorEnergySolar.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_solar/shared.lua | 5 | Space/Ent/GeneratorEnergySolar.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_steam_turbine/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_steam_turbine/init.lua | 186 | Space/Ent/GeneratorEnergySteamTurbine.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_steam_turbine/shared.lua | 5 | Space/Ent/GeneratorEnergySteamTurbine.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_wind/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_energy_wind/init.lua | 134 | Space/Ent/GeneratorEnergyWind.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_energy_wind/shared.lua | 6 | Space/Ent/GeneratorEnergyWind.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_gas/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_gas/init.lua | 239 | Space/Ent/GeneratorGas.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_gas/shared.lua | 5 | Space/Ent/GeneratorGas.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_gas_o2h_water/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_gas_o2h_water/init.lua | 207 | Space/Ent/GeneratorGasO2hWater.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_gas_o2h_water/shared.lua | 5 | Space/Ent/GeneratorGasO2hWater.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_gas_steam/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_gas_steam/init.lua | 218 | Space/Ent/GeneratorGasSteam.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_gas_steam/shared.lua | 5 | Space/Ent/GeneratorGasSteam.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_liquid_hvywater/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_liquid_hvywater/init.lua | 196 | Space/Ent/GeneratorLiquidHvywater.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_liquid_hvywater/shared.lua | 5 | Space/Ent/GeneratorLiquidHvywater.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_liquid_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_liquid_nitrogen/init.lua | 193 | Space/Ent/GeneratorLiquidNitrogen.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_liquid_nitrogen/shared.lua | 6 | Space/Ent/GeneratorLiquidNitrogen.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_liquid_water/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_liquid_water/init.lua | 224 | Space/Ent/GeneratorLiquidWater.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_liquid_water/shared.lua | 6 | Space/Ent/GeneratorLiquidWater.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_liquid_water2/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_liquid_water2/init.lua | 205 | Space/Ent/GeneratorLiquidWater2.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_liquid_water2/shared.lua | 5 | Space/Ent/GeneratorLiquidWater2.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_ramscoop/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_ramscoop/init.lua | 133 | Space/Ent/GeneratorRamscoop.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_ramscoop/shared.lua | 5 | Space/Ent/GeneratorRamscoop.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/generator_recycler_liq_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_recycler_liq_nitrogen/init.lua | 195 | Space/Ent/GeneratorRecyclerLiqNitrogen.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_recycler_liq_nitrogen/shared.lua | 6 | Space/Ent/GeneratorRecyclerLiqNitrogen.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_recycler_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/generator_recycler_nitrogen/init.lua | 193 | Space/Ent/GeneratorRecyclerNitrogen.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/generator_recycler_nitrogen/shared.lua | 6 | Space/Ent/GeneratorRecyclerNitrogen.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 (numbers and strings compared against the Lua by script; generator_liquid_water read in full) |
| entities/nature_dev_tree/cl_init.lua | 17 | Space/Ent/NatureDevTreeClInit.cs | client side, translated whole | translated 1:1 |
| entities/nature_dev_tree/init.lua | 58 | Space/Ent/NatureDevTree.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/nature_dev_tree/shared.lua | 13 | Space/Ent/NatureDevTree.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/nature_plant/cl_init.lua | 108 | Space/Ent/NaturePlantClInit.cs | client side, translated whole | translated 1:1 |
| entities/nature_plant/init.lua | 119 | Space/Ent/NaturePlant.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/nature_plant/shared.lua | 3 | Space/Ent/NaturePlant.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_dispenser/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/other_dispenser/init.lua | 88 | Space/Ent/OtherDispenser.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_dispenser/shared.lua | 5 | Space/Ent/OtherDispenser.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_lamp/cl_init.lua | 2 | - | empty / include only | n/a |
| entities/other_lamp/init.lua | 111 | Space/Ent/OtherLamp.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_lamp/shared.lua | 5 | Space/Ent/OtherLamp.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_probe/cl_init.lua | 186 | Space/Ent/OtherProbeClInit.cs | client side, translated whole | translated 1:1 |
| entities/other_probe/init.lua | 125 | Space/Ent/OtherProbe.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_probe/shared.lua | 5 | Space/Ent/OtherProbe.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_screen/cl_init.lua | 276 | Space/Ent/OtherScreenClInit.cs | client side, translated whole | translated 1:1 |
| entities/other_screen/init.lua | 233 | Space/Ent/OtherScreen.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_screen/shared.lua | 4 | Space/Ent/OtherScreen.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_spotlight/cl_init.lua | 2 | - | empty / include only | n/a |
| entities/other_spotlight/init.lua | 111 | Space/Ent/OtherSpotlight.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/other_spotlight/shared.lua | 5 | Space/Ent/OtherSpotlight.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/rd_ent_valve/cl_init.lua | 164 | Space/Ent/RdEntValveClInit.cs | client side, translated whole | translated 1:1 |
| entities/rd_ent_valve/init.lua | 193 | Space/Ent/RdEntValve.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/rd_ent_valve/shared.lua | 14 | Space/Ent/RdEntValve.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/rd_node_valve/cl_init.lua | 164 | Space/Ent/RdNodeValveClInit.cs | client side, translated whole | translated 1:1 |
| entities/rd_node_valve/init.lua | 202 | Space/Ent/RdNodeValve.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/rd_node_valve/shared.lua | 14 | Space/Ent/RdNodeValve.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/rd_one_way_valve/cl_init.lua | 164 | Space/Ent/RdOneWayValveClInit.cs | client side, translated whole | translated 1:1 |
| entities/rd_one_way_valve/init.lua | 224 | Space/Ent/RdOneWayValve.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/rd_one_way_valve/shared.lua | 14 | Space/Ent/RdOneWayValve.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/rd_pump/cl_init.lua | 399 | Space/Ent/RdPumpClInit.cs | client side, translated whole | translated 1:1 |
| entities/rd_pump/init.lua | 374 | Space/Ent/RdPump.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/rd_pump/shared.lua | 16 | Space/Ent/RdPump.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/resource_node/cl_init.lua | 239 | Space/Ent/ResourceNodeClInit.cs | client side, translated whole | translated 1:1 |
| entities/resource_node/init.lua | 123 | Space/Ent/ResourceNode.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/resource_node/shared.lua | 13 | Space/Ent/ResourceNode.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_cache/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_cache/init.lua | 340 | Space/Ent/StorageCache.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_cache/shared.lua | 5 | Space/Ent/StorageCache.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_energy/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_energy/init.lua | 103 | Space/Ent/StorageEnergy.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_energy/shared.lua | 5 | Space/Ent/StorageEnergy.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_gas/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_gas/init.lua | 142 | Space/Ent/StorageGas.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_gas/shared.lua | 5 | Space/Ent/StorageGas.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_gas_steam/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_gas_steam/init.lua | 136 | Space/Ent/StorageGasSteam.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_gas_steam/shared.lua | 5 | Space/Ent/StorageGasSteam.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_hot_liquid_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_hot_liquid_nitrogen/init.lua | 96 | Space/Ent/StorageHotLiquidNitrogen.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_hot_liquid_nitrogen/shared.lua | 5 | Space/Ent/StorageHotLiquidNitrogen.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_liquid_hvywater/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_liquid_hvywater/init.lua | 97 | Space/Ent/StorageLiquidHvywater.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_liquid_hvywater/shared.lua | 5 | Space/Ent/StorageLiquidHvywater.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_liquid_nitrogen/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_liquid_nitrogen/init.lua | 97 | Space/Ent/StorageLiquidNitrogen.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_liquid_nitrogen/shared.lua | 5 | Space/Ent/StorageLiquidNitrogen.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_liquid_water/cl_init.lua | 3 | - | empty / include only | n/a |
| entities/storage_liquid_water/init.lua | 98 | Space/Ent/StorageLiquidWater.cs | Lua quirks (nil globals) reproduced as thrown errors; old by-reading class still serves old consumers until the cutover | translated 1:1 |
| entities/storage_liquid_water/shared.lua | 5 | Space/Ent/StorageLiquidWater.cs | shared.lua folded into the same class; old by-reading class still serves old consumers until the cutover | translated 1:1 |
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
| vgui/caf_gui.lua | 106 | Space/Vgui/CafGui.cs | client side, translated whole | translated 1:1 |
| vgui/caf_gui_button.lua | 66 | Space/Vgui/CafGuiButton.cs | client side, translated whole | translated 1:1 |
| vgui/dcaf_collapsablecategory.lua | 315 | Space/Vgui/DcafCollapsableCategory.cs | client side, translated whole | translated 1:1 |
| vgui/dverticalpropertysheet.lua | 211 | Space/Vgui/DverticalPropertysheet.cs | client side, translated whole | translated 1:1 |
| vgui/dverticalscroller.lua | 123 | Space/Vgui/DverticalScroller.cs | client side, translated whole | translated 1:1 |
| weapons/gmod_tool/stools/grav_plate.lua | 72 | Tools/Rd/GravPlate.cs (RdLinkTool base: Tools/Rd/RdLinkTool.cs) | TOOL.* fields, language.Add, ClientConVar, BuildCPanel and the click functions in the Lua order; gaps: see the tools group notes | translated 1:1 |
| weapons/gmod_tool/stools/rd3_dev_link.lua | 325 | Tools/Rd/Rd3DevLink.cs (RdLinkTool base: Tools/Rd/RdLinkTool.cs) | TOOL.* fields, language.Add, ClientConVar, BuildCPanel and the click functions in the Lua order; gaps: see the tools group notes | translated 1:1 |
| weapons/gmod_tool/stools/rd3_dev_link2.lua | 151 | Tools/Rd/Rd3DevLink2.cs (RdLinkTool base: Tools/Rd/RdLinkTool.cs) | TOOL.* fields, language.Add, ClientConVar, BuildCPanel and the click functions in the Lua order; gaps: see the tools group notes | translated 1:1 |
| weapons/gmod_tool/stools/rd3_dev_link3.lua | 291 | Tools/Rd/Rd3DevLink3.cs (RdLinkTool base: Tools/Rd/RdLinkTool.cs) | TOOL.* fields, language.Add, ClientConVar, BuildCPanel and the click functions in the Lua order; gaps: see the tools group notes | translated 1:1 |
| weapons/gmod_tool/stools/rd3_dev_link_adv.lua | 238 | Tools/Rd/Rd3DevLinkAdv.cs (RdLinkTool base: Tools/Rd/RdLinkTool.cs) | TOOL.* fields, language.Add, ClientConVar, BuildCPanel and the click functions in the Lua order; gaps: see the tools group notes | translated 1:1 |
| weapons/gmod_tool/stools/rd3_dev_link_en_valve.lua | 287 | Tools/Rd/Rd3DevLinkEnValve.cs (RdLinkTool base: Tools/Rd/RdLinkTool.cs) | TOOL.* fields, language.Add, ClientConVar, BuildCPanel and the click functions in the Lua order; gaps: see the tools group notes | translated 1:1 |
| weapons/gmod_tool/stools/rd3_dev_link_valve.lua | 239 | Tools/Rd/Rd3DevLinkValve.cs (RdLinkTool base: Tools/Rd/RdLinkTool.cs) | TOOL.* fields, language.Add, ClientConVar, BuildCPanel and the click functions in the Lua order; gaps: see the tools group notes | translated 1:1 |
| weapons/gmod_tool/stools/rd3_resdebug.lua | 35 | Tools/Rd/Rd3Resdebug.cs (RdLinkTool base: Tools/Rd/RdLinkTool.cs) | TOOL.* fields, language.Add, ClientConVar, BuildCPanel and the click functions in the Lua order; gaps: see the tools group notes | translated 1:1 |
| weapons/gmod_tool/stools/startup_tool.lua | 38 | Tools/Rd/StartupTool.cs (RdLinkTool base: Tools/Rd/RdLinkTool.cs) | TOOL.* fields, language.Add, ClientConVar, BuildCPanel and the click functions in the Lua order; gaps: see the tools group notes | translated 1:1 |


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

- Entities translated 1:1 into Space/Ent (registered in SbEntities.Register with the Load() of BaseTerraformer, OtherScreen and RdPump): the storage_*, generator_energy_*, generator_ramscoop, base_air_exchanger, base_temperature_exchanger, base_gravity_control, base_climate_control, base_terraformer, nature_dev_tree, nature_plant, other_dispenser/lamp/spotlight/probe/screen, rd_ent_valve, rd_node_valve, rd_one_way_valve, rd_pump and resource_node. Tests: Wire.Tests/Space/SbEntitiesTests.cs.
  - The nine generators of the base_rd3_entity commit were generated by a script; every number and string literal of their Lua was compared by script against the C#, generator_liquid_water was read in full.
  - Gaps: WireLib.BuildDupeInfo/ApplyDupeInfo (no wire ports on shim entities), env_projectedtexture of lamp/spotlight (the host realises it), numeric networked keys ("1", "2" strings). Quirks kept: LS_Destruct is a nil global, rd_node_valve SetNode2 tests the nil global node1, other_screen clears the entity modifier of the nil global ent, other_probe BeepCount is shared by all probes.
  - Cutover: see the next entry.

- Cutover done. `EntityRegistry.Create(w, cls)` for every Spacebuild class returns a `SpaceDevice` (Space/SpaceDevice.cs); `SpaceHost` (Space/SpaceHost.cs) is the engine glue that stands the scripted entity on it (`ents.Create` + Spawn, `SetPlayer`, Wire ports, `EmitSound`, Use, removal both ways). Because ents.Create is CAF's override, the host routes the CAF spawn hook (`CAF2.EntsCreated`, 0.1 s timer) too. Old by-reading classes deleted: Entities/RdDevice, SpaceNetwork, SpaceStorage, SpaceGenerators, SpaceEnergy, SpaceEnvironment, SpaceLife, Space/SbSystem, Space/LifeSupport; `livable_module` added as Space/Ent/LivableModule.cs; the SBEP space entities in Entities/SbepSpace.cs reduced to SbepSprite (SbepDoor etc. still non-translated, step 4). Wire/Core consumers (RdLinkTools, CafTool, CafFuncs) and every test moved to the translations; no second path remains.
  - rd3_dev_link / link2 / link3 / adv / valve / en_valve, rd3_resdebug, grav_plate, startup_tool translated whole (Tools/RdLinkTools.cs, since split per Lua file, see the tools group entry below).
  - Faithful quirks that the tests now assert: base_gravity_control OnEnvironment never returns (the controller is inert); generator_recycler_nitrogen needs a "Multiplier" input before its Think works; TurnOnOverdrive sets OOO 2; livable_module Destruct errors with the nil global LS_Destruct; base_cube_environment CreateEnvironment takes a parent entity first; rd3_dev_link right click on a node valve calls the non-existent `GetNode` and errors (the tool keeps its first object); the storage/pump tank sizes (`ent.MAXRESOURCE`, `ent.mass`) are set only by the tool funcs, so tests set them like the tool does.
  - Spacebuild status: SB.GetStatus() is only true on a Spacebuild map (SB_InSpace = 1 from the logic_case planets read by Register_Environments), so tests that exercise the suit, solar, wind, gas compressors or the sb stools build such a map (`Sp.W(map: true)` / `Sp.SpacebuildMap`) instead of assuming it.
  - Shim fixes found by the cutover: Entity.Call falls back to IsValid, Entity.SetMaxHealth reaches the engine entity, CafFuncs.LinkInRange unboxes the node's int netid (a swallowed InvalidCastException had left the auto link a no-op).
  - The approximations Tools/CafTool.cs, CafFuncs.cs, CafData.cs, CafExtras.cs were replaced by the tools group below.

- Tools group translated 1:1. caf core: tool_ents.lua (Space/Caf/ToolEnts.cs), tool_helpers.lua (ToolHelpers.cs: CAFToolSetup, CAFTool), tool_manifest.lua (ToolManifest.cs), caf_tools.lua (CafTools.cs: CAF_* helpers and `CafLegacyTool`), the 10 caf/stools and 20 extras (Space/Caf/Stools, one C# file per Lua file). weapons/gmod_tool/stools: rd3_dev_link, link2, link3, adv, valve, en_valve, rd3_resdebug, grav_plate, startup_tool in Tools/Rd (one file per Lua file, `RdLinkTool` is the ToolObj base). Tests: Wire.Tests/Tools/SpaceLinkToolTests.cs, the Caf tool tests.
  - The tool object (CafToolObj, RdLinkTool, CafLegacyTool) is both server and client in the shim (`CLIENT` is false), so the CLIENT blocks (language.Add, TOOL.Tab, BuildCPanel) fill the object unconditionally and the `if (CLIENT) then return true end` lines are kept but never taken.
  - Gaps, all in the toolgun host (S&box has no toolgun, spawn menu or GMod client): 
    - CPPI: the global `CPPI` is nil in S&box, so `CPPI and CPPI.GetOwner ...` (resourcenodes.lua) and `if CPPI then ent:CPPISetOwner(Player) end` (livable_module) take their fallback branches; the owner is the shim's SetPlayer / GetPlayerName.
    - Ghost entity: `MakeGhostEntity` / `StartGhostEntity` / `ReleaseGhostEntity` are `IToolGhost` in Gmod/ShimToolgun.cs, 1:1 with `gamemodes/sandbox/entities/weapons/gmod_tool/ghostentity.lua` (CONFIRMED against that file: PrecacheModel, the server/client gate of multiplayer, `IsFirstTimePredicted` gate, util.IsValidProp, prop_physics ghost with PhysicsDestroy, MOVETYPE_NONE, SetNotSolid, RENDERMODE_TRANSCOLOR, Color(255,255,255,150), `DoNotDuplicate`, `IsToolGhost`; the unused GhostEntities/GhostOffset clearing), implemented by CafLegacyTool and SbepPartSpawnerTool. `UpdateGhostEntity` is not ported (nothing here calls it). Gaps: the server of multiplayer makes no ghost (as in GMod), a client world makes it through `GmodWorld.CreateClientPropEngine` (ents.CreateClientProp) and `IsValidPropEngine` (util.IsValidProp is C++); `IsFirstTimePredicted` is always true (no prediction); `WireTool.UpdateGhost` of the wire tools is still the host's.
    - `language.Add`: kept as strings in the tool's `Lang` and in the shim's `language.Strings`; no localisation engine.
    - `TOOL:CreateConVars()` / `CreateClientConVar`: the ClientConVar table is handed to the host (WireTool.ClientConVar -> ToolConVars); SbepTool.CreateConVars does it for the shim world.
    - Sandbox calls are the shim's (Gmod/ShimToolgun.cs). `sources/` has no sandbox Lua; they are translated from a read-only reference copy of GMod's own Lua on this disk, `/home/kompatiq/work/tools-dl/gmodlua/gm/garrysmod/` (paths below are relative to it). CONFIRMED against that copy, function by function: `Player:CheckLimit` / `GetCount` / `AddCount` / `AddCleanup` / `LimitHit` = `gamemodes/sandbox/gamemode/player_extension.lua` (PlayerCheckLimit hook, `sbox_max<name>` through cvars.Number default 0, no limit in single player or below 0, timer-batched `QueueUpdateCounts` / `QueueUpdateCleanup`, the `GetCountUpdate` CallOnRemove, `LimitHit` once per `engine.TickCount()` with the `%q` SendLua string); `Player:AddFrozenPhysicsObject` / `PhysgunUnfreeze` / `UnfreezePhysicsObjects` = `gamemodes/base/gamemode/obj_player_extend.lua`, with `GM:CanPlayerUnfreeze` (`gamemodes/sandbox/gamemode/player.lua`) and `GM:PlayerFrozeObject` / `PlayerUnfrozeObject` (`gamemodes/sandbox/gamemode/init.lua`) as the fallbacks of `gamemode.Call`; `cleanup.Register/GetTable/GetList/Add/ReplaceEntity/CC_Cleanup/CC_AdminCleanup` and the EntityRemoved housekeeping = `lua/includes/modules/cleanup.lua`; `undo.Create/SetCustomUndoText/AddEntity/AddFunction/ReplaceEntity/SetPlayer/Finish/Do_Undo/CC_UndoLast/CC_UndoNum` and its housekeeping = `lua/includes/modules/undo.lua` (CanCreateUndo / PreUndo / PostUndo / CanUndo hooks, the Undo_AddUndo / Undo_Undone / Undo_FireUndo net messages as net.Start ... net.Send). UNCONFIRMED against any Lua (C++ in the engine, so no source to compare): `Player:PrintMessage` (logged in `PrintedMessages`, then `PrintMessageEngine`), `util.IsValidProp`, `Entity:PhysicsDestroy`, `Entity:CallOnRemove` and `Entity:IsMarkedForDeletion` semantics. Gaps: `Player:GetCount` answers 0 for an invalid player (Lua returns nil); `saverestore` hooks of cleanup and undo are not modelled; `game.CleanUpMap`'s completion callback in `CC_AdminCleanup` runs at once (the shim's CleanUpMap has no callback); the client halves (undo panel, cleanup panel, `Undo_*` receivers, notification sounds) are the engine's; AddCount counts the shim entity, the engine entity of a MakeWireEnt is counted by the host.
    - DTree / DForm panels (`CAF_BuildCPanel`, `ToolPanel.AddControl("DTree", ...)`, cl_tab.lua): recorded as data by ToolPanel, no widgets; cl_tab.lua is translated since (Space/Caf/ClTab.cs: spawnmenu.AddToolTab).
    - `self:GetOwner():SendLua("GAMEMODE:AddNotify(...)")`: stands in as `IToolEnv.Notify(text, NOTIFY_GENERIC, 7)` (RdLinkTool.AddNotify, CafLegacyTool); the client GAMEMODE does not exist.
    - `hook.Add("CanTool", "grav_plate_CanTool", ...)`: GravPlateTool.OverrideCanTool / RegisterHooks are translated, but the host's CanTool (IGameWorld.CanTool) does not call shim hooks, so the override is not consulted; grav_plate Data is stored on both the shim entity (EntityMods) and the game entity (Env.StoreEntityModifier) because the engine duplicator reads the latter.
    - rd3_resdebug right click prints clientside in the Lua (`not IsFirstTimePredicted()`); here SERVER is true, so it returns true like the server branch.
    - Beam cables (RD.Beam_*) are shim NWString relations only (no render).
- Client side translated whole: cl_caf_autostart, caf client addons (lifesupport, lifesupport1/2, lsents, resdistrib1/2, resourcedistribution, spacebuild), cl_tab, client module_loader, the vgui files, the warpcore_breach effect and the cl_init.lua of base_rd3_entity, base_sb_environment, base_terraformer, nature_dev_tree, nature_plant, other_probe, other_screen, rd_pump, resource_node and the three valves; autorun inputs.lua and resources_api.lua (Space/Caf/Inputs.cs, ResourcesApi.cs).
  - Lua bugs kept: resdistrib1/2 and lifesupport1/2 read the globals GLOBAL/LIFESUPPORT/RES_DISTRIB that nothing sets (status false); lifesupport_think is nil so the hook is added with nil; resources_api.lua uses the undefined globals toolname, category, amtTotal and RD (the server never has RD, so every Entity method that reaches RD throws the Lua error; ResConsume/Register call RD.Consume/RD.RegisterDevice that do not exist); inputs.lua calls `tonumer(entid)` and the old TriggerInput without self.
  - Gaps isolated in the shim (Lua call beside each): Vector:ToScreen, DrawColorModify / DrawBloom / DrawSunbeams, render.GetDXLevel / UpdateRefractTexture / SupportsPixelShaders_2_0, properties.Add (recorded in `properties.List`), Entity instance TriggerInput (SpaceHost.WireInput checks the delegate stored in the entity table before the class method).
  - Checked: the client "CAF Think" hook id is the one of the server (both come from sh_general_caf.lua).

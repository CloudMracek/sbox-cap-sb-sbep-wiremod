# Smoke FAIL classification

Source: tools/smoke.sh re-run (/tmp/smoke2-*.txt) against `sources/`. (a) box/none by design, (b) Lua names a model that is not deployed (HL2/CS/GMod base models are converted in assets-out but NOT deployed to the content addon), (c) real bug.

| group | classes | FAIL | a | b | c |
|---|---|---|---|---|---|
| cap | 138 | 42 | 30 | 11 | 1 |
| sb | 73 | 61 | 60 | 1 | 0 |
| sbep | 6 | 6 | 5 | 1 | 0 |
| wire | 107 | 106 | 102 | 4 | 0 |

Total: a=197, b=17, c=1

## (b) model paths not deployed

- `models/Combine_Helicopter/helicopter_bomb01.mdl`
- `models/player/charple.mdl`
- `models/props_c17/door01_left.mdl`
- `models/props_c17/pottery03a.mdl`
- `models/props_combine/combine_binocular01.mdl`
- `models/props_junk/popcan01a.mdl`
- `models/props_junk/tpplug.mdl`
- `models/props_lab/binderblue.mdl`
- `models/props_lab/harddrive02.mdl`
- `models/props_lab/huladoll.mdl`
- `models/props_lab/reciever01b.mdl`
- `models/props_phx/box_amraam.mdl`
- `models/props_phx/carseat2.mdl`
- `models/props_wasteland/tram_leverbase01.mdl`

## (c) real bugs

- sg_vehicle_daedalus: Box3D assert at spawn (engine warning, model loads, components ok). Open.

## fixed in this task (were (c))

- ring_panel / ring_base: Attach cast failure (499 console lines), fixed in 1b726990f.
- Six CAP vehicle specs took a model from commented-out Lua; five specs blanked, ENT.Model used for the rest (542f5e5db, 580f19de3).
- ScriptedDevices.Stand / CapCatalog.ModelOf now return the Lua model for classes the menu does not list.

## rows

| group | class | bucket | deciding Lua line | reason | smoke model |
|---|---|---|---|---|---|
| cap | atlantis_light | a | sources/RafaelDeJongh_cap/lua/entities/atlantis_light.lua:15 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | brazier | a | sources/RafaelDeJongh_cap/lua/entities/brazier.lua:21 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | cap_console | a | sources/RafaelDeJongh_cap/lua/entities/cap_console.lua:23 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | cap_doors | a | sources/RafaelDeJongh_cap/lua/entities/cap_doors.lua:28 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | cap_doors_contr | a | sources/RafaelDeJongh_cap/lua/entities/cap_doors_contr.lua:40 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | cap_doors_frame | a | sources/RafaelDeJongh_cap/lua/entities/cap_doors_frame.lua:38 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | cloaking | a | sources/RafaelDeJongh_cap/lua/entities/cloaking.lua:36 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | cloaking_generator | a | sources/RafaelDeJongh_cap/lua/entities/cloaking_generator.lua:46 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | control_panel | a | sources/RafaelDeJongh_cap/lua/entities/control_panel.lua:178 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | dakara_door | a | sources/RafaelDeJongh_cap/lua/entities/dakara_door.lua:28 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | dart_harvester | b | - | models/props_c17/pottery03a.mdl | models/dev/sphere.vmdl [ok] |
| cap | drone_launcher | b | - | models/props_phx/box_amraam.mdl | models/dev/box.vmdl [box] |
| cap | floorchevron | a | sources/RafaelDeJongh_cap/lua/entities/floorchevron.lua:28 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | gate_nuke | b | - | models/player/charple.mdl | models/dev/box.vmdl [box] |
| cap | gate_nuke_rings | a | sources/RafaelDeJongh_cap/lua/entities/gate_nuke_rings.lua:23 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | goauld_iris | a | sources/RafaelDeJongh_cap/lua/entities/goauld_iris.lua:39 | invisible root (SetColor alpha 0/1): model set outside Initialize: models/Madman07/shields/goauld_iris.mdl | - [none] |
| cap | gravitycontroller | a | sources/RafaelDeJongh_cap/lua/entities/gravitycontroller.lua:19 | Initialize sets no model; stool sources/RafaelDeJongh_cap/lua/weapons/gmod_tool/stools/gravitycontroller.lua:195 | models/dev/box.vmdl [box] |
| cap | iris_computer | b | sources/RafaelDeJongh_cap/lua/entities/iris_computer.lua:22 | models/props_lab/reciever01b.mdl | gmod/models/props_lab/reciever01b.vmdl [ERROR] |
| cap | jamming_device | a | sources/RafaelDeJongh_cap/lua/entities/jamming_device.lua:27 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | kull_disruptor | a | sources/RafaelDeJongh_cap/lua/entities/kull_disruptor.lua:14 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | mobile_dhd | a | sources/RafaelDeJongh_cap/lua/entities/mobile_dhd.lua:39 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | ramp | a | sources/RafaelDeJongh_cap/lua/entities/ramp.lua:18 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | ramp_2 | a | sources/RafaelDeJongh_cap/lua/entities/ramp_2.lua:18 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | sg_turret_daedalus | a | sources/RafaelDeJongh_cap/lua/entities/sg_turret_daedalus.lua:29 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | sg_vehicle_daedalus | c | sources/RafaelDeJongh_cap/lua/entities/sg_vehicle_daedalus/init.lua:31 | Box3D assert det>=0 (body.c:1038) on spawn; model loads. Engine-side, hypothesis: inertia of the huge mesh; open | gmod/models/madman07/daedalus/daedalus.vmdl [ok] |
| cap | sg_vehicle_f302 | b | sources/RafaelDeJongh_cap/lua/entities/sg_vehicle_f302/init.lua:28 | models/props_junk/popcan01a.mdl | models/dev/sphere.vmdl [ok] |
| cap | sg_vehicle_shuttle | b | sources/RafaelDeJongh_cap/lua/entities/sg_vehicle_shuttle.lua:39 | models/props_phx/carseat2.mdl | models/dev/box.vmdl [box] |
| cap | sg_vehicle_teltac | b | sources/RafaelDeJongh_cap/lua/entities/sg_vehicle_teltac.lua:41 | models/props_c17/door01_left.mdl | models/dev/box.vmdl [box] |
| cap | sgc_monitor | a | sources/RafaelDeJongh_cap/lua/entities/sgc_monitor/cl_init.lua:131 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | sgc_server | b | sources/RafaelDeJongh_cap/lua/entities/sgc_server.lua:63 | models/props_lab/harddrive02.mdl | models/dev/box.vmdl [box] |
| cap | sgu_ramp | a | sources/RafaelDeJongh_cap/lua/entities/sgu_ramp.lua:25 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | shield_identifier | b | - | models/props_lab/reciever01b.mdl | models/dev/box.vmdl [box] |
| cap | ship_hangar_button | a | sources/RafaelDeJongh_cap/lua/entities/ship_hangar_button.lua:27 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | staff_weapon_glider | b | - | models/props_combine/combine_binocular01.mdl | models/dev/box.vmdl [box] |
| cap | stargate_iris | a | sources/RafaelDeJongh_cap/lua/entities/stargate_iris/init.lua:34 | invisible root (SetColor alpha 0/1): Initialize sets no model | - [none] |
| cap | stargate_supergate | a | sources/RafaelDeJongh_cap/lua/entities/stargate_supergate/init.lua:49 | invisible root (SetColor alpha 0/1): model set outside Initialize: models/Iziraider/supergate/circle.mdl | - [none] |
| cap | stargate_universe | a | sources/RafaelDeJongh_cap/lua/entities/stargate_universe/cl_init.lua:57 | invisible root (SetColor alpha 0/1): Initialize sets no model | - [none] |
| cap | supergate_dhd | a | sources/RafaelDeJongh_cap/lua/entities/supergate_dhd.lua:43 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | tokra_emmiter | a | sources/RafaelDeJongh_cap/lua/entities/tokra_emmiter.lua:27 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | tokra_key | a | sources/RafaelDeJongh_cap/lua/entities/tokra_key.lua:34 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | tollan_disabler | a | sources/RafaelDeJongh_cap/lua/entities/tollan_disabler.lua:47 | Initialize sets no model | models/dev/box.vmdl [box] |
| cap | wraith_harvester | b | - | models/props_c17/pottery03a.mdl | models/dev/sphere.vmdl [ok] |
| sb | base_air_exchanger | a | sources/spacebuild_spacebuild/lua/entities/base_air_exchanger/init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | base_climate_control | a | sources/spacebuild_spacebuild/lua/entities/base_climate_control/init.lua:10 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | base_cube_environment | a | sources/spacebuild_spacebuild/lua/entities/base_cube_environment/init.lua:5 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | base_gravity_control | a | sources/spacebuild_spacebuild/lua/entities/base_gravity_control/init.lua:10 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | base_rd3_entity | a | sources/spacebuild_spacebuild/lua/entities/base_rd3_entity/init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | base_sb_environment | a | sources/spacebuild_spacebuild/lua/entities/base_sb_environment/init.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | base_sb_planet1 | a | sources/spacebuild_spacebuild/lua/entities/base_sb_planet1/init.lua:5 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | base_sb_planet2 | a | sources/spacebuild_spacebuild/lua/entities/base_sb_planet2/init.lua:5 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | base_sb_star1 | a | sources/spacebuild_spacebuild/lua/entities/base_sb_star1/init.lua:5 | Initialize sets no model | - [gone] |
| sb | base_sb_star2 | a | sources/spacebuild_spacebuild/lua/entities/base_sb_star2/init.lua:5 | Initialize sets no model | - [gone] |
| sb | base_temperature_exchanger | a | sources/spacebuild_spacebuild/lua/entities/base_temperature_exchanger/init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | base_terraformer | a | sources/spacebuild_spacebuild/lua/entities/base_terraformer/init.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | energy_beam2 | a | sources/RafaelDeJongh_cap/lua/entities/energy_beam2.lua:19 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | energy_laser | a | sources/RafaelDeJongh_cap/lua/entities/energy_laser.lua:23 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | energy_pulse | a | sources/RafaelDeJongh_cap/lua/entities/energy_pulse.lua:40 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | energy_pulse_stun | a | sources/RafaelDeJongh_cap/lua/entities/energy_pulse_stun.lua:41 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_energy_fusion | a | sources/spacebuild_spacebuild/lua/entities/generator_energy_fusion/init.lua:20 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_energy_hydro | a | sources/spacebuild_spacebuild/lua/entities/generator_energy_hydro/init.lua:10 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_energy_solar | a | sources/spacebuild_spacebuild/lua/entities/generator_energy_solar/init.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_energy_steam_turbine | a | sources/spacebuild_spacebuild/lua/entities/generator_energy_steam_turbine/init.lua:13 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_energy_wind | a | sources/spacebuild_spacebuild/lua/entities/generator_energy_wind/init.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_gas | a | sources/spacebuild_spacebuild/lua/entities/generator_gas/init.lua:12 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_gas_o2h_water | a | sources/spacebuild_spacebuild/lua/entities/generator_gas_o2h_water/init.lua:12 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_gas_steam | a | sources/spacebuild_spacebuild/lua/entities/generator_gas_steam/init.lua:12 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_liquid_hvywater | a | sources/spacebuild_spacebuild/lua/entities/generator_liquid_hvywater/init.lua:12 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_liquid_nitrogen | a | sources/spacebuild_spacebuild/lua/entities/generator_liquid_nitrogen/init.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_liquid_water | a | sources/spacebuild_spacebuild/lua/entities/generator_liquid_water/init.lua:10 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_liquid_water2 | a | sources/spacebuild_spacebuild/lua/entities/generator_liquid_water2/init.lua:12 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_ramscoop | a | sources/spacebuild_spacebuild/lua/entities/generator_ramscoop/init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_recycler_liq_nitrogen | a | sources/spacebuild_spacebuild/lua/entities/generator_recycler_liq_nitrogen/init.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | generator_recycler_nitrogen | a | sources/spacebuild_spacebuild/lua/entities/generator_recycler_nitrogen/init.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | gyropod_advanced | a | sources/spacebuild_sbep/lua/entities/gyropod_advanced/cl_init.lua:3 | Initialize sets no model; stool sources/spacebuild_sbep/lua/weapons/gmod_tool/stools/gyropod_advanced.lua:89 | models/dev/box.vmdl [box] |
| sb | livable_module | a | sources/spacebuild_sbep/lua/entities/livable_module/init.lua:10 | Initialize sets no model; stool sources/spacebuild_sbep/lua/weapons/gmod_tool/stools/sbep_part_spawner.lua:35 | models/dev/box.vmdl [box] |
| sb | nature_dev_tree | a | sources/spacebuild_spacebuild/lua/entities/nature_dev_tree/init.lua:21 | model set outside Initialize: models/ce_ls3additional/plants/plantfull.mdl | models/dev/box.vmdl [box] |
| sb | nature_plant | a | sources/spacebuild_spacebuild/lua/entities/nature_plant/init.lua:5 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | other_dispenser | a | sources/spacebuild_spacebuild/lua/entities/other_dispenser/init.lua:7 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | other_lamp | a | sources/spacebuild_spacebuild/lua/entities/other_lamp/init.lua:10 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | other_probe | a | sources/spacebuild_spacebuild/lua/entities/other_probe/init.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | other_screen | a | sources/spacebuild_spacebuild/lua/entities/other_screen/cl_init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | other_spotlight | a | sources/spacebuild_spacebuild/lua/entities/other_spotlight/init.lua:10 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | rd_ent_valve | a | sources/spacebuild_spacebuild/lua/entities/rd_ent_valve/init.lua:7 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | rd_node_valve | a | sources/spacebuild_spacebuild/lua/entities/rd_node_valve/init.lua:7 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | rd_one_way_valve | a | sources/spacebuild_spacebuild/lua/entities/rd_one_way_valve/init.lua:7 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | rd_pump | a | sources/spacebuild_spacebuild/lua/entities/rd_pump/cl_init.lua:12 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | resource_node | a | sources/spacebuild_spacebuild/lua/entities/resource_node/init.lua:7 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | ring_ring | a | sources/RafaelDeJongh_cap/lua/entities/ring_ring.lua:13 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | sat_blast_wave | b | - | models/player/charple.mdl | models/dev/box.vmdl [box] |
| sb | sg_turret_base | a | sources/RafaelDeJongh_cap/lua/entities/sg_turret_base.lua:28 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | sg_turret_part | a | sources/RafaelDeJongh_cap/lua/entities/sg_turret_part.lua:25 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | sg_vehicle_base | a | sources/RafaelDeJongh_cap/lua/entities/sg_vehicle_base.lua:59 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | shield_core_buble | a | sources/RafaelDeJongh_cap/lua/entities/shield_core_buble/cl_init.lua:69 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | staff_stationary_part | a | sources/RafaelDeJongh_cap/lua/entities/staff_stationary_part.lua:26 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | storage_cache | a | sources/spacebuild_spacebuild/lua/entities/storage_cache/init.lua:7 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | storage_energy | a | sources/spacebuild_spacebuild/lua/entities/storage_energy/init.lua:5 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | storage_gas | a | sources/spacebuild_spacebuild/lua/entities/storage_gas/init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | storage_gas_steam | a | sources/spacebuild_spacebuild/lua/entities/storage_gas_steam/init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | storage_hot_liquid_nitrogen | a | sources/spacebuild_spacebuild/lua/entities/storage_hot_liquid_nitrogen/init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | storage_liquid_hvywater | a | sources/spacebuild_spacebuild/lua/entities/storage_liquid_hvywater/init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | storage_liquid_nitrogen | a | sources/spacebuild_spacebuild/lua/entities/storage_liquid_nitrogen/init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | storage_liquid_water | a | sources/spacebuild_spacebuild/lua/entities/storage_liquid_water/init.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| sb | wireless_gyropod | a | sources/spacebuild_sbep/lua/entities/wireless_gyropod/cl_init.lua:5 | Initialize sets no model | models/dev/box.vmdl [box] |
| sbep | sbep_base_docking_clamp | a | sources/spacebuild_sbep/lua/entities/sbep_base_docking_clamp/cl_init.lua:4 | Initialize sets no model; stool sources/spacebuild_sbep/lua/weapons/gmod_tool/stools/sbep_docking_clamp.lua:32 | models/dev/box.vmdl [box] |
| sbep | sbep_base_door | a | sources/spacebuild_sbep/lua/entities/sbep_base_door/init.lua:146 | Initialize sets no model | models/dev/box.vmdl [box] |
| sbep | sbep_base_door_controller | a | sources/spacebuild_sbep/lua/entities/sbep_base_door_controller/init.lua:9 | Initialize sets no model; stool sources/spacebuild_sbep/lua/weapons/gmod_tool/stools/sbep_door.lua:44 | models/dev/box.vmdl [box] |
| sbep | sbep_base_sprite | b | sources/spacebuild_sbep/lua/entities/sbep_base_sprite/init.lua:35 | models/Combine_Helicopter/helicopter_bomb01.mdl | gmod/models/combine_helicopter/helicopter_bomb01.vmdl [ERROR] |
| sbep | sbep_elev_housing | a | sources/spacebuild_sbep/lua/entities/sbep_elev_housing/init.lua:75 | Initialize sets no model | models/dev/box.vmdl [box] |
| sbep | sbep_elev_system | a | sources/spacebuild_sbep/lua/entities/sbep_elev_system/init.lua:26 | Initialize sets no model; stool sources/spacebuild_sbep/lua/weapons/gmod_tool/stools/sbep_lift_designer.lua:707 | models/dev/box.vmdl [box] |
| wire | gmod_wire_addressbus | a | sources/wiremod_wire/lua/entities/gmod_wire_addressbus.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_adv_emarker | a | sources/wiremod_wire/lua/entities/gmod_wire_adv_emarker.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_adv_input | a | sources/wiremod_wire/lua/entities/gmod_wire_adv_input.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_balloondeployer | a | sources/wiremod_wire/lua/entities/gmod_wire_balloondeployer.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_buoyancy | a | sources/wiremod_wire/lua/entities/gmod_wire_buoyancy.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_button | a | sources/wiremod_wire/lua/entities/gmod_wire_button.lua:13 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_cameracontroller | a | sources/wiremod_wire/lua/entities/gmod_wire_cameracontroller.lua:368 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_cd_disk | a | sources/wiremod_wire/lua/entities/gmod_wire_cd_disk.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_cd_lock | a | sources/wiremod_wire/lua/entities/gmod_wire_cd_lock.lua:13 | Initialize sets no model | - [gone] |
| wire | gmod_wire_cd_ray | a | sources/wiremod_wire/lua/entities/gmod_wire_cd_ray.lua:13 | Initialize sets no model | - [gone] |
| wire | gmod_wire_characterlcd | a | sources/wiremod_wire/lua/entities/gmod_wire_characterlcd/cl_init.lua:5 | Initialize sets no model | - [gone] |
| wire | gmod_wire_clutch | a | sources/wiremod_wire/lua/entities/gmod_wire_clutch.lua:9 | Initialize sets no model | - [gone] |
| wire | gmod_wire_colorer | a | sources/wiremod_wire/lua/entities/gmod_wire_colorer.lua:90 | Initialize sets no model | - [gone] |
| wire | gmod_wire_consolescreen | a | sources/wiremod_wire/lua/entities/gmod_wire_consolescreen/cl_init.lua:28 | Initialize sets no model | - [gone] |
| wire | gmod_wire_cpu | a | sources/wiremod_wire/lua/entities/gmod_wire_cpu.lua:16 | Initialize sets no model | - [gone] |
| wire | gmod_wire_damage_detector | a | sources/wiremod_wire/lua/entities/gmod_wire_damage_detector.lua:31 | Initialize sets no model | - [gone] |
| wire | gmod_wire_data_satellitedish | a | sources/wiremod_wire/lua/entities/gmod_wire_data_satellitedish.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_data_store | a | sources/wiremod_wire/lua/entities/gmod_wire_data_store.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_data_transferer | a | sources/wiremod_wire/lua/entities/gmod_wire_data_transferer.lua:13 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_dataplug | a | sources/wiremod_wire/lua/entities/gmod_wire_dataplug.lua:15 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_dataport | a | sources/wiremod_wire/lua/entities/gmod_wire_dataport.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_datarate | a | sources/wiremod_wire/lua/entities/gmod_wire_datarate.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_datasocket | a | sources/wiremod_wire/lua/entities/gmod_wire_datasocket.lua:29 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_detonator | a | sources/wiremod_wire/lua/entities/gmod_wire_detonator.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_dhdd | a | sources/wiremod_wire/lua/entities/gmod_wire_dhdd.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_digitalscreen | a | sources/wiremod_wire/lua/entities/gmod_wire_digitalscreen/cl_init.lua:28 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_dual_input | a | sources/wiremod_wire/lua/entities/gmod_wire_dual_input.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_dynamic_button | a | sources/wiremod_wire/lua/entities/gmod_wire_dynamic_button.lua:40 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_egp | a | sources/wiremod_wire/lua/entities/gmod_wire_egp/cl_init.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_egp_emitter | a | sources/wiremod_wire/lua/entities/gmod_wire_egp_emitter.lua:16 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_egp_hud | a | sources/wiremod_wire/lua/entities/gmod_wire_egp_hud/cl_init.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_emarker | a | sources/wiremod_wire/lua/entities/gmod_wire_emarker.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_exit_point | a | sources/wiremod_wire/lua/entities/gmod_wire_exit_point.lua:7 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_explosive | a | sources/wiremod_wire/lua/entities/gmod_wire_explosive.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_extbus | a | sources/wiremod_wire/lua/entities/gmod_wire_extbus.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_eyepod | a | sources/wiremod_wire/lua/entities/gmod_wire_eyepod.lua:56 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_forcer | a | sources/wiremod_wire/lua/entities/gmod_wire_forcer.lua:17 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_fpga | a | sources/wiremod_wire/lua/entities/gmod_wire_fpga/init.lua:109 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_freezer | a | sources/wiremod_wire/lua/entities/gmod_wire_freezer.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_friendslist | a | sources/wiremod_wire/lua/entities/gmod_wire_friendslist.lua:10 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_fx_emitter | b | sources/wiremod_wire/lua/entities/gmod_wire_fx_emitter.lua:93 | models/props_junk/tpplug.mdl | models/dev/box.vmdl [box] |
| wire | gmod_wire_gimbal | a | sources/wiremod_wire/lua/entities/gmod_wire_gimbal.lua:41 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_gps | a | sources/wiremod_wire/lua/entities/gmod_wire_gps.lua:24 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_gpu | a | sources/wiremod_wire/lua/entities/gmod_wire_gpu/cl_init.lua:82 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_gpulib_controller | a | sources/wiremod_wire/lua/entities/gmod_wire_gpulib_controller.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_grabber | a | sources/wiremod_wire/lua/entities/gmod_wire_grabber.lua:13 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_graphics_tablet | a | sources/wiremod_wire/lua/entities/gmod_wire_graphics_tablet.lua:21 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_gyroscope | a | sources/wiremod_wire/lua/entities/gmod_wire_gyroscope.lua:43 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_hdd | a | sources/wiremod_wire/lua/entities/gmod_wire_hdd.lua:16 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_holoemitter | a | sources/wiremod_wire/lua/entities/gmod_wire_holoemitter.lua:14 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_hologrid | a | sources/wiremod_wire/lua/entities/gmod_wire_hologrid.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_hoverball | a | sources/wiremod_wire/lua/entities/gmod_wire_hoverball.lua:86 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_hudindicator | a | sources/wiremod_wire/lua/entities/gmod_wire_hudindicator/init.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_hydraulic | a | sources/wiremod_wire/lua/entities/gmod_wire_hydraulic.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_igniter | a | sources/wiremod_wire/lua/entities/gmod_wire_igniter.lua:13 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_indicator | a | sources/wiremod_wire/lua/entities/gmod_wire_indicator.lua:126 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_input | a | sources/wiremod_wire/lua/entities/gmod_wire_input.lua:15 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_interactiveprop | a | sources/wiremod_wire/lua/entities/gmod_wire_interactiveprop.lua:342 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_keyboard | a | sources/wiremod_wire/lua/entities/gmod_wire_keyboard/init.lua:60 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_keypad | a | sources/wiremod_wire/lua/entities/gmod_wire_keypad.lua:177 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_lamp | a | sources/wiremod_wire/lua/entities/gmod_wire_lamp.lua:27 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_las_receiver | a | sources/wiremod_wire/lua/entities/gmod_wire_las_receiver.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_latch | a | sources/wiremod_wire/lua/entities/gmod_wire_latch.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_lever | b | sources/wiremod_wire/lua/entities/gmod_wire_lever.lua:176 | models/props_wasteland/tram_leverbase01.mdl | models/dev/box.vmdl [box] |
| wire | gmod_wire_light | a | sources/wiremod_wire/lua/entities/gmod_wire_light.lua:22 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_locator | a | sources/wiremod_wire/lua/entities/gmod_wire_locator.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_materializer | a | sources/wiremod_wire/lua/entities/gmod_wire_materializer.lua:14 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_motor | a | sources/wiremod_wire/lua/entities/gmod_wire_motor.lua:10 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_nailer | a | sources/wiremod_wire/lua/entities/gmod_wire_nailer.lua:14 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_numpad | a | sources/wiremod_wire/lua/entities/gmod_wire_numpad.lua:13 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_oscilloscope | a | sources/wiremod_wire/lua/entities/gmod_wire_oscilloscope.lua:31 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_output | a | sources/wiremod_wire/lua/entities/gmod_wire_output.lua:10 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_painter | a | sources/wiremod_wire/lua/entities/gmod_wire_painter.lua:14 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_pixel | a | sources/wiremod_wire/lua/entities/gmod_wire_pixel.lua:14 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_plug | a | sources/wiremod_wire/lua/entities/gmod_wire_plug.lua:56 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_pod | a | sources/wiremod_wire/lua/entities/gmod_wire_pod.lua:117 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_radio | b | sources/wiremod_wire/lua/entities/gmod_wire_radio.lua:8 | models/props_lab/binderblue.mdl | models/dev/box.vmdl [box] |
| wire | gmod_wire_ranger | a | sources/wiremod_wire/lua/entities/gmod_wire_ranger.lua:19 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_relay | a | sources/wiremod_wire/lua/entities/gmod_wire_relay.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_rt_camera | a | sources/wiremod_wire/lua/entities/gmod_wire_rt_camera.lua:7 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_rt_screen | a | sources/wiremod_wire/lua/entities/gmod_wire_rt_screen.lua:91 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_screen | a | sources/wiremod_wire/lua/entities/gmod_wire_screen.lua:35 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_sensor | b | sources/wiremod_wire/lua/entities/gmod_wire_sensor.lua:8 | models/props_lab/huladoll.mdl | models/dev/box.vmdl [box] |
| wire | gmod_wire_simple_explosive | a | sources/wiremod_wire/lua/entities/gmod_wire_simple_explosive.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_socket | a | sources/wiremod_wire/lua/entities/gmod_wire_socket.lua:79 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_soundemitter | a | sources/wiremod_wire/lua/entities/gmod_wire_soundemitter.lua:20 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_spawner | a | sources/wiremod_wire/lua/entities/gmod_wire_spawner.lua:26 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_spu | a | sources/wiremod_wire/lua/entities/gmod_wire_spu/cl_init.lua:114 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_target_finder | a | sources/wiremod_wire/lua/entities/gmod_wire_target_finder.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_teleporter | a | sources/wiremod_wire/lua/entities/gmod_wire_teleporter.lua:11 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_textentry | a | sources/wiremod_wire/lua/entities/gmod_wire_textentry.lua:88 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_textreceiver | a | sources/wiremod_wire/lua/entities/gmod_wire_textreceiver.lua:28 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_textscreen | a | sources/wiremod_wire/lua/entities/gmod_wire_textscreen.lua:6 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_thruster | a | sources/wiremod_wire/lua/entities/gmod_wire_thruster.lua:35 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_trail | a | sources/wiremod_wire/lua/entities/gmod_wire_trail.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_trigger | a | sources/wiremod_wire/lua/entities/gmod_wire_trigger.lua:34 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_turret | a | sources/wiremod_wire/lua/entities/gmod_wire_turret.lua:13 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_twoway_radio | a | sources/wiremod_wire/lua/entities/gmod_wire_twoway_radio.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_user | a | sources/wiremod_wire/lua/entities/gmod_wire_user.lua:13 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_value | a | sources/wiremod_wire/lua/entities/gmod_wire_value.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_vectorthruster | a | sources/wiremod_wire/lua/entities/gmod_wire_vectorthruster.lua:56 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_vehicle | a | sources/wiremod_wire/lua/entities/gmod_wire_vehicle.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_watersensor | a | sources/wiremod_wire/lua/entities/gmod_wire_watersensor.lua:8 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_waypoint | a | sources/wiremod_wire/lua/entities/gmod_wire_waypoint.lua:29 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_weight | a | sources/wiremod_wire/lua/entities/gmod_wire_weight.lua:9 | Initialize sets no model | models/dev/box.vmdl [box] |
| wire | gmod_wire_wheel | a | sources/wiremod_wire/lua/entities/gmod_wire_wheel.lua:12 | Initialize sets no model | models/dev/box.vmdl [box] |

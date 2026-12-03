# Smoke FAIL rows, classified

Source: the in-editor smoke run of 2026-12-03 01:50-01:59 (`tools/smoke.sh`, /tmp/smoke-{cap,sb,sbep,wire}.txt), 225 FAIL rows. Each row is checked against the Lua in `sources/`. Rechecked in the editor after 542f5e5db and cfe664b84 (12:09-12:40).

Buckets:

- (a) by design: the Lua Initialize sets no model of its own (the stool, gatespawner or parent supplies it, or the class is an abstract base), or the Lua hides the entity.
- (b) the model the Lua names is missing from AssetManifest or is not deployed in the live content addon.
- (c) a real bug: a wrong model or class in the port, an exception, or an engine error.

| bucket | cap | sb | sbep | wire | total |
|---|---|---|---|---|---|
| a | 33 | 61 | 5 | 104 | 203 |
| b | 4 | 0 | 1 | 2 | 7 |
| c | 3 | 12 | 0 | 0 | 15 |
| all | 40 | 73 | 6 | 106 | 225 |

The sb group of the smoke tool also holds the CAP classes that are not in CapCatalog (projectiles, bases), because tools/smoke/classes.cs puts everything that is not cap, sbep or gmod_wire_ there.

## (c) real bugs

- 12 CAP projectiles stood as a box: ScriptedDevices.Stand read models only from CapCatalog.Entries, which leaves out projectiles. Fixed in 542f5e5db. Editor 12:09: all 12 show their own model [ok].
- sg_vehicle_shuttle and sg_vehicle_teltac: the generated spec carried a child prop model. Fixed in 542f5e5db and unit-tested. The running editor still has the old `static readonly CapSpec`, because hot reload keeps static fields, so it shows a box until the editor restarts.
- sg_vehicle_daedalus: model ok, but Box3D asserts `det >= 0.0f` (body.c:1038) on the converted daedalus physics hull. Open: asset or engine side.
- Regression found on the recheck: base_sb_star1/2 threw `bad argument #2 to 'remove'` on every scripted spawn. CapCatalog.ModelOf (542f5e5db) removed its probe device, which runs the Lua ENT:Remove (`table.remove(TrueSun, self:GetPos())`, base_sb_star1/init.lua:107). Fixed in cfe664b84: the probe of a device that is not a CAP device is dropped together with its world. Test ModelOfDoesNotRunTheRemoveOfAClassItOnlyLooksAt; editor: spawns, 0 messages.
- Smoke tool: inspect.cs read only enabled ModelRenderers, so the four roots the Lua hides showed as "[none]". Fixed: the state is now [hidden] and counts as ok. Editor: goauld_iris, stargate_iris, stargate_supergate, stargate_universe all ok.

## (b) models to convert or deploy

In AssetManifest since 1e0b3c6a4 but not in the live content addon:

- `models/props_lab/reciever01b.mdl`: iris_computer.lua:22
- `models/Combine_Helicopter/helicopter_bomb01.mdl`: sbep_base_sprite/init.lua:35
- `models/props_lab/harddrive02.mdl`: sgc_server.lua:63
- `models/props_lab/huladoll.mdl`: gmod_wire_sensor.lua:7
- `models/props_combine/combine_binocular01.mdl`: staff_weapon_glider (console)
- `models/props_c17/pottery03a.mdl`: wraith_harvester, dart_harvester (console)
- `models/player/charple.mdl`: sat_blast_wave.lua:119, gate_nuke.lua:84 (seen on the recheck)
- `models/props_phx/carseat2.mdl`: sg_vehicle_shuttle.lua:259 seats
- `models/props_c17/door01_left.mdl`: sg_vehicle_teltac.lua:453 door
- `models/props_phx/box_amraam.mdl`: drone_launcher (console of the 12:04 rerun)
- `models/props_junk/popcan01a.mdl`: sg_vehicle_f302 in the 12:04 rerun (the editor still holds the pre-542f5e5db static spec, as with shuttle/teltac)

Not in AssetManifest:

- `models/props_lab/tpplug.mdl`: gmod_wire_fx_emitter.lua:93
- `models/props_lab/binderblue.mdl`: gmod_wire_radio (local MODEL; Stand passes it since 542f5e5db)

Not listed: `models/props_wasteland/tram_leverbase01.mdl` is set only by ConvertFromOldLever (gmod_wire_lever.lua:176), never on spawn. 9da1f9672 (the parallel thread's version of this file) listed `models/props_junk/tpplug.mdl`; the Lua path is props_lab. Its deciding lines took the first Initialize of a file, which is the client one in several entities (e.g. cloaking.lua:36; the server one is :112). This version replaces it.

## Rows

| class | group | bucket | deciding Lua | note |
|---|---|---|---|---|
| sg_vehicle_daedalus | cap | c | `RafaelDeJongh_cap/lua/entities/sg_vehicle_daedalus/init.lua:31` | model [ok]; Box3D assert det >= 0 (body.c:1038) from the converted daedalus physics hull: open, asset/engine side |
| sg_vehicle_shuttle | cap | c | `RafaelDeJongh_cap/lua/entities/sg_vehicle_shuttle.lua:39 ENT.Model, set by sg_vehicle_base.lua:61` | spec carried carseat2 (a seat child, shuttle.lua:259); fixed in 542f5e5db (spec = ENT.Model), unit-tested; the running editor still holds the old static spec (hot reload keeps statics), so the box remains until an editor restart |
| sg_vehicle_teltac | cap | c | `RafaelDeJongh_cap/lua/entities/sg_vehicle_teltac.lua:41 ENT.Model, set by sg_vehicle_base.lua:61` | spec carried door01_left (a child door, teltac.lua:453); fixed in 542f5e5db (spec = ENT.Model), unit-tested; the running editor still holds the old static spec, box until an editor restart |
| 302missile | sb | c | `RafaelDeJongh_cap/lua/entities/302missile.lua:118 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| asgard_beam | sb | c | `RafaelDeJongh_cap/lua/entities/asgard_beam.lua:44 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| chair_drone | sb | c | `RafaelDeJongh_cap/lua/entities/chair_drone.lua:52 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| dakara_wave | sb | c | `RafaelDeJongh_cap/lua/entities/dakara_wave.lua:48 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| drone | sb | c | `RafaelDeJongh_cap/lua/entities/drone.lua:46 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| horizon_missile | sb | c | `RafaelDeJongh_cap/lua/entities/horizon_missile.lua:44 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| mini_drone | sb | c | `RafaelDeJongh_cap/lua/entities/mini_drone.lua:19 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| minidrone_key_ent | sb | c | `RafaelDeJongh_cap/lua/entities/minidrone_key_ent.lua:26 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| minidrone_platform | sb | c | `RafaelDeJongh_cap/lua/entities/minidrone_platform.lua:28 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| ori_beam_cannon | sb | c | `RafaelDeJongh_cap/lua/entities/ori_beam_cannon.lua:35 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| sg_adrenaline_thrown | sb | c | `RafaelDeJongh_cap/lua/entities/sg_adrenaline_thrown.lua:12 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| wraiths_grenade | sb | c | `RafaelDeJongh_cap/lua/entities/wraiths_grenade.lua:13 (SetModel in Initialize)` | fixed in 542f5e5db (ScriptedDevices.Stand passed only CapCatalog.Entries models; projectiles and other non-menu classes stood as a box); verified in the editor 12:09, model [ok] |
| iris_computer | cap | b | `RafaelDeJongh_cap/lua/entities/iris_computer.lua:22` | models/props_lab/reciever01b.mdl: in AssetManifest, not deployed (ERROR) |
| sgc_server | cap | b | `RafaelDeJongh_cap/lua/entities/sgc_server.lua:63` | models/props_lab/harddrive02.mdl: in AssetManifest, not deployed |
| staff_weapon_glider | cap | b | `RafaelDeJongh_cap/lua/entities/staff_weapon_glider.lua (console)` | root box by design (stool model); console: models/props_combine/combine_binocular01.mdl in AssetManifest, not deployed |
| wraith_harvester | cap | b | `RafaelDeJongh_cap/lua/entities/wraith_harvester.lua (console)` | root dev sphere by design; console: models/props_c17/pottery03a.mdl in AssetManifest, not deployed |
| sbep_base_sprite | sbep | b | `spacebuild_sbep/lua/entities/sbep_base_sprite/init.lua:35` | models/Combine_Helicopter/helicopter_bomb01.mdl: in AssetManifest, not deployed (ERROR) |
| gmod_wire_fx_emitter | wire | b | `wiremod_wire/lua/entities/gmod_wire_fx_emitter.lua:93` | models/props_lab/tpplug.mdl: NOT in AssetManifest (Stand passes it since 542f5e5db) |
| gmod_wire_sensor | wire | b | `wiremod_wire/lua/entities/gmod_wire_sensor.lua:7,11` | models/props_lab/huladoll.mdl: in AssetManifest, not deployed; Stand did not pass it (c), fixed in 542f5e5db |
| atlantis_light | cap | a | `RafaelDeJongh_cap/lua/entities/atlantis_light.lua:15 Initialize sets no model of its own (stool / parent supplies it)` |  |
| brazier | cap | a | `RafaelDeJongh_cap/lua/entities/brazier.lua:21 Initialize sets no model of its own (stool / parent supplies it)` |  |
| cap_console | cap | a | `RafaelDeJongh_cap/lua/entities/cap_console.lua:23 Initialize sets no model of its own (stool / parent supplies it)` |  |
| cap_doors | cap | a | `RafaelDeJongh_cap/lua/entities/cap_doors.lua:28 Initialize sets no model of its own (stool / parent supplies it)` |  |
| cap_doors_contr | cap | a | `RafaelDeJongh_cap/lua/entities/cap_doors_contr.lua:40 Initialize sets no model of its own (stool / parent supplies it)` |  |
| cap_doors_frame | cap | a | `RafaelDeJongh_cap/lua/entities/cap_doors_frame.lua:53 SetModel on the child door, frame model from the stool` |  |
| cloaking | cap | a | `RafaelDeJongh_cap/lua/entities/cloaking.lua:112 Initialize sets no model of its own (stool / parent supplies it)` |  |
| cloaking_generator | cap | a | `RafaelDeJongh_cap/lua/entities/cloaking_generator.lua:46 Initialize sets no model of its own (stool / parent supplies it)` |  |
| control_panel | cap | a | `RafaelDeJongh_cap/lua/entities/control_panel.lua:178 Initialize sets no model of its own (stool / parent supplies it)` |  |
| dakara_door | cap | a | `RafaelDeJongh_cap/lua/entities/dakara_door.lua:28 Initialize sets no model of its own (stool / parent supplies it)` |  |
| drone_launcher | cap | a | `RafaelDeJongh_cap/lua/entities/drone_launcher.lua:39 Initialize sets no model of its own (stool / parent supplies it)` |  |
| floorchevron | cap | a | `RafaelDeJongh_cap/lua/entities/floorchevron.lua:19 ENT.Models table, picked by the stool / gatespawner` |  |
| gate_nuke | cap | a | `RafaelDeJongh_cap/lua/entities/gate_nuke.lua:84 SetModel on burnt players, not on self` |  |
| gate_nuke_rings | cap | a | `RafaelDeJongh_cap/lua/entities/gate_nuke_rings.lua:23 Initialize sets no model of its own (stool / parent supplies it)` |  |
| goauld_iris | cap | a | `RafaelDeJongh_cap/lua/entities/goauld_iris.lua:39 (SetModel), :45-47 RENDERMODE_TRANSALPHA + alpha 0` | the Lua hides the root; the engine disables its renderer, model and collider stay. "[none]" was a smoke bug (inspect.cs read only enabled renderers), fixed: now [hidden], ok in the editor |
| gravitycontroller | cap | a | `RafaelDeJongh_cap/lua/entities/gravitycontroller.lua:22 SetModel(self.ConTable["sModel"][2]): stool ConTable` |  |
| jamming_device | cap | a | `RafaelDeJongh_cap/lua/entities/jamming_device.lua:27 Initialize sets no model of its own (stool / parent supplies it)` |  |
| kull_disruptor | cap | a | `RafaelDeJongh_cap/lua/entities/kull_disruptor.lua:14 Initialize sets no model of its own (stool / parent supplies it)` |  |
| mobile_dhd | cap | a | `RafaelDeJongh_cap/lua/entities/mobile_dhd.lua:39 Initialize sets no model of its own (stool / parent supplies it)` |  |
| ramp | cap | a | `RafaelDeJongh_cap/lua/entities/ramp.lua:18 Initialize sets no model of its own (stool / parent supplies it)` |  |
| ramp_2 | cap | a | `RafaelDeJongh_cap/lua/entities/ramp_2.lua:18 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sg_turret_daedalus | cap | a | `RafaelDeJongh_cap/lua/entities/sg_turret_daedalus.lua:29 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sgc_monitor | cap | a | `RafaelDeJongh_cap/lua/entities/sgc_monitor/init.lua:11 SetModel commented out (stool)` |  |
| sgu_ramp | cap | a | `RafaelDeJongh_cap/lua/entities/sgu_ramp.lua:25 Initialize sets no model of its own (stool / parent supplies it)` |  |
| shield_identifier | cap | a | `RafaelDeJongh_cap/lua/entities/shield_identifier.lua:23 Initialize sets no model of its own (stool / parent supplies it)` |  |
| ship_hangar_button | cap | a | `RafaelDeJongh_cap/lua/entities/ship_hangar_button.lua:27 Initialize sets no model of its own (stool / parent supplies it)` |  |
| stargate_iris | cap | a | `RafaelDeJongh_cap/lua/entities/stargate_iris/init.lua:34 (model from the stool), :43 SetNoDraw(true)` | the Lua hides the root; the engine disables its renderer, model and collider stay. "[none]" was a smoke bug (inspect.cs read only enabled renderers), fixed: now [hidden], ok in the editor |
| stargate_supergate | cap | a | `RafaelDeJongh_cap/lua/entities/stargate_supergate/init.lua:49` | the Lua hides the root; the engine disables its renderer, model and collider stay. "[none]" was a smoke bug (inspect.cs read only enabled renderers), fixed: now [hidden], ok in the editor |
| stargate_universe | cap | a | `RafaelDeJongh_cap/lua/entities/stargate_universe/init.lua:138 (self.Models.Base)` | the Lua hides the root; the engine disables its renderer, model and collider stay. "[none]" was a smoke bug (inspect.cs read only enabled renderers), fixed: now [hidden], ok in the editor |
| supergate_dhd | cap | a | `RafaelDeJongh_cap/lua/entities/supergate_dhd.lua:43 Initialize sets no model of its own (stool / parent supplies it)` |  |
| tokra_emmiter | cap | a | `RafaelDeJongh_cap/lua/entities/tokra_emmiter.lua:27 Initialize sets no model of its own (stool / parent supplies it)` |  |
| tokra_key | cap | a | `RafaelDeJongh_cap/lua/entities/tokra_key.lua:34 Initialize sets no model of its own (stool / parent supplies it)` |  |
| tollan_disabler | cap | a | `RafaelDeJongh_cap/lua/entities/tollan_disabler.lua:47 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_air_exchanger | sb | a | `spacebuild_spacebuild/lua/entities/base_air_exchanger/init.lua:6 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_climate_control | sb | a | `spacebuild_spacebuild/lua/entities/base_climate_control/init.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_cube_environment | sb | a | `spacebuild_spacebuild/lua/entities/base_cube_environment/init.lua:5 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_gravity_control | sb | a | `spacebuild_spacebuild/lua/entities/base_gravity_control/init.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_rd3_entity | sb | a | `spacebuild_spacebuild/lua/entities/base_rd3_entity/init.lua:6 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_sb_environment | sb | a | `spacebuild_spacebuild/lua/entities/base_sb_environment/init.lua:11 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_sb_planet1 | sb | a | `spacebuild_spacebuild/lua/entities/base_sb_planet1/init.lua:5 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_sb_planet2 | sb | a | `spacebuild_spacebuild/lua/entities/base_sb_planet2/init.lua:5 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_sb_star1 | sb | a | `spacebuild_spacebuild/lua/entities/base_sb_star1/init.lua:5 Initialize sets no model of its own (stool / parent supplies it)` | base_sb_star1/2: spawn threw after 542f5e5db (CapCatalog.ModelOf probe ran the Lua ENT:Remove, table.remove(TrueSun, Vector)); fixed here |
| base_sb_star2 | sb | a | `spacebuild_spacebuild/lua/entities/base_sb_star2/init.lua:5 Initialize sets no model of its own (stool / parent supplies it)` | base_sb_star1/2: spawn threw after 542f5e5db (CapCatalog.ModelOf probe ran the Lua ENT:Remove, table.remove(TrueSun, Vector)); fixed here |
| base_temperature_exchanger | sb | a | `spacebuild_spacebuild/lua/entities/base_temperature_exchanger/init.lua:6 Initialize sets no model of its own (stool / parent supplies it)` |  |
| base_terraformer | sb | a | `spacebuild_spacebuild/lua/entities/base_terraformer/init.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| energy_beam2 | sb | a | `RafaelDeJongh_cap/lua/entities/energy_beam2.lua:19 Initialize sets no model of its own (stool / parent supplies it)` |  |
| energy_laser | sb | a | `RafaelDeJongh_cap/lua/entities/energy_laser.lua:23 Initialize sets no model of its own (stool / parent supplies it)` |  |
| energy_pulse | sb | a | `RafaelDeJongh_cap/lua/entities/energy_pulse.lua:40 Initialize sets no model of its own (stool / parent supplies it)` |  |
| energy_pulse_stun | sb | a | `RafaelDeJongh_cap/lua/entities/energy_pulse_stun.lua:41 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_energy_fusion | sb | a | `spacebuild_spacebuild/lua/entities/generator_energy_fusion/init.lua:20 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_energy_hydro | sb | a | `spacebuild_spacebuild/lua/entities/generator_energy_hydro/init.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_energy_solar | sb | a | `spacebuild_spacebuild/lua/entities/generator_energy_solar/init.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_energy_steam_turbine | sb | a | `spacebuild_spacebuild/lua/entities/generator_energy_steam_turbine/init.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_energy_wind | sb | a | `spacebuild_spacebuild/lua/entities/generator_energy_wind/init.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_gas | sb | a | `spacebuild_spacebuild/lua/entities/generator_gas/init.lua:12 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_gas_o2h_water | sb | a | `spacebuild_spacebuild/lua/entities/generator_gas_o2h_water/init.lua:12 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_gas_steam | sb | a | `spacebuild_spacebuild/lua/entities/generator_gas_steam/init.lua:12 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_liquid_hvywater | sb | a | `spacebuild_spacebuild/lua/entities/generator_liquid_hvywater/init.lua:12 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_liquid_nitrogen | sb | a | `spacebuild_spacebuild/lua/entities/generator_liquid_nitrogen/init.lua:11 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_liquid_water | sb | a | `spacebuild_spacebuild/lua/entities/generator_liquid_water/init.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_liquid_water2 | sb | a | `spacebuild_spacebuild/lua/entities/generator_liquid_water2/init.lua:12 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_ramscoop | sb | a | `spacebuild_spacebuild/lua/entities/generator_ramscoop/init.lua:6 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_recycler_liq_nitrogen | sb | a | `spacebuild_spacebuild/lua/entities/generator_recycler_liq_nitrogen/init.lua:11 Initialize sets no model of its own (stool / parent supplies it)` |  |
| generator_recycler_nitrogen | sb | a | `spacebuild_spacebuild/lua/entities/generator_recycler_nitrogen/init.lua:11 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gyropod_advanced | sb | a | `spacebuild_sbep/lua/entities/gyropod_advanced/init.lua:15 Initialize sets no model of its own (stool / parent supplies it)` |  |
| livable_module | sb | a | `spacebuild_sbep/lua/entities/livable_module/init.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| nature_dev_tree | sb | a | `spacebuild_spacebuild/lua/entities/nature_dev_tree/init.lua:6 (the SetModel at :21 is ENT:SetRate(rate, setmodel), called by the stool)` |  |
| nature_plant | sb | a | `spacebuild_spacebuild/lua/entities/nature_plant/init.lua:5 Initialize sets no model of its own (stool / parent supplies it)` |  |
| other_dispenser | sb | a | `spacebuild_spacebuild/lua/entities/other_dispenser/init.lua:7 Initialize sets no model of its own (stool / parent supplies it)` |  |
| other_lamp | sb | a | `spacebuild_spacebuild/lua/entities/other_lamp/init.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| other_probe | sb | a | `spacebuild_spacebuild/lua/entities/other_probe/init.lua:11 Initialize sets no model of its own (stool / parent supplies it)` |  |
| other_screen | sb | a | `spacebuild_spacebuild/lua/entities/other_screen/init.lua:101 Initialize sets no model of its own (stool / parent supplies it)` |  |
| other_spotlight | sb | a | `spacebuild_spacebuild/lua/entities/other_spotlight/init.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| rd_ent_valve | sb | a | `spacebuild_spacebuild/lua/entities/rd_ent_valve/init.lua:7 Initialize sets no model of its own (stool / parent supplies it)` |  |
| rd_node_valve | sb | a | `spacebuild_spacebuild/lua/entities/rd_node_valve/init.lua:7 Initialize sets no model of its own (stool / parent supplies it)` |  |
| rd_one_way_valve | sb | a | `spacebuild_spacebuild/lua/entities/rd_one_way_valve/init.lua:7 Initialize sets no model of its own (stool / parent supplies it)` |  |
| rd_pump | sb | a | `spacebuild_spacebuild/lua/entities/rd_pump/init.lua:126 Initialize sets no model of its own (stool / parent supplies it)` |  |
| resource_node | sb | a | `spacebuild_spacebuild/lua/entities/resource_node/init.lua:7 Initialize sets no model of its own (stool / parent supplies it)` |  |
| ring_ring | sb | a | `RafaelDeJongh_cap/lua/entities/ring_ring.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sat_blast_wave | sb | a | `RafaelDeJongh_cap/lua/entities/sat_blast_wave.lua:43 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sg_turret_base | sb | a | `RafaelDeJongh_cap/lua/entities/sg_turret_base.lua:31 SetModel(self.BaseModel): abstract base, BaseModel nil` |  |
| sg_turret_part | sb | a | `RafaelDeJongh_cap/lua/entities/sg_turret_part.lua:25 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sg_vehicle_base | sb | a | `RafaelDeJongh_cap/lua/entities/sg_vehicle_base.lua:61 SetModel(self.Model): abstract base, Model nil` |  |
| shield_core_buble | sb | a | `RafaelDeJongh_cap/lua/entities/shield_core_buble/init.lua:55 Initialize sets no model of its own (stool / parent supplies it)` |  |
| staff_stationary_part | sb | a | `RafaelDeJongh_cap/lua/entities/staff_stationary_part.lua:26 Initialize sets no model of its own (stool / parent supplies it)` |  |
| storage_cache | sb | a | `spacebuild_spacebuild/lua/entities/storage_cache/init.lua:7 Initialize sets no model of its own (stool / parent supplies it)` |  |
| storage_energy | sb | a | `spacebuild_spacebuild/lua/entities/storage_energy/init.lua:5 Initialize sets no model of its own (stool / parent supplies it)` |  |
| storage_gas | sb | a | `spacebuild_spacebuild/lua/entities/storage_gas/init.lua:6 Initialize sets no model of its own (stool / parent supplies it)` |  |
| storage_gas_steam | sb | a | `spacebuild_spacebuild/lua/entities/storage_gas_steam/init.lua:6 Initialize sets no model of its own (stool / parent supplies it)` |  |
| storage_hot_liquid_nitrogen | sb | a | `spacebuild_spacebuild/lua/entities/storage_hot_liquid_nitrogen/init.lua:6 Initialize sets no model of its own (stool / parent supplies it)` |  |
| storage_liquid_hvywater | sb | a | `spacebuild_spacebuild/lua/entities/storage_liquid_hvywater/init.lua:6 Initialize sets no model of its own (stool / parent supplies it)` |  |
| storage_liquid_nitrogen | sb | a | `spacebuild_spacebuild/lua/entities/storage_liquid_nitrogen/init.lua:6 Initialize sets no model of its own (stool / parent supplies it)` |  |
| storage_liquid_water | sb | a | `spacebuild_spacebuild/lua/entities/storage_liquid_water/init.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| wireless_gyropod | sb | a | `spacebuild_sbep/lua/entities/wireless_gyropod/init.lua:36 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sbep_base_docking_clamp | sbep | a | `spacebuild_sbep/lua/entities/sbep_base_docking_clamp/init.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sbep_base_door | sbep | a | `spacebuild_sbep/lua/entities/sbep_base_door/init.lua:146 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sbep_base_door_controller | sbep | a | `spacebuild_sbep/lua/entities/sbep_base_door_controller/init.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sbep_elev_housing | sbep | a | `spacebuild_sbep/lua/entities/sbep_elev_housing/init.lua:75 Initialize sets no model of its own (stool / parent supplies it)` |  |
| sbep_elev_system | sbep | a | `spacebuild_sbep/lua/entities/sbep_elev_system/init.lua:26 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_addressbus | wire | a | `wiremod_wire/lua/entities/gmod_wire_addressbus.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_adv_emarker | wire | a | `wiremod_wire/lua/entities/gmod_wire_adv_emarker.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_adv_input | wire | a | `wiremod_wire/lua/entities/gmod_wire_adv_input.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_balloondeployer | wire | a | `wiremod_wire/lua/entities/gmod_wire_balloondeployer.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_buoyancy | wire | a | `wiremod_wire/lua/entities/gmod_wire_buoyancy.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_button | wire | a | `wiremod_wire/lua/entities/gmod_wire_button.lua:61 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_cameracontroller | wire | a | `wiremod_wire/lua/entities/gmod_wire_cameracontroller.lua:368 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_cd_disk | wire | a | `wiremod_wire/lua/entities/gmod_wire_cd_disk.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_cd_lock | wire | a | `wiremod_wire/lua/entities/gmod_wire_cd_lock.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_cd_ray | wire | a | `wiremod_wire/lua/entities/gmod_wire_cd_ray.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_characterlcd | wire | a | `wiremod_wire/lua/entities/gmod_wire_characterlcd/init.lua:23 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_clutch | wire | a | `wiremod_wire/lua/entities/gmod_wire_clutch.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_colorer | wire | a | `wiremod_wire/lua/entities/gmod_wire_colorer.lua:90 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_consolescreen | wire | a | `wiremod_wire/lua/entities/gmod_wire_consolescreen/init.lua:80 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_cpu | wire | a | `wiremod_wire/lua/entities/gmod_wire_cpu.lua:16 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_damage_detector | wire | a | `wiremod_wire/lua/entities/gmod_wire_damage_detector.lua:31 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_data_satellitedish | wire | a | `wiremod_wire/lua/entities/gmod_wire_data_satellitedish.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_data_store | wire | a | `wiremod_wire/lua/entities/gmod_wire_data_store.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_data_transferer | wire | a | `wiremod_wire/lua/entities/gmod_wire_data_transferer.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_dataplug | wire | a | `wiremod_wire/lua/entities/gmod_wire_dataplug.lua:15 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_dataport | wire | a | `wiremod_wire/lua/entities/gmod_wire_dataport.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_datarate | wire | a | `wiremod_wire/lua/entities/gmod_wire_datarate.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_datasocket | wire | a | `wiremod_wire/lua/entities/gmod_wire_datasocket.lua:49 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_detonator | wire | a | `wiremod_wire/lua/entities/gmod_wire_detonator.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_dhdd | wire | a | `wiremod_wire/lua/entities/gmod_wire_dhdd.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_digitalscreen | wire | a | `wiremod_wire/lua/entities/gmod_wire_digitalscreen/init.lua:77 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_dual_input | wire | a | `wiremod_wire/lua/entities/gmod_wire_dual_input.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_dynamic_button | wire | a | `wiremod_wire/lua/entities/gmod_wire_dynamic_button.lua:40 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_egp | wire | a | `wiremod_wire/lua/entities/gmod_wire_egp/init.lua:7 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_egp_emitter | wire | a | `wiremod_wire/lua/entities/gmod_wire_egp_emitter.lua:16 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_egp_hud | wire | a | `wiremod_wire/lua/entities/gmod_wire_egp_hud/init.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_emarker | wire | a | `wiremod_wire/lua/entities/gmod_wire_emarker.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_exit_point | wire | a | `wiremod_wire/lua/entities/gmod_wire_exit_point.lua:7 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_explosive | wire | a | `wiremod_wire/lua/entities/gmod_wire_explosive.lua:11 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_extbus | wire | a | `wiremod_wire/lua/entities/gmod_wire_extbus.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_eyepod | wire | a | `wiremod_wire/lua/entities/gmod_wire_eyepod.lua:56 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_forcer | wire | a | `wiremod_wire/lua/entities/gmod_wire_forcer.lua:17 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_fpga | wire | a | `wiremod_wire/lua/entities/gmod_wire_fpga/init.lua:109 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_freezer | wire | a | `wiremod_wire/lua/entities/gmod_wire_freezer.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_friendslist | wire | a | `wiremod_wire/lua/entities/gmod_wire_friendslist.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_gimbal | wire | a | `wiremod_wire/lua/entities/gmod_wire_gimbal.lua:41 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_gps | wire | a | `wiremod_wire/lua/entities/gmod_wire_gps.lua:24 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_gpu | wire | a | `wiremod_wire/lua/entities/gmod_wire_gpu/init.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_gpulib_controller | wire | a | `wiremod_wire/lua/entities/gmod_wire_gpulib_controller.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_grabber | wire | a | `wiremod_wire/lua/entities/gmod_wire_grabber.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_graphics_tablet | wire | a | `wiremod_wire/lua/entities/gmod_wire_graphics_tablet.lua:85 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_gyroscope | wire | a | `wiremod_wire/lua/entities/gmod_wire_gyroscope.lua:43 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_hdd | wire | a | `wiremod_wire/lua/entities/gmod_wire_hdd.lua:16 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_holoemitter | wire | a | `wiremod_wire/lua/entities/gmod_wire_holoemitter.lua:175 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_hologrid | wire | a | `wiremod_wire/lua/entities/gmod_wire_hologrid.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_hoverball | wire | a | `wiremod_wire/lua/entities/gmod_wire_hoverball.lua:86 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_hudindicator | wire | a | `wiremod_wire/lua/entities/gmod_wire_hudindicator/init.lua:11 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_hydraulic | wire | a | `wiremod_wire/lua/entities/gmod_wire_hydraulic.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_igniter | wire | a | `wiremod_wire/lua/entities/gmod_wire_igniter.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_indicator | wire | a | `wiremod_wire/lua/entities/gmod_wire_indicator.lua:126 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_input | wire | a | `wiremod_wire/lua/entities/gmod_wire_input.lua:15 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_interactiveprop | wire | a | `wiremod_wire/lua/entities/gmod_wire_interactiveprop.lua:406 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_keyboard | wire | a | `wiremod_wire/lua/entities/gmod_wire_keyboard/init.lua:60 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_keypad | wire | a | `wiremod_wire/lua/entities/gmod_wire_keypad.lua:177 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_lamp | wire | a | `wiremod_wire/lua/entities/gmod_wire_lamp.lua:27 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_las_receiver | wire | a | `wiremod_wire/lua/entities/gmod_wire_las_receiver.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_latch | wire | a | `wiremod_wire/lua/entities/gmod_wire_latch.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_lever | wire | a | `wiremod_wire/lua/entities/gmod_wire_lever.lua:83 (the SetModel at :176 is ConvertFromOldLever)` |  |
| gmod_wire_light | wire | a | `wiremod_wire/lua/entities/gmod_wire_light.lua:131 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_locator | wire | a | `wiremod_wire/lua/entities/gmod_wire_locator.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_materializer | wire | a | `wiremod_wire/lua/entities/gmod_wire_materializer.lua:14 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_motor | wire | a | `wiremod_wire/lua/entities/gmod_wire_motor.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_nailer | wire | a | `wiremod_wire/lua/entities/gmod_wire_nailer.lua:14 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_numpad | wire | a | `wiremod_wire/lua/entities/gmod_wire_numpad.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_oscilloscope | wire | a | `wiremod_wire/lua/entities/gmod_wire_oscilloscope.lua:226 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_output | wire | a | `wiremod_wire/lua/entities/gmod_wire_output.lua:10 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_painter | wire | a | `wiremod_wire/lua/entities/gmod_wire_painter.lua:14 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_pixel | wire | a | `wiremod_wire/lua/entities/gmod_wire_pixel.lua:14 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_plug | wire | a | `wiremod_wire/lua/entities/gmod_wire_plug.lua:56 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_pod | wire | a | `wiremod_wire/lua/entities/gmod_wire_pod.lua:117 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_radio | wire | a | `wiremod_wire/lua/entities/gmod_wire_radio.lua:62 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_ranger | wire | a | `wiremod_wire/lua/entities/gmod_wire_ranger.lua:19 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_relay | wire | a | `wiremod_wire/lua/entities/gmod_wire_relay.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_rt_camera | wire | a | `wiremod_wire/lua/entities/gmod_wire_rt_camera.lua:7 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_rt_screen | wire | a | `wiremod_wire/lua/entities/gmod_wire_rt_screen.lua:91 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_screen | wire | a | `wiremod_wire/lua/entities/gmod_wire_screen.lua:131 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_simple_explosive | wire | a | `wiremod_wire/lua/entities/gmod_wire_simple_explosive.lua:11 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_socket | wire | a | `wiremod_wire/lua/entities/gmod_wire_socket.lua:106 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_soundemitter | wire | a | `wiremod_wire/lua/entities/gmod_wire_soundemitter.lua:20 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_spawner | wire | a | `wiremod_wire/lua/entities/gmod_wire_spawner.lua:26 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_spu | wire | a | `wiremod_wire/lua/entities/gmod_wire_spu/init.lua:15 (the SetModel at :43 is on SoundSources)` |  |
| gmod_wire_target_finder | wire | a | `wiremod_wire/lua/entities/gmod_wire_target_finder.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_teleporter | wire | a | `wiremod_wire/lua/entities/gmod_wire_teleporter.lua:11 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_textentry | wire | a | `wiremod_wire/lua/entities/gmod_wire_textentry.lua:88 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_textreceiver | wire | a | `wiremod_wire/lua/entities/gmod_wire_textreceiver.lua:28 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_textscreen | wire | a | `wiremod_wire/lua/entities/gmod_wire_textscreen.lua:217 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_thruster | wire | a | `wiremod_wire/lua/entities/gmod_wire_thruster.lua:71 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_trail | wire | a | `wiremod_wire/lua/entities/gmod_wire_trail.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_trigger | wire | a | `wiremod_wire/lua/entities/gmod_wire_trigger.lua:34 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_turret | wire | a | `wiremod_wire/lua/entities/gmod_wire_turret.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_twoway_radio | wire | a | `wiremod_wire/lua/entities/gmod_wire_twoway_radio.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_user | wire | a | `wiremod_wire/lua/entities/gmod_wire_user.lua:13 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_value | wire | a | `wiremod_wire/lua/entities/gmod_wire_value.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_vectorthruster | wire | a | `wiremod_wire/lua/entities/gmod_wire_vectorthruster.lua:92 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_vehicle | wire | a | `wiremod_wire/lua/entities/gmod_wire_vehicle.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_watersensor | wire | a | `wiremod_wire/lua/entities/gmod_wire_watersensor.lua:8 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_waypoint | wire | a | `wiremod_wire/lua/entities/gmod_wire_waypoint.lua:29 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_weight | wire | a | `wiremod_wire/lua/entities/gmod_wire_weight.lua:9 Initialize sets no model of its own (stool / parent supplies it)` |  |
| gmod_wire_wheel | wire | a | `wiremod_wire/lua/entities/gmod_wire_wheel.lua:12 Initialize sets no model of its own (stool / parent supplies it)` |  |

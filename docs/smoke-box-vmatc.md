# CAP smoke follow-up (2026-12-04)

## Box stand-ins (31 classes, spawned through cap_creator)
cap_creator.lua has no model argument, and most entity Lua files set no model in Initialize: the model comes from the entity's own STOOL (default `model` ClientConVar) or from the entity that creates it. The box is the shim answer for an entity nobody gave a model. Measured by running the class's own stool in the throwaway scene (`tools/smoke-scene.sh <shot> label:stool,...`):

| class | stool | model after the stool spawn | state |
|---|---|---|---|
| atlantis_light | atlantis_light | gmod/models/madman07/wall_decoration/decoration1.vmdl | ok |
| brazier | braziers | gmod/models/boba_fett/props/brazier.vmdl | ok |
| cap_console | cappanel | models/MarkJaw/ancient_console/console.mdl | MODEL MISSING IN PIPELINE (SetModel: no converted model) |
| cloaking_generator | stargate_cloaking | gmod/models/props_c17/clock01.vmdl | ok |
| control_panel | controlpanel | gmod/models/madman07/ring_panel/goauld_panel.vmdl | ok |
| mobile_dhd | stargate_dhd | gmod/models/props_c17/clock01.vmdl | ok (stool default) |
| supergate_dhd | supergate_dhd | - | stool needs a supergate target, not run (CAP thread file) |
| cap_doors_contr | capdoors_contr | gmod/models/iziraider/destinybutton/destinybutton.vmdl | ok |
| cap_doors_frame | capdoors | gmod/models/cryptalchemy_models/destiny/bridge_door/bridge_door_frame.vmdl | ok |
| drone_launcher | drones | gmod/models/props_trainstation/trashcan_indoor001b.vmdl | ok (stool default) |
| floorchevron | floorchevron | models/the_sniper_9/universe/stargate/floorchevron.mdl exists in content | stool needs a stargate_universe target, not run |
| gravitycontroller | gravitycontroller | gmod/models/props_c17/utilityconducter001.vmdl | ok |
| jamming_device | jamming | gmod/models/micropro/shield_gen.vmdl | ok |
| ramp | non_anim_ramps | gmod/models/iziraider/ramp1/ramp1.vmdl | ok |
| sgc_monitor | sgc_screen | gmod/models/props_lab/monitor01a.vmdl | ok |
| shield_identifier | stargate_shield_identifier | gmod/models/props_lab/reciever01b.vmdl | ok |
| tokra_key | tokra_shield_key | gmod/models/madman07/tokra_shield/controller.vmdl | ok |
| tokra_emmiter | tokra_shield_emmiter | gmod/models/madman07/tokra_shield/generator.vmdl | ok |
| tollan_disabler | tollan_disabler | gmod/models/iziraider/disabler/disabler.vmdl | ok |
| wraith_harvester | wraith_harvester | gmod/models/props_c17/lampshade001a.vmdl | ok (CAP thread file) |
| ramp_2, sgu_ramp | ring_ramps / anim_ramps | ramps via their stools resolve (spawn_ring.vmdl, 2010_ramp.vmdl); the sgu_ramp models (boba_fett/ramps/sgu_ramp/*.vmdl, markjaw/sgu_ramp.vmdl) exist in content | stool path of these two classes not run separately |
| cloaking, sg_turret_daedalus, dakara_door, staff_weapon_glider, ship_hangar_button, kull_disruptor, dart_harvester, tokra_shield, cap_doors | none | Lua sets no model (created and modelled by another entity: vehicle, hangar, shield core, door opener) | by design, not run standalone; kull_disruptor, sg_turret_daedalus, wraith_harvester, atlantis_light are CAP-thread files |

No C# needed changing for the model question: every class that has a stool resolves the Lua model through it. Open: cap_console model (`models/MarkJaw/ancient_console/console.mdl`) is not converted.

## Missing vmat_c (42 unique)
Full list: `/tmp/capsmoke/missing_vmat_c.txt` (copied below). Measured: every one of the 42 has the `.vmat` in the content addon (the pipeline wrote them, incl. skin-family targets like light_on), and every one has its `.vmt` in `sources/RafaelDeJongh_cap_resources/materials`. What is missing is the compiled `.vmat_c`. The editor does NOT compile them on demand (measured 2026-12-04 21:04: Material.Load of stairs_act, apple_core/light_on, markjaw/body_off logged ERROR_FILEOPEN for the vmat_c, asset IsCompiled=False, no file written). `Editor.AssetSystem.FindByPath(p).Compile(true)` (build/kqpt/recompile.cs) compiled all 42 at 21:05 (42/42 on disk, re-probe IsCompiled=True, 0 not-found lines). A run over the other 337 uncompiled gmod vmats stopped at 21:06:48 because drive F: was full (0 bytes free), leaving 51 zero-byte .vmat_c. Those need a recompile once there is space. tools/assets/build.py (convert_vmt + the skinN material groups) is what converts them; nothing to convert again.

```
gmod/materials/assassin21/apple_core/light_on.vmat_c
gmod/materials/cebt/sgt_chev_indicato2.vmat_c
gmod/materials/iziraider/capbuild/hangar/screen_dart.vmat_c
gmod/materials/iziraider/capbuild/hangar/screen_glider.vmat_c
gmod/materials/iziraider/capbuild/hangar/screen_jumper.vmat_c
gmod/materials/iziraider/capbuild/hangar/screen_needle.vmat_c
gmod/materials/iziraider/destiny_dhd/dhd_on.vmat_c
gmod/materials/iziraider/destiny_dhd/rt_camera.vmat_c
gmod/materials/markjaw/2010/stairs_act.vmat_c
gmod/materials/markjaw/2010/stairs_in.vmat_c
gmod/materials/markjaw/2010/stairs_out.vmat_c
gmod/materials/markjaw/body_off.vmat_c
gmod/materials/markjaw/drone_chair/chair_base_ac_on.vmat_c
gmod/materials/markjaw/drone_chair/chair_base_ac_red.vmat_c
gmod/materials/markjaw/drone_chair/chair_base_blue_off.vmat_c
gmod/materials/markjaw/drone_chair/chair_base_blue_on.vmat_c
gmod/materials/markjaw/drone_chair/chair_base_blue_red.vmat_c
gmod/materials/markjaw/drone_chair/chair_on.vmat_c
gmod/materials/markjaw/mark2/core_on.vmat_c
gmod/materials/markjaw/mark2/core_over.vmat_c
gmod/materials/markjaw/mark2/screen_on.vmat_c
gmod/materials/markjaw/mark2/screen_over.vmat_c
gmod/materials/markjaw/mcd/mcd_atl.vmat_c
gmod/materials/markjaw/mcd/mcd_on_atl.vmat_c
gmod/materials/markjaw/mcd/mcd_on.vmat_c
gmod/materials/micropro/zpmslot/zpm_slot_buttons_off.vmat_c
gmod/materials/micropro/zpmslot/zpm_slot_off.vmat_c
gmod/materials/models/pg_props/pg_stargate/pg_asuran_hub_off.vmat_c
gmod/materials/models/pg_props/pg_zpm/pg_lights_off.vmat_c
gmod/materials/models/pg_props/pg_zpm/zpm_on.vmat_c
gmod/materials/models/pg_props/pg_zpm/zpm_tampered_on.vmat_c
gmod/materials/models/pg_props/pg_zpm/zpm_tampered.vmat_c
gmod/materials/zsdaniel/atlantis_console/buttons_on.vmat_c
gmod/materials/zsdaniel/atlantis_console/lights_on.vmat_c
gmod/materials/zsdaniel/icarus_ramp/light_on.vmat_c
gmod/materials/zsdaniel/ori-ringpanel/buttons_1.vmat_c
gmod/materials/zsdaniel/ori-ringpanel/buttons_2.vmat_c
gmod/materials/zsdaniel/ori-ringpanel/buttons_3.vmat_c
gmod/materials/zsdaniel/ori-ringpanel/buttons_4.vmat_c
gmod/materials/zsdaniel/ori-ringpanel/buttons_5.vmat_c
gmod/materials/zsdaniel/ori-ringpanel/buttons_crystal.vmat_c
gmod/materials/zsdaniel/ori-ringpanel/buttons_on.vmat_c
```

## cap_console

`models/MarkJaw/ancient_console/console.mdl` (cappanel.lua default convar) does not exist in RafaelDeJongh/cap_resources: not at HEAD, and no commit ever touched models/markjaw/ancient_console (GitHub API, 2026-12-04). In GMod the default spawns an error model until a model from the ConsoleModels list is picked. The port keeps the default 1:1 (Cappanel.cs, CapToolTests). In-editor smoke: default gives an error model, `models/MarkJaw/atlantis_console/console.mdl` and `models/ZsDaniel/atlantis_console/console.mdl` both resolve (gmod/models/.../console.vmdl). There is nothing to convert. The markjaw console also needs gmod/materials/markjaw/atlantis_console/on.vmat_c, which is not compiled yet.

# sb_caexian: what the map uses and how it could come to S&box

Analysis of `sb_caexian.vmf` (Hammer mapversion 332) and `sb_caexian.vmx` (autosave, mapversion 331), both Hammer editorversion 400 build 8506, received 2026-12-03. Everything below was counted from the files by the scripts in `tools/maps/`. Nothing here was imported or tested in S&box.

## Method and sources

- `tools/maps/vmf.py <vmf> <out.json>` parses the KeyValues tree. Objects hidden in Hammer (`hidden{}` blocks, top level and inside entities) are lifted into their parent and counted.
- The shipped map is workshop item 2027610249 (`sb_caexian.gma`, `maps/sb_caexian.bsp`, VBSP v20). `tools/maps/bsppak.py` reads its entity lump, static prop dictionary, texture string table and pakfile.
- Asset lookup (`tools/maps/inventory.py`) checks each model `.mdl` and material `.vmt` against:
  - GMod and HL2 VPKs (`vpkindex.py`; 83,232 entries from garrysmod, fallbacks, content_hl2, content_cstrike, hl2_misc, hl2_textures and ep2_pak).
  - Every installed workshop GMA (`gmaindex.py`; 61,837 entries) and the legacy LZMA `.bin` cache (`binindex.py`; 26,965 entries, 2 of 94 files unreadable: 228565540, 444403353).
  - `sources/RafaelDeJongh_cap_resources`, the extracted GMAs in `gma-src`, and the BSP pakfile.
- "manifest" means `src/Wire.Core/Menu/AssetManifest.cs` maps the GMod path to an S&box asset. "deployed" means the compiled `_c` file exists in the live content addon.
- 2026-12-04: the 92 models of the caexian gma (e.g. `caex_models/sb_caexian/cold`, `habitable`, `habitable_sky`) and `props_lab/freightelevatorbutton` were deployed since this was counted. The "deployed" column below predates that.
- Port status per class comes from a grep of `src/` and `sbox/Code/` for the quoted class name. That is a name search. It finds code that uses the class, not a working implementation.

## VMF vs VMX vs BSP

- The vmf and vmx have the same entity classes and counts. The vmx has 19 more entity solids: METALHULL003A +27 and METALHULL010B +94 sides, NODRAW -5. The vmf is the newer file and is used for everything below.
- The BSP entity lump has 655 entities. That is exactly the vmf's entities minus the classes vbsp strips (env_cubemap 33, func_detail 179, func_viscluster 525, info_overlay 1, prop_static 576).
- The BSP model set equals the vmf's: 114 models, made of 34 entity models plus 80 static-prop dictionary entries.
- The BSP pakfile has 501 files. The largest groups are materials/maps 212, models/props_foliage 106, materials/micropro 38, models/caex_models 18.
- The cordon is inactive.

## Size

- worldspawn: message "Space Build Map for Caex Spacebuild", skyname `caexian_skybox_`, detailmaterial `detail/detailsprites`.
- 1,286 world solids with 7,730 sides, of which 559 are displacements.
- 1,968 entities (511 of them hidden func_viscluster) with 3,406 brush solids between them.
- 104 I/O outputs on 27 entities.
  - Outputs: OnPressed 21, OnTrigger 12, OnClose 11, OnStartTouchAll 10, OnEndTouchAll 10, OnIn 8, OnOut 8, OnOpen 7, others fewer.
  - Inputs: Open 26, Close 20, Lock 11, Unlock 11, Enable 9, Disable 9, PlaySound 5, StopSound 4, others fewer.
  - caex_trigger has 2 outputs with an empty name.

## Entity classes (46)

| class | count | brush | port status |
|---|---:|---|---|
| prop_static | 576 |  | compile-time: vbsp moves it into the static prop lump; no port code |
| func_viscluster | 525 | yes | compile-time vis helper (14 visible + 511 hidden in Hammer); irrelevant to S&box |
| light | 290 |  | no map-entity code (the string only matches the Wire light tool) |
| func_detail | 179 | yes | compile-time: merged into world geometry; the port only creates one inside RingBaseInit (CAP Lua), not from a map |
| prop_dynamic_override | 64 |  | created by CAP Lua through the shim (StargateAtlantisInit and others); no map loader |
| env_fire | 40 |  | created by CAP Lua through the shim (Brazier, GoauldRamp); no map loader |
| env_cubemap | 33 |  | compile-time: baked into the BSP; S&box uses its own envmap probes |
| func_brush | 28 | yes | created by CAP Lua (RingBaseInit) only; no map loader |
| func_rotating | 28 | yes | created by CAP Lua (AtlantisTransporterInit, GateClient) only; no map loader |
| infodecal | 24 |  | no code mentions the class; no map loader |
| ambient_generic | 20 |  | no code mentions the class; no map loader |
| prop_physics_multiplayer | 14 |  | no code mentions the class; no map loader |
| func_button | 13 | yes | no code mentions the class; no map loader |
| func_door | 13 | yes | created by CAP Lua (rings, transporter) only; no map loader |
| func_door_rotating | 12 | yes | created by CAP Lua (rings, transporter) only; no map loader |
| info_target | 11 |  | created by CAP Lua (EnergyBeam, GateOverloader) only; no map loader |
| func_movelinear | 9 | yes | created by CAP Lua (rings, transporter) only; no map loader |
| keyframe_rope | 8 |  | no code mentions the class; no map loader |
| light_spot | 7 |  | no code mentions the class; no map loader |
| info_ladder_dismount | 6 |  | no code mentions the class; no map loader |
| trigger_multiple | 6 | yes | no code mentions the class; no map loader |
| func_occluder | 5 | yes | no code mentions the class; no map loader |
| caex_trigger | 4 | yes | no Lua anywhere in sources; the [Caex] gamemode's own class |
| logic_case | 4 |  | READ by Spacebuild.cs:379 (planet setup) and DakaraWave; nothing creates map logic_case and SboxEntity.GetKeyValues() returns empty (SboxEntity.cs:258) |
| move_rope | 4 |  | no code mentions the class; no map loader |
| sb_environment | 4 | yes | no Lua anywhere in sources; the [Caex] gamemode's own class. Spacebuild.lua only lists the name in MapEntities (physgun/cleanup protection) |
| trigger_hurt | 4 | yes | no code mentions the class; no map loader |
| trigger_physics_trap | 4 | yes | no code mentions the class; no map loader |
| env_smokestack | 3 |  | no code mentions the class; no map loader |
| env_steam | 3 |  | no code mentions the class; no map loader |
| info_player_start | 3 |  | read by CAP FindGates (ents.FindByClass); no map loader creates it |
| prop_dynamic | 3 |  | created by CAP Lua through the shim (DhdBaseInit, EventHorizonInit); no map loader |
| func_precipitation | 2 | yes | ported 1:1: effects.cpp CPrecipitation (server) and c_effects.cpp CClient_Precipitation, ash and snowfall (src/Wire.Core/Source/CEffects.cs); GAPs in its header |
| info_particle_system | 2 |  | created by CAP Lua (StargateAsuran) only; no map loader |
| info_teleport_destination | 2 |  | no code mentions the class; no map loader |
| logic_auto | 2 |  | no code mentions the class; no map loader |
| logic_relay | 2 |  | only a test mentions the name; no map loader |
| point_tesla | 2 |  | only a comment in LifeSupport.cs; no map loader |
| trigger_teleport | 2 | yes | no code mentions the class; no map loader |
| env_sun | 1 |  | READ by Spacebuild.cs:283 (Register_Sun); nothing creates a map env_sun |
| func_areaportalwindow | 1 | yes | no code mentions the class; no map loader |
| func_useableladder | 1 |  | no code mentions the class; no map loader |
| info_overlay | 1 |  | compile-time: baked into the BSP; no port code |
| light_environment | 1 |  | no code mentions the class; no map loader |
| point_spotlight | 1 |  | no code mentions the class; no map loader |
| water_lod_control | 1 |  | no code mentions the class; no map loader |

Update 2026-12-03: `MapLoader` (sbox/Code/Game/MapLoader.cs) now stands the lump's entities, see "Status" at the end. There is still no entity I/O system in the port. Every engine class above that the port mentions is either created by translated CAP or SB Lua through the shim, or looked up by it.

## Spacebuild, CAP, SBEP and Wire dependencies

### Spacebuild

The map works through the SB3 gamemode code, not through SB entities.

- **4 logic_case** with Case01 `planet2`. These are read by `caf/addons/server/spacebuild.lua`, which runs `ents.Create("base_sb_planet2")` and then `CreateEnvironment`. The mapping is:
  - radius Case02, gravity Case03, atmosphere Case04, pressure Case05
  - stemperature Case06, ltemperature Case07, flags Case08
  - o2 Case09, co2 Case10, n Case11, h Case12, name Case13
  - COLORID Case15, BloomID Case16

| targetname | name | radius | gravity | atmosphere | pressure | stemp | ltemp | flags | o2 | co2 | n | h |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| amoria_env | Amoria | 4096 | 1 | 1 | 1 | 288 | 288 | 0 | 70 | 0 | 15 | 15 |
| domito_env | Domito | 4098 | 1 | 1 | 1 | 288 | 288 | 0 | 70 | 0 | 15 | 15 |
| izone_env | Izone | 3072 | .6 | 1 | .5 | 37 | 73 | 1 | 0 | 0 | 30 | 70 |
| gion_env | Gion 6 | 2048 | .6 | 1 | .5 | 500 | 1000 | 0 | 0 | 0 | 100 | 0 |

  - Case14 is "Gion 6" on one of them. Case15 is empty on all four. Case16 is "0" on two.
  - The port's `Spacebuild.cs` translates this loop and its `ents.FindByClass("logic_case")` call (line 379). In S&box nothing creates map logic_case entities, and `SboxEntity.GetKeyValues()` returns an empty list (sbox/Code/Game/SboxEntity.cs:258). **The planets would not exist until a map loader creates these entities with their keyvalues.** (Done 2026-12-03 by MapLoader + MapEntities.GetKeyValues, see "Status".)
- **1 env_sun** (`caexian_sun`, angles 0 315 0, pitch -35, material `sprites/light_glow02_add_noz`). Register_Sun reads it at Spacebuild.cs:283. It has the same gap.
- **4 sb_environment** (Skyrox's Hideaway EnvID 7, one unnamed EnvID 2, Station Theta 107 EnvID 1, Asuran City-Ship EnvID 3) and **4 caex_trigger** (sky_door_trig, h_sky_force, skyrox_hideaway, gion_6_trigger). All their brushes are `tools/toolstrigger`.
  - No Lua for either class exists in any source we have. They belong to the [Caex] gamemode.
  - With the SB3 we port, they do not spawn even in GMod, so those four habitats are not environments there either.
  - Porting them needs the Caex code, which we do not have.
- Spacebuild models used as plain props: `ce_ls3additional/asteroids` 200/250/400/500, all deployed.

### CAP

- No CAP entity class is placed in the map. CAP models appear only as props (prop_static / prop_dynamic_override):
  - goauld_brazier, jaffa_brazier, quantum_mirror, horizon, jumper, a supergate segment
  - madman07 decoration1
  - markjaw atlantis_console, dhd_open, mcd
  - universegate and universechevrons
  - zsdaniel console and ramp
- All of these are in AssetManifest and deployed. They are static props. Nothing dials, and no CAP Lua runs for them.
- The CAP materials used on brushes:
  - `boba_fett/textures/atlantis/*` and other CAP texture paths come from cap_resources (see the material table).
  - `dm_stargate/atlantis3` (30 faces) and `dm_stargate/sga_floor2b` (8 faces) were found nowhere, and they are not in the BSP texture table either.

### SBEP and Wire

- None. No SBEP or Wire class or model is used.
- Slyfo props from workshop items are used (barrel_unrefined, refinery_large, refinery_small) and are deployed.

## Models (114)

- 22 are in AssetManifest, 21 of them deployed. `props_lab/freightelevatorbutton` is mapped but not deployed.
- 92 are not in the manifest. They come from:
  - HL2 / EP2 (hl2_misc, ep2_pak), CS:S (content_cstrike) or garrysmod.vpk.
  - Only the map's own pakfile for 21 models: caex_models, bynari, micropro ancient_screen, props/balcony_rail and walkway_rails, props_farm/shovel01, much of props_foliage.
- Every model was found in some source.


| model | uses | S&box path in AssetManifest | deployed | found in |
|---|---:|---|---|---|
| models/boba_fett/props/goauld_brazier.mdl | 20 | gmod/models/boba_fett/props/goauld_brazier.vmdl | yes | cap_resources, workshop 180210973, workshop cache |
| models/boba_fett/props/jaffa_brazier.mdl | 3 | gmod/models/boba_fett/props/jaffa_brazier.vmdl | yes | cap_resources, workshop 180210973, workshop cache |
| models/bynari/dusty.mdl | 1 | - | no | map BSP pakfile, workshop 104585425, workshop 215884660, workshop cache |
| models/bynari/toxic.mdl | 1 | - | no | map BSP pakfile, workshop 104585425, workshop 215884660, workshop cache |
| models/caex_models/sb_caexian/cold.mdl | 1 | - | no | map BSP pakfile |
| models/caex_models/sb_caexian/habitable.mdl | 1 | - | no | map BSP pakfile |
| models/caex_models/sb_caexian/habitable_sky.mdl | 1 | - | no | map BSP pakfile |
| models/ce_ls3additional/asteroids/asteroid_200.mdl | 1 | gmod/models/ce_ls3additional/asteroids/asteroid_200.vmdl | yes | gma-src/spacebuild3, workshop 174499158, workshop 693838486, workshop 822566180, workshop cache |
| models/ce_ls3additional/asteroids/asteroid_250.mdl | 1 | gmod/models/ce_ls3additional/asteroids/asteroid_250.vmdl | yes | gma-src/spacebuild3, workshop 174499158, workshop 693838486, workshop 822566180, workshop cache |
| models/ce_ls3additional/asteroids/asteroid_400.mdl | 1 | gmod/models/ce_ls3additional/asteroids/asteroid_400.vmdl | yes | gma-src/spacebuild3, workshop 174499158, workshop 693838486, workshop 822566180, workshop cache |
| models/ce_ls3additional/asteroids/asteroid_500.mdl | 1 | gmod/models/ce_ls3additional/asteroids/asteroid_500.vmdl | yes | gma-src/spacebuild3, workshop 174499158, workshop 693838486, workshop 822566180, workshop cache |
| models/combine_room/combine_wire001.mdl | 2 | - | no | hl2_misc.vpk |
| models/combine_room/combine_wire002.mdl | 3 | - | no | hl2_misc.vpk |
| models/iziraider/artifacts/quantum_mirror.mdl | 1 | gmod/models/iziraider/artifacts/quantum_mirror.vmdl | yes | cap_resources, workshop 180210973, workshop cache |
| models/iziraider/horizon/horizon.mdl | 1 | gmod/models/iziraider/horizon/horizon.vmdl | yes | cap_resources, workshop 180232188, workshop cache |
| models/iziraider/jumper/jumper.mdl | 1 | gmod/models/iziraider/jumper/jumper.vmdl | yes | cap_resources, workshop 180230992, workshop cache |
| models/iziraider/supergate/segment.mdl | 1 | gmod/models/iziraider/supergate/segment.vmdl | yes | cap_resources, workshop 180227098, workshop cache |
| models/madman07/wall_decoration/decoration1.mdl | 8 | gmod/models/madman07/wall_decoration/decoration1.vmdl | yes | cap_resources, workshop 180210973, workshop cache |
| models/markjaw/atlantis_console/console.mdl | 1 | gmod/models/markjaw/atlantis_console/console.vmdl | yes | cap_resources, workshop 180088121, workshop cache |
| models/markjaw/dhd_new/dhd_open.mdl | 1 | gmod/models/markjaw/dhd_new/dhd_open.vmdl | yes | cap_resources, workshop 180094475, workshop cache |
| models/markjaw/mcd/mcd.mdl | 2 | gmod/models/markjaw/mcd/mcd.vmdl | yes | cap_resources, workshop 180095783, workshop cache |
| models/maxofs2d/companion_doll.mdl | 1 | - | no | garrysmod.vpk |
| models/maxofs2d/logo_gmod_b.mdl | 1 | - | no | garrysmod.vpk |
| models/micropro/ancientscreen/ancient_screen.mdl | 1 | - | no | map BSP pakfile |
| models/micropro/ancientscreen/ancient_screen_wall.mdl | 1 | - | no | map BSP pakfile |
| models/props/balcony_rail.mdl | 1 | - | no | map BSP pakfile |
| models/props/cs_office/snowman_arm.mdl | 2 | - | no | content_cstrike.vpk |
| models/props/cs_office/snowman_body.mdl | 1 | - | no | content_cstrike.vpk |
| models/props/cs_office/snowman_eye1.mdl | 3 | - | no | content_cstrike.vpk |
| models/props/cs_office/snowman_face.mdl | 1 | - | no | content_cstrike.vpk |
| models/props/cs_office/snowman_hat.mdl | 1 | - | no | content_cstrike.vpk |
| models/props/walkway_rails.mdl | 1 | - | no | map BSP pakfile |
| models/props_c17/gravestone003a.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_c17/handrail04_cap.mdl | 10 | - | no | hl2_misc.vpk |
| models/props_c17/handrail04_corner.mdl | 4 | - | no | hl2_misc.vpk |
| models/props_c17/handrail04_long.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_c17/handrail04_medium.mdl | 3 | - | no | hl2_misc.vpk |
| models/props_c17/handrail04_short.mdl | 4 | - | no | hl2_misc.vpk |
| models/props_c17/light_decklight01_on.mdl | 6 | - | no | hl2_misc.vpk |
| models/props_c17/light_industrialbell02_on.mdl | 4 | - | no | content_cstrike.vpk |
| models/props_c17/metalladder002.mdl | 4 | - | no | hl2_misc.vpk |
| models/props_c17/oildrum001.mdl | 11 | - | no | hl2_misc.vpk |
| models/props_c17/pushbroom.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_canal/rock_riverbed01a.mdl | 3 | - | no | hl2_misc.vpk |
| models/props_canal/rock_riverbed01b.mdl | 6 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_canal/rock_riverbed01c.mdl | 7 | - | no | hl2_misc.vpk |
| models/props_canal/rock_riverbed01d.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_combine/breenlight.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_combine/combine_fence01a.mdl | 5 | - | no | hl2_misc.vpk |
| models/props_combine/combine_fence01b.mdl | 5 | - | no | hl2_misc.vpk |
| models/props_combine/combine_intmonitor003.mdl | 6 | - | no | garrysmod.vpk, hl2_misc.vpk |
| models/props_combine/masterinterface.mdl | 2 | - | no | hl2_misc.vpk |
| models/props_farm/shovel01.mdl | 1 | - | no | map BSP pakfile |
| models/props_foliage/ah_ash_tree_cluster1.mdl | 1 | - | no | map BSP pakfile |
| models/props_foliage/ah_ash_tree_small001.mdl | 2 | - | no | map BSP pakfile |
| models/props_foliage/ah_fern_single001.mdl | 8 | - | no | map BSP pakfile |
| models/props_foliage/ah_grass_128x64_001.mdl | 1 | - | no | map BSP pakfile |
| models/props_foliage/ah_grass_512x512_001.mdl | 13 | - | no | map BSP pakfile |
| models/props_foliage/ah_hedge_2048_tall_mix.mdl | 2 | - | no | map BSP pakfile |
| models/props_foliage/cattails.mdl | 8 | - | no | hl2_misc.vpk, workshop 489460336 |
| models/props_foliage/driftwood_clump_03a.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_foliage/ivy_01.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_foliage/low_bush01.mdl | 1 | - | no | map BSP pakfile |
| models/props_foliage/oak_tree01.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_foliage/r_shrub1.mdl | 14 | - | no | map BSP pakfile |
| models/props_foliage/r_shrub2.mdl | 1 | - | no | map BSP pakfile |
| models/props_foliage/r_smallbush1.mdl | 5 | - | no | map BSP pakfile |
| models/props_foliage/rd_bush04.mdl | 1 | - | no | map BSP pakfile |
| models/props_foliage/rd_tree01a.mdl | 1 | - | no | map BSP pakfile |
| models/props_foliage/shrub_01a.mdl | 57 | - | no | hl2_misc.vpk, map BSP pakfile |
| models/props_foliage/tree_cliff_01a.mdl | 2 | - | no | hl2_misc.vpk, map BSP pakfile |
| models/props_foliage/tree_deciduous_01a.mdl | 2 | - | no | ep2_pak.vpk, hl2_misc.vpk, map BSP pakfile |
| models/props_foliage/tree_deciduous_02a.mdl | 4 | - | no | ep2_pak.vpk, hl2_misc.vpk, map BSP pakfile |
| models/props_foliage/tree_deciduous_03a.mdl | 2 | - | no | hl2_misc.vpk, map BSP pakfile |
| models/props_foliage/tree_deciduous_03b.mdl | 1 | - | no | hl2_misc.vpk, map BSP pakfile |
| models/props_foliage/waterlily01.mdl | 6 | - | no | map BSP pakfile |
| models/props_junk/metalbucket01a.mdl | 2 | - | no | hl2_misc.vpk |
| models/props_lab/freightelevatorbutton.mdl | 1 | gmod/models/props_lab/freightelevatorbutton.vmdl | no | gma-src/hl2extra, hl2_misc.vpk |
| models/props_lab/generatortube.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_lab/lab_flourescentlight001a.mdl | 28 | - | no | hl2_misc.vpk |
| models/props_lab/powerbox02b.mdl | 2 | - | no | hl2_misc.vpk, workshop 489460336 |
| models/props_wasteland/light_spotlight02_lamp.mdl | 6 | - | no | hl2_misc.vpk, workshop 489460336 |
| models/props_wasteland/prison_cagedlight001a.mdl | 22 | - | no | hl2_misc.vpk, workshop 489460336 |
| models/props_wasteland/rockcliff01b.mdl | 21 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockcliff01c.mdl | 28 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockcliff01e.mdl | 28 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockcliff01f.mdl | 37 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockcliff01g.mdl | 4 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockcliff01j.mdl | 35 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockcliff01k.mdl | 9 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockcliff05a.mdl | 3 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockcliff06d.mdl | 10 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockcliff06i.mdl | 22 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockcliff07b.mdl | 36 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockcliff_cluster01a.mdl | 2 | - | no | content_cstrike.vpk |
| models/props_wasteland/rockcliff_cluster01b.mdl | 11 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockcliff_cluster02b.mdl | 6 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockcliff_cluster02c.mdl | 1 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockcliff_cluster03a.mdl | 1 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockcliff_cluster03b.mdl | 2 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockcliff_cluster03c.mdl | 2 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockgranite01a.mdl | 3 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockgranite01b.mdl | 6 | - | no | ep2_pak.vpk, hl2_misc.vpk |
| models/props_wasteland/rockgranite01c.mdl | 3 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockgranite03b.mdl | 11 | - | no | hl2_misc.vpk |
| models/props_wasteland/rockgranite04b.mdl | 14 | - | no | hl2_misc.vpk |
| models/slyfo/barrel_unrefined.mdl | 3 | gmod/models/slyfo/barrel_unrefined.vmdl | yes | workshop 822566180, workshop cache |
| models/slyfo/refinery_large.mdl | 1 | gmod/models/slyfo/refinery_large.vmdl | yes | workshop 822566180, workshop cache |
| models/slyfo/refinery_small.mdl | 1 | gmod/models/slyfo/refinery_small.vmdl | yes | workshop 822566180, workshop cache |
| models/the_sniper_9/universe/stargate/universechevrons.mdl | 1 | gmod/models/the_sniper_9/universe/stargate/universechevrons.vmdl | yes | cap_resources, workshop 180228917, workshop cache |
| models/the_sniper_9/universe/stargate/universegate.mdl | 1 | gmod/models/the_sniper_9/universe/stargate/universegate.vmdl | yes | cap_resources, workshop 180228917, workshop cache |
| models/weapons/w_spade.mdl | 1 | - | no | garrysmod.vpk |
| models/zsdaniel/atlantis_console/console.mdl | 3 | gmod/models/zsdaniel/atlantis_console/console.vmdl | yes | cap_resources, workshop 180088121, workshop cache |
| models/zsdaniel/ramp/ramp.mdl | 1 | gmod/models/zsdaniel/ramp/ramp.vmdl | yes | cap_resources, workshop 180212109, workshop cache |


## Materials (197)

- Counted: 29304 uses, made of 178 brush materials, entity keys (decals, overlay, ropes, sprites, smokestack), the 6 skybox faces and the detail sprite material.
- 7 are deployed in S&box form.
- 63 exist only in the map's pakfile, mostly cubemap-patched `maps/sb_caexian/...` copies, plus micropro, egypt, nature and the skybox.
- 5 were counted as found in no source. Correction 2026-12-03: `/red` and `/rubber` are `materials/red.vmt` and `materials/rubber.vmt` in garrysmod_dir.vpk (the leading slash is the vmf's), both converted. The 3 below stay missing:
  - `dm_stargate/atlantis3` and `dm_stargate/sga_floor2b`.
  - `zup/ground/blend_stone009_sand009` (330 faces). It exists only as a pak vtf plus a patch vmt with LightmappedGeneric base `Zup/ground/stone009`, so it needs converting from those.


| material | uses | deployed | found in |
|---|---:|---|---|
| /red | 5 | no | NOT FOUND |
| /rubber | 10 | no | NOT FOUND |
| boba_fett/textures/atlantis/door_conl | 10 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/floor | 203 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/floor_dark | 7 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/floor_grunge | 1 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/text | 67 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/wall_coridor | 10 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/wall_green | 179 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/wall_red | 16 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/wall_red_dark_simple | 28 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/wall_red_simple | 103 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/atlantis/wall_stair | 31 | no | cap_resources, workshop 180095434, workshop cache |
| boba_fett/textures/metal_map | 6 | no | cap_resources, map BSP pakfile, workshop 180095434, workshop cache |
| cable/cable | 12 | no | garrysmod.vpk, hl2_misc.vpk |
| cmats/base_metal_hole | 100 | yes | workshop 1340942101, workshop 822569462, workshop cache |
| concrete/concreteceiling003a | 393 | no | hl2_misc.vpk |
| concrete/concreteceiling004a | 334 | no | hl2_misc.vpk |
| concrete/concretefloor001a | 64 | no | hl2_misc.vpk |
| concrete/concretefloor003c | 69 | no | hl2_misc.vpk |
| concrete/concretefloor005a | 36 | no | hl2_misc.vpk |
| concrete/concretefloor008a | 27 | no | hl2_misc.vpk |
| concrete/concretefloor008b | 48 | no | hl2_misc.vpk |
| concrete/concretefloor011a_c17 | 6 | no | hl2_misc.vpk |
| concrete/concretefloor016a | 7 | no | hl2_misc.vpk |
| concrete/concretefloor026a | 55 | no | hl2_misc.vpk |
| concrete/concretewall001a | 90 | no | hl2_misc.vpk |
| concrete/concretewall002a | 20 | no | hl2_misc.vpk |
| concrete/concretewall036a | 67 | no | hl2_misc.vpk |
| concrete/concretewall059e | 392 | no | hl2_misc.vpk |
| concrete/concretewall065a | 34 | no | hl2_misc.vpk |
| concrete/concretewall073c | 144 | no | hl2_misc.vpk |
| concrete/concretewall_silo01a | 22 | no | content_hl2.vpk, ep2_pak.vpk, map BSP pakfile |
| decals/decalmetalgrate016a | 12 | no | hl2_misc.vpk |
| decals/decalmetalgrate017a | 4 | no | hl2_misc.vpk |
| decals/decalmetalhatch003a | 1 | no | hl2_misc.vpk, workshop 489460336 |
| decals/decalmetalhatch005a | 1 | no | hl2_misc.vpk |
| decals/decalmetalvent006a | 3 | no | hl2_misc.vpk |
| decals/decalsigndanger001c | 1 | no | hl2_misc.vpk, workshop 489460336 |
| decals/decalsignpainted001a | 2 | no | hl2_misc.vpk |
| detail/detailsprites | 1 | no | ep2_pak.vpk, garrysmod.vpk, hl2_misc.vpk |
| dev/dev_measurecrate02 | 164 | no | hl2_misc.vpk |
| dev/dev_measuregeneric01 | 1 | no | hl2_misc.vpk |
| dev/dev_measuregeneric01b | 5 | no | hl2_misc.vpk |
| dev/dev_measurewall01d | 2 | no | hl2_misc.vpk |
| dm_stargate/atlantis3 | 30 | no | NOT FOUND |
| dm_stargate/sga_floor2b | 8 | no | NOT FOUND |
| effects/combineshield/comshieldwall3 | 8 | no | hl2_misc.vpk |
| effects/shielda | 97 | no | cap_resources, workshop 180215491, workshop cache |
| egypt/block04b | 10 | no | map BSP pakfile |
| egypt/marker1bg | 2 | no | map BSP pakfile |
| egypt/stone04b | 209 | no | map BSP pakfile |
| egypt/stone05b | 6 | no | map BSP pakfile |
| egypt/stone06b | 52 | no | map BSP pakfile |
| egypt/stone08c | 128 | no | map BSP pakfile |
| egypt/stone08d | 7 | no | map BSP pakfile |
| glass/combineglass001a | 94 | no | hl2_misc.vpk |
| glass/glasswindow007a | 14 | no | hl2_misc.vpk |
| glass/glasswindow070c | 296 | no | hl2_misc.vpk |
| ground/blendsnow_asphault | 66 | no | content_cstrike.vpk |
| iziraider/gateglider/gray | 446 | yes | cap_resources, workshop 180230992, workshop cache |
| james/teltac/gold | 113 | yes | cap_resources, workshop 180230992, workshop cache |
| james/teltac/gold_text | 87 | yes | cap_resources, workshop 180230992, workshop cache |
| lights/combine_lightpanel001 | 3 | no | hl2_misc.vpk |
| lights/fluorescentcool001a | 192 | no | hl2_misc.vpk |
| lights/fluorescentcool001b | 192 | no | hl2_misc.vpk |
| lights/fluorescentcool003a | 8 | no | hl2_misc.vpk |
| lights/white001 | 278 | no | hl2_misc.vpk, workshop 489460336 |
| lights/white004 | 78 | no | hl2_misc.vpk |
| maps/sg_quadrants/boba_fett/textures/atlantis/window_central_8192_7616_2928 | 3 | no | map BSP pakfile |
| maps/sg_quadrants/boba_fett/textures/atlantis/window_central_8192_7840_2880 | 3 | no | map BSP pakfile |
| maps/sg_quadrants/boba_fett/textures/atlantis/window_side_8192_7840_2880 | 2 | no | map BSP pakfile |
| maps/sg_quadrants/glass/glasswindow017a_-4664_4552_8328 | 9 | no | map BSP pakfile |
| maps/sg_quadrants/glass/glasswindow017a_8000_8160_1376 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/glass/glasswindow017a_8352_8224_1376 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/glass/glasswindow069a_8192_7840_2880 | 1 | no | map BSP pakfile |
| maps/sg_quadrants/glass/glasswindow070c_7632_8528_2912 | 4 | no | map BSP pakfile |
| maps/sg_quadrants/glass/glasswindow070c_8192_8192_2880 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/glass/glasswindow070c_8192_8824_2776 | 5 | no | map BSP pakfile |
| maps/sg_quadrants/glass/glasswindow070c_8768_7904_2736 | 2 | no | map BSP pakfile |
| maps/sg_quadrants/glass/pipes01_11840_11712_0 | 1 | no | map BSP pakfile |
| maps/sg_quadrants/glass/pipes01_8192_8824_2776 | 2 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall076a_-3680_5792_8296 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall076a_7632_8528_2912 | 2 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall076a_8192_7616_2928 | 2 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall076a_8192_7840_2880 | 2 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall076a_8192_8192_3384 | 16 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall076a_8192_8824_2776 | 2 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall101b_7632_8528_2912 | 79 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall101b_8000_8160_1376 | 12 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall101b_8192_7616_2928 | 71 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall101b_8192_7840_2880 | 174 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall101b_8192_8192_2880 | 99 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall101b_8192_8192_3384 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall101b_8192_8824_2776 | 9 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall101b_8352_8224_1376 | 8 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_metalwall101b_8768_7904_2736 | 50 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilefloor016a_11840_11712_0 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilefloor016a_7632_8528_2912 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilefloor016a_8192_8192_3384 | 1 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilefloor016a_8192_8824_2776 | 10 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilefloor016a_8768_7904_2736 | 5 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilewall005a_-3680_5792_8296 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilewall005a_7632_8528_2912 | 5 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilewall005a_8192_7840_2880 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilewall005a_8192_8192_3384 | 14 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilewall005a_8192_8824_2776 | 2 | no | map BSP pakfile |
| maps/sg_quadrants/metal/citadel_tilewall005a_8768_7904_2736 | 3 | no | map BSP pakfile |
| maps/sg_quadrants/metal/metalwall101a_7632_8528_2912 | 4 | no | map BSP pakfile |
| maps/sg_quadrants/metal/metalwall101a_8000_8160_1376 | 3 | no | map BSP pakfile |
| maps/sg_quadrants/metal/metalwall101a_8192_7616_2928 | 13 | no | map BSP pakfile |
| maps/sg_quadrants/metal/metalwall101a_8192_8192_2880 | 4 | no | map BSP pakfile |
| maps/sg_quadrants/metal/metalwall101a_8192_8192_3384 | 2 | no | map BSP pakfile |
| maps/sg_quadrants/metal/metalwall101a_8192_8824_2776 | 8 | no | map BSP pakfile |
| maps/sg_quadrants/metal/metalwall101a_8768_7904_2736 | 6 | no | map BSP pakfile |
| maps/sg_quadrants/metal/metalwall101a_9216_2864_704 | 3 | no | map BSP pakfile |
| metal/citadel_metalwall063a | 237 | no | hl2_misc.vpk |
| metal/citadel_metalwall072c | 180 | no | hl2_misc.vpk |
| metal/citadel_metalwall076a | 251 | no | hl2_misc.vpk |
| metal/citadel_metalwall077a | 59 | no | hl2_misc.vpk |
| metal/citadel_metalwall078a | 160 | no | hl2_misc.vpk, workshop 489460336 |
| metal/citadel_tilefloor016a | 6 | no | hl2_misc.vpk, workshop 489460336 |
| metal/citadel_tilewall005a | 272 | no | hl2_misc.vpk |
| metal/lighthouse_platform | 7 | no | hl2_misc.vpk |
| metal/metalceiling005a | 58 | no | hl2_misc.vpk |
| metal/metalcombine002 | 267 | no | hl2_misc.vpk, workshop 489460336 |
| metal/metalfloor002a | 52 | no | hl2_misc.vpk |
| metal/metalfloor005a | 164 | no | hl2_misc.vpk |
| metal/metalfloor007a | 112 | no | hl2_misc.vpk |
| metal/metalfloor010a | 48 | no | hl2_misc.vpk |
| metal/metalgrate013b | 210 | no | hl2_misc.vpk |
| metal/metalgrate014a | 17 | no | ep2_pak.vpk, hl2_misc.vpk |
| metal/metalhull003a | 411 | no | hl2_misc.vpk |
| metal/metalhull010b | 1336 | no | hl2_misc.vpk |
| metal/metalhull010c | 16 | no | hl2_misc.vpk |
| metal/metalhull013a | 113 | no | hl2_misc.vpk |
| metal/metalpipe006a | 214 | no | hl2_misc.vpk |
| metal/metalpipe009a | 197 | no | hl2_misc.vpk |
| metal/metalrail012c | 96 | no | hl2_misc.vpk |
| metal/metalrail013a | 44 | no | hl2_misc.vpk |
| metal/metalroof005a | 100 | no | hl2_misc.vpk |
| metal/metalvent015a | 9 | no | hl2_misc.vpk |
| metal/metalwall020a | 18 | no | hl2_misc.vpk |
| metal/metalwall045a | 8 | no | hl2_misc.vpk |
| metal/metalwall069a | 22 | no | hl2_misc.vpk |
| metal/metalwall076a | 1063 | no | hl2_misc.vpk |
| metal/metalwall090a | 25 | no | hl2_misc.vpk |
| metal/metalwall091a | 1362 | no | hl2_misc.vpk |
| metal/metalwall102a | 88 | no | hl2_misc.vpk |
| metal/metalwall_silo01a | 50 | no | content_hl2.vpk, ep2_pak.vpk, map BSP pakfile |
| metal/prodcaution | 24 | no | content_cstrike.vpk |
| nature/ah_blend_gravel_grass1 | 226 | no | map BSP pakfile |
| nature/ah_ivy_2 | 1 | no | map BSP pakfile |
| nature/blendrocksand008c | 2420 | no | hl2_misc.vpk |
| nature/blendtoxictoxic004a | 16 | no | hl2_misc.vpk |
| nature/dirtfloor005c | 4 | no | hl2_misc.vpk |
| nature/rockwall010b | 72 | no | hl2_misc.vpk |
| nature/rockwall010c | 24 | no | hl2_misc.vpk |
| nature/rockwall015a | 4 | no | hl2_misc.vpk |
| nature/toxicslime002a | 2 | no | ep2_pak.vpk, hl2_misc.vpk |
| nature/water_canals_water2 | 1 | no | hl2_misc.vpk |
| particle/smokestack | 3 | no | hl2_misc.vpk |
| phoenix_storms/blue_steel | 67 | no | garrysmod.vpk, gma-src/hl2extra |
| phoenix_storms/life_support/cex_panel | 4 | yes | gma-src/spacebuild3, workshop 693838486, workshop 822569462, workshop cache |
| phoenix_storms/pack2/bluelight | 152 | no | garrysmod.vpk, gma-src/hl2extra |
| phoenix_storms/pack2/darkblue | 39 | no | garrysmod.vpk, gma-src/hl2extra |
| props/carpetfloor001a | 21 | no | hl2_misc.vpk |
| props/doorbutton002a | 2 | no | hl2_misc.vpk |
| props/metalbreaker002a | 4 | no | hl2_misc.vpk |
| props/metalcomputerpanel001a | 12 | no | hl2_misc.vpk |
| props/metalcrate004d | 8 | no | hl2_misc.vpk |
| props/metalduct001a | 96 | no | hl2_misc.vpk |
| props/metalstainless01 | 809 | no | hl2_misc.vpk |
| skybox/caexian_skybox_bk | 1 | no | map BSP pakfile |
| skybox/caexian_skybox_dn | 1 | no | map BSP pakfile |
| skybox/caexian_skybox_ft | 1 | no | map BSP pakfile |
| skybox/caexian_skybox_lf | 1 | no | map BSP pakfile |
| skybox/caexian_skybox_rt | 1 | no | map BSP pakfile |
| skybox/caexian_skybox_up | 1 | no | map BSP pakfile |
| spacebuild/fusion2 | 24 | yes | workshop 1340942101, workshop 822569462, workshop cache |
| sprites/light_glow02_add_noz | 2 | no | hl2_misc.vpk |
| sprites/physbeam | 2 | no | garrysmod.vpk, hl2_misc.vpk |
| tools/toolsareaportal | 6 | no | hl2_misc.vpk |
| tools/toolsblocklight | 18 | no | hl2_misc.vpk |
| tools/toolsclip | 247 | no | hl2_misc.vpk |
| tools/toolsclip_metalgrate | 30 | no | garrysmod.vpk |
| tools/toolshint | 60 | no | hl2_misc.vpk |
| tools/toolsinvisible | 36 | no | hl2_misc.vpk |
| tools/toolsinvisibleladder | 18 | no | garrysmod.vpk, hl2_misc.vpk |
| tools/toolsnodraw | 7231 | no | hl2_misc.vpk |
| tools/toolsplayerclip | 204 | no | hl2_misc.vpk |
| tools/toolsskybox | 36 | no | hl2_misc.vpk |
| tools/toolstrigger | 3843 | no | hl2_misc.vpk |
| vgui/black | 13 | no | hl2_misc.vpk |
| yokko/light_cian | 1 | no | map BSP pakfile |
| zup/ground/blend_stone009_sand009 | 330 | no | NOT FOUND |
| zup/stargate/effect_02 | 2 | yes | cap_resources, workshop 180223815, workshop cache |


## Sounds, particles, decals, ropes

- ambient_generic (20) wav files:
  - ambient/energy/force_field_loop1, ambient/gas/steam2 (3)
  - ambient/machines/city_ventpump_loop1 (3), ambient/machines/combine_shield_touch_loop1 (2)
  - hl1/fvox/deactivated, npc/combine_gunship/dropship_engine_distant_loop1 (2)
  - These 8 wav files are in hl2_sound_misc_dir.vpk.
- Soundscripts, all found in `garrysmod_dir.vpk` scripts/sounds:
  - Doors.Move11, Doors.Move12, Doors.Move13, Doors.Move14, Doors.FullClose1 and Doors.FullClose14: hl2_game_sounds_world.txt
  - DoorSound.DoorStop1, DoorSound.DefaultMove and DoSpark: hl1_game_sounds.txt
  - Streetwar.d3_c17_10b_doormove3: level_sounds_streetwar2.txt
  - k_lab.ringsrotating (6 ambient_generic): level_sounds_k_lab.txt
- dakara/dakara_door.wav is in cap_resources.
- Not checked: whether these sounds are converted or deployed for S&box. The port resolves soundscripts only through the `GmodWorld.SoundProperties` gap (ShimShield.cs:202), and no map entity would play them yet.
- Particles: info_particle_system `electric_beam` and `magic_portal`. env_fire 40, env_smokestack 3 (`particle/SmokeStack`), env_steam 3, point_tesla 2 (`sprites/physbeam`), func_precipitation 2 (gion_ash, izone_snow).
- Decals: 24 infodecal across 7 `decals/decalmetal*` / `decalsign*` materials, plus 1 info_overlay `nature/ah_ivy_2`.
- Ropes: 8 keyframe_rope and 4 move_rope, `cable/cable`.

## Proposed import path (VMF to S&box scene)

Facts that decide the route:

- S&box's `bin/win64/tools/hammer.dll` contains no "vmf" string, in ASCII or UTF-16. So there is no VMF importer in the S&box tools.
- The documented route is Half-Life: Alyx Hammer's VMF import (Valve "Porting Legacy Content / Maps"). Two problems:
  - Alyx is not installed on this machine; its folder holds only steam_appid.txt.
  - S&box marks its own Hammer as deprecated in favour of scene mapping tools.
- Our pipeline already converts models and materials (tools/assets, Windows resourcecompiler) and maps GMod paths through AssetManifest.

Proposed route, none of it built or verified:

1. **Geometry.**
   - A Python step extends `tools/maps/vmf.py`. It clips each brush's planes into face polygons and builds the 559 displacement grids. It keeps the uaxis/vaxis texture mapping and the material per face.
   - It skips tool faces (nodraw, toolstrigger and other tool textures), which become trigger volumes or are dropped.
2. **Scene build in the editor.**
   - C# run through `tools/editor.sh` (run_csharp) builds GameObjects with MeshComponent/PolygonMesh: positions, faces, texture U/V axes, scale and offset, and materials. It saves a `.scene`.
   - World brushes and func_detail go into a few static meshes. Brush entities get their own GameObject per entity.
3. **Props.** prop_static, prop_dynamic(_override) and prop_physics_multiplayer become prefab or ModelRenderer objects through `ModelMap.Resolve` / AssetManifest. The 92 unmapped models need converting first.
4. **Materials.**
   - Convert the 190 not-yet-deployed materials with the existing pipeline. That includes the cubemap-patched pak copies, which should resolve to their base material.
   - The 5 missing materials need a source, or a decision from Honza.
5. **Lights.** light, light_spot, light_environment and point_spotlight map to S&box point, spot and directional lights. The skybox `caexian_skybox_` needs a converted sky material.
6. **Spacebuild hooks.** logic_case and env_sun become shim entities that carry their keyvalues, so that `ents.FindByClass` and `GetKeyValues` return them. Then the translated `Spacebuild.cs` code runs unchanged and creates the 4 planets and the sun.
7. **Map logic.** An I/O shim is needed for the 104 connections, plus behaviour for func_door, func_door_rotating, func_movelinear, func_button, func_rotating, trigger_*, logic_relay, logic_auto, ambient_generic and point_tesla. This is the largest piece. These are C++ engine classes. `sources/` holds no Lua or C++ for them, so there is nothing to translate 1:1. The behaviour has to be written from the Source SDK description, and that is a decision for Honza.
8. **Out of reach.** sb_environment and caex_trigger need the Caex gamemode code, which we do not have.

Open: no step of this route has been tried. The first useful check is step 1 plus 2 on the world brushes alone, opened in the editor.

## Status (2026-12-03)

Assets (commit c9ec19332, not deployed; Honza deploys):
- Models: 92 of 92 unmapped models extracted (tools/maps/extract-root.py, GMod mount order) and converted with tools/assets/build.py, 81 with a .phy hull. AssetManifest: 7114 models.
- Materials: 194 of 197 converted (build.py --materials), AssetManifest.Materials. Missing everywhere: `dm_stargate/atlantis3`, `dm_stargate/sga_floor2b`, `zup/ground/blend_stone009_sand009` (only the pak patch vmt exists, its base vmt is gone).
- Known losses in conversion: micropro screen materials and the textures `detail/wood_bark`, `yokko/light_cian` not found; the 4 WorldVertexTransition blends lose their second texture; water, sky, sprite and cable shaders fall back to the complex shader.

Entity loader (commit bb0865f3f), route step 3 (entity props) and step 6:
- tools/maps/ents.py writes sbox/Assets/maps/sb_caexian.ents (lump 0, 655 entities) and .props (576 static props, sprp v6).
- src/Wire.Core/Gmod/MapEntities.cs: MapEntity_ParseToken, CBaseEntity::KeyValue order (angle/angles/origin/targetname before the datadesc), GetKeyValues from the CBaseEntity, CLogicCase and CSun datadesc keyfields, self-removal on spawn (unnamed lights, infodecal), prop_dynamic_override -> prop_dynamic.
- sbox/Code/Game/MapLoader.cs (`GmodMap` component): one GameObject per kept entity, props with model, skin, colour, scale, shadows, collision and Rigidbody as props.cpp sets them, static props as non-entities, then CAF starts and the translated Spacebuild registers the planets.
- Verified in the editor (throwaway scene, play scene untouched): 332 entities stood (323 removed on spawn), 4 logic_case, 1 env_sun with pitch -35 and angles 0 315 0, SunAngle (0.7071, -0.7071, 0), environments Amoria, Domito, Izone, Gion 6 (each twice in GetEnvironments, as in the Lua). 32 of 81 props and 571 of 576 static props had no converted model because the new models are not deployed.

Engine classes, geometry and lights (commits e8f73e6a7, 6ddff4aea, 123fee622), steps 1, 2, 5, 7:
- src/Wire.Core/Source: the Source SDK server classes the lump uses, one file per .cpp (util.cpp factory, mapentities.cpp, cbase.cpp
  outputs and CEventQueue, logicrelay, logicauto, logicentities, subs, doors, buttons, bmodels, func_movelinear, triggers, sound, beam_shared),
  with their datadescs, inputs and outputs. tools/maps/ents.py also writes the model lump (maps/sb_caexian.models) for SetModel("*N").
- MapLoader runs MapEntity_ParseAllEntities before CAF starts; sbox/Code/Game/MapSource.cs adopts the 160 entities onto their MapEntity
  objects, loads mount://gmod/maps/sb_caexian.bsp.scene additively (world model with collision and its lightmapped materials, brush models
  brush_N.vmdl / model_N.vphys, 254 baked PointLight and 1 DirectionalLight, decals, 2D sky, water, ladders), removes the mount's own entity
  components (BrushDoor, Button, PlayerTrigger, MapRelay...), its prop copies, HUD and camera, puts each brush model under its entity by
  model index, and MapSourceSync applies EF_NODRAW, render colour and the solid type / FSOLID_TRIGGER to renderers and colliders every frame.
  Trigger touches: the trigger colliders' Touching. MapSourceSound plays CBaseEntity::EmitSound / UTIL_EmitAmbientSound.
- The mount needs the BSP patched by tools/maps/bsppatch.py (159 NaN dispvert alphas) in GarrysMod/garrysmod/cache/workshop.
- Verified in the editor (throwaway scene): world, 254 + 1 lights, 0 mount entity components left, 160 SDK entities adopted,
  sky_door_relay_open drives sky_door_1 to TS_AT_TOP and its brush moves with it (z -11168.4 -> -11302.4), triggers have trigger colliders.

Re-verified after 73bd9075d (editor, throwaway scene, 2026-12-04 00:19): 113 brush models on their entities, the 4 trigger_physics_trap
boxes, 0 mount entity components left. The brush entities still without a model are those the mount builds none for: sb_environment
*22 *54 *55 *128 and caex_trigger *78 *85 *90 *92 (Caex code), func_precipitation izone_snow *56 and gion_ash *58 (precipitation ported, see below), and func_rotating amoria_sky_rot *57 (no visible faces; the mount hangs the habitable_sky prop under it).

Open: func_precipitation GAPs (no DT_Precipitation networking, no FX_WaterRipple, no PVS culling, no atlas, rain material not converted, hull traces are lines; list in the CEffects.cs header), the lights are the mount's bake (CLight / CEnvLight not linked: TurnOn/TurnOff of a named light do nothing), soundscript names are not
resolved, triggers have no brush-exact shape where the mount builds none (trigger_physics_trap gets its box, exact for this map), geometry is
host-only (no networking), point_tesla, env_spark, func_physbox, the 3 missing materials, sb_environment and caex_trigger: GAP, data-only, no Lua exists in sources for them (Caex gamemode code).
Not play-tested.

Sky wedge and dark interiors (editor throwaway scene, 2026-12-04, screenshots /tmp/shots/map/wedge_a-d.png, int_before.png, int_after.png):
the black wedge is map content, not a port defect. Sky alone renders clean in all 6 axis directions (0 black pixels, world disabled). With the
world, the black pixels are where the first drawn BSP face is VGUI/BLACK (ray test of the BSP's faces against the render: 104 of 107 dark samples
in wedge_a, 288 of 288 in wedge_d; 2194 such faces, z -11846..16328; TOOLS/TOOLSSKYBOX faces, SURF_SKY, are not drawn). Source draws vgui/black
as UnlitGeneric black too. Interiors: the world faces use the mount's baked lightmap materials (sb_caexian.bsp_lightmap_N), so they are the
map's own vrad result. The mount's DirectionalLight (color 1.57 1.37 1.13 = light_environment _light 255 240 220 400, SkyColor 0 = the _ambient
255 240 220 60 is not carried) and 7835 LightProbeVolumes only light dynamic objects: setting SkyColor changed the render by 0 bytes (cmp).
Not measured: how a prop or player is lit inside an interior compared with Source's leaf ambient cube. No tint applied.

Prop (dynamic model) lighting in interiors (editor throwaway scene, 2026-12-04; shots /tmp/shots/map/prop_light_*.png, white sphere at (6298,-8300,-10100)):
Measured, Source side: the BSP's leaf ambient cubes (lump 56, LDR; lump 52 index; lump 55 HDR has no HDR lightmaps behind it) are all but black, 25 of
55325 samples above 0.01 (max 0.058), and the cubes at this point are 0.0. Dynamic entities then take their light from the worldlights (lump 15:
290 emit_point, 7 emit_spotlight, 1000 emit_surface that the engine does not use), 33 of them within 600 units of this point.
Measured, port side: the sphere shows 0.089 0.093 0.085 (display value of the bitmap, white albedo), and that comes only from the mount's
LightProbeVolumes (probes off: 0.000). The mount's 1299 baked PointLights do nothing to a dynamic object: switched off no change, Intensity 100 no
change (0.089 -> 0.089), while a PointLight I add myself lights the sphere (0.384). So they are bake-only.
Inferred, not measured (the engine's light cache is not in the SDK, only bspfile.h's dworldlight_t): the sum of the 4 strongest emit_point /
emit_spotlight worldlights with intensity/(c0+c1*d+c2*d^2), n.l = 1 and no occlusion is 0.28 0.33 0.32 linear here, so Source lights a model in
this hall clearly brighter than the port does. GAP: R_LightingForPoint / LightcacheGet (engine/lightcache.cpp, studiorender LightDesc_t::
ComputeLightAtPoints, mathlib/lightdesc.cpp are all closed) are not translated; no stand-in light added, no tint.


Entity walk (editor throwaway scene, 2026-12-04, MapLoader.Load; 332 entities stand, 171 of the SDK classes adopted onto their objects, 130 brush models):
linked now: info_player_start / info_landmark (3 spawn points), info_player_deathmatch, water_lod_control (1), func_occluder (5), point_tesla (2, server half),
on top of the earlier doors, buttons, movelinear, rotating, brush, triggers, logic_*, ambient_generic, info_target, precipitation. Output connections of
the whole lump were tallied by target class and input: every one lands on a linked class except point_tesla (TurnOn, DoSpark: now handled) and
prop_dynamic Skin (2 connections, A_Jumperbay_control).
Ported afterwards (2026-12-04, each 1:1 from the SDK .cpp, Core mirror in sbox/Code/Core; unit tests in Wire.Tests/Source):
- env_fire x40: Source/Fire.cs (fire.cpp, fire_smoke.cpp, plasma.cpp: CFire, CFireSmoke "_firesmoke", CPlasma "_plasma", FireSystem_*, env_firesource,
  env_firesensor) and Source/FireSmokeClient.cs (c_fire_smoke.cpp C_FireSmoke: picks env_fire_tiny/small/medium/large[_smoke] by size). Gaps in the
  file header: spatial partition (entity list scan), debug overlays, DT networking, pcf particles (ParticleProp()->Create is recorded, null). _plasma has no
  client class in the SDK. C_EntityFlame is not translated (no map entity).
- keyframe_rope x8, move_rope x4: Source/Rope.cs, RopeClient.cs, RopePhysics.cs (rope.cpp, c_rope.cpp, rope_physics, rope_shared). Gap: the strip is not
  drawn (CRopeManager meshes, cable material, ComputeLighting); the simulation and BuildRope run.
- point_spotlight x1 (Source/PointSpotlight.cs; the beam path draws nothing: beam rendering is a gap), prop_dynamic Skin input (Source/DynamicProp.cs).
- point_tesla client half, func_areaportalwindow (linked: the factory in Source/Util.cs, 1 instance in sb_caexian.ents), func_useableladder and its
  dismounts, env_steam, env_smokestack, info_particle_system: see the earlier commits.
Still not done: player ladder movement (S&box player is not CGameMovement), the pcf particle systems themselves, rope strip and beam drawing.
Not played: nothing here ran with a player in play mode.

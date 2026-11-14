# SBEP parity (sources/spacebuild_sbep)

Rule (CLAUDE.md, docs/PORTING.md): one C# file per Lua file, Lua names, order, constants, comments, on the GMod shim (src/Wire.Core/Gmod). Status words as in docs/spacebuild-parity.md: **translated 1:1**, **written-by-reading** (existing C#, a WireDevice or WireTool written from the behaviour, a candidate for replacement), **missing**.

## Inventory (44 Lua files, 12367 lines)

Existing C# of the SBEP side: Entities/SbepSpace.cs (SbepSprite, 67), SbepDoors.cs (SbepDoor, SbepDoorController, 251), SbepDoorData.cs, SbepDockingClamp.cs (262), SbepDockData.cs, SbepElevator.cs (SbepElevHousing, SbepElevSystem, 550), SbepLiftData.cs, SbepGyropod.cs (639), Tools/SbepTools.cs (the eight stools, 525); tests in Wire.Tests (SbepSpaceTests, SbepDoorTests, SbepDockingClampTests, SbepToolTests). Space/Ent/LivableModule.cs is already a whole translation (shared, init, cl_init). The entities are WireDevices of the engine, not shim `Entity`s: the cutover pattern of Spacebuild (Space/SpaceDevice.cs + SpaceHost: the scripted shim entity stands on a device of the engine layer) is what replaces them.

Data files: autorun/sbep_part_data.lua, sbep_model_lists.lua, sbep_smallbridge_lists.lua, data/sbep/smallbridge_filename_changes.lua, autorun/client/cl_spawnlist_gen.lua are tables of models and part data (4.4k lines); they are translated as C# tables in file order (one C# file each). Assets (models, materials, sound) are in sources/spacebuild_sbep and are not Lua.

Order of work: sbep_global, sbep_base_sprite, sbep_base_door and controller, sbep_base_docking_clamp, sbep_elev_housing and system, gyropods, then the stools, the data tables and the client files.

## Per file

| Lua file | lines | C# | status |
|---|---:|---|---|
| autorun/client/cl_spawnlist_gen.lua | 1129 | Space/Sbep/ClSpawnlistGen.cs | translated whole |
| autorun/client/sbep_dupe_fix.lua | 120 | Space/Sbep/SbepDupeFix.cs | translated 1:1 |
| autorun/sbep_global.lua | 37 | Space/Sbep/SbepGlobal.cs | translated 1:1 |
| autorun/sbep_model_lists.lua | 715 | src/Wire.Core/Space/Sbep/SbepModelLists.cs | translated whole |
| autorun/sbep_part_data.lua | 1909 | Space/Sbep/SbepPartData.cs | translated whole |
| autorun/sbep_smallbridge_lists.lua | 950 | Space/Sbep/SbepSmallbridgeLists.cs | translated whole |
| autorun/server/sv_sbep_menu.lua | 41 | Space/Sbep/SvSbepMenu.cs | translated 1:1 |
| autorun/sh_sbep_vehicles.lua | 272 | Space/Sbep/ShSbepVehicles.cs | translated whole |
| data/sbep/smallbridge_filename_changes.lua | 587 | Space/Sbep/SbepSmallbridgeFilenameChanges.cs | translated whole (text kept verbatim, served by gmfile.AddLua) |
| entities/gyropod_advanced/cl_init.lua | 7 | Space/Sbep/GyropodAdvancedClInit.cs | translated 1:1 |
| entities/gyropod_advanced/init.lua | 740 | Space/Sbep/GyropodAdvanced.cs | translated 1:1 |
| entities/gyropod_advanced/shared.lua | 27 | Space/Sbep/GyropodAdvanced.cs | translated 1:1 |
| entities/livable_module/cl_init.lua | 2 | Space/Ent/LivableModule.cs | translated 1:1 |
| entities/livable_module/init.lua | 564 | Space/Ent/LivableModule.cs | translated 1:1 |
| entities/livable_module/shared.lua | 8 | Space/Ent/LivableModule.cs | translated 1:1 |
| entities/sbep_base_docking_clamp/cl_init.lua | 86 | Space/Sbep/SbepBaseDockingClamp*.cs | translated whole |
| entities/sbep_base_docking_clamp/init.lua | 478 | Space/Sbep/SbepBaseDockingClamp*.cs | translated whole |
| entities/sbep_base_docking_clamp/shared.lua | 36 | Space/Sbep/SbepBaseDockingClamp*.cs | translated whole |
| entities/sbep_base_door/cl_init.lua | 10 | Space/Sbep/SbepBaseDoor*.cs | translated whole |
| entities/sbep_base_door/init.lua | 417 | Space/Sbep/SbepBaseDoor*.cs | translated whole |
| entities/sbep_base_door/shared.lua | 11 | Space/Sbep/SbepBaseDoor*.cs | translated whole |
| entities/sbep_base_door_controller/cl_init.lua | 10 | Space/Sbep/SbepBaseDoorController*.cs | translated whole |
| entities/sbep_base_door_controller/init.lua | 164 | Space/Sbep/SbepBaseDoorController*.cs | translated whole |
| entities/sbep_base_door_controller/shared.lua | 10 | Space/Sbep/SbepBaseDoorController*.cs | translated whole |
| entities/sbep_base_sprite/cl_init.lua | 55 | Space/Sbep/SbepBaseSpriteClInit.cs | translated 1:1 |
| entities/sbep_base_sprite/init.lua | 106 | Space/Sbep/SbepBaseSprite.cs | translated 1:1 |
| entities/sbep_base_sprite/shared.lua | 7 | Space/Sbep/SbepBaseSprite.cs | translated 1:1 |
| entities/sbep_elev_housing/cl_init.lua | 12 | Space/Sbep/SbepElevHousingClInit.cs | translated 1:1 (WireLib.BuildDupeInfo / ApplyDupeInfo are GAPs) |
| entities/sbep_elev_housing/init.lua | 281 | Space/Sbep/SbepElevHousing.cs | translated 1:1 (WireLib.BuildDupeInfo / ApplyDupeInfo are GAPs) |
| entities/sbep_elev_housing/shared.lua | 10 | Space/Sbep/SbepElevHousing.cs | translated 1:1 (WireLib.BuildDupeInfo / ApplyDupeInfo are GAPs) |
| entities/sbep_elev_system/cl_init.lua | 20 | Space/Sbep/SbepElevSystemClInit.cs | translated 1:1 (WireLib.BuildDupeInfo / ApplyDupeInfo are GAPs) |
| entities/sbep_elev_system/init.lua | 668 | Space/Sbep/SbepElevSystem.cs | translated 1:1 (WireLib.BuildDupeInfo / ApplyDupeInfo are GAPs) |
| entities/sbep_elev_system/shared.lua | 20 | Space/Sbep/SbepElevSystem.cs | translated 1:1 (WireLib.BuildDupeInfo / ApplyDupeInfo are GAPs) |
| entities/wireless_gyropod/cl_init.lua | 10 | Space/Sbep/WirelessGyropodClInit.cs | translated 1:1 |
| entities/wireless_gyropod/init.lua | 439 | Space/Sbep/WirelessGyropod.cs | translated 1:1 |
| entities/wireless_gyropod/shared.lua | 27 | Space/Sbep/WirelessGyropod.cs | translated 1:1 |
| weapons/gmod_tool/stools/gyropod_advanced.lua | 187 | Tools/Sbep/GyropodAdvancedStool.cs | translated whole (ents.Create / table.Merge / AddCount are GAPs of the toolgun host, see SbepTool) |
| weapons/gmod_tool/stools/sbep_docking_clamp.lua | 204 | Tools/Sbep/SbepDockingClampStool.cs | translated whole (BuildCPanel on the vgui shim; ents.Create / undo are GAPs of the toolgun host, see SbepTool) |
| weapons/gmod_tool/stools/sbep_door.lua | 173 | Tools/Sbep/SbepDoorStool.cs | translated whole (BuildCPanel on the vgui shim; umsg error reaches usermessage.Hook through SbepTool.BridgeUserMessages) |
| weapons/gmod_tool/stools/sbep_lift_designer.lua | 873 | Tools/Sbep/SbepLiftDesignerStool.cs (client menu, camera hooks, net receivers, Think, the SBEP_Lift*_ser console commands, MakeLift, BuildCPanel; the convar sets of ply:ConCommand go through the toolgun host, the client RunConsoleCommand reaches the server commands through a tool helper, net.BytesWritten is approximated) | translated whole |
| weapons/gmod_tool/stools/sbep_part_assembler.lua | 461 | Tools/Sbep/SbepPartAssemblerStool.cs | translated whole |
| weapons/gmod_tool/stools/sbep_part_spawner.lua | 196 | Tools/Sbep/SbepPartSpawnerStool.cs | translated whole |
| weapons/gmod_tool/stools/sbep_smb_skin_selector.lua | 116 | Tools/Sbep/SbepSmbSkinSelectorStool.cs | translated whole |
| weapons/gmod_tool/stools/wireless_gyropod.lua | 171 | Tools/Sbep/WirelessGyropodStool.cs | translated whole (the own-pod check compares .pl as the Lua does, ConstructGyropod stores owner, so it never matches) |

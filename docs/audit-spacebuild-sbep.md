# Audit: Spacebuild and SBEP files marked "translated 1:1"

Auditor pass, read-only on src/ and sbox/ (2026-12-02). Slice: every row of docs/spacebuild-parity.md (186 translated files, sources/spacebuild_spacebuild) and docs/sbep-parity.md (44 files, sources/spacebuild_sbep) that is marked "translated 1:1" or "translated whole". Findings become tickets; nothing was fixed here.

## Method and what it can and cannot claim

Done mechanically over all 230 Lua/C# pairs (scripts were in /tmp/audit, not committed): comment-stripped Lua against C# for
- every numeric literal (set and multiplicity),
- every string literal (set and multiplicity),
- every `function` name and every called name,
- every Lua `--` comment (is its text present in the C#),
- counts of the GMod calls that carry behaviour (EmitSound, StopSound, SetSkin, SetColor, SetMaterial, SetModel, NextThink, SetNW*, SetNetworked*, TriggerOutput, ConsumeResource, SupplyResource, PrecacheModel ...),
- ordered token alignment (difflib) to find blocks of Lua with no counterpart.

Then by hand, line against line: entities/storage_gas_steam, storage_gas, sbep_elev_housing (all 47 model/ZUD/ZDD/AT rows checked by script, 0 mismatches), the tool_manifest loop, sv/cl_caf_autostart debug and kick paths, ButtonHoldThink block of resourcedistribution.lua, generator_energy_fusion sounds, every stool GAP comment.

Result: the translation is much closer to the Lua than the "shortcut" bar suggests. No changed constant, no reordered branch, no substituted skin/material/sound/timer was found in the 186 + 44 files by these checks. All strings, all numbers, all functions are present. What the audit did find is listed below. I did NOT read all ~41k Lua lines side by side; a deviation that keeps every literal and every call name (a swapped branch condition, a wrong operator, a changed truthiness test, `and`/`or` precedence, off-by-one on `[0]`/`[1]` indices) would pass the mechanical checks and is not excluded. Entities with the largest control-flow surface that deserve a human read if the bar is absolute: base_sb_environment/init.lua (284 numbers, 332 in C#), caf/addons/server/spacebuild.lua, resourcedistribution.lua, gyropod_advanced/init.lua, sbep_elev_system/init.lua, sbep_lift_designer.lua.

Severity: high = player-visible behaviour differs from GMod; medium = a Lua statement is replaced or dropped but is only observable in some paths; low = structure/naming/comment deviation, or a gap the C# itself documents.

Totals: 0 high, 5 medium, 12 low (counted as findings below; F-L entries group many files).

## Resolution (2026-12-02, each finding re-read against the Lua)

Fixed:
- M1: the drip sound is played (`surface.PlaySound("ambient/water/drip"..math.random(1,4)..".wav")`) after the notification.
- M2: partly a false positive. `SBEPDoc` is defined in no file of sources/ (grep), so in the original it is nil as well and the button is never made. The block is now translated behind the nil check (`SbepLiftDesignerTool.SBEPDoc`).
- M3: the doors are added to the undo entry again (`UndoAddEntity( door )`, shim entities go to the undo library of the shim), tests updated.
- M5, part DoGeneric / DoGenericPhysics: the calls are in MakeFunc of sbep_door, sbep_docking_clamp, sbep_lift_designer, livable_module, sbep_base_door (the shim has duplicator.DoGeneric / DoGenericPhysics since the wirelib migration).
- L1: util.PrecacheSound lines are code again, in the static constructor of each entity (23 files); the shim function exists.
- L2: the helpers ce() / cm() are inlined as `math.ceil(...)` in BaseClimateControl and LivableModule.
- L5: gmod_version_required and the VERSION check are translated in both autostart files (the shim defines Gmod.VERSION).
- L7: the unused `files` list of tool_manifest.lua is kept.

False positives:
- L6, second half: "Error making a profile for ..." is not silent in C#; it throws the nil-index error the Lua throws (SvCafAutostart.cs:177).
- L8, strings: "CAF_UseTab" / "Custom Addon Framework" are in `RdLinkTool.SetTab`, which StartupTool and GravPlate call. The rest of L8 stays a documented host gap.
- L10, strings: the AccessorFunc names are in the C# comments next to the properties; Derma_Hook is the Derma shim's.
- L11: all error strings of json.lua are in Json.cs, built by concatenation (the mechanical pass saw only whole literals); the escape pattern `[%z%c\\"/]` is the regex at Json.cs:171 (0x7f included).

Left as they are, with the reason:
- M4, L12 (WireLib.CreateInputs / TriggerOutput names): wait for the wirelib migration (another thread), by order.
- M5, order of SetModel / SetPos / SetPlayer before Spawn in the stools: the host spawns the entity (IToolEnv.MakeWireEnt); changing that is host work, not a stool edit. Open.
- L3: the client and server halves of caf_autostart are one partial class CAF2 by design (ClCafAutostart.cs header); not split.
- L4: a second return value (`return nil, "Missing Argument"`) has no C# form without a tuple on every caller; the callers ignore it. The comment names it.
- L6, kickgarry: `kickgarry` is a constant false and the shim has no Player:Kick; the block stays a comment.
- L9 (CPPI): another thread.
- L10, Derma_Hook / `DFrame.Think(self)`: Derma shim thread.
- L12: `ThinkClient` is the C# name for the client ENT:Think of a class that holds both realms; `AddNotify(text)` for the SendLua strings, `Chat(...)` for PrintMessage(HUD_PRINTTALK) (GyropodAdvancedStool.cs belongs to the toolgun thread) and `LSAddon` for CAF.GetAddon("Life Support") stay.

## Medium

M1. caf/core/shared/tool_helpers.lua:462 -> Space/Caf/ToolHelpers.cs:513-515. Lua: `SendLua("GAMEMODE:AddNotify('Object cannot be repaired!', NOTIFY_GENERIC, 7); surface.PlaySound(\"ambient/water/drip"..math.random(1,4)..".wav\")")`. C#: `math.random(1, 4)` is called and its result thrown away, then `Env.Notify(...)`. The drip sound is never played. A discarded random call is the exact "stand-in effect" the rule forbids. Same pattern: every `GAMEMODE:AddNotify` SendLua in rd3_dev_link*.lua, grav_plate.lua (about 54 call sites) goes through `AddNotify(text)` / `Env.Notify(text, 0, 7)`; there the Lua has no sound, so only the call name differs (low), but M1 loses a real sound.

M2. weapons/gmod_tool/stools/sbep_lift_designer.lua:848-868 -> Tools/Sbep/SbepLiftDesignerStool.cs:1093. The whole `if SBEPDoc then ... HelpB:SetText("Lift Designer Help Page") ... SBEPDoc.OpenPage("Construction","Lift Systems.txt") end` block is replaced by one comment ("nil here"). In GMod with SBEP installed SBEPDoc exists, so the button is present. The string "Lift Designer Help Page" and the button do not exist in C#. Needs the SBEPDoc help browser (an SBEP client file that is not in this port's slice at all: check whether it is in the 44-file inventory; it is not).

M3. autorun/sbep dock/door/lift stools: `undo.AddEntity` for the doors (weapons/gmod_tool/stools/sbep_docking_clamp.lua:76-81 and 134-139, sbep_door.lua:93-99). C# SbepDockingClampStool.cs:86 and SbepDoorStool.cs:134 document: "the doors are entities of the shim without an engine entity, the undo list holds the controller; its OnRemove removes the doors". The Lua puts every door into the undo block; C# puts one entity. Observable: undo order/partial undo (undoing a door alone is impossible in C#), and the undo message. Lua behaviour is changed on purpose.

M4. entities/*/init.lua, 12 entity files: Build/ApplyDupeInfo. PreEntityCopy/PostEntityPaste keep the RD.BuildDupeInfo / ApplyDupeInfo calls but `WireLib.BuildDupeInfo`, `duplicator.StoreEntityModifier(self,"WireDupeInfo",...)` and `WireLib.ApplyDupeInfo(...)` are commented out as a GAP ("an entity of the shim has no wire ports"). Files: base_rd3_entity/init.lua:196-209 (BaseRd3Entity.cs:342,354), base_sb_environment/init.lua:234-236 (BaseSbEnvironment.cs:367,383), rd_ent_valve:179-191 (RdEntValve.cs:300,312), rd_node_valve:188-200 (RdNodeValve.cs:313,325), rd_one_way_valve:210-222 (RdOneWayValve.cs:331,343), rd_pump:356-358 (RdPump.cs:547,559), resource_node:109-121 (ResourceNode.cs:190,202), other_screen:198-203 (OtherScreen.cs:296,309), livable_module (LivableModule.cs:190,203), gyropod_advanced:734 (GyropodAdvanced.cs:1175,1196), sbep_base_docking_clamp:457 (SbepBaseDockingClamp.cs:604,659), sbep_base_door_controller:160 (SbepBaseDoorController.cs:249,275), sbep_elev_housing:279 (SbepElevHousing.cs:382,409), sbep_elev_system (SbepElevSystem.cs:918,957). Wire links of these entities are lost on duplication/paste. Lua comes with the Wiremod slice; ticket should say "depends on a wire-layer BuildDupeInfo for shim entities".

M5. weapons/gmod_tool/stools/sbep_part_spawner.lua:56-58,37 / ents.Create + SetModel + Spawn (SbepPartSpawnerStool.cs:54-61) and gyropod_advanced.lua / wireless_gyropod.lua `ents.Create ... Spawn` (GyropodAdvancedStool.cs:129, WirelessGyropodStool.cs:57), sbep_docking_clamp.lua (SbepDockingClampStool.cs:68), sbep_lift_designer MakeLift (SbepLiftDesignerStool.cs:899-934): Lua sets fields between `ents.Create` and `Spawn()`; C# runs them as a pre-spawn hook of the host. SetPlayer, SetAngles, SetPos, SetModel call counts are lower than in the Lua (mechanical count: 25 dropped calls over 10 stool files), because the host spawns the entity. Same end state if the hook runs, but not the Lua order. Also `duplicator.DoGeneric / DoGenericPhysics` are dropped in MakeFunc of sbep_door, sbep_docking_clamp, sbep_lift_designer, LivableModule, SbepBaseDoor (SbepBaseDoor.cs:812,815; LivableModule.cs:212,214; SbepDoorStool.cs:85,88; SbepDockingClampStool.cs:59,62; SbepLiftDesignerStool.cs:903,906): the generic position/model restoration of a pasted dupe is left to "the engine layer". Unverified that it exists.

## Low

L1. util.PrecacheSound dropped (comment only) in 23 entity files, 53 statements: BaseClimateControl, BaseGravityControl, BaseTerraformer, GeneratorEnergyFusion (Lua lines 4-9, C# 30-35), GeneratorEnergyHydro, GeneratorEnergySteamTurbine, GeneratorGas, GeneratorGasO2hWater, GeneratorGasSteam, GeneratorLiquidHvywater, GeneratorLiquidNitrogen, GeneratorLiquidWater, GeneratorLiquidWater2, GeneratorRecyclerLiqNitrogen, GeneratorRecyclerNitrogen, LivableModule, OtherDispenser, OtherLamp, OtherProbe, OtherScreen, OtherSpotlight, RdPump, StorageCache. The shim has no `util.PrecacheSound`; the convention says add it to the shim as a no-op with the original name instead of commenting the line out. Lua line is always in the first 9 lines of init.lua.

L2. `math.ceil(self.maxsize / 1024)` is replaced by a helper `cm()` in BaseClimateControl.cs:52-53 (50 uses; Lua base_climate_control/init.lua:46,224,229 ... 113 ceil calls) and LivableModule.cs:48-49 (48 uses; livable_module/init.lua:332,344,376 ...). Arithmetic is identical; it is a refactor, which docs/PORTING.md forbids ("Do not improve, merge or simplify"), and it makes line-by-line comparison harder.

L3. autorun/client/cl_caf_autostart.lua:45-47 (`hooks["think"]`, `hooks["think2"]`, `hooks["think3"]`), 125-152 (WriteToDebugFile, ClearDebugFile). The client Lua file has its own `hooks`, `WriteToDebugFile` and `ClearDebugFile`. C# does not translate them into ClCafAutostart.cs: the single server implementation SvCafAutostart.cs:328-353 serves both (`DebugDir => IsClient ? ...`, `hooks` shared, defined at SvCafAutostart.cs:54). One Lua file per C# file is not kept; `DEBUG` message "Filename: " is only in the server file. Client `think` hooks are therefore the same table as the server's.

L4. Lost second return value: `return nil, CAF.GetLangVar("Missing Argument")` (cl_caf_autostart.lua:121,133,144) and `return nil, "Missing Argument"` (sv_caf_autostart.lua:244 and others) are `return null; // nil, "Missing Argument"` in C#. The error text is never returned (C# has single return). Callers in the Lua ignore it, so unobservable today.

L5. sv_caf_autostart.lua:1 `local gmod_version_required = 145`, and the `VERSION < gmod_version_required` error ("CAF: Your gmod is out of date: found version ", also cl_caf_autostart.lua) removed. Documented in SvCafAutostart.cs:39. 145 and the strings do not exist in C#.

L6. sv_caf_autostart.lua:398-405 `kickgarry` block (`ply:Kick("We don't want you here!")` for STEAM_0:1:7099) is a comment (SvCafAutostart.cs:527); kickgarry is false in the Lua, so no behaviour change. sv_caf_autostart.lua:98 "Error making a profile for ..." commented (SvCafAutostart.cs:168): Lua would throw (undefined `ply`), C# is silent. Both deliberate and documented.

L7. caf/core/shared/tool_manifest.lua:9-20 `local files = {...}` (with the typo "ls3_other_ligths") is unused in the Lua and dropped in C#; the loop uses the table of ToolManifest.cs:20-30. Also the load loop is now `Load1(mode)` per mode plus a scratch world (ToolManifest.cs:76-90): control flow differs (the Lua loop runs once at include time, C# per tool-mode on registry load). Behaviour-equivalent but not 1:1.

L8. caf/core/shared/tool_helpers.lua: DTree client panel (lines 196-275 -> ToolHelpers.cs:281, "no DTree in the addon, nodes are recorded as a DTree control"), PrecacheModel (45), CreateConVar (80), `TOOL.Tab = "Custom Addon Framework"` (38, string "CAF_UseTab"), MakeGhostEntity and the ghost update every tick (557; also loses `ent:SetNoDraw(true)` semantics, 524: "the Lua leaves the ghost as it was when nothing is hit: GAP, it is hidden here"). Documented, mostly host work. Same strings "CAF_UseTab" / "Custom Addon Framework" are missing in StartupTool.cs, GravPlate.cs. Lines in startup_tool.lua / grav_plate.lua.

L9. caf/stools/resourcenodes.lua:43 and the `CPPI.GetOwner` branch: C# Resourcenodes.cs:196 "CPPI does not exist in S&box ... only the fallback applies". The CPPI/CPPISetOwner calls (LivableModule, SbepBaseDockingClamp, SbepBaseDoorController, SbepElevSystem, sbep_part_spawner.lua:56-58, 8 sites, 12 call sites in rd3_dev_link*.lua `GetOwner`) have no counterpart. Another thread owns CPPI; this just records that the dropped calls are in these files.

L10. vgui/dverticalpropertysheet.lua:14 `Derma_Hook(PANEL, "Paint", "Paint", "PropertySheet")` is commented out (DverticalPropertysheet.cs:14); `dverticalscroller.lua` DefineControl calls and `dcaf_collapsablecategory.lua:125-131` (AccessorFunc m_iPadding / m_bSizeExpanded ...) are handled by the C# properties; the string "m_iPadding" does not exist. Panels (OtherScreenClInit.cs:184, BaseTerraformerClInit.cs:71, RdPumpClInit.cs:217): `DFrame.Think(self)` replaced by "the engine layer's panel does it".

L11. includes/modules/json.lua error strings absent in Json.cs: `"Invalid number: '%s'"`, `"Invalid input: '%s'"`, `"Invalid comment: %s"`, `"Error reading '%s': %s"`, `"Nil string: '%s'"`, and the type names "thread", "userdata", the pattern `[%z%c\\"/]` (10 strings, json.lua:4-16 region). Probably expressed differently (exceptions with .NET messages, a manual escape). Only observable in error output / on strings with control characters. Needs a side-by-side read; I could not verify the escape table.

L12. Renames of GMod calls instead of the original names (convention: "GMod calls go through one thin shim with the original names"): `WireLib.CreateInputs/CreateOutputs/TriggerOutput` -> `Wire_CreateInputs/Wire_TriggerOutput` (GeneratorEnergyFusion.cs:67-407), `Think` -> `ThinkClient` for client entities (BaseRd3EntityClInit.cs:369, RdEntValveClInit.cs:208, RdNodeValveClInit.cs, BaseSbEnvironmentClInit.cs; the Lua defines ENT:Think only `if Wire_UpdateRenderBounds`), `SendLua(...AddNotify...)` -> `AddNotify(text)`, `owner:PrintMessage(HUD_PRINTTALK, ...)` -> `Chat(...)` (GyropodAdvancedStool.cs:60-72 for gyropod_advanced.lua:31-39; WirelessGyropodStool.cs same, 4 sites), `CAF.GetAddon("Life Support")` -> `LSAddon` (33 sites), `Initialize` of cl_init.lua (gyropod_advanced/cl_init.lua, wireless_gyropod/cl_init.lua: nothing translated, Lua has an empty/commented Initialize), `ENT:PhysicsCollide/OnTakeDamage/Touch/OnRemove` of sbep_base_docking_clamp/init.lua:319-333 are empty in Lua and comments in C# (SbepBaseDockingClamp.cs:490-493: faithful). Names change the call-site greppability only.

## Documented gaps (not deviations of intent, listed so tickets exist)

TODO/GAP inventory, 105 lines in Space/ and Tools/Sbep/, Tools/Rd/ (grep: `GAP|approximat|stand-in|not ported|TODO|FIXME|skipped`). Beyond the ones above:
- Tools/Rd/*.cs (Rd3DevLink, Rd3DevLink2/3/Adv/EnValve/Valve, Rd3Resdebug): `if ( CLIENT ) return true;` lines are "GAP: CLIENT is false in the shim". 22 sites. The client halves of these tools (`if CLIENT then return true end` returns on the client) therefore run server-side.
- Tools/Rd/GravPlate.cs:55,102: duplicator modifiers kept by the engine layer; `hook.Add("CanTool","grav_plate_CanTool")` not called by the host's CanTool (so the override for the tool is not active).
- Space/Caf/ResourcesApi.cs:81: the Lua passes `v.model` as the makefunc of CAF_AddStoolItem; the shim takes a function, so nothing is passed (Lua bug reproduced as "nothing"; fine unless a makefunc was expected).
- Space/Caf/ToolEnts.cs:140: ents.Create/SetModel/SetAngles/SetPos/SetPlayer/Spawn of CAFEnts.MakeEnt done by IToolEnv.MakeWireEnt.
- Space/Sbep/SbepGlobal.cs:67: the Lua's own TODO (no umsg to admins) kept.
- Space/Sbep/SbepBaseDockingClamp.cs:468 and WirelessGyropod.cs:519: Lua comments (FIXME/TODO) kept.
- Space/Rd/ResourceDistributionServer.cs:314: `ents.GetByIndex` only finds shim entities; engine devices registered here are removed by their host (RD removal path differs).
- Tools/Sbep/SbepPartAssemblerStool.cs:232-242: `undo.AddFunction(MoveUndo,...)`, `constraint.NoCollide`, `constraint.Weld` are host GAPs. constraint.NoCollide/Weld are no-ops in the shim (docs/PORTING.md), so assembled SBEP parts are not welded or no-collided until the host provides them. That is player-visible; severity medium once the host call is missing, listed here because the C# calls IToolEnv.NoCollide/Weld.
- Tools/Sbep/SbepPartSpawnerStool.cs:79 `constraint.Weld(SMBProp, trace.Entity, 0, trace.PhysicsBone, 0, collision == 1, false)` same.
- Tools/Sbep/SbepPartSpawnerStool.cs:16,197: ghost entity (`MakeGhostEntity`) is the engine's.
- Space/Ent/OtherProbeClInit.cs:24: `HasOOO` is a never-assigned global in the Lua; kept as nil, so the "Mode:" block is skipped (faithful).

## False positives of the mechanical pass, checked and cleared

Single-quoted strings nested in `SendLua("...")`; `"Life Support"`/`"Resource Distribution"` (replaced by typed addon helper); `shared.lua`/`cl_init.lua` include strings (AddCSLuaFile/include dropped by design); the 90/270/24/64 stool constants (present as `90d` etc.); `1024`, the `ceil` helper (L2); `args[4]` -> `args[3]` in the ButtonHoldThink block (resourcedistribution.lua:1515-1532, correct 0-based translation); SBEP sprite names built from a prefix helper (`A("SWSH","swshblue",42,30)`) in SbepPartAssemblerStool.cs; model/ZUD/ZDD/AT rows of sbep_elev_housing (47/47 match).

## What is not covered

Because the Lua is not a spec I can run, anything that keeps all literals and call names was not examined. Ordering of table fields in `for k,v in pairs()` loops (Lua order is undefined, C# dictionary order differs) was not examined. Client-only draw code (cl_init.lua of other_probe, other_screen, nature_plant, other pumps) was only checked by the literal/call passes. Wiremod-dependent paths (WireLib) are GAPs by design.

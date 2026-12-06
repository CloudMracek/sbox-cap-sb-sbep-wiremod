# Wiremod parity (sources/wiremod_wire)

Rule (CLAUDE.md, docs/PORTING.md): one C# file per Lua file, Lua names, order, constants, comments, on the GMod shim (src/Wire.Core/Gmod). Status words as in docs/spacebuild-parity.md and docs/sbep-parity.md: **translated whole**, **by-reading** (existing C#, written from the behaviour, a candidate for replacement), **missing** (nothing yet), n/a (not a port target). The table is regenerated from the source tree; the C# column names where the behaviour lives today.

## Inventory

464 Lua files, 137380 lines. Counted from the table below on 2026-12-03: translated 20 files / 6119 lines, by-reading 377 / 103989, partial 2 / 1907, missing 53 / 23946, n/a 12 / 1419. (At the start of the inventory: by-reading 393 / 109681, missing 59 / 26280.)

## State of the existing C#

Wiremod was ported before the shim existed, by reading, in a different architecture: engine-free `WireNode` / `WireDevice` classes (src/Wire.Core/WireNode.cs, WireLib.cs, Entities/*.cs), `WireTool` stools (Tools/*.cs) and `Gate` tables (Gates/*.cs), with the E2 language as a C# compiler and runtime (src/Wire.Core/E2). Several entities live in one C# file (Entities/Buttons.cs etc.), not one file per Lua file. The CAP, Spacebuild and SBEP ports run on the shim (scripted `Entity`, `GmodWorld`); they reach wirelib through a handful of shim calls (Wire_CreateInputs / Wire_CreateOutputs / Wire_TriggerOutput, WireLib.TriggerOutput / CreateOutputs / CreateSpecialInputs on a shim entity) and the client globals Wire_Render / Wire_UpdateRenderBounds are nil (gap in Gmod/ShimClientRd.cs). WireLib.BuildDupeInfo / ApplyDupeInfo are open gaps in the SBEP elevator files.

parity/wire.csv holds the older item matrix (entity / stool / gate / e2func rows, status tested: tested means the C# is exercised by Wire.Tests, not that it is a translation).

## Decision: E2 internals

The E2 compiler, parser, tokenizer, preprocessor and the E2 extension libraries (entities/gmod_wire_expression2/base and core, 56k Lua lines counting the libs) are an intentional engine-free reimplementation: E2 runs in Wire.Core against `IGameWorld` fakes, with 2069 e2func rows covered by Wire.Tests (including the corpus tests, parity/e2-corpus-coverage.txt). CORRECTION (checked in base/compiler.lua, 2127 lines): the original does NOT emit Lua source or eval anything (no CompileString/loadstring/RunString in it; CompileString appears only in core/extloader.lua:96 and core/e2tests.lua:68). It builds a tree of closures `function(state) ... end` (RuntimeOperator) and calls registered functions as `op(state, lhs(state), rhs(state))`, so the earlier 'C# has no eval' reason was wrong and a closure-for-closure translation is not ruled out by it. The compiler stays the typed E2Compiler.cs for now because its operators and functions come from the typed C# registry, not from wire_expression2_funcs; whether that is a real exception or work to be done is being decided in the compiler.lua row below. The extension libs are registered by `e2function` declarations over the Lua runtime and are a plain translation target only after the entity layer (E2 chip, wirelink, entity/player libs) sits on the shim; until then they are left as they are. They are marked by-reading in the table so nothing hides, and are not scheduled. The tokenizer, parser and preprocessor are kept as C# but are checked against the original: tools/e2diff runs the Lua files under LuaJIT and diffs a text dump (tokens, AST, directives, messages with traces) against E2Dump over the corpus and random/mutated snippets; rerun with `tools/e2diff/run.sh <tokens|front> [list]` (needs a venv with lupa at /tmp/lv, E2DIFF_VENV).

Registry differential (tools/e2diff/run_ext.sh, `python3 tools/e2diff/cmp_ext.py`): the original core/*.lua, core/custom/*.lua and the CAP stargate.lua run under LuaJIT through extpp/registerFunction semantics; every registered signature, return type, cost (definition-time `__e2getcost`, nil resolved at the file footer, +10 for legacy), argument names, attributes and extension is diffed against E2Registry.CreateStandard(). Status: 0 differences in cost, attributes, argument names and extension. Remaining, both explained: (1) `op:indexset(xeos)` has a different return type in every Lua run (the registration loop takes the type from pairs() order, so there is no stable value to match; the C# registers one per type); (2) the 15 `egpX(xwl:nt)` rows exist in C# but not in the Lua dump, because the harness has no EGP.Objects table (egpobjects.lua:827), not because the original lacks them.

## Order of work

1. wirelib core on the shim: wire_paths.lua, client/cl_wirelib.lua (Wire_Render, Wire_UpdateRenderBounds, Wire_GetWireRenderBounds), server/wirelib.lua, wireshared.lua, wirenet.lua, autorun/wire_load.lua.
2. entities/base_wire_entity.lua (shared, init, cl_init halves) as the base of shim entities.
3. entities, stools, gates in order of use (the ones CAP/Spacebuild/SBEP already call first), then the client files.

Staging note: wire/server/wirelib.lua (the port core: Inputs/Outputs tables, Wire_Link, TriggerOutput) cannot be replaced alone. The 115 entities, the gates, E2 and the engine layer (sbox/Code) all sit on the typed WireNode/WireInput/WireOutput layer, and the shim entities are bridged onto it by SpaceHost. It is replaced together with entities/base_wire_entity.lua and those users, one family at a time, never keeping both paths for a family. Done so far: wire_paths, wirenet, cl_wirelib and the player-table / transform-cache / notify part of wireshared, with tests in Wire.Tests/Wiremod. Family migrated: the shim entities (Lua-shaped ports on the translated wirelib, the engine device fed by the mirror). Families migrated: motion (gmod_wire_gps, gmod_wire_gyroscope, gmod_wire_speedometer) buttons (gmod_wire_button, gmod_wire_dynamic_button), value (gmod_wire_value), numpad (gmod_wire_numpad), lamp (gmod_wire_lamp) and light (gmod_wire_light), translated whole on BaseWireEntity and hosted by WireEntHost (the device spawns the scripted entity, runs ent:Setup with the arguments in RegisterEntityClass order, copies those fields plus the network vars as DT, runs the CLIENT Think on the same instance and mirrors OverlayData.txt as the overlay; ENT:Use gets the caller, an ENTITY output carries the engine entity to the device, ent:ReadCell / WriteCell are forwarded, WireLib.AddNotify reaches the engine player). Not yet: the other typed wire entities, gates and E2 (WireNode).

## Per file (ordered: wirelib core, entities, gates and stools, ZVM, client, rest)

| Lua file | lines | C# today | status |
|---|---:|---|---|
| autorun/wire_load.lua | 150 | Wiremod/WireLoad.cs | partial (the includes translated so far, in Lua order; grows with each file; runs once per world in GmodWorld.For, so CAP-only worlds get the wireshared state too) |
| entities/base_wire_entity.lua | 533 | Wiremod/BaseWireEntity.cs (+ Gmod/ShimBaseWireEntity.cs) | translated whole as the shim class BaseWireEntity : Entity (file level BaseWireEntity.Load / LoadClient, run by WireLoad after the autorun includes): the CLIENT Draw / AddWorldTip / GetWorldTipPositions / DrawWorldTipOutline / DrawWorldTipBody / DrawWorldTip, the HUDPaint, Think and PreDrawHalos hooks, BeingLookedAtByLocalPlayer over base_gmodentity's (translated into the shim with its per-frame trace), DoNormalDraw, ThinkClient, DrawEntityOutline, the legacy GetOverlayText and the wire_overlay_data receiver; the shared SetOverlayText / SetOverlayData / GetOverlayData; the server overlay sync (wire_overlay_request, the player table, the WireOverlayUpdate timer), Initialize with WireDebugName, OnRestore, Build/ApplyDupeInfo, PreEntityCopy, OnEntityCopyTableFinish, EntityLookup, OnDuplicated, PostEntityPaste, LINK_STATUS_* and ColorByLinkStatus; tests in Wire.Tests/Wiremod/BaseWireEntityTests.cs. GAPs: surface.DrawPoly, render.CullMode, draw.NoTexture and halo.Add are logged draw calls the engine layer does not replay yet; IsDormant is always false; FrameNumber / RealFrameTime are set by nobody yet; WireLib.WiringToolRenderAvoid stays nil until wire_adv.lua is translated. Translated entities derive from it and are hosted by Wiremod/WireEntHost.cs (WireEntDevice per class, registered through Wiremod/Entities/WireEntities.cs); the remaining WireDevice entities (Entities/WireDevice.cs) still carry the old overlay path until their family moves |
| wire/client/cl_wirelib.lua | 295 | Wiremod/ClWirelib.cs | translated whole (Wire_Render and Wire_UpdateRenderBounds now set; gaps in Gmod/ShimWirelib.cs: PrintName provider, ITracerBeam for the entsTbl getters) |
| wire/server/sents_registry.lua | 1328 | Wiremod/SentsRegistry.cs | translated whole (WireLib.SentSpawn.Register / Unregister, the 108 register calls in Lua order (gmod_wire_socket twice, the second replaces the first as in GMod), every _preFactory / _postFactory as SentPreFactory / SentPostFactory; run by WireLoad after debuggerlib. Gaps: MakeWireMotor / MakeWireHydraulic (WireLib.MakeWireMotorFn / MakeWireHydraulicFn, set when stools/motor.lua and hydraulic.lua are translated), ComboBox_Wire_FX_Emitter_Options (set by gmod_wire_fx_emitter.lua), constraint.Motor (Gmod/ShimSents.cs, nil until the engine layer has a motor), entity methods of the sents (AddClutch, SetWheelBase...) go through GmodWorld.EntityCall; the E2 side still reads the typed IGameWorld.SentRegistry) |
| wire/server/wirelib.lua | 1757 | Wiremod/Wirelib.cs (head: DataType, PortComparator, TriggerInput, GetDefaultForType, ClearPorts, Remove, Wire_Unlink, Link_Clear), WireLib.cs, WireNode.cs, Entities/WireDevice.cs | partial: head + ParsePortName, AdjustSpecialInputs/Outputs, DisconnectOutput, RetypeInputs/Outputs, Restored, Wire_Link, Link_Start/Node/End/Cancel, WireAll, Weld, BuildDupeInfo/ApplyDupeInfo (+ the Wire_AddWirelink hook), CalcElasticConsts, AddInputAlias/AddOutputAlias, GetVersion + wireversion, IsValidMaterial, CanEditVariable, SetColor, ClampSoundLevel/SoundExists/CheckFont, server Notify/NotifyGroup/NotifyAll translated on Entity overloads (the client notify is now WireLib.ClientNotify; gmstring.GetNormalizedFilepath fixed; game file system, soundscripts and user groups are engine-layer providers on GmodWorld; CreateOutputIterator (LuaOutputIterator: Wire.OutputIterator is the typed one), NumModelSkins, CanModel, MakeWireEnt, CanTool/CanPhysgun/CanPickup/CanPunt/CanUse/CanDamage/CanDrive/CanProperty (no CPPI, so the hook branches), the PatchedDuplicator block and the WireDupeInfo modifier, in Lua order in LoadWirelib; gaps: WireMapInterfaceLookup until wire_map_interface.lua, CreateWirelinkOutput/CreateEntityOutput until stools/wire_adv.lua, duplicator.DoGenericPhysics is a no-op, model validity and skin count are engine providers; CreateSpecialInputs/Outputs, TriggerOutput, RefreshSpecialOutputs, Create/AdjustInputs/Outputs and the Wire_* compat globals (Gmod/ShimWirelib.cs) translated; the shim entities (CAP, Spacebuild, SBEP) are migrated onto them, the legacy Entity bridge (ShimWireLibEntity.cs, the Spacebuild/railgun/stargate-tool stand-ins) is gone; engine layer: _SetInputs/_SetOutputs mirror the port names to WireInputNames/WireOutputNames + OnWirePorts, TriggerOutput raises OnSetWire, the hosts deliver inputs through WireLib.TriggerInput; Entity SetWire/GetWire/CreateWire* are stargate/server/wire_rd.lua), the rest by-reading, the typed wire entities still on the typed layer |
| wire/tool_loader.lua | 753 | Tools/WireTool.cs, Tools/ToolRegistry.cs, Wiremod/ToolLoader.cs, Wiremod/ToolLoaderMarks.cs | translated except host/client parts (WireToolObj fields and Link/Unlink/ClearEntities against the shim entity, WireToolSetup TOOL/open/close/setCategory/setToolMenuIcon/BaseLang/SetupMax/SetupLinking, net WireLinkedEntsRequest + wire_singleplayer_tool_wtfgarry, SendMarks. Gaps: CreateConVars is the toolgun host, DrawToolScreen/surface fonts/spawnmenu option/vgui ControlPresets/DrawHUD lines are client drawing, debug.getinfo SourceFile, SetupSingleplayerClickHacks stub) |
| wire/wire_paths.lua | 111 | Wiremod/WirePaths.cs | translated whole |
| wire/wiregates.lua | 57 | Gates/GateAction.cs, Gates/WireGate.cs, Wiremod/WireGates.cs | translated whole (LoadWireGates: WireGatesSorted by group; wire_banned_gate_categories convar, UpdateBannedGates and its change callback; the gamt table is GateGroup/GateActions in Gates/GateAction.cs. Gap: RunConsoleCommand("spawnmenu_reload") of the CLIENT branch) |
| wire/wirenet.lua | 215 | Wiremod/WireNet.cs | translated whole (server and client Lua states are WireLib.Net and WireLib.NetClient; util.Compress / net streams are identity gaps in the shim) |
| wire/wireshared.lua | 1626 | Wiremod/WireShared.cs, Gmod/ShimWireshared.cs | translated whole (Lua-shaped Inputs/Outputs tables beside the typed WireTypes; WireLib.DT is the Lua-shaped parallel). E2Lib.Function in e2t_infer_tp is nil in the original (e2lib.lua exports the closure metatable as E2Lib.Lambda; grep of sources/ finds no assignment), so closures are not inferred as "f" there either, same in C#. E2Lib.getOwner is wired (GmodWorld.E2LibGetOwner, set by E2Lib.Load() in Wiremod/E2Lib.cs; WireLib.GetOwner calls it; test WireLibGetOwnerIsE2LibGetOwner). Remaining gaps, the shim net is value-based so BytesWritten counts values, the Debugger field is nil until wire_debugger.lua |
| entities/gmod_wire_addressbus.lua | 103 | Wiremod/Entities/GmodWireAddressbus.cs | translated whole on BaseWireEntity (Initialize, Setup, Think data rate, ReadCell / WriteCell over the four Memory inputs, TriggerInput, RegisterEntityClass); legacy WireAddressBus removed; tests in Wire.Tests/Entities/DataDeviceTests.cs. Inputs[].Src of a typed device reaches it as a TypedDeviceEntity proxy (GAP, goes with the last typed device) |
| entities/gmod_wire_adv_emarker.lua | 161 | Wiremod/Entities/GmodWireAdvEmarker.cs | translated whole on BaseWireEntity (CheckEnt, LinkEnt, UnlinkEnt with CallOnRemove, ClearEntities, UpdateOutputs, WireLib.SendMarks, BuildDupeInfo / ApplyDupeInfo, RegisterEntityClass); legacy WireAdvEmarker removed; tests in Wire.Tests/Entities/MarkerTests.cs |
| entities/gmod_wire_adv_input.lua | 105 | Wiremod/Entities/GmodWireAdvInput.cs | translated whole |
| entities/gmod_wire_balloondeployer.lua | 148 | Wiremod/Entities/GmodWireBalloondeployer.cs | translated whole on BaseWireEntity (Setup, TriggerInput, DeployBalloon with TraceLine / CanConstrain / Weld or Rope, RetractBalloon with the balloon_pop effect, PrepareOverlayData, Lenght input alias, sent_deployableballoons alias; shim: ents.Create("gmod_balloon") as GmodBalloon, constraint.CanConstrain / Rope / Weld(5), Entity:DeleteOnRemove(constraint), ColorRand, scripted_ents.Alias; GAP: IGameWorld.CreateBalloon takes owner, position and colour at once, so the balloon owner is not handed to the engine body; the duplicator key is the Lua misspelling BallonType) |
| entities/gmod_wire_buoyancy.lua | 153 | Wiremod/Entities/GmodWireBuoyancy.cs | translated whole on BaseWireEntity (Marks, LinkEnt / UnlinkEnt / ClearEntities, dupe marks, PhysgunDrop / GravGunOnDropped hooks registered; shim: PhysObj:SetBuoyancyRatio; GAP: the engine layer does not raise those two hooks yet) |
| entities/gmod_wire_button.lua | 184 | Wiremod/Entities/GmodWireButton.cs | translated whole on BaseWireEntity (NetworkVar On, CLIENT Initialize / Think with gmod_button's UpdateLever (Gmod/ShimWireEntities.cs, from the sandbox gamemode), Draw and the PreDrawHalos hook; the anims table, Initialize, TriggerInput, Use with the pod caller, Think, Setup, Switch, ShowOutput, RegisterEntityClass); legacy WireButton removed; tests in Wire.Tests/Entities/WireButtonTests.cs. ENT:Setup does not keep the description, so a copy has none (the legacy class kept it). GAPs: the lever pose parameter is stored only; SetSequence keeps the id |
| entities/gmod_wire_cameracontroller.lua | 1128 | Wiremod/Entities/GmodWireCameracontroller.cs | translated whole on BaseWireEntity (server half, nested per-world client half with CalcView / InputMouseApply / PlayerBindPress / NetworkEntityCreated hooks and both net receivers, hispeed ports, vehicle hooks, leave command, old-dupe path; LerpAngle and Matrix in Gmod/ShimCameracontroller.cs, util.TraceHull to the engine hull trace) |
| entities/gmod_wire_cd_disk.lua | 105 | Wiremod/Entities/GmodWireCdDisk.cs | translated whole on BaseWireEntity (geometry from the OBB, dupe info with DiskData<n> tables, Setup / ShowOutput) |
| entities/gmod_wire_cd_lock.lua | 124 | Wiremod/Entities/GmodWireCdLock.cs | translated whole on BaseWireEntity (AttachDisk with NoCollide + Weld, CallOnRemove "wire_cd_remove_on_weld", DoNextThink; shim: constraint.NoCollideConstraint returns the constraint entity, Constraint:DeleteOnRemove; GAP: Constraint:Remove runs its callbacks at once where GMod defers them, so the Disable input guards the Disk reset) |
| entities/gmod_wire_cd_ray.lua | 275 | Wiremod/Entities/GmodWireCdRay.cs | translated whole on BaseWireEntity (Command / WriteBuffer tables, DoJob, Think with the trace, ReadCell / WriteCell; Range is no entity field, as in the Lua duplicator) |
| entities/gmod_wire_characterlcd/cl_init.lua | 669 | client half folded into Entities/Screens.cs | by-reading |
| entities/gmod_wire_characterlcd/init.lua | 263 | Entities/Screens.cs | by-reading |
| entities/gmod_wire_characterlcd/shared.lua | 10 | Entities/Screens.cs | by-reading |
| entities/gmod_wire_clutch.lua | 290 | Wiremod/Entities/GmodWireClutch.cs | translated whole on BaseWireEntity (AddClutch / RemoveClutch / SetClutchFriction / UpdateFriction with the mass save, the delay timer, dupe pairs; shim: constraint.AdvBallsocket returning a constraint with Ent1 / Ent2 / Type; the first ENT:OnRemove is kept as OnRemove_Shadowed because the Lua defines OnRemove twice and the second wins) |
| entities/gmod_wire_colorer.lua | 188 | Entities/Tools.cs | by-reading |
| entities/gmod_wire_consolescreen/cl_init.lua | 734 | client half folded into Entities/Screens.cs | by-reading |
| entities/gmod_wire_consolescreen/init.lua | 296 | Entities/Screens.cs | by-reading |
| entities/gmod_wire_consolescreen/shared.lua | 10 | Entities/Screens.cs | by-reading |
| entities/gmod_wire_cpu.lua | 327 | Entities/ZvmDevices.cs | by-reading |
| entities/gmod_wire_customprop/cl_init.lua | 159 | client half folded into Entities/CustomProp.cs | by-reading |
| entities/gmod_wire_customprop/init.lua | 234 | Entities/CustomProp.cs | by-reading |
| entities/gmod_wire_customprop/shared.lua | 104 | Entities/CustomProp.cs | by-reading |
| entities/gmod_wire_damage_detector.lua | 296 | Entities/Mechanics.cs | by-reading |
| entities/gmod_wire_data_satellitedish.lua | 50 | Wiremod/Entities/GmodWireDataSatellitedish.cs | translated whole on BaseWireEntity (LinkEnt / UnlinkEnt with the WireLib.SendMarks call, ShowOutput, dupe info); the transferer reads Transmitter through TblMember; legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_data_store.lua | 15 | Wiremod/Entities/GmodWireDataStore.cs | translated whole on BaseWireEntity (Values A..H, shared with the transferer through TblMember); legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_data_transferer.lua | 144 | Wiremod/Entities/GmodWireDataTransferer.cs | translated whole on BaseWireEntity (Think trace upwards, BeamLength NetworkVar, store / dish / transferer branches, ReceiveValue); legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_dataplug.lua | 63 | Wiremod/Entities/GmodWireDataplug.cs | translated whole on BaseWireEntity extending gmod_wire_plug (Memory input, Connected output, ReadCell / WriteCell through the socket with the infloop guard); legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_dataport.lua | 66 | Wiremod/Entities/GmodWireDataport.cs | translated whole on BaseWireEntity (Ports / OutPorts, queued writes until Think, ReadCell / WriteCell); legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_datarate.lua | 90 | Wiremod/Entities/GmodWireDatarate.cs | translated whole on BaseWireEntity (smoothed data rates, ReadCell / WriteCell through the Memory entity, LatchStore of typed gates reached with TblMember); legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_datasocket.lua | 135 | Wiremod/Entities/GmodWireDatasocket.cs | translated whole on BaseWireEntity extending gmod_wire_socket (SetMemory, ReadCell / WriteCell with the infloop guard, own client block); legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_detonator.lua | 67 | Entities/Mechanics.cs | by-reading |
| entities/gmod_wire_dhdd.lua | 144 | Wiremod/Entities/GmodWireDhdd.cs | translated whole on BaseWireEntity (Memory table, Size rules, AllowWrite, Think-deferred outputs, BuildDupeInfo / ApplyDupeInfo, ROM); legacy class removed; GAP: the array wire value is a list so table key 0 is not carried through the Data input; tests in Wire.Tests/Entities/DataStorageTests |
| entities/gmod_wire_digitalscreen/cl_init.lua | 352 | client half folded into Entities/Screens.cs | by-reading |
| entities/gmod_wire_digitalscreen/init.lua | 432 | Entities/Screens.cs | by-reading |
| entities/gmod_wire_digitalscreen/shared.lua | 10 | Entities/Screens.cs | by-reading |
| entities/gmod_wire_dual_input.lua | 92 | Wiremod/Entities/GmodWireDualInput.cs | translated whole |
| entities/gmod_wire_dynamic_button.lua | 174 | Wiremod/Entities/GmodWireDynamicButton.cs | translated whole on BaseWireEntity (NetworkVar On, CLIENT Draw and PreDrawHalos hook, Initialize, TriggerInput, Use, Think, Setup with the materials and colours, Switch, ShowOutput, RegisterEntityClass); legacy WireDynamicButton removed |
| entities/gmod_wire_egp/cl_init.lua | 54 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/init.lua | 52 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/egplib/framecontrol.lua | 31 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/egplib/materials.lua | 50 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/egplib/objects.lua | 470 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/egplib/parenting.lua | 280 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/egplib/queuesystem.lua | 143 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/egplib/textlayouter.lua | 335 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/egplib/transmitreceive.lua | 709 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/egplib/umsgsystem.lua | 70 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/egplib/usefulfunctions.lua | 519 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/init.lua | 47 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/3dtracker.lua | 112 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/box.lua | 45 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/boxoutline.lua | 68 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/circle.lua | 64 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/circleoutline.lua | 52 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/line.lua | 86 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/linestrip.lua | 14 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/poly.lua | 161 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/polyoutline.lua | 33 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/roundedbox.lua | 74 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/roundedboxoutline.lua | 30 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/text.lua | 118 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/textlayout.lua | 94 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/wedge.lua | 60 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/lib/objects/wedgeoutline.lua | 31 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp/shared.lua | 19 | Egp/EgpObject.cs, Egp/EgpOps.cs, Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp_emitter.lua | 178 | Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp_hud/cl_init.lua | 26 | client half folded into Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp_hud/huddraw.lua | 270 | Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp_hud/init.lua | 125 | Entities/Egp.cs | by-reading |
| entities/gmod_wire_egp_hud/shared.lua | 16 | Entities/Egp.cs | by-reading |
| entities/gmod_wire_emarker.lua | 83 | Wiremod/Entities/GmodWireEmarker.cs | translated whole on BaseWireEntity (LinkEnt, UnlinkEnt, OnRemove, BuildDupeInfo / ApplyDupeInfo, RegisterEntityClass "Data"); legacy WireEmarker removed; tests in Wire.Tests/Entities/MarkerTests.cs |
| entities/gmod_wire_exit_point.lua | 204 | Entities/Mechanics.cs | by-reading |
| entities/gmod_wire_explosive.lua | 275 | Entities/Weapons.cs | by-reading |
| entities/gmod_wire_extbus.lua | 204 | Wiremod/Entities/GmodWireExtbus.cs | translated whole on BaseWireEntity (control area, device scan with the file-level recursiveCounter, ReadCell / WriteCell); legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_eyepod.lua | 382 | Entities/Vehicles.cs | by-reading |
| entities/gmod_wire_forcer.lua | 137 | Entities/Tools.cs | by-reading |
| entities/gmod_wire_fpga/cl_init.lua | 392 | client half | missing |
| entities/gmod_wire_fpga/init.lua | 985 | Entities/Fpga.cs, Fpga/FpgaGates.cs, Fpga/FpgaData.cs | by-reading |
| entities/gmod_wire_fpga/shared.lua | 145 | Entities/Fpga.cs, Fpga/FpgaGates.cs, Fpga/FpgaData.cs | by-reading |
| entities/gmod_wire_freezer.lua | 187 | Entities/Misc.cs | by-reading |
| entities/gmod_wire_friendslist.lua | 244 | Entities/FriendsAndText.cs | by-reading |
| entities/gmod_wire_fx_emitter.lua | 135 | Entities/Misc.cs | by-reading |
| entities/gmod_wire_gate.lua | 233 | Gates/WireGate.cs | by-reading |
| entities/gmod_wire_gimbal.lua | 139 | Entities/Misc.cs | by-reading |
| entities/gmod_wire_gps.lua | 111 | Wiremod/Entities/GmodWireGps.cs | translated whole on BaseWireEntity (CLIENT Think overlay, Initialize, Setup, Think, TriggerInput, RegisterEntityClass "Data"), hosted by Wiremod/WireEntHost.cs; legacy WireGps removed; tests in Wire.Tests/Entities/MotionSpawnerTests.cs |
| entities/gmod_wire_gpu/cl_gpuvm.lua | 2532 | client VM not ported | missing |
| entities/gmod_wire_gpu/cl_init.lua | 498 | client VM not ported | missing |
| entities/gmod_wire_gpu/init.lua | 408 | Entities/ZvmDevices.cs, Zvm/ (server half only) | by-reading |
| entities/gmod_wire_gpu/shared.lua | 10 | Entities/ZvmDevices.cs, Zvm/ (server half only) | by-reading |
| entities/gmod_wire_gpulib_controller.lua | 88 | Entities/Misc.cs | by-reading |
| entities/gmod_wire_grabber.lua | 196 | Entities/Tools.cs | by-reading |
| entities/gmod_wire_graphics_tablet.lua | 182 | Entities/Displays.cs | by-reading |
| entities/gmod_wire_gyroscope.lua | 79 | Wiremod/Entities/GmodWireGyroscope.cs | translated whole on BaseWireEntity (NetworkVar Out180, CLIENT Think with the rot_yaw / rot_roll pose parameters and the overlay, Setup, Think, RegisterEntityClass "Data", "out180"); legacy WireGyroscope removed. GAP: SetPoseParameter is stored by the shim, the engine layer does not pose the model by it yet |
| entities/gmod_wire_hdd.lua | 330 | Wiremod/Entities/GmodWireHdd.cs | translated whole on BaseWireEntity (block cache, FLASH1 / legacy drive format, write-back from Think and OnRemove); legacy class removed; GAP: file.CreateDir and file.* run on the in-memory data folder; tests in Wire.Tests/Entities/DataStorageTests |
| entities/gmod_wire_holoemitter.lua | 430 | Entities/Holo.cs | by-reading |
| entities/gmod_wire_hologram.lua | 445 | Entities/Holo.cs | by-reading |
| entities/gmod_wire_hologrid.lua | 74 | Wiremod/Entities/GmodWireHologrid.cs | translated whole on BaseWireEntity (Initialize, Setup, TriggerInput, Use, BuildDupeInfo / ApplyDupeInfo, RegisterEntityClass "Data","usegps"); legacy WireHoloGrid removed; tests in Wire.Tests/Entities/MarkerTests.cs. GAP: the client reads NWEntity "reference" (the holoemitter draw), not drawn here |
| entities/gmod_wire_hoverball.lua | 242 | Entities/Constrained.cs | by-reading |
| entities/gmod_wire_hudindicator/cl_init.lua | 281 | client half folded into Entities/HudIndicator.cs | by-reading |
| entities/gmod_wire_hudindicator/init.lua | 390 | Entities/HudIndicator.cs | by-reading |
| entities/gmod_wire_hudindicator/shared.lua | 10 | Entities/HudIndicator.cs | by-reading |
| entities/gmod_wire_hydraulic.lua | 228 | Entities/Constrained.cs | by-reading |
| entities/gmod_wire_igniter.lua | 70 | Entities/Weapons.cs | by-reading |
| entities/gmod_wire_indicator.lua | 240 | Entities/NumpadDevices.cs | by-reading |
| entities/gmod_wire_input.lua | 100 | Wiremod/Entities/GmodWireInput.cs | translated whole |
| entities/gmod_wire_interactiveprop.lua | 499 | Entities/Displays.cs | by-reading |
| entities/gmod_wire_keyboard/cl_init.lua | 65 | client half folded into Entities/Keyboard.cs | by-reading |
| entities/gmod_wire_keyboard/init.lua | 444 | Entities/Keyboard.cs | by-reading |
| entities/gmod_wire_keyboard/remap.lua | 471 | Entities/Keyboard.cs | by-reading |
| entities/gmod_wire_keyboard/shared.lua | 10 | Entities/Keyboard.cs | by-reading |
| entities/gmod_wire_keypad.lua | 245 | Entities/Keypad.cs | by-reading |
| entities/gmod_wire_lamp.lua | 209 | Wiremod/Entities/GmodWireLamp.cs | translated whole on BaseWireEntity (SetupDataTables with the NetworkVarNotify, GetEntityDriveMode, Initialize with the LampModels skin, GetLightInfo, the CLIENT DrawTranslucent sprites, OnVarChanged, Think with its ProjectedTexture, OnRemove, TriggerInput, PrepareOverlayData, Setup, RegisterEntityClass). The LampModels list of the sandbox lamp tool is in ShimLights.cs. The RGB input zeroes the colour, as the Lua does (value.r of a Vector is nil). GAP: the CLIENT realm runs on the same instance, so the notifies are always registered; ProjectedTexture and util.PixelVisible are recorded for the engine layer (GmodWorld.ProjectedTextures, PixelVisibleProvider), which does not realise them yet |
| entities/gmod_wire_las_receiver.lua | 62 | Entities/LasReceiver.cs | by-reading |
| entities/gmod_wire_latch.lua | 209 | Entities/Switches.cs | by-reading |
| entities/gmod_wire_lever.lua | 270 | Entities/Switches.cs | by-reading |
| entities/gmod_wire_light.lua | 282 | Wiremod/Entities/GmodWireLight.cs | translated whole on BaseWireEntity (SetupDataTables, the CLIENT Initialize / GetMyColor / DrawTranslucent / Think with the DynamicLight and wire_light_block / the world tip colour box, the server Initialize, Directional with its env_projectedtexture, Radiant with its light_dynamic, UpdateLight, TriggerInput, Setup, RegisterEntityClass). render.DrawSprite ignores the fifth argument the Lua passes. GAP: env_projectedtexture and light_dynamic are ents.Create entities with their key values, realised only where the engine layer's ents.Create knows the class |
| entities/gmod_wire_locator.lua | 21 | Wiremod/Entities/GmodWireLocator.cs | translated whole on BaseWireEntity (GetBeaconPos / GetBeaconVelocity) |
| entities/gmod_wire_materializer.lua | 57 | Entities/Tools.cs | by-reading |
| entities/gmod_wire_motor.lua | 128 | Entities/Constrained.cs | by-reading |
| entities/gmod_wire_nailer.lua | 110 | Entities/Tools.cs | by-reading |
| entities/gmod_wire_numpad.lua | 125 | Wiremod/Entities/GmodWireNumpad.cs | translated whole on BaseWireEntity (keynames / keyenums / nametoenum, Initialize, ReadCell, WriteCell, TriggerInput through numpad.Activate / Deactivate, Setup with its impulses, NumpadActivate / NumpadDeactivate, Switch, ShowOutput, OnRemove, the WireNumpad_On / Off functions, RegisterEntityClass); legacy WireNumpadDevice removed; tests in Wire.Tests/Entities/SwitchDeviceTests.cs. The numpad module it calls is Gmod/ShimNumpad.cs, translated from GMod's lua/includes/modules/numpad.lua over the world's WireNumpad impulses (the engine's wire_numpad command presses them): impulse arguments plus the player index, removal when the function returns false, Activate's keystate check, FromButton. As in the Lua, a second Setup on the same entity registers a second set of impulses. GAP: the `all` impulses of an invalid player fire only for an invalid presser |
| entities/gmod_wire_oscilloscope.lua | 306 | Entities/Displays.cs | by-reading |
| entities/gmod_wire_output.lua | 66 | Wiremod/Entities/GmodWireOutput.cs | translated whole |
| entities/gmod_wire_painter.lua | 43 | Entities/Tools.cs | by-reading |
| entities/gmod_wire_pixel.lua | 63 | Entities/Displays.cs | by-reading |
| entities/gmod_wire_plug.lua | 200 | Wiremod/Entities/GmodWirePlug.cs | translated whole on BaseWireEntity (ArrayInput / number ports, SetValue, WriteCell / ReadCell, ResendValues / ResetValues); legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_pod.lua | 726 | Entities/Pod.cs | by-reading |
| entities/gmod_wire_radio.lua | 210 | Wiremod/Entities/GmodWireRadio.cs | translated whole on BaseWireEntity (Channel objects, Channels / Secure_Channels tables, Setup, Register / Unregister, NotifyDataRecieved, ReadCell / WriteCell, ShowOutput, OnRestore / OnRemove); legacy class removed; channel tables are process wide as the Lua file locals |
| entities/gmod_wire_ranger.lua | 344 | Entities/Ranger.cs | by-reading |
| entities/gmod_wire_relay.lua | 163 | Wiremod/Entities/GmodWireRelay.cs | translated whole |
| entities/gmod_wire_rt_camera.lua | 224 | Entities/Media.cs | by-reading |
| entities/gmod_wire_rt_screen.lua | 325 | Entities/Media.cs | by-reading |
| entities/gmod_wire_screen.lua | 162 | Entities/Displays.cs | by-reading |
| entities/gmod_wire_sensor.lua | 213 | Wiremod/Entities/GmodWireSensor.cs | translated whole on BaseWireEntity (Setup, Think, ShowOutput, TriggerOutputs, LinkEnt / UnlinkEnt, dupe info); beacons answer GetBeaconPos through Entity:Call, typed devices through TypedDeviceEntity |
| entities/gmod_wire_simple_explosive.lua | 93 | Entities/Weapons.cs | by-reading |
| entities/gmod_wire_socket.lua | 399 | Wiremod/Entities/GmodWireSocket.cs | translated whole on BaseWireEntity (GetClosestPlug, weld with CallOnRemove, dupe info with the delayed weld search, client link helper line). GAP: Vec3:ToScreen has no camera in the shim (GmodWirePlugGap.ToScreen); legacy class removed; tests in Wire.Tests/Entities (DataDeviceTests, DataStorageTests) |
| entities/gmod_wire_soundemitter.lua | 206 | Entities/Media.cs | by-reading |
| entities/gmod_wire_spawner.lua | 255 | Entities/Spawner.cs | by-reading |
| entities/gmod_wire_speedometer.lua | 70 | Wiremod/Entities/GmodWireSpeedometer.cs | translated whole on BaseWireEntity (Initialize, Setup, Think, PrepareOverlayData, RegisterEntityClass "Data", "z_only", "AngVel"); legacy WireSpeedometer removed; the stool hands Setup its values under those names |
| entities/gmod_wire_spu/cl_init.lua | 205 | client VM not ported | missing |
| entities/gmod_wire_spu/cl_spuvm.lua | 466 | client VM not ported | missing |
| entities/gmod_wire_spu/init.lua | 354 | Entities/ZvmDevices.cs, Zvm/ (server half only) | by-reading |
| entities/gmod_wire_spu/shared.lua | 10 | Entities/ZvmDevices.cs, Zvm/ (server half only) | by-reading |
| entities/gmod_wire_target_finder.lua | 518 | Wiremod/Entities/GmodWireTargetFinder.cs | translated whole on BaseWireEntity (Setup with the 29 duplicator keys, Think scan, IsTargeted / IsOnHold, SelectorNext, TargetPainter, GetBeaconPos / GetBeaconVelocity; shim: Entity.IsEFlagSet (GAP: no eflags, always false), EFL_SERVER_ONLY, Player:SteamID64, Player:GetName is Nick; the two max ConVars are also made in Load) |
| entities/gmod_wire_teleporter.lua | 338 | Entities/Teleporter.cs | by-reading |
| entities/gmod_wire_textentry.lua | 300 | Entities/TextDevices.cs | by-reading |
| entities/gmod_wire_textreceiver.lua | 160 | Entities/TextDevices.cs | by-reading |
| entities/gmod_wire_textscreen.lua | 312 | Entities/FriendsAndText.cs | by-reading |
| entities/gmod_wire_thruster.lua | 299 | Entities/Thrusters.cs | by-reading |
| entities/gmod_wire_trail.lua | 49 | Entities/Media.cs | by-reading |
| entities/gmod_wire_trigger.lua | 103 | Entities/Detectors.cs | by-reading |
| entities/gmod_wire_trigger_entity.lua | 63 | Entities/Detectors.cs | by-reading |
| entities/gmod_wire_turret.lua | 164 | Entities/Weapons.cs | by-reading |
| entities/gmod_wire_twoway_radio.lua | 178 | Wiremod/Entities/GmodWireTwowayRadio.cs | translated whole on BaseWireEntity (RadioLink, ReceiveRadio, LinkEnt / UnlinkEnt, ShowOutput, dupe info; the Lua self.Other.UnlinkEnt() call without self is kept as a call on nil); legacy class removed |
| entities/gmod_wire_user.lua | 44 | Entities/Detectors.cs | by-reading |
| entities/gmod_wire_value.lua | 153 | Wiremod/Entities/GmodWireValue.cs | translated whole on BaseWireEntity (Initialize, types_lookup, SetupLegacy, the parsers with their Lua patterns, ParseValue, Setup with the in-place DataType upper-casing and the Gmod12 ValueN names, ReadCell, RegisterEntityClass); legacy WireValue removed; ValueEntry is the { DataType, Value } row; tests in Wire.Tests/Entities/WireValueTests.cs. The host forwards ent.ReadCell, hands VECTOR2/VECTOR4 tables to the device as double[] and delivers WireLib.AddNotify (net wire_addnotify) to the engine player |
| entities/gmod_wire_vectorthruster.lua | 296 | Entities/Thrusters.cs | by-reading |
| entities/gmod_wire_vehicle.lua | 83 | Entities/Vehicles.cs | by-reading |
| entities/gmod_wire_watersensor.lua | 23 | Entities/Vehicles.cs | by-reading |
| entities/gmod_wire_waypoint.lua | 103 | Wiremod/Entities/GmodWireWaypoint.cs | translated whole on BaseWireEntity (waypoints tables, SetNextWaypoint, OnRemove, GetBeaconPos); GAP: the client Draw (physbeam) is not exercised by tests |
| entities/gmod_wire_weight.lua | 37 | Entities/Mechanics.cs | by-reading |
| entities/gmod_wire_wheel.lua | 191 | Entities/Constrained.cs | by-reading |
| entities/info_wiremapinterface/convert.lua | 281 | Entities/MapInterface.cs | by-reading |
| entities/info_wiremapinterface/entitycontrol.lua | 304 | Entities/MapInterface.cs | by-reading |
| entities/info_wiremapinterface/entityoverride.lua | 868 | Entities/MapInterface.cs | by-reading |
| entities/info_wiremapinterface/gmodoutputs.lua | 76 | Entities/MapInterface.cs | by-reading |
| entities/info_wiremapinterface/init.lua | 654 | Entities/MapInterface.cs | by-reading |
| entities/info_wiremapinterface/io.lua | 941 | Entities/MapInterface.cs | by-reading |
| entities/info_wiremapinterface/networking.lua | 100 | Entities/MapInterface.cs | by-reading |
| entities/info_wiremapinterface/savestate.lua | 308 | Entities/MapInterface.cs | by-reading |
| entities/info_wiremapinterface_savestate/init.lua | 188 | Entities/MapInterface.cs | by-reading |
| weapons/gmod_tool/stools/wire_adv.lua | 1358 | Tools/WireAdv.cs | by-reading; the SERVER block is translated (Wiremod/WireAdvServer.cs: CreateWirelinkOutput / CreateEntityOutput duplicator modifiers, remove*Output, wireAdvUpload / Unwire / RemoveUGLinks, the wire_adv_upload receiver). Gap: WireLib.DT.WIRELINK is made by E2 registerType (core/init.lua) which does not feed WireLib.DT yet, so creating a wirelink output on a real entity needs it |
| weapons/gmod_tool/stools/wire_debugger.lua | 475 | Tools/WireDebuggerHud.cs | by-reading |
| weapons/gmod_tool/stools/wire_namer.lua | 68 | Tools/Tools/GroupEWire.cs | by-reading |
| weapons/laserpointer/cl_init.lua | 57 | - | missing |
| weapons/laserpointer/init.lua | 38 | - | missing |
| weapons/laserpointer/shared.lua | 75 | - | missing |
| weapons/remotecontroller.lua | 130 | - | missing |
| wire/cpu_gates/arithmetic.lua | 115 | CPU gate tables (cpugates.lua) not ported as Lua tables; ZVM opcodes cover the machine | missing |
| wire/cpu_gates/bit_operations.lua | 45 | CPU gate tables (cpugates.lua) not ported as Lua tables; ZVM opcodes cover the machine | missing |
| wire/cpu_gates/conversion.lua | 195 | CPU gate tables (cpugates.lua) not ported as Lua tables; ZVM opcodes cover the machine | missing |
| wire/cpu_gates/logic.lua | 244 | CPU gate tables (cpugates.lua) not ported as Lua tables; ZVM opcodes cover the machine | missing |
| wire/cpu_gates/memory.lua | 70 | CPU gate tables (cpugates.lua) not ported as Lua tables; ZVM opcodes cover the machine | missing |
| wire/cpu_gates/selection.lua | 149 | CPU gate tables (cpugates.lua) not ported as Lua tables; ZVM opcodes cover the machine | missing |
| wire/cpugates.lua | 38 | - | missing |
| wire/cpulib.lua | 1637 | Zvm/ZvmChips.cs, Wiremod/CpuLib.cs (instruction table, hooks), Wiremod/Hlzasm/CpuLibLua.cs (Lua view for the compiler) | partial |
| wire/cpulib_example_extension.lua | 81 | - | missing |
| wire/default_data_generator.lua | 38 | - | missing |
| wire/flir.lua | 214 | - | missing |
| wire/fpga_gates/constants.lua | 81 | Fpga/FpgaGates.cs | by-reading |
| wire/fpga_gates/execution.lua | 311 | Fpga/FpgaGates.cs | by-reading |
| wire/fpga_gates/io.lua | 183 | Fpga/FpgaGates.cs | by-reading |
| wire/fpgagates.lua | 38 | Fpga/FpgaGates.cs | by-reading |
| wire/fx_emitter_default.lua | 101 | - | missing |
| wire/gates/angle.lua | 346 | Gates/AngleGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/arithmetic.lua | 431 | Gates/ArithmeticGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/array.lua | 153 | Gates/ArrayGates.cs | by-reading |
| wire/gates/bitwise.lua | 73 | Gates/BitwiseGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/comparison.lua | 113 | Gates/ComparisonGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/entity.lua | 1277 | Gates/EntityGates.cs | by-reading |
| wire/gates/find.lua | 145 | Gates/FindGates.cs | by-reading |
| wire/gates/highspeed.lua | 44 | Gates/HighspeedGates.cs | by-reading |
| wire/gates/logic.lua | 141 | Gates/LogicGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/memory.lua | 453 | Gates/MemoryGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/rangerdata.lua | 215 | Gates/RangerGates.cs | by-reading |
| wire/gates/selection.lua | 157 | Gates/SelectionGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/serverinfo.lua | 117 | Gates/ServerInfoGates.cs | by-reading |
| wire/gates/string.lua | 423 | Gates/StringGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/time.lua | 344 | Gates/TimeGates.cs | by-reading |
| wire/gates/trig.lua | 208 | Gates/TrigGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/unitconv.lua | 60 | Gates/UnitConvGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gates/vector.lua | 718 | Gates/VectorGates.cs | by-reading, diff-tested (tools/gatediff: every gate output + label over value pools, LuaJIT vs C#, identical bar harness artefacts) |
| wire/gpulib.lua | 869 | - | missing |
| wire/server/debuggerlib.lua | 161 | Wiremod/Debuggerlib.cs | translated whole (WireLib.Debugger.formatPort with its __index default, registerDebuggerFormat; loaded by WireLoad after wirelib; formatPort.BONE is nil at load as in GMod, e2_tostring_bone is a world global nil until core/bone.lua is translated; the debugger stool still formats through its own copies in Tools/WireDebuggerHud.cs and Tools/GroupEWire.cs until wire_debugger.lua is translated) |
| wire/server/wire_map_interface.lua | 63 | Wiremod/WireMapInterface.cs | translated whole (WireMapInterfaceValidateId, the WireMapInterfaceLookup table with add/remove/getBy*, set by WireLoad, read by wirelib's ApplyDupeInfo lookup; the Lua remove() leaves entsBySpawnID in place, kept; Entity:RemoveCallOnRemove added to the shim; nothing calls add until entities/info_wiremapinterface is translated, its C# Entities/MapInterface.cs is on the typed layer) |
| wire/sh_modelplug.lua | 71 | Wiremod/ShModelplug.cs | translated whole (ModelPlug.ListAddModels/ListAddGenerics, the Wire_Socket_Models list, hook ModelPlugLuaRefresh; loaded first by WireLoad; the plug/socket entity and both tools read the list through WireSocketModels instead of their three hand copies; Menu/ModelMap.cs is the engine model resolver, not this file) |
| wire/stools/7seg.lua | 112 | Tools/GroupATools1.cs | by-reading |
| wire/stools/addressbus.lua | 72 | Tools/GroupATools1.cs | by-reading |
| wire/stools/adv_emarker.lua | 22 | Tools/GroupATools1.cs | by-reading |
| wire/stools/adv_input.lua | 53 | Tools/GroupATools1.cs | by-reading |
| wire/stools/balloondeployer.lua | 36 | Tools/GroupATools1.cs | by-reading |
| wire/stools/buoyancy.lua | 29 | Tools/GroupATools1.cs | by-reading |
| wire/stools/button.lua | 51 | Tools/ToolsGroupA.cs | by-reading |
| wire/stools/cam.lua | 75 | Tools/GroupATools1.cs | by-reading |
| wire/stools/cd_disk.lua | 53 | Tools/GroupATools1.cs | by-reading |
| wire/stools/cd_ray.lua | 80 | Tools/GroupATools1.cs | by-reading |
| wire/stools/characterlcd.lua | 73 | Tools/GroupATools1.cs | by-reading |
| wire/stools/clutch.lua | 310 | Tools/GroupEPhysics.cs | by-reading |
| wire/stools/colorer.lua | 33 | Tools/GroupATools1.cs | by-reading |
| wire/stools/consolescreen.lua | 32 | Tools/GroupATools1.cs | by-reading |
| wire/stools/cpu.lua | 498 | Tools/GroupEChips.cs | by-reading |
| wire/stools/damage_detector.lua | 32 | Tools/GroupATools1.cs | by-reading |
| wire/stools/data_satellitedish.lua | 18 | Tools/GroupATools2.cs | by-reading |
| wire/stools/data_store.lua | 21 | Tools/GroupATools2.cs | by-reading |
| wire/stools/data_transferer.lua | 39 | Tools/GroupATools2.cs | by-reading |
| wire/stools/dataplug.lua | 88 | Tools/GroupATools2.cs | by-reading |
| wire/stools/dataport.lua | 20 | Tools/GroupATools2.cs | by-reading |
| wire/stools/datarate.lua | 20 | Tools/GroupATools2.cs | by-reading |
| wire/stools/detonator.lua | 35 | Tools/GroupATools2.cs | by-reading |
| wire/stools/dhdd.lua | 24 | Tools/GroupATools2.cs | by-reading |
| wire/stools/digitalscreen.lua | 35 | Tools/GroupATools2.cs | by-reading |
| wire/stools/dual_input.lua | 59 | Tools/GroupATools2.cs | by-reading |
| wire/stools/dynamic_button.lua | 90 | Tools/GroupATools2.cs | by-reading |
| wire/stools/egp.lua | 402 | Tools/GroupEChips.cs | by-reading |
| wire/stools/emarker.lua | 22 | Tools/ToolsGroupB.cs | by-reading |
| wire/stools/exit_point.lua | 21 | Tools/ToolsGroupB.cs | by-reading |
| wire/stools/explosive.lua | 83 | Tools/ToolsGroupB.cs | by-reading |
| wire/stools/expression2.lua | 1099 | Tools/GroupEChips.cs | by-reading |
| wire/stools/extbus.lua | 16 | Tools/ToolsGroupB.cs | by-reading |
| wire/stools/eyepod.lua | 160 | Tools/ToolsGroupB.cs | by-reading |
| wire/stools/forcer.lua | 43 | Tools/ToolsGroupB.cs | by-reading |
| wire/stools/fpga.lua | 370 | Tools/GroupEChips.cs | by-reading |
| wire/stools/freezer.lua | 20 | Tools/ToolsGroupB.cs | by-reading |
| wire/stools/friendslist.lua | 297 | Tools/GroupB2.cs | by-reading |
| wire/stools/fx_emitter.lua | 41 | Tools/GroupB2.cs | by-reading |
| wire/stools/gates.lua | 331 | Tools/GroupEPhysics.cs | by-reading |
| wire/stools/gimbal.lua | 25 | Tools/GroupB2.cs | by-reading |
| wire/stools/gps.lua | 22 | Tools/GroupB2.cs | by-reading |
| wire/stools/gpu.lua | 244 | Tools/GroupEChips.cs | by-reading |
| wire/stools/gpulib_switcher.lua | 23 | Tools/GroupB2.cs | by-reading |
| wire/stools/grabber.lua | 42 | Tools/GroupB2.cs | by-reading |
| wire/stools/graphics_tablet.lua | 48 | Tools/GroupB2.cs | by-reading |
| wire/stools/gyroscope.lua | 27 | Tools/GroupB2.cs | by-reading |
| wire/stools/hdd.lua | 315 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/holoemitter.lua | 71 | Tools/GroupB2.cs | by-reading |
| wire/stools/hologrid.lua | 74 | Tools/GroupB2.cs | by-reading |
| wire/stools/hoverball.lua | 46 | Tools/GroupB2.cs | by-reading |
| wire/stools/hudindicator.lua | 394 | Tools/GroupEPhysics.cs | by-reading |
| wire/stools/hydraulic.lua | 209 | Tools/GroupEPhysics.cs | by-reading |
| wire/stools/igniter.lua | 36 | Tools/GroupB3.cs | by-reading |
| wire/stools/indicator.lua | 121 | Tools/GroupB3.cs | by-reading |
| wire/stools/input.lua | 44 | Tools/GroupB3.cs | by-reading |
| wire/stools/interactiveprop.lua | 32 | Tools/GroupB3.cs | by-reading |
| wire/stools/keyboard.lua | 59 | Tools/GroupB3.cs | by-reading |
| wire/stools/keypad.lua | 53 | Tools/GroupB3.cs | by-reading |
| wire/stools/lamp.lua | 153 | Tools/GroupCTools.cs | by-reading |
| wire/stools/las_receiver.lua | 20 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/latch.lua | 103 | Tools/GroupCTools.cs | by-reading |
| wire/stools/lever.lua | 34 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/light.lua | 142 | Tools/GroupCTools.cs | by-reading |
| wire/stools/locator.lua | 20 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/materializer.lua | 59 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/motor.lua | 226 | Tools/GroupEPhysics.cs | by-reading |
| wire/stools/nailer.lua | 31 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/numpad.lua | 37 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/oscilloscope.lua | 31 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/output.lua | 35 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/painter.lua | 77 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/pixel.lua | 21 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/plug.lua | 128 | Tools/GroupCTools.cs | by-reading |
| wire/stools/pod.lua | 23 | Tools/GroupCTools.cs | by-reading |
| wire/stools/radio.lua | 37 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/ranger.lua | 77 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/relay.lua | 107 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/rom.lua | 33 | Tools/GroupCTools.cs | by-reading |
| wire/stools/rt_camera.lua | 75 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/rt_screen.lua | 46 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/screen.lua | 64 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/sensor.lua | 51 | Tools/GroupCTools.cs | by-reading |
| wire/stools/simple_explosive.lua | 46 | Tools/ToolsGroupC.cs | by-reading |
| wire/stools/soundemitter.lua | 96 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/spawner.lua | 78 | Tools/GroupDSpecial.cs | by-reading |
| wire/stools/speedometer.lua | 31 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/spu.lua | 226 | Tools/GroupEChips.cs | by-reading |
| wire/stools/target_finder.lua | 136 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/teleporter.lua | 43 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/textentry.lua | 38 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/textreceiver.lua | 112 | Tools/GroupDSpecial.cs | by-reading |
| wire/stools/textscreen.lua | 146 | Tools/GroupDSpecial.cs | by-reading |
| wire/stools/thruster.lua | 164 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/trail.lua | 28 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/trigger.lua | 134 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/turret.lua | 76 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/twoway_radio.lua | 19 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/user.lua | 30 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/value.lua | 465 | Tools/GroupDSpecial.cs | by-reading |
| wire/stools/vehicle.lua | 19 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/vthruster.lua | 245 | Tools/GroupEPhysics.cs | by-reading |
| wire/stools/watersensor.lua | 23 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/waypoint.lua | 96 | Tools/GroupDSpecial.cs | by-reading |
| wire/stools/weight.lua | 30 | Tools/ToolsGroupD.cs | by-reading |
| wire/stools/wheel.lua | 120 | Tools/GroupDSpecial.cs | by-reading |
| wire/timedpairs.lua | 94 | Wiremod/Timedpairs.cs | translated whole (server state WireLib.*, client state WireLib.Client.*, per world; loaded by WireLoad; WireTimers.cs is the GMod timer library, not this file; gap: nothing raises PostRenderVGUI yet, so the client table does not tick) |
| wire/von.lua | 822 | Wiremod/Von.cs | translated whole (WireLib.von.serialize/deserialize with the jobstate and checkRecursion references; a deserialized table is a Dictionary<object, object?> with double number keys; errors carry "lua/wire/von.lua:LINE:"; E2Lib/SerializationLib.cs still holds its own by-reading vON reader/writer over E2 tables until core/serialization.lua is translated) |
| wire/wiremonitors.lua | 271 | Entities/Screens.cs | by-reading |
| entities/gmod_wire_expression2/base/compiler.lua | 2127 | E2/E2Compiler.cs, a documented exception to 1:1 (see "compiler.lua exception" below) | compile-time behaviour checked differentially against the original under LuaJIT (113 corpus files + 3000 fuzz files identical: warnings, global variable types, user function and method signatures, registered events, error text and trace); runtime semantics by-reading plus Wire.Tests |
| entities/gmod_wire_expression2/base/debug.lua | 106 | E2/Debug.cs (Trace, Warning, Error with debug/display/stitch, %q quoting as LuaJIT) | translated whole; messages and traces are covered by the front-end and compiler differentials (the dumps print Trace and Error text from both sides) |
| entities/gmod_wire_expression2/base/parser.lua | 1116 | intentional engine-free reimplementation: E2/Parser.cs (see decision below) | by-reading; front end proven identical to the original Lua under LuaJIT 2.1 by tools/e2diff/run.sh (tokens: 113 corpus files + 3000 fuzz; front = preprocessor+tokenizer+parser: 113 corpus + 3000 fragment fuzz + 3000 corpus-mutation fuzz, tokens, AST, directives, warnings, errors, traces, quick fixes all equal) |
| entities/gmod_wire_expression2/base/preprocessor.lua | 664 | intentional engine-free reimplementation: E2/PreProcessor.cs (see decision below) | by-reading; front end proven identical to the original Lua under LuaJIT 2.1 by tools/e2diff/run.sh (tokens: 113 corpus files + 3000 fuzz; front = preprocessor+tokenizer+parser: 113 corpus + 3000 fragment fuzz + 3000 corpus-mutation fuzz, tokens, AST, directives, warnings, errors, traces, quick fixes all equal) |
| entities/gmod_wire_expression2/base/tokenizer.lua | 510 | intentional engine-free reimplementation: E2/Tokenizer.cs (see decision below) | by-reading; front end proven identical to the original Lua under LuaJIT 2.1 by tools/e2diff/run.sh (tokens: 113 corpus files + 3000 fuzz; front = preprocessor+tokenizer+parser: 113 corpus + 3000 fragment fuzz + 3000 corpus-mutation fuzz, tokens, AST, directives, warnings, errors, traces, quick fixes all equal) |
| entities/gmod_wire_expression2/cl_init.lua | 223 | Entities/E2Linkable.cs, E2/E2Chip.cs (the entity is WireDevice based) | by-reading |
| entities/gmod_wire_expression2/core/angle.lua | 411 | intentional engine-free reimplementation: E2/Lib/AngleLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/array.lua | 596 | intentional engine-free reimplementation: E2/Lib/ArrayLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/bitwise.lua | 83 | intentional engine-free reimplementation: E2/Lib/BitwiseLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/bone.lua | 417 | intentional engine-free reimplementation: E2/Lib/BoneLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/chat.lua | 167 | intentional engine-free reimplementation: E2/Lib/ChatLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/cl_console.lua | 11 | intentional engine-free reimplementation: E2/Lib/ConsoleLib.cs | by-reading |
| entities/gmod_wire_expression2/core/cl_debug.lua | 58 | intentional engine-free reimplementation: E2/Lib/DebugLib.cs | by-reading |
| entities/gmod_wire_expression2/core/cl_files.lua | 105 | intentional engine-free reimplementation: E2/Lib/FilesLib.cs | by-reading |
| entities/gmod_wire_expression2/core/cl_hologram.lua | 77 | intentional engine-free reimplementation: E2/Lib/HologramLib.cs | by-reading |
| entities/gmod_wire_expression2/core/cl_player.lua | 13 | intentional engine-free reimplementation: E2/Lib/PlayerLib.cs | by-reading |
| entities/gmod_wire_expression2/core/color.lua | 324 | intentional engine-free reimplementation: E2/Lib/ColorLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/compat.lua | 123 | intentional engine-free reimplementation: E2/Lib/CompatLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/complex.lua | 423 | intentional engine-free reimplementation: E2/Lib/ComplexLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/console.lua | 137 | intentional engine-free reimplementation: E2/Lib/ConsoleLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/constraint.lua | 322 | intentional engine-free reimplementation: E2/Lib/ConstraintLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/core.lua | 317 | intentional engine-free reimplementation: E2/Lib/CoreLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/custom.lua | 3 | E2/E2Registry.cs, E2/Registry.cs (registry and loader are C# attributes and static tables; intentional engine-free) | by-reading |
| entities/gmod_wire_expression2/core/custom/cl_constraintcore.lua | 48 | intentional engine-free reimplementation: E2/Lib/ConstraintCoreLib.cs | by-reading |
| entities/gmod_wire_expression2/core/custom/cl_prop.lua | 151 | intentional engine-free reimplementation: E2/Lib/PropLib.cs | by-reading |
| entities/gmod_wire_expression2/core/custom/cl_remoteupload.lua | 9 | intentional engine-free reimplementation: E2/Lib/RemoteUploadLib.cs | by-reading |
| entities/gmod_wire_expression2/core/custom/cl_wiring.lua | 7 | intentional engine-free reimplementation: E2/Lib/WiringLib.cs | by-reading |
| entities/gmod_wire_expression2/core/custom/constraintcore.lua | 691 | intentional engine-free reimplementation: E2/Lib/ConstraintCoreLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/custom/effects.lua | 191 | intentional engine-free reimplementation: E2/Lib/EffectsLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/custom/prop.lua | 1911 | intentional engine-free reimplementation: E2/Lib/PropLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/custom/remoteupload.lua | 86 | intentional engine-free reimplementation: E2/Lib/RemoteUploadLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/custom/wiring.lua | 157 | intentional engine-free reimplementation: E2/Lib/WiringLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/damage.lua | 155 | intentional engine-free reimplementation: E2/Lib/DamageLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/datasignal.lua | 431 | intentional engine-free reimplementation: E2/Lib/DataSignalLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/debug.lua | 560 | intentional engine-free reimplementation: E2/Lib/DebugLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/e2doc.lua | 233 | E2/E2Registry.cs, E2/Registry.cs (registry and loader are C# attributes and static tables; intentional engine-free) | by-reading |
| entities/gmod_wire_expression2/core/e2lib.lua | 1472 | Wiremod/E2Lib.cs (Lua-shaped on the shim: e2TypeNameToLuaTypeID, fixDefault, getHash, typeName, splitType, generate_signature, replace_function, validPhysics, getOwner, isFriend, isOwner, canModifyPlayer, filterList, the extension list with sql status, PrettyList, isValidFileWritePath), E2/Lexicon.cs + E2/Debug.cs + E2/E2Runtime.cs + E2/E2Frontend.cs (tokens, errorHandler, limitString, RuntimeContext, compileScript); typed registry E2/E2Registry.cs, E2/Registry.cs | translated whole for the shim-side part (43 tests in Wire.Tests/Wiremod/E2LibTests.cs, expectations from the original under LuaJIT: typeName, splitType, generate_signature, limitString, filterList, extension list, PrettyList); by-reading for the rest. Gaps: the net/concommand extension commands, wire_expression2_reload, UpdateClientsideExtensionsList |
| entities/gmod_wire_expression2/core/e2tests.lua | 105 | E2/E2Registry.cs, E2/Registry.cs (registry and loader are C# attributes and static tables; intentional engine-free) | by-reading |
| entities/gmod_wire_expression2/core/easings.lua | 14 | E2/Lib/EasingsLib.cs (30 easeX(n); registry row checked against the original under LuaJIT by tools/e2diff/run_ext.sh. GAP: math.ease is GMod engine Lua, not in sources/, so the formulas are the easings.net ones; endpoints tested only) | translated whole |
| entities/gmod_wire_expression2/core/egpfunctions.lua | 1343 | intentional engine-free reimplementation: E2/Lib/EgpLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/egpobjects.lua | 869 | intentional engine-free reimplementation: E2/Lib/EgpObjectLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/entity.lua | 1506 | intentional engine-free reimplementation: E2/Lib/EntityLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/extloader.lua | 190 | E2/E2Registry.cs, E2/Registry.cs (registry and loader are C# attributes and static tables; intentional engine-free) | by-reading |
| entities/gmod_wire_expression2/core/extpp.lua | 311 | E2/E2Registry.cs, E2/Registry.cs (registry and loader are C# attributes and static tables; intentional engine-free) | by-reading |
| entities/gmod_wire_expression2/core/files.lua | 492 | intentional engine-free reimplementation: E2/Lib/FilesLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/find.lua | 1070 | intentional engine-free reimplementation: E2/Lib/FindLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/functions.lua | 53 | intentional engine-free reimplementation: E2/Lib/FunctionsLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/gametick.lua | 45 | intentional engine-free reimplementation: E2/Lib/GameTickLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/globalvars.lua | 415 | intentional engine-free reimplementation: E2/Lib/GlobalVarsLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/hologram.lua | 1673 | intentional engine-free reimplementation: E2/Lib/HologramLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/http.lua | 146 | intentional engine-free reimplementation: E2/Lib/HttpLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/init.lua | 446 | E2/E2Registry.cs, E2/Registry.cs (registry and loader are C# attributes and static tables; intentional engine-free) | by-reading |
| entities/gmod_wire_expression2/core/matrix.lua | 1437 | intentional engine-free reimplementation: E2/Lib/MatrixLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/npc.lua | 172 | intentional engine-free reimplementation: E2/Lib/NpcLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/number.lua | 614 | intentional engine-free reimplementation: E2/Lib/NumberLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/player.lua | 1125 | intentional engine-free reimplementation: E2/Lib/PlayerLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/quaternion.lua | 727 | intentional engine-free reimplementation: E2/Lib/QuaternionLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/ranger.lua | 606 | intentional engine-free reimplementation: E2/Lib/RangerLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/remote.lua | 30 | intentional engine-free reimplementation: E2/Lib/RemoteLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/selfaware.lua | 369 | intentional engine-free reimplementation: E2/Lib/SelfAwareLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/serialization.lua | 464 | intentional engine-free reimplementation: E2/Lib/SerializationLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/serverinfo.lua | 107 | intentional engine-free reimplementation: E2/Lib/ServerInfoLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/signal.lua | 273 | intentional engine-free reimplementation: E2/Lib/SignalLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/sound.lua | 339 | intentional engine-free reimplementation: E2/Lib/SoundLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/steamidconv.lua | 15 | intentional engine-free reimplementation: E2/Lib/SteamIdConvLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/string.lua | 557 | intentional engine-free reimplementation: E2/Lib/StringLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/table.lua | 1314 | intentional engine-free reimplementation: E2/Lib/TableLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/timer.lua | 467 | intentional engine-free reimplementation: E2/Lib/TimerLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/unitconv.lua | 31 | intentional engine-free reimplementation: E2/Lib/UnitConvLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/vector.lua | 744 | intentional engine-free reimplementation: E2/Lib/VectorLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/vector2.lua | 987 | intentional engine-free reimplementation: E2/Lib/Vector2Lib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/weapon.lua | 255 | intentional engine-free reimplementation: E2/Lib/WeaponLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/core/wirelink.lua | 668 | intentional engine-free reimplementation: E2/Lib/WirelinkLib.cs (E2 library, see decision below) | by-reading |
| entities/gmod_wire_expression2/init.lua | 991 | Entities/E2Linkable.cs, E2/E2Chip.cs (the entity is WireDevice based) | by-reading |
| entities/gmod_wire_expression2/shared.lua | 30 | Entities/E2Linkable.cs, E2/E2Chip.cs (the entity is WireDevice based) | by-reading |
| autorun/netstream.lua | 434 | - | missing |
| effects/jump_in.lua | 38 | Cap/Effects/JumpIn.cs | translated whole on the shim EffectBase (Entity:WorldSpaceAABB added to the shim; registered by EffectClasses.Load; the legacy Entities/WireEffects.cs stays until the teleporter / jumper entities move; tests in Wire.Tests/Cap/WireEffectsTests.cs) |
| effects/jump_out.lua | 39 | Cap/Effects/JumpOut.cs | translated whole on the shim EffectBase (Entity:WorldSpaceAABB added to the shim; registered by EffectClasses.Load; the legacy Entities/WireEffects.cs stays until the teleporter / jumper entities move; tests in Wire.Tests/Cap/WireEffectsTests.cs) |
| effects/thruster_ring.lua | 30 | Cap/Effects/ThrusterRing.cs | translated whole on the shim EffectBase (Entity:WorldSpaceAABB added to the shim; registered by EffectClasses.Load; the legacy Entities/WireEffects.cs stays until the teleporter / jumper entities move; tests in Wire.Tests/Cap/WireEffectsTests.cs) |
| wire/zvm/tests/benchmarks/benchmark_page_bios.lua | 601 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/benchmarks/benchmark_zasm_assembler.lua | 492 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/example.lua | 19 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/execute_from_iobus.lua | 35 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/file_example.lua | 30 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/ifdefs.lua | 115 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/includes.lua | 29 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/intentional_compile_error.lua | 11 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/intentional_failed_test.lua | 19 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/no_internal_mem.lua | 24 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/virtualiobus.lua | 24 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/tests/virtualmembus.lua | 20 | ZVM Lua self tests, not a port target (Wire.Tests covers the C# ZVM) | n/a |
| wire/zvm/zvm_core.lua | 827 | Zvm/ZvmMachine.cs | by-reading |
| wire/zvm/zvm_data.lua | 499 | Zvm/ZvmOpcodes.cs | by-reading |
| wire/zvm/zvm_features.lua | 1148 | Zvm/ZvmExec.cs | by-reading |
| wire/zvm/zvm_opcodes.lua | 1849 | Zvm/ZvmOpcodes.cs | by-reading |
| wire/zvm/zvm_tests.lua | 532 | - | missing |
| wire/client/cl_modelplug.lua | 741 | Wiremod/ClModelplug.cs | translated whole (ModelPlug.LoadClient, included after cl_wirelib by WireLoad: cl_showmodeltextbox, the commented WireModelPacks block kept as a comment, externalModels behind file.Exists(v[2], "GAME"), the three singleton list.Set calls with a nil value (no entry, as in GMod; list.Set of the shim now removes on nil), every ListAddModels/ListAddGenerics block, the dynamic button materials and Cheeze's buttons; the tool menu (Menu/ModelMap.cs TabsFor) reads these lists through list.Get, Menu/ModelLists.cs keeps only the lists of stools not translated yet (thruster, wheel, cd_disk); GAP: the engine layer does not set gmfile.ExistsIn, so the external models stay out of the lists in S&box) |
| wire/client/cl_wire_map_interface.lua | 235 | - | missing |
| wire/client/customspawnmenu.lua | 745 | - | missing |
| wire/client/e2_extension_menu.lua | 56 | - | missing |
| wire/client/e2_viewrequest_menu.lua | 139 | - | missing |
| wire/client/e2descriptions.lua | 1907 | Editor/E2Descriptions.cs (generated by tools/gen-e2descriptions.py) | by-reading |
| wire/client/e2helper.lua | 543 | Editor/E2Helper.cs | by-reading |
| wire/client/gmod_tool_auto.lua | 211 | - | missing |
| wire/client/hlzasm/hc_codetree.lua | 703 | Wiremod/Hlzasm/HcCodetree.cs | translated, tools/lua2cs.py transpile (regen: tools/regen_hlzasm.sh), differential test vs original under LuaJIT (HlzasmTests, 42 of 43 byte-identical; udh_test string pool order is pairs() order in the original, size equal) |
| wire/client/hlzasm/hc_compiler.lua | 913 | Wiremod/Hlzasm/HcCompiler.cs | translated, tools/lua2cs.py transpile (regen: tools/regen_hlzasm.sh), differential test vs original under LuaJIT (HlzasmTests, 42 of 43 byte-identical; udh_test string pool order is pairs() order in the original, size equal) |
| wire/client/hlzasm/hc_expression.lua | 1076 | Wiremod/Hlzasm/HcExpression.cs | translated, tools/lua2cs.py transpile (regen: tools/regen_hlzasm.sh), differential test vs original under LuaJIT (HlzasmTests, 42 of 43 byte-identical; udh_test string pool order is pairs() order in the original, size equal) |
| wire/client/hlzasm/hc_opcodes.lua | 88 | Wiremod/Hlzasm/HcOpcodes.cs | translated, tools/lua2cs.py transpile (regen: tools/regen_hlzasm.sh), differential test vs original under LuaJIT (HlzasmTests, 42 of 43 byte-identical; udh_test string pool order is pairs() order in the original, size equal) |
| wire/client/hlzasm/hc_optimize.lua | 136 | Wiremod/Hlzasm/HcOptimize.cs | translated, tools/lua2cs.py transpile (regen: tools/regen_hlzasm.sh), differential test vs original under LuaJIT (HlzasmTests, 42 of 43 byte-identical; udh_test string pool order is pairs() order in the original, size equal) |
| wire/client/hlzasm/hc_output.lua | 673 | Wiremod/Hlzasm/HcOutput.cs | translated, tools/lua2cs.py transpile (regen: tools/regen_hlzasm.sh), differential test vs original under LuaJIT (HlzasmTests, 42 of 43 byte-identical; udh_test string pool order is pairs() order in the original, size equal) |
| wire/client/hlzasm/hc_preprocess.lua | 273 | Wiremod/Hlzasm/HcPreprocess.cs | translated, tools/lua2cs.py transpile (regen: tools/regen_hlzasm.sh), differential test vs original under LuaJIT (HlzasmTests, 42 of 43 byte-identical; udh_test string pool order is pairs() order in the original, size equal) |
| wire/client/hlzasm/hc_syntax.lua | 1621 | Wiremod/Hlzasm/HcSyntax.cs | translated, tools/lua2cs.py transpile (regen: tools/regen_hlzasm.sh), differential test vs original under LuaJIT (HlzasmTests, 42 of 43 byte-identical; udh_test string pool order is pairs() order in the original, size equal) |
| wire/client/hlzasm/hc_tokenizer.lua | 654 | Wiremod/Hlzasm/HcTokenizer.cs | translated, tools/lua2cs.py transpile (regen: tools/regen_hlzasm.sh), differential test vs original under LuaJIT (HlzasmTests, 42 of 43 byte-identical; udh_test string pool order is pairs() order in the original, size equal) |
| wire/client/node_editor/nodeeditor.lua | 2757 | - | missing |
| wire/client/node_editor/wire_fpga_editor.lua | 1253 | - | missing |
| wire/client/rendertarget_fix.lua | 118 | - | missing |
| wire/client/sound_browser.lua | 1055 | - | missing |
| wire/client/text_editor/issue_viewer.lua | 306 | - | missing |
| wire/client/text_editor/modes/e2.lua | 723 | Editor/E2Syntax.cs | by-reading |
| wire/client/text_editor/modes/zcpu.lua | 395 | Wiremod/Hlzasm/ModeZcpu.cs (keywordsTable and tokenizer data only; editor UI not yet) | partial |
| wire/client/text_editor/texteditor.lua | 3157 | Editor/CodeBuffer.cs | by-reading |
| wire/client/text_editor/wire_expression2_editor.lua | 2103 | Editor/E2Scripts.cs | by-reading |
| wire/client/thrusterlib.lua | 836 | - | missing |
| wire/client/wire_expression2_browser.lua | 409 | - | missing |
| wire/client/wire_filebrowser.lua | 683 | - | missing |
| wire/client/wire_listeditor.lua | 590 | - | missing |
| wire/client/wire_soundpropertylist.lua | 239 | - | missing |
| wire/client/wiredermaexts.lua | 107 | - | missing |
| wire/client/wiremenus.lua | 50 | - | missing |


## compiler.lua exception

Why it is not a closure-for-closure translation. Measured in base/compiler.lua: it emits no Lua source (no CompileString/loadstring in it), it builds closures `function(state)` and calls registered functions as `op(state, lhs(state), rhs(state))`. Every operator and function is looked up in `wire_expression2_funcs[signature]`, a Lua-shaped row `{signature, return type, Lua function, cost, argnames, attributes}` whose Lua function takes untyped Lua values and a `self` runtime table. The C# registry (E2/E2Registry.cs) holds typed delegates over IGameEntity and E2Context instead, because the 2069 e2function bodies are translated onto the typed entity layer, not onto Lua tables. A literal translation of the compiler would need those rows as untyped Lua-value functions, i.e. a second boxing layer over every library. That is the whole reason: the registry boundary is typed, and the compiler sits on it. It is not that the original needs eval; it does not.

What the C# does to match behaviour. E2Compiler.cs resolves operators and functions by signature against the typed registry and is checked against the original only through the outputs listed below; I have not verified that its internal phases match the original line for line. The registry reproduces the original's rows (signature, return type, extension, cost, argument names, attributes), proven by the registry differential. The compile-time output is diffed against the original compiler: `tools/e2diff/run_comp.sh [list]` runs base/compiler.lua under LuaJIT and E2Dump `comp` on the same files and compares warnings (sorted, the original emits them in pairs() order), global variable types, user functions and methods with return types, registered events, and the error message with trace. Result: 113 corpus files and 3000 generated files (tools/e2diff/fuzz_comp.py, seeds 11 and 12) identical.

Limits of that evidence. Only about 72 of 3000 generated programs get past the first compile error, so the fuzz mostly proves error text and position, not deep semantics. Runtime execution (cost accounting, perf limits, quota, execution order) is not differentially tested; it rests on Wire.Tests and the corpus tests. Two original quirks are reproduced on purpose: compiler.lua:2061 passes the undefined local `trace` (the engine's global trace library), so that error has no position (the C# passes null); compiler.lua:1964 does tostring() of a table, which prints an address (the C# says "table"; run_comp.sh normalizes it).

## Runtime call differential (core and extension functions)

Method: `tools/e2diff/run_call.sh [seed] [per-sig] [types]` generates argument sets (edge values: 0, negatives, 1e-5, 1e10, nan, inf, empty and long strings, arrays, vectors, angles, matrices) for every registered signature whose types are pure data (n s c q xv2 xv4 xm2 m xm4 r v a). The original function body runs under LuaJIT in the fake GMod env (`gmodvec.lua` models Vector/Angle with 32-bit floats; `call_part.lua` builds the RuntimeContext the way build() does, non-strict by default, `E2DIFF_STRICT=1` for strict). The C# runs the same case through `E2Dump call`. `call_diff.py` compares result, error text and the arguments after the call (the originals mutate arguments).

Result at seed 1, 3 cases per signature: 4191 cases, 3229 identical, 793 harness-limited (fake engine: Color, Entity, players, files, convars), 54 listed as engine state, 115 different over 44 signatures. After the float32 fix and the `.pitch/.yaw/.roll` alias in the fake, the remaining 44 signatures are:

- Fake-engine math (the fake Vector/Angle formulas are not the engine's): forward/right/up(a:), toAngle(v:), toAngle(q:), quat(vv), matrix4(a), rotate(v:nnn), rotateAroundAxis, toLocalPosAng/toWorldPosAng, hsv2rgb/rgb2hsv (fake Color), pointContents, teamColor, runOn* and sentGetWhitelisted (no chip entity), vonDecode/vonError. Not a C# finding; needs the real engine to settle.
- Known divergence, original behaviour not representable: `findClipFromBox/ToBox` call `sanitize` which swaps components of the caller's own min/max vectors in place (find.lua:977); C# Vec3 values are immutable, so the caller's variables are not swapped. matrix2/matrix `swapElements` and matrix4 `row` with NaN or out-of-range index (matrix.lua:288, 1086) produce Lua tables with nil holes; C# double[] gives zeros. `op:indexset(r..)` return value in the original is the result of an assignment with nil/nondeterministic return type; C# returns null.
- Open: toUnicodeByte(s:nn) with a fractional start index (fake `utf8` side effect suspected, not yet confirmed).

Limits: single-seed sample, functions needing a chip, entity, player or file are not exercised, hooks are not exercised. This is evidence of parity for pure functions, not a proof.

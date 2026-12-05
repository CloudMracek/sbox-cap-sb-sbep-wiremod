# CAP stargate / DHD parity checklist

Original behaviours read from sources/RafaelDeJongh_cap (stargate_base, stargate_sg1, event_horizon, dhd_base, effects, stargate/vgui/stargatemenus.lua).
`[x]` done and observed or unit-tested, `[~]` done in code but not observed in the editor, `[ ]` open.

## Ring and chevrons (stargate_sg1/init.lua, modules/dialling.lua)
- [x] Ring motor = func_rotating (AddRing: maxspeed 30, friction 100, spawnflags 4+16): spin up and down as a linear ramp of 1.13 s (RingMotor.cs; the ramp is derived from the 17 deg coast the Lua calibrates tickSlowDial with, 7.5/15/45/60 give the same ratio). Unit-tested
- [x] Slow dial per symbol (OUTBOUND DIALLING): Reverse + start (first symbol turns the roll down, RingDir -1 -> 1), 0.5 s later SetRingMoving, RingTickSG1 stops the ring with StopFormula (angle = roll + 3, window 17 +- 0.4 before the SymbolsLockGroup angle) so it coasts onto the symbol; unit-tested (rests within 1.5 deg of the symbol, 9 deg per symbol)
- [x] After the stop (PauseActions released): +0.87 s StopRingSound and chevron sound, +0.4 s chevron 7 animation and chevron 7 lights, +1.3 s chevron i lights, +0.4 s chevron 7 off, +0.4 s next symbol; last chevron: +0.97 s chevron 7 lights, LockUnlockLong, lock sound, horizon after CalcDelaySlow - 0.1 s
- [x] Fast dial (dialling.lua timeline: ring at 0.1 s, chevron 1 at 1.0 s, random 0.3-1.0 s waits, ring stop 0.8 s before the lock, 9 chevron sound), chevrons light in order (1..6, lock chevron 7; 8 and 9 for longer addresses via Phys), chevron_dhd sound, lock chevron_lock
- [x] Chevron lights are the model skin (Fire("skin",1)): tools/assets/build.py emits every differing mdl skin family as a MaterialGroup "skinN" (chevron.mdl skin1: light_off_sg1 -> light_on_sg1); the gate sets MaterialGroup "skin1"; no tint of the whole chevron. Until 2026-12-04 this was claimed but not drawn: the groups remapped from the mesh's bare name ("light_off_sg1.vmat") while ModelDoc matches the default group's resolved material, so all 3764 non-default groups of all converted models were dead (an editor render of lit vs idle chevrons differed in 39 of 691200 pixels). build.py now writes the resolved path and keeps every family so the group index is the Source skin number; tools/assets/checkgroups.py fails on a dead group; 873 multi-skin models redeployed (backups assets-backup-live-2026-12-04-skin)
- [x] Chevron sprite (ChevronColor 200,65,0, alpha 100, 24 units) and a 150 unit dynamic light per lit chevron
- [x] Ring sound alexalx/stargate/gate_roll_long.wav (Sounds.Slow, pitch 97 at 30 deg/s), chevron sounds chevron/chevron2 (slow), chevron_dhd (fast), chevron_lock, chevron_incoming; dial_fail_sg1 for sg1/infinity/movie; the generic gate_roll only for other classes
- [x] Chevron 7 lock motion: Fire("SetAnimation","LockUnlock") / "LockUnlockLong" on the chevron prop_dynamic. chevron.mdl and chevron_movie.mdl are built as skinned DMX (bind-pose skeleton, VVD weights, every mdl sequence an AnimFile, looping off) by tools/assets/srcdmx.py; GateClientSystem draws them through a SkinnedModelRenderer and plays the named sequence once and holds the last frame like prop_dynamic (Sequence.Looping must be set after Name, because the native SetSequence turns looping back on). Measured in the editor on 2026-12-05: the ChevLight bones of chevron 7 travel 2.5 units, the sequence ends at TimeNormalized 1.00 / IsFinished and holds until the next lock replays it. The whole-model Chev7Curve stand-in has been removed. Not observed in play
- [x] Model frame: the converter drew the raw VVD (bind pose), the engine draws sequence 0 frame 0; 224 of the 530 CAP models differ (the gate models: Bone01 bound at -90 deg about z, idle identity), so the converted gate lay 90 deg off its own forward and the chevron rolls (-40 * i about x) / ring spin tumbled out of the ring plane. tools/assets/srcmodel.py `idle_skin` applies boneToWorld(idle) * poseToBone per vertex (and normal); tools/cap/mdl-attachments.py reads attachments in the idle pose; GateClientTests.TheChevronsStandOnTheRingTurnedAboutTheGatesAxis pins the Lua roll. The converted CAP models must be redeployed (tools/assets/build.py --force --convert cap, then deploy) for the game to show it.
- [x] DHD button presses (OnButtonChevron: ring starts on the first press with dhd_ring, stops 0.9 s after the '#', chevron lights per button, chevron_usual sounds, lock sound; '#' with 6-8 symbols locks the called gate and lights its incoming chevrons); unit-tested
- [x] Progressive inbound chevrons of a fast dial (dialling.lua Dial(inbound): own random timeline, +1.9 s, SGC Type: ring turns, stops and locks with sgc sounds); the half dialled target resets when the caller aborts; unit-tested
- [x] Ring Symbol / Ring Rotation / Dialing Symbol / Dialed Symbol / SGC Type outputs from the ring tick; Rotate Ring, Ring Speed Mode 7.5/15/30/45/60, Chevron Encode, Chevron 7 Lock, Encode Symbol, Lock Symbol (RingTickSG1 branches, SeqEncodeChevron, Chevron7Lock, wire block); unit-tested
- [x] Sounds in original order: roll, chevron, lock (chevron 7), incoming, open, close, fail

## Event horizon (event_horizon, effects/eventhorizon_*, stargate_kawoosh)
- [x] Open/close sounds, wormhole loop, kawoosh kill rules, teleport rules (sim)
- [~] Open: horizon grows, kawoosh burst, light (CapHorizon.cs, compiled, not observed in play)
- [ ] Refraction material (zup horizon_dudv/normal, refract_ring): needs a custom refraction shader that cannot be checked without play mode; the horizon stays the animated sprite and the enter effect uses a faint ring instead. Needs a decision of the owner (write a shader blind or keep the sprites)
- [x] Gate enter effect: gulp sound (one of 8, pitch 90..110) and the growing ring (20 t^0.2 + start size over 1 s, sin(t pi) opacity) at the entered horizon, and at the exit 0.05 s later unless an iris blocked it (event raised in the sim, unit-tested; the ring is a sprite, not observed in play)
- [ ] Model clip plane for props half way through (BUFFER ClipStart / ClipStop): S&box has no per model clip plane; the prop is moved at once
- [~] Collapse with the 18-frame eh_closing animation (25 fps) (implemented, not observed)
- [~] Teleport FOV/flash effect, screenshake (implemented, not observed)
- [~] Kawoosh particle types per gate (implemented, not observed)

## DHD (dhd_base, stargate/vgui/stargatemenus.lua)
- [x] SgDhd is a port of dhd_base PressButton/RemoveButton: per button toggle, busy windows (0.55 s, 1.5 s for '#' / 9th symbol, 2.5 s after dial, 3 s close), '#' locks the called gate, central DIAL dials only with '#' and 8-10 entries, DIAL closes an open gate, shutdown and 20 s abort timers, wire Press Button mapping (Enter, Backspace, numpad), Buttons Mode / Lock Buttons / Lock Main Button / Disable DHD / Disable Menu; unit-tested
- [x] +use on the 3D buttons: ENT:GetCurrentButton port (DhdLayout.cs generated from the Lua tables: 3.1 deg, DIAL 5 deg, city 5 deg), one prop per button whose material group switches to skin(SkinNumber+1) while lit, SkinBase on the base, per class press/lock sounds (ChevSounds, PlorkSound, LockSound), the lit buttons mirror the gate while it dials otherwise
- [~] Glyph overlay of cl_init: the translated ENT:Draw (DhdBaseCl.Draw) runs on the client realm, and cam.Start3D2D / draw.SimpleText are recorded render calls. GateClientSystem draws each SimpleText as a world TextRenderer lying on the 3D2D plane: x along ang:Forward, y along ang:Right, readable from ang:Up, scale is units per font pixel, TEXT_ALIGN mapped, the additive font flag maps to BlendMode.Lighten (SrcAlpha + One). Measured in the editor on 2026-12-05: 30/30 SG1 glyphs sit on their keys. GAP: the font face goes to S&box by name (Calibri), and weight and antialias are not applied. Concept/city DHD not checked; not observed in play
- [~] SControlePanelDHD / SAddressSelect: address book list (glyphs, address with group suffix, group/type, name, blocked rows red), search with 0.5 s delay, address field input rules, recent addresses, DHD/computer dial mode checkbox, dial and abort; FindGate follows the group rules of lib.lua; the glyph column is plain text (no glyph font); razor not observed in play
- [~] Stargate info HUD (HUDPaint ShowAddressAndGroupAndName: address, group / type or galaxy, name of the aimed gate, red when blocked): GateInfoHud.razor, not observed in play
- [ ] CAP tool panels
- [ ] Original TTF glyph fonts in the UI

## Iris (stargate_iris/init.lua, modules/iris.lua, modules/shield.lua, iris_computer.lua, dhd_base)

- [x] Activate / Toggle wire inputs with the Lua rules (Activate toggles only when it changes the state, Toggle always), Activated output, busy: close 3.8 s, open 3.6 s, shield variant (goauld_iris) 0.7 s (unit-tested)
- [x] Closed iris on the target gate kills / blocks whoever comes through, a goauld_iris shield blocks without killing; iris hits raise the hit sound (unit-tested)
- [x] ENT:Touch kill window: whatever stands in the iris the first 0.1 s after closing is killed (host, FindBodies 60 units)
- [x] IrisProtection: an activated iris no computer controls opens after 15 s (unit-tested)
- [x] City DHD IRIS button toggles the iris entity (busy rules), honours "Disable Iris Toggle"
- [x] iris_computer is the translated lua/entities/iris_computer.lua (Cap/Weapons/IrisComputer.cs, shared + init + cl_init): FindGate, the touch lock (LockedGate / LockedIrisComp), Auto-close, Don't Auto-Open, Close time, Iris Control, codes (RecieveIrisCode results -2..3), GDO Status / Text, outputs, 4.2 s code reset, dupe info (unit-tested). The old CapIrisComputer is a spec shell; stargate_iris:IsComputer uses the LockedIris rule of the Lua.
- [~] iris_computer code menu (Use -> gdopc_sendinfo net message, Derma tree): translated; the Derma panels are recorded calls the engine layer must draw (GAP), not observed in play
- [~] Sounds: open / close pitched 98..103 %, atlantis set for the shield, idle loop 1.5 s after closing, OpenEnergy, model hidden 3.6 s after opening (shield at once); the model is a static OBJ in S&box, the iris_close / iris_open animation is not available; not observed in play

## Supergate (stargate_supergate/init.lua, modules/dialling.lua)

- [x] Dial timeline: slow 0.48 s per segment over 36 s, fast 0.07 s per segment over 7 s, the gate opens when the sequence ends; the called supergate runs 0.07 s segments (slow: after 29 s); "Active Segment" wire output 1..72, 0 on reset (unit-tested)
- [~] 72 segment models (radius 2375, roll 5 per step) spawned as they light up, supergate.wav at the start, cleared on reset; orientation and size not observed in play

## Ring transporter (ring_base/init.lua, ring_ring.lua, ring_panel*.lua, energy_laser.lua)

- [x] StartSequence / DoRings / ReadyChecks / DoTeleport / ReturnRings timeline: five rings leave at 3.7/3.5/3.0/2.5/2.0 s (ceiling 3.6 first), ready when within 10 units, teleport 0.3 s after both sets are ready, 10 s wait timeout, rings home at 0.2/0.7/1.0/1.2/1.4 s, usable again 3 s after the return (unit-tested)
- [x] Ceiling rule (a world hit sends the rings to the ceiling, Lua precedence), bones lift, ground fix, player flash, allowed/protected rules, partner removal
- [x] Wire inputs Dial Closest / Dial Address / Set Range / UnUsable as in ring_base, outputs Usable / Active
- [x] Panels: button tables, GetAimingButton, Use (menu or button), PressButton timers (skin 0.5 s, reset 3 s / 2 s), DIAL, DoCallback with the 3571 laser code and the O'Neill beam (unit-tested for the sim)
- [~] S&box visuals: rings follow per-ring exponential approach (shadow control approximation), static models (no up/down sequence), transportcore flash, panel 3D aim, skin groups, labels as projected text, dial window; not observed in play

## Merge status of the three translated groups (rings, shields, transporters + stools)

State after merging the rings, shields and transporter/stool branches into main. Everything below is unit-tested through the shim
(`dotnet test`, 5448 tests) and compiles in the S&box whitelist check (`tools/check.sh`); nothing here was run in play mode.

### Rings
- [x] ring_base, ring_ring, ring_panel*, energy_laser run as translated entities on the shared shim (unit-tested).
- [~] Laser versus shield: the ring laser now calls the single `StarGate.Trace` (StarGateTracelines.cs of the shield port), so
      `IsInShieldCore`, `IsRayBoxIntersect` and `RayPhysicsPluckerIntersect` apply to it. No dedicated test covers a laser stopped by a shield; not observed in play.
- [ ] Open: the S&box visuals listed in the ring section above remain unobserved.

### Shields
- [x] shield_generator, shield_core, ship shield, shield_identifier, tokra emitter and key, shield tracelines are translated entities (unit-tested through ShieldHost).
- [~] The shield host chains the default touch probe so ring and laser classes keep theirs (unit-tested for the reflect case only).
- [ ] Open: collisions of real physics bodies with a shield bubble, the bubble render and sounds are not observed in play.

### Transporters (Atlantis and Asgard transporter, CAP doors controller)
- [x] AtlantisTransporter*, Transporter, CapDoorsContr translated 1:1 on the shared shim; the old TransportSim is removed (TransportHost tests ported).
- [~] Teleport of real props and players, the beam effects and the sounds go through the engine layer: not observed in play.
- [ ] Open: Resource Distribution is not part of the addon (AddResource / GetResource are no-ops, as with RD absent in the Lua).

### Stools
- [x] The 34 CAP stools of CapStools/ plus the four shield stools of Tools/ share one base (`StargateBaseTool`, `ToolPanel`, one `numpad`).
- [x] shield_door is registered once, from CapStools/ShieldDoor.cs. The second port (Tools/ShieldDoor.cs of the shield branch) was removed as a duplicate.
- [~] Gaps (isolated in the shims, with the Lua call beside them): Derma panels (ToolPanel only records the controls), client sounds (surface.PlaySound), the internet help button.
- [~] The shield stools now spawn through the shared SpawnerMake (convars as settings, `e:SetModel` in PreEntitySpawn); the duplicator key save (`SetKey`) that the old shield base did after spawn is not part of the shared base. Not covered by a test.
- [ ] Not observed in play: ghost preview, spawn effects, control panels.

## Weapons (weapon_staff, ori_staff_weapon, weapon_zat, weapon_gdo, energy_pulse, effects, iris_computer)

One C# file per Lua file under Cap/Weapons/ (WeaponStaff, OriStaffWeapon, WeaponZat, WeaponGdo, EnergyPulse, EnergyPulseCl, EnergyMuzzle, ZatTracer, ZatImpact,
ZatDisintegrate, IrisComputer), run on the shim (`Swep` base in ShimSwep.cs). `WeaponClasses` registers them once per world; `SwepHost` stands the iris_computer
device on the scripted entity and answers the shim's gate/iris questions from the stargate simulation.
- [x] Staff primary (energy_pulse with inaccuracy rules), secondary (disengage / engage), muzzle effect, ori staff, pulse entity with its impact and shield / event horizon rules (unit-tested: pulse is spawned and owned by the shooter)
- [x] Zat: tracer, multiple trace targets, the ZatMode rule (hit 1 paralyse, hit 2 kill, hit 3 dissolve of the ragdoll / prop) and the 15 s LastZat window (unit-tested for paralyse then kill)
- [x] GDO: FindEnt, SendCode through the gate "Transmit" input, the iris_computer answer (RecieveIrisCode), the iris status display timers (unit-tested: code opens a closed iris)
- [~] GAP (shim): gates and irises are not scripted entities, their members (IsOpen, Target, GetIris, Toggle, IsBusy ...) are read through `GmodWorld.StargateOf` (SwepHost.GateApi); event_horizon members through `GmodWorld.EventHorizonOf` (no provider in the engine layer yet, so zat / staff shots at a horizon take the "no target" branch); `NoxDialingType` is always false (the simulation has no such type)
- [~] GAP (shim): client side (viewmodel bones, cam/render targets, Derma, killicons, language, the "CLIENT" blocks) is kept as recorded calls; `CLIENT` / `SERVER` follow the world the code runs in (true only in the GateClient world, docs/derma-parity.md), so the shared "CLIENT" blocks run there and the server world skips them
- [ ] Not observed in play: giving the SWEPs to players (sbox glue), firing, animations (ACT_VM_*), sounds, the GDO screen render target, the iris_computer menu

## Stationary railgun (stationary_railgun, effects/bullet_tracer, effects/energy_hit)

One C# file per Lua file under Cap/Weapons/ (StationaryRailgun with its client half StationaryRailgunCl, BulletTracer, EnergyHit); `RailgunHost` is glue only
(Attach, the tail of ENT:SpawnFunction, input conversion, Use, FireBullets hitscan and damage, the Bullet_tracer relay to the engine beam, removing the engine entity).
- [x] Wire mode: Active / Fire / Reload / Vector / Entity, the 0.5 deg approach, the yaw clamp `math.Clamp(d,160,-160)` (always -160, kept), ammo 1000, reload +25 per think, Ammo output and NWInt "ammo" (unit-tested: shots, ammo, damage 10)
- [x] Driver mode: Use / Enter / Exit (spectate, strip and give weapons, view entity, InRailgun), keys IN_MOVELEFT / RIGHT / FORWARD / BACK / JUMP and Control 1 aim mode, IN_USE exit with the Pressed timer, IN_RELOAD reload (unit-tested: Use enters, JUMP fires)
- [x] Shoot: StarGate.Trace, Bullet_tracer and MuzzleEffect, FireBullets with spread 0.01, sound, ScreenShake, 0.04-0.10 s timer; SpawnRagdoll / RagdollPose kept (uncalled in the Lua); dupe info; client Draw (ammo screen), HUDPaint crosshair, CalcView
- [~] GAP (shim): the Turn and Cann props are scripted prop_physics entities with no engine body or model (nothing is drawn for them, the stand is the engine's); constraint.Ballsocket is a recorded relation; the models carry no attachments in S&box, so Ball / FIRE / head / ScreenCenter come from a table read out of the original .mdl files (tools/cap/mdl-attachments.py, ShimModelAttachments.cs); PhysObj:ComputeShadowControl controls the angle only when no position target is given
- [~] GAP (shim): the motion controller is called PhysicsSimulate in the shim, the Lua's PhysicsUpdate(phys, dt) is run from it; Player:Spectate / SetViewEntity / DrawViewModel are forwarded to IGamePlayer defaults that do nothing yet
- [ ] Not observed in play: driving the railgun, the view from the head attachment, the tracer beam, the cannon following the aim

## Ramps (ramp, ramp_2, future_ramp, goauld_ramp, icarus_ramp, sgc_ramp, sgu_ramp, bearing, effects/icarus_zap, stools ring_ramps, bearing)

Translated 1:1 in `src/Wire.Core/Cap/Ramps/` (one file per Lua file, the client halves as `*Cl` classes). `RampHost` is glue only (attach, TriggerInput, OnSetWire relay); `RampClasses` is the file-level registration. The gate members the ramps read (`NewActive`, `IsOpen`, `Outbound`, `Active`, `GetWire(..., true)`) come from the stargate simulation through `GateApi` of `SwepHost`.

Gaps:
- `duplicator.RegisterEntityClass` of each ramp is not made (the engine layer's duplicator); `PostEntityPaste` is translated but only runs when the engine calls it. The convar `sbox_maxanim_ramps` is created with 10 in `RampClasses`.
- `env_fire` (goauld_ramp) keeps its key values and inputs; the flames and the burn damage are the engine layer's (`EnvFire` in `ShimRamps.cs`).
- The client classes (`sgc_ramp#cl`, `icarus_ramp#cl`, `bearing#cl`) and the `icarus_zap` effect are registered, but the engine layer does not instantiate client classes yet; `CreateSound` and `ParticleEmitter` are record only. `render.StartBeam/AddBeam/EndBeam` are recorded like `DrawBeam`.
- `timer.Stop` pauses the timer (WireTimers has no stop with reset).
- `StarGate.GetConstrainedEnts(ent, 2)` and the stool constraint walk have the depth limit of the shim (as in floorchevron).
- `math.random(lo, hi)` with fractions or `hi < lo` follows LuaJIT (`floor(r*(hi-lo+1))+lo`): `math.random(-0.3, 0)` gives -0.3, `math.random(-180, -200)` gives -199..-181.
- `bearing:Bearing(skin)` is `BearingEntity.Bearing(bool)` (a C# member cannot carry its class name); its caller is `stargate_universe` (next section).

## Universe gate (stargate_universe, dhd_universe)

Translated 1:1 in `src/Wire.Core/Cap/Universe/`: `StargateUniverseShared.cs` (shared.lua), `StargateUniverseInit.cs` (init.lua incl. `UniverseSequence.DialFail`), `UniverseDialling.cs` (modules/dialling.lua: Dial, InstantOpen, OnButtonDialFail, OnButtonChevron), `UniverseWireDial.cs` (modules/wire_dial.lua), `StargateUniverseCl.cs` (cl_init.lua, class `stargate_universe#cl`), `DhdUniverse.cs` (dhd_universe.lua server and client). `UniverseClasses` is the file level registration (event horizon type "universe", `list.Set("CAP.Entity")`, `scripted_ents.Register`); `UniverseHost` only creates the scripted gate on demand. The entity Lua code runs on the translated `stargate_base` (next section); the Universe gate derives from `StargateBase` (`StargateUniverseCl` from `StargateBaseCl`) as the `ENT.Base` chain says.
Shim additions: derive system (`SetDerive`, `DeriveOnSetColor`, `ShimDerive.cs`), `CSoundPatch:PlayEx/SetSoundLevel`, the `Tick` hook, number/bool `SetNetworkedEntity`/`GetNetworkedEntity`, `timer.Pause/UnPause`, `engine.TickInterval`.

Gaps:
- The scripted Universe gate is not attached to the gates the player spawns: its colour has alpha 1 (invisible) and the ring, chevrons and 45 symbols are `prop_dynamic_override` children that the engine layer does not draw. The gates the player spawns are these scripted entities now (`GateHost`, see "Remaining"); the native `StargateSim`/`StargateHost` are deleted.
- `dhd_base` is translated (section "DHD scripted entities" below); dhd_universe derives from it.
- `floorchevron:FloorChev` is a stub (`ShimUniverse.cs`).
- `PlaySpVal` does not exist on the Universe gate, so the Lua entries with that `f` are dropped by RunActions (omitted).
- `SymbolsLockGroup`/`SymbolsLockGalaxy` keys are strings; the Lua has numeric keys for `9`, `0`... (`tonumber(symbol) or symbol` is the same lookup), but `pairs` yields the number there, so the "Ring Symbol" wire gets the digit as text.
- `duplicator.RegisterEntityClass` and `properties.Add` (the `Properties` class has the Filter/Receive functions) are the engine layer's.
- Client: `stargate_universe#cl` is registered but the engine layer does not instantiate client classes yet; `self.Gate` stays nil on the client as in the Lua, so `Draw` draws no sprites (as in the original).
- Not observed in play: ring rotation, symbol lighting, steam, chevron dynamic lights.

## stargate_base (shared, init, cl_init, modules lib / events / wire_lib)

Translated 1:1 in `src/Wire.Core/Cap/Stargate/`: `StargateBaseShared.cs` (shared.lua), `StargateBaseInit.cs` (init.lua), `StargateBaseLib.cs` (modules/lib.lua), `StargateBaseEvents.cs` (modules/events.lua: `Act`, `ActionList`, `StargateSequence`, the sequence/dial entry points), `StargateBaseWireLib.cs` (modules/wire_lib.lua), `StargateBaseCl.cs` (cl_init.lua, abstract `stargate_base#cl`). The old subset `StargateBase.cs` is gone. File level calls are made once per world: `StargateBase.RegisterEventHorizon` / `RegisterLib` and `StargateBaseCl.RegisterCl` from `UniverseClasses.Register`.
Shim additions: `ShimStargateBase.cs` (convars of `StarGate.CreateSGConvars`, key table, RD capacity stubs), `ShimTemperature.cs` (cap.lua heat code: `UpdateGateTemperatures`, `CoolGate`, `TintGate`, `DrawGateHeatEffects`, `MakeGateFlicker`, `HeatEntity`, `CoolEntity`, `CauseHeatDamage`, `GetRemoteStargate`), `Entity.IsIris/IsActivated/Toggle/HitIris/Ignite`, `DamageInfo.GetDamageType`, `net.WriteVector/ReadVector`, `gui.MousePos`, `draw.WordBox`.
Kept Lua quirks (reproduced on purpose): `table.HasValue(list, {fresh table})` never matches (`WireGetAddresses` never de-duplicates); `SeqFirstActivation(n, true)` passes an undefined global; `WireActivateStargate` calls `DialFail(nil, true)` (a nil call, thrown as `InvalidOperationException`); `WireDialGate` with no target gate calls `target:EmergencyShutdown` on a string (Lua error); `ResetVars` calls `Close(ignore)` with an undefined global; `IsBlocked` compares with an undefined `v` (always true); `WireGetEnergy` has `if (issgu)` always true.
Gaps:
- RD is absent (`HasRD` false): the non-RD branches run (CheckEnergy always true, resources 0).
- The members the gate Lua reads off the other entities go through interfaces until those entities are translated: `IGateEventHorizon` (event_horizon), `IGateDhd` (dhd_base), the iris (engine entity via `Entity.Stargate`; `HitIris` of the native iris is a GAP no-op).
- `SaveVar` (PreEntityCopy/PostEntityPaste of RingInbound, ChevLight, Classic, AtlType, Chev9Special) used reflection in the first draft; it is now the virtual `TryGetSaveVar/TrySetSaveVar`, which the gate classes that have those fields must override (none translated yet).
- Client: `StargateBaseCl.GetAllGates` and the HUD read both the client table (`StargateBaseCl`) and the server entity (`StargateBase`) because one process holds both realms; `IsGroupDHD` of a DHD is read from the entity table until `dhd_base#cl` exists.
- The `Properties` DisableMenu filters use `ent_ is not StargateBase`, so DHD entities fail them until dhd_base exists.
- `StargateUniverse` overrides `HasShutdown`/`ShutdownGate` (the Lua tests `self.Shutdown`).
- Properties menu labels/icons, `duplicator.RegisterEntityClass` and the context menu belong to the engine layer.

## DHD scripted entities (dhd_base, dhd_sg1, atlantis, city, concept, infinity, universe)

Translated 1:1 in `src/Wire.Core/Cap/Dhd/`: `DhdBaseShared.cs` (shared.lua: `DhdBaseCommon`, chevron position tables, `GetCurrentButton`, `Properties`), `DhdBaseInit.cs` (init.lua: `DhdBase : IGateDhd`), `DhdBaseCl.cs` (cl_init.lua: `DhdBaseCl`, Draw with cam.Start3D2D/draw.SimpleText), one file per variant (`DhdSg1`, `DhdAtlantis`, `DhdCity`, `DhdConcept`, `DhdInfinity`, each with its `...Cl` class); `DhdUniverse` now derives from the real base. `DhdClasses.Register` is the per-world file level registration (called from `UniverseClasses.Register`). Shim: `ShimDhd.cs` (ramp offset tables, `FindPlayer`, `FindIris`, `ents.GetByIndex`, `util.GetPlayerTrace`), `gui.ScreenToVector`. Tests: `Wire.Tests/Cap/DhdTests.cs`.
Kept Lua quirks: button keys are strings (Lua `[1]` and `"1"` are one key); the random dial `"*"` raises the original `"DialRand"..self.EntIndex()` concatenation error; `dhd_city` SpawnFunction calls `SetAngles(ang)` with an undefined global (throws after spawning); `dhd_universe` LockSound false is null.
Gaps:
- The live DHDs are these scripted entities (`GateHost` attaches them to the spawned `dhd_*` devices); the native `SgDhd` is deleted.
- Gate members the DHD reads that exist only on the gate classes not yet translated (`Jamming`, `Stop`, `Gate`, `Ring`, `WireManualDial`) go through the dynamic `e["..."]` indexer; replace with typed members in item 3.
- PewPew support is not ported. Client halo hooks (`PreDrawHalos`, `GUIMousePressed`, `PreventScreenClicks`: vgui, properties.GetHovered, halo.Add, input) are recorded GAPs; `gui.ScreenToVector` falls back to the local player's aim vector; `duplicator.RegisterEntityClass` is the engine layer's.
- Not observed in play: button models, skins, sounds, Draw glyphs.

## Gate entities (stargate_sg1, atlantis, infinity, movie, orlin, supergate, tollan)

Translated 1:1, one C# file per Lua file, in `src/Wire.Core/Cap/<Gate>/` (`StargateXShared.cs`, `StargateXInit.cs`, `XDialling.cs` with a nested `XSequence : StargateSequence`, `XWireDial.cs` for sg1/atlantis/infinity/movie, `StargateXCl.cs` as `<class>#cl`, `XClasses.cs` registration, `XHost.cs` creates the gate like the Lua SpawnFunction tail). SaveVars are the `TryGetSaveVar/TrySetSaveVar` overrides (supergate and tollan have none of their own). Tests: `Wire.Tests/Cap/{Sg1,Atlantis,Infinity,Movie,Orlin,Supergate,Tollan}Tests.cs`.
Gaps (all isolated in the shim or noted at the call):
- `func_rotating` (the ring of sg1, infinity, movie, atlantis) is `FuncRotating` over `RingMotor` (documented gap, 1.13 s ramp).
- RD (`HasRD`) is omitted; `duplicator.RegisterEntityClass`, the CPPI owner and the `Properties` labels/icons are the engine layer's.
- Orlin: the Lua jams other gates by rebinding their functions to dummies; the base carries `Dummy*` flags (Close, Open, EmergencyShutdown, DeactivateStargate, ActivateStargate return early) and `GateBackups`. The AcceptInput dummy is omitted.
- Atlantis `Ring` is a plain table. Supergate and Tollan client members the client never reads (`IsSuper`, `IsSupergate`, `StargateNoEHSelect`, `StargateTwoPoO`) are comments.
- The Supergate/Tollan hosts do not call `CartersRamps` (it needs a trace). The supergate segment fields (`direction`, `alpha`) use the dynamic Entity indexer, as the Lua stores them on the prop.
- Not observed in play: all of it (models, skins, sounds, dynamic lights).

### Remaining
1. DONE: `event_horizon`. 2. DONE: `dhd_base` and variants. 3. DONE: the seven gate entities above.
4. DONE (Core): the cutover. `src/Wire.Core/Cap/Stargate/GateHost.cs` is the engine glue on the model of `RingsHost`: every `CapEntityDevice` of `Kind` Gate/Dhd gets the translated scripted entity (`gw.Attach<T>(class, device.GameEntity)`, through the class hosts' `Create` for the gates and `Attach` + `Spawn` + `Activate` for the DHDs), the shim events (`OnEmitSound/OnEffect/OnUmsg/OnSetWire/OnSequence/OnSoundPatch/OnBlastDamage/OnNet`) are relayed to wire outputs and `CapFxBus`, `Use/PressButton/Dial/Abort/DialFromPanel/AbortFromDhd/MenuRows/IrisToggle` call the entity code (console commands `_StarGate.SetValue` and `_StarGate.DHD.AddSymbol_Group` run as the player), and `Publish` writes the synced device fields (flags, address/group/name, ChevMask from the chevron skins, RingAngle from the `func_rotating`, DhdLit, DhdFlags). `IrisHost.cs` runs what the engine iris entities (`stargate_iris`, `goauld_iris`, not translated) do by themselves (IrisProtection every 15 s, the touch for 0.1 s after closing). The translated gates find the iris through `ents.FindInSphere` and `e.IsIris` (`SwepHost` answers `GmodWorld.StargateOf`; `GateHost` creates it). Deleted: `StargateSim.cs`, `StargateHost.cs`, `SgDhd.cs`, `SgTypes.cs`, the classes `stargate_base`, `dhd_base`, `event_horizon`, `kawoosh_hurt` of `CapEntities`/`EntityRegistry`, and their tests (`StargateSimTests`, `StargateHostTests`). Gates dial each other (they are all `StargateBase`). Integration tests: `Wire.Tests/Cap/GateIntegrationTests.cs` (two gates and a DHD: dial, open, teleport a player, close; the iris of the target blocks; the menu rows).
   The sbox side (`CapVisual`, `CapDhd`) reads `GateHost` (`GateOf`, `Use`, `DialFromPanel`, `AbortFromDhd`, `MenuRows`) and the data of the scripted gate (`EventHorizonData`, `BoundingRadius`, the info line of `HUDPaintShowAddressAndGroupAndName`); it compiles with `tools/addon-check.sh`.
5. OPEN, not verifiable without play mode (all of it is untested in the editor):
   - The child props the Lua creates (chevrons, ring, event horizon, kawoosh_hurt, symbols, DHD buttons) are shown by `sbox/Code/GateClientSystem.cs`: `GateHost.Snapshot` (`PartState` text, synced in `CapVisual.PartsText`) -> `GateClient` (Core: the translated `<class>#cl` classes on a client `GmodWorld`) -> replay of `GmodWorld.RenderCalls` (Entity:DrawModel as a `ModelRenderer` with model and skin, render.DrawSprite as a `SpriteRenderer`) and `DynamicLights` (`PointLight`). Gaps: sprite materials that are not converted (tools/assets/sprites.py; only effects/multi_purpose_noz so far) fall back to the generated glow; `render.MaterialOverride` / `Entity:SetMaterial` are not applied (no refraction shader); a resized device keeps unscaled parts; the chevron animation is known only for `LockUnlock` / `LockUnlockLong` (Z curve of ChevLight04, the converted models carry no sequences); a generated disc is the fallback when the Lua horizon model cannot be loaded; the `eventhorizon_open/closing/collapse` effect sprites and the kawoosh particles are still the engine layer's stand-ins. Everything of it compiles (`tools/addon-check.sh`) but was never seen in play mode.
   - Event horizon trigger: `GateHost.TouchProbe` tests the collision box of players, NPCs and physics entities against the convex piece of the original `.phy` of the horizon model (`Gmod/ShimModelHulls.cs`, generated by `tools/cap/phy-hulls.py` with `tools/assets/srcphy.py`; stargate_horizon, stargate_horizon_orlin, supergate eh; separating axis test in `Gmod/ShimConvexPiece.cs`). Remaining gap: an engine entity is tested by its box (`OBBMins/OBBMaxs`, turned with the entity, a player's does not turn), not by its own convex pieces, because the engine layer answers no physics shapes; a horizon model without a `.phy` in the table keeps the shim's default probe. Props are teleported by `EventHorizonTeleport` from Think; the integration test teleports a player, not a prop.
   - `stargate_asuran` is translated (`src/Wire.Core/Cap/Asuran/{StargateAsuran,AsuranClasses,AsuranHost}.cs`, shim additions in `Gmod/ShimAsuran.cs`; tests `Wire.Tests/Cap/AsuranTests.cs`). `AsuranHost` stands the satellite on the engine entity of the device and `GateHost.Adopt` hands it over so the child Atlantis gate, the shield and their parts are listed/synced like those of a gate. Gaps: `ENT:PhysicsUpdate` has no engine caller, the shim's motion controller (`PhysicsSimulate`) runs it and passes the tick as deltatime; `Entity:SetGravity` has no engine counterpart (stored only); the particle system of DoKill (`info_particle_system` citadel_shockwave_06) and the effects `dirtyxplo` / `propspawn` are not drawn; the gibs are scripted `prop_physics` without an engine body; the `StarGate.CheckModule("devices")` switch and CPPI are not ported; APC driving (GetPassenger, KeyDown) is covered by a fake only. Not verifiable without play mode.
   - `DhdLayouts` (`DhdLayout.cs`, `DhdPick.cs`) is the client mirror of `ChevronPositions` used for aiming; it duplicates the tables of `dhd_base` shared.lua.
   - `CartersRampsDHD` (the placement against the player's trace) is not called; the engine snaps the pose.
   - `DialGate(addr, false)` (slow, computer-like dialling) on a Universe gate did not finish within 150 s in a test; the cause is not investigated (fast dialling, as the DHD does, works).
   - The no-game stand-in code in `CapEntityDevice` (worlds without `world.Game`) is still there for the other device kinds.
   - Flaky tests fixed: `WireTypes` registry, the shim registries (`duplicator.Modifiers`, `list.Set`, ...) are concurrent now; `math.random` has one source (`math.randomseed` makes a test reproducible).

## Verification limits
Converted models are static (no animations), no refraction shader, many original sounds are not in sbox/Assets/capsounds.
- Engine sounds: the hand written gate open/close/roll/fail sounds of CapVisual.GateTick, the wormhole loop of CapHorizon and the fixed shield/transporter sounds of CapFx are removed; the EmitSound and CreateSound calls of the translated Lua (bus "snd:" / "loop:") play with their own path and pitch, for every device kind. Not observed in play.

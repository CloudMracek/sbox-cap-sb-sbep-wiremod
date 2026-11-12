# Architecture

Goal: the gameplay of a GMod multiplayer server running Sandbox + Wiremod + Spacebuild (SB3/LS3/RD3)
+ SBEP + Stargate CAP, rebuilt on S&box. Personal use only (CAP is CC BY-NC-SA and its authors ask to
be contacted before anything derived is published, so nothing here gets published).

## Layers

```
src/
  Wire.Core/          engine-free C# (net10.0): wire types, ports, link graph, propagation,
                      gates, E2 (lexer, parser, compiler, runtime, function library).
                      Unit-tested with `dotnet test` on Linux. No Sandbox.* references.
  Space.Core/         engine-free: resource networks (RD3), LS3 devices, environments/planets
                      (SB3 atmosphere, gravity, temperature), as plain simulation.
  Gate.Core/          engine-free: stargate address book, dialing state machine, DHD logic, iris,
                      shield/ZPM energy rules (CAP).
  Wire.Tests/ etc.    xunit tests, many of them golden tests against behaviour read from the Lua.

sbox/                 the S&box project (library + gamemode glue), compiled against the managed
                      assemblies of the Linux dedicated server (tools/sbox-server/bin/managed)
                      with Sandbox.Generator as analyzer. Components wrap the Core objects:
                      WireComponent (ports on a GameObject), tools (toolgun modes), entities,
                      HUD/overlay, E2 editor UI (Razor).
```

Why the split: the S&box client with a GPU does not run in this WSL box, but `dotnet test` does.
Everything that can be expressed without the engine lives in a Core library, so the bulk of parity
(gate truth tables, E2 semantics, resource maths, dialing rules) is proven by tests here. The S&box
layer stays thin: physics, rendering, networking, input.

## Wire core (port of lua/wire/server/wirelib.lua)

- Types: the WireLib.DT set (NORMAL, VECTOR, VECTOR2, VECTOR4, ANGLE, COLOR, ENTITY, STRING, TABLE,
  BIDIRTABLE, ANY, ARRAY, BIDIRARRAY, WIRELINK) with the same Zero/Validator rules: an invalid value
  becomes the type's zero, not an error.
- Ports: `"Name (Desc) [TYPE]"` parsing, Create/Adjust inputs and outputs with Keep semantics
  (a retyped input is unlinked, a vanished port is cleared).
- Propagation is the original's, not a "nicer" one: TriggerOutput sets the value only if it changed
  (ARRAY/TABLE/ENTITY always fire), 8 triggers per output and per input per tick, fan-out queued
  breadth-first in an OutputIterator that devices pass along. Gate networks with feedback loops
  (latches, oscillators) depend on exactly this order.
- Units: S&box world units are inches like Source, so positions and speeds carry over 1:1.
- Number formatting in overlays follows Lua's tostring (%.14g).

## Spacebuild / life support

RD3 resource networks (nodes, links, storage, generators), LS3 devices and the SB3 environment
system (planets, atmospheres, gravity, temperature, suits). Engine-free simulation in Space.Core,
ticked by a component; devices are components with wire ports from Wire.Core.

## CAP

Stargate framework first (gate entity, chevrons, address/dialing state machine, DHD, event horizon
travel, iris, kawoosh damage), then the rest of the 167 entities by family (shields, ZPMs, weapons,
ships, rings, transporters). Wire and E2 integration via Wire.Core.

## SBEP

Mostly models (1397 .mdl) plus a handful of entities and tools (docking clamps, doors, lifts,
weapons). Comes last because it is mostly assets.

## Assets (Source 1 -> Source 2)

Source: .mdl/.vvd/.vtx/.phy models, .vmt/.vtf materials, .wav/.mp3 sounds.
Path: mdl -> decompile (Crowbar CLI or the open-source `sourcepp`/`mdl` tooling) -> SMD/DMX + QC ->
generate .vmdl (ModelDoc text format, physics from the .phy hulls) -> compile with the S&box resource
compiler. vtf -> png/tga (VTFLib/`vtf2img`) -> .vmat. Sounds load as-is (wav/mp3) into .sound
resources. Compiling Source 2 resources needs the S&box editor/resourcecompiler, which is Windows;
the decompile and generation steps are scripted on Linux under tools/assets/.

## What "done" means

parity/*.csv has one row per entity, tool, weapon, effect, gate, E2 function and asset folder.
Status: todo -> ported (C# exists) -> compiled (builds against real S&box assemblies) -> tested
(unit test or dedicated-server run) -> verified (seen in-game next to the original). `tools/progress.sh`
prints the counts. Nothing is marked verified without an in-game check.

## Port order

1. Wire.Core: types, ports, links, propagation; all 284 gates; then E2.
2. S&box layer for wire: WireComponent, wire tool, gate tool, overlay, a first chip spawnable.
3. Space.Core + LS3/RD3 devices, SB3 environments.
4. CAP stargate framework, then CAP families.
5. SBEP.
Assets run alongside from step 2, as soon as the conversion pipeline is proven on one model.

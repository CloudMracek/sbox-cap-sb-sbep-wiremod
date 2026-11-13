# Rules for every agent in this repo

This is a port of Garry's Mod addons (CAP, Spacebuild, SBEP, Wiremod) to S&box. The owner expects 1:1 parity of code and behaviour with the original Lua. Originals are in `sources/`.

## No shortcuts (owner, 2026-11-13: "tohle jsou zkratky za ktere budu v budoucnu vrazdit")

- The port is a 1:1 translation of the Lua into C# / S&box syntax: one C# file per Lua file, same function names, order, constants, control flow and comments. GMod API calls go through a thin shim with the original names. Convention: `docs/PORTING.md`.
- Do what the original does, the way it does it. Example of a forbidden shortcut: a lit chevron got an orange tint on the whole model; the original switches the model skin (`Fire("skin",1)`) and draws a sprite and a dynamic light. A stand-in effect that looks similar is a bug, not a port.
- Never replace a model skin, material, sound, animation or timer sequence by something "close enough". If S&box cannot do it, keep the original structure, isolate the gap in the shim, write the Lua call it stands for next to it, and say so in the report.
- Read the Lua file fully before writing its C#. Do not guess from names.
- Do not stop after the first item. Finish the whole brief, then report: done, verified (tests, editor compile), not verifiable without play mode.

## Hard constraints

- Never delete anything in the live content addon (`F:\SteamLibrary\steamapps\common\sbox\addons\content\Assets\gmod`, WSL `/mnt/f/...`). Never run `tools/assets/deploy.sh`. Never restart the S&box editor. The owner's play session is off limits except `tools/editor.sh` queries.
- Commit with explicit paths after `dotnet test` (Wire.Core) and `tools/check.sh` pass. No Co-Authored-By or any Claude attribution. No push.

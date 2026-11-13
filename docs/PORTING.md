# Porting convention: Lua to C#

The port is a 1:1 translation of the CAP Lua, not a re-implementation.

- One C# file per Lua file, named after it (ring_base/init.lua -> RingBaseInit.cs, partial class when the entity is split).
- Same function names, same order, same constants and magic numbers, same control flow and timer sequences. Keep the Lua comments.
- GMod calls (timer.Simple, Fire, SetNWBool, SetWire, ents.FindInSphere, EmitSound ...) go through one thin shim with the original names, so a translated body reads like the Lua.
- Do not improve, merge or simplify logic. Where S&box has no equivalent, keep the structure and isolate the gap in the shim with a comment naming the Lua call.
- Engine-free parts live in src/Wire.Core (copied to sbox/Code/Core by tools/sync-core.sh), engine parts in sbox/Code.

Status: the ring code (RingBaseInit.cs, RingNetwork.cs, RingPanel.cs) is split per Lua file but still uses its own scheduler (RingNetwork.At) as the timer.Simple shim. Shield and transporter sims are not yet translated in this form.

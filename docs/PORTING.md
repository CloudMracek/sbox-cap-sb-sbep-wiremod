# Porting convention: Lua to C#

The port is a 1:1 translation of the CAP Lua, not a re-implementation.

- One C# file per Lua file, named after it (ring_base/init.lua -> RingBaseInit.cs, partial class when the entity is split).
- Same function names, same order, same constants and magic numbers, same control flow and timer sequences. Keep the Lua comments.
- GMod calls (timer.Simple, Fire, SetNWBool, SetWire, ents.FindInSphere, EmitSound ...) go through one thin shim with the original names, so a translated body reads like the Lua.
- Do not improve, merge or simplify logic. Where S&box has no equivalent, keep the structure and isolate the gap in the shim with a comment naming the Lua call.
- Engine-free parts live in src/Wire.Core (copied to sbox/Code/Core by tools/sync-core.sh), engine parts in sbox/Code.

Status: the GMod shim exists in src/Wire.Core/Gmod (GmodWorld, Entity, PhysObj, Libs: timer, ents, util, constraint, hook, umsg, duplicator, CreateSound, StarGate helpers incl. StarGate.Trace). The CAP rings are rewritten on it, one C# file per Lua file in src/Wire.Core/Cap/Rings (ring_base shared/init/cl_init, ring_base_ancient/goauld/ori, ring_ring, energy_laser, ring_panel + three variants); RingNetwork is gone and RingsHost is only engine glue (stands each device on a scripted entity, turns sound/effect/umsg/wire events into CapFxBus and wire outputs). Shield, transporter and the CAP tool panels are not yet translated in this form. Known gaps: ComputeShadowControl numerics are modelled (vphysics unverified), StartTouch needs the engine TouchProbe (no vphysics shape), env_laser native behaviour, shield interaction of the laser waits for the shield port (StarGate.Trace.IsInShieldCore hook), client vgui windows and the HUD address box are not drawn, ring_ramps stool is not ported, constraint.NoCollide/Weld are no-ops, animation sequences are only raised as events.

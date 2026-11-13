# CAP stargate / DHD parity checklist

Original behaviours read from sources/RafaelDeJongh_cap (stargate_base, stargate_sg1, event_horizon, dhd_base, effects, stargate/vgui/stargatemenus.lua).
`[x]` done and observed or unit-tested, `[~]` done in code but not observed in the editor, `[ ]` open.

## Ring and chevrons (stargate_sg1/init.lua, modules/dialling.lua)
- [~] Ring turns about the gate axis (func_rotating, 15 deg/s normal dial, 30 deg/s start), no spin on a DHD fast dial or an inbound call
- [~] Ring direction flips with every chevron (RingDir = -RingDir), stops while a chevron locks, restarts after
- [~] Ring sound loop with pitch 95 (normal), 93 slow, 102/106 faster; stops at the lock
- [~] Chevron lights: chevrons 1..6 light in order, 7 is the lock chevron, 8 and 9 for longer addresses
- [~] Chevron 7 lock motion (LockUnlock: down and up, 0.4 s delay), then the lock sound
- [~] Symbol-accurate ring stop: ring turns toward and holds at the SymbolsLockGroup angle (9 deg per symbol) of the dialled symbol; not observed in play
- [ ] Original chevron animation sequences (model animation, converted models are static)
- [x] Sounds in original order: roll, chevron, lock (chevron 7), incoming, open, close, fail (existing GateTick)

## Event horizon (event_horizon, effects/eventhorizon_*, stargate_kawoosh)
- [x] Open/close sounds, wormhole loop, kawoosh kill rules, teleport rules (sim)
- [~] Open: horizon grows, kawoosh burst, light (CapHorizon.cs, compiled, not observed in play)
- [ ] Refraction material (zup horizon_dudv/normal): no refraction shader in S&box, generated sprite stays
- [~] Collapse with the 18-frame eh_closing animation (25 fps) (implemented, not observed)
- [~] Teleport FOV/flash effect, screenshake (implemented, not observed)
- [~] Kawoosh particle types per gate (implemented, not observed)

## DHD (dhd_base, stargate/vgui/stargatemenus.lua)
- [x] DHD range, entered symbols, central button dial/close (DhdPanel logic)
- [ ] +use on 3D glyph buttons with glow and 3D glyph overlay (needs per-button models/hitboxes)
- [~] Original SControlePanelDHD / SAddressSelect layout (only title/label/colours adjusted; full Derma layout still open) (Derma look), stargate-info HUD, CAP tool panels
- [ ] Original TTF glyph fonts in the UI

## Verification limits
Converted models are static (no animations), no refraction shader, many original sounds are not in sbox/Assets/capsounds.

# CAP stargate / DHD parity checklist

Original behaviours read from sources/RafaelDeJongh_cap (stargate_base, stargate_sg1, event_horizon, dhd_base, effects, stargate/vgui/stargatemenus.lua).
`[x]` done and observed or unit-tested, `[~]` done in code but not observed in the editor, `[ ]` open.

## Ring and chevrons (stargate_sg1/init.lua, modules/dialling.lua)
- [x] Ring motor = func_rotating (AddRing: maxspeed 30, friction 100, spawnflags 4+16): spin up and down as a linear ramp of 1.13 s (RingMotor.cs; the ramp is derived from the 17 deg coast the Lua calibrates tickSlowDial with, 7.5/15/45/60 give the same ratio). Unit-tested
- [x] Slow dial per symbol (OUTBOUND DIALLING): Reverse + start (first symbol turns the roll down, RingDir -1 -> 1), 0.5 s later SetRingMoving, RingTickSG1 stops the ring with StopFormula (angle = roll + 3, window 17 +- 0.4 before the SymbolsLockGroup angle) so it coasts onto the symbol; unit-tested (rests within 1.5 deg of the symbol, 9 deg per symbol)
- [x] After the stop (PauseActions released): +0.87 s StopRingSound and chevron sound, +0.4 s chevron 7 animation and chevron 7 lights, +1.3 s chevron i lights, +0.4 s chevron 7 off, +0.4 s next symbol; last chevron: +0.97 s chevron 7 lights, LockUnlockLong, lock sound, horizon after CalcDelaySlow - 0.1 s
- [x] Fast dial (DHD/wire): ring starts at 0.9 s, stops 0.8 s before the lock, chevrons light in order (1..6, lock chevron 7; 8 and 9 for longer addresses via Phys), chevron_dhd sound, lock chevron_lock
- [x] Chevron lights are the model skin (Fire("skin",1)): tools/assets/build.py emits every differing mdl skin family as a MaterialGroup "skinN" (chevron.mdl skin1: light_off_sg1 -> light_on_sg1); the gate sets MaterialGroup "skin1"; no tint of the whole chevron
- [x] Chevron sprite (ChevronColor 200,65,0, alpha 100, 24 units) and a 150 unit dynamic light per lit chevron
- [x] Ring sound alexalx/stargate/gate_roll_long.wav (Sounds.Slow, pitch 97 at 30 deg/s), chevron sounds chevron/chevron2 (slow), chevron_dhd (fast), chevron_lock, chevron_incoming; dial_fail_sg1 for sg1/infinity/movie; the generic gate_roll only for other classes
- [~] Chevron 7 lock motion: LockUnlock 1.03 s (nodelay: LockUnlockLong 1.43 s) from the mdl sequence table; the dip is a sine of 8 units, the real bone curve of the animation is not read (converted models are static)
- [~] Not observed in play (no screenshots possible); the roll sign (FromAxis(thin axis, +roll)) follows the chevron placement of AddChevron
- [x] DHD button presses (OnButtonChevron: ring starts on the first press with dhd_ring, stops 0.9 s after the '#', chevron lights per button, chevron_usual sounds, lock sound; '#' with 6-8 symbols locks the called gate and lights its incoming chevrons); unit-tested
- [ ] The slow dial-in of the target gate (progressive inbound chevrons, RingInbound) is not ported; the target lights its chevrons at the lock
- [ ] Ring Symbol / Ring Rotation wire outputs from the ring tick, wire-driven ring rotation (Rotate Ring, Ring Speed Mode 7.5/15/30/45/60)
- [x] Sounds in original order: roll, chevron, lock (chevron 7), incoming, open, close, fail

## Event horizon (event_horizon, effects/eventhorizon_*, stargate_kawoosh)
- [x] Open/close sounds, wormhole loop, kawoosh kill rules, teleport rules (sim)
- [~] Open: horizon grows, kawoosh burst, light (CapHorizon.cs, compiled, not observed in play)
- [ ] Refraction material (zup horizon_dudv/normal): no refraction shader in S&box, generated sprite stays
- [~] Collapse with the 18-frame eh_closing animation (25 fps) (implemented, not observed)
- [~] Teleport FOV/flash effect, screenshake (implemented, not observed)
- [~] Kawoosh particle types per gate (implemented, not observed)

## DHD (dhd_base, stargate/vgui/stargatemenus.lua)
- [x] SgDhd is a port of dhd_base PressButton/RemoveButton: per button toggle, busy windows (0.55 s, 1.5 s for '#' / 9th symbol, 2.5 s after dial, 3 s close), '#' locks the called gate, central DIAL dials only with '#' and 8-10 entries, DIAL closes an open gate, shutdown and 20 s abort timers, wire Press Button mapping (Enter, Backspace, numpad), Buttons Mode / Lock Buttons / Lock Main Button / Disable DHD / Disable Menu; unit-tested
- [x] +use on the 3D buttons: ENT:GetCurrentButton port (DhdLayout.cs generated from the Lua tables: 3.1 deg, DIAL 5 deg, city 5 deg), one prop per button whose material group switches to skin(SkinNumber+1) while lit, SkinBase on the base, per class press/lock sounds (ChevSounds, PlorkSound, LockSound), the lit buttons mirror the gate while it dials otherwise
- [~] Glyph overlay of cl_init (nearby buttons within 20 deg / city 30, aimed button highlight, '#' blink, alpha rules): drawn as projected screen text (no cam3D2D surface text in S&box); not observed in play
- [~] SControlePanelDHD / SAddressSelect: address book list (glyphs, address with group suffix, group/type, name, blocked rows red), search with 0.5 s delay, address field input rules, recent addresses, DHD/computer dial mode checkbox, dial and abort; FindGate follows the group rules of lib.lua; the glyph column is plain text (no glyph font); razor not observed in play
- [ ] stargate-info HUD, CAP tool panels
- [ ] Original TTF glyph fonts in the UI

## Verification limits
Converted models are static (no animations), no refraction shader, many original sounds are not in sbox/Assets/capsounds.

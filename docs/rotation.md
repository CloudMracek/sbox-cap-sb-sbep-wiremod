# Positions and angles: GMod -> S&box

Every ported entity places itself with the Lua's own math, so a wrong pose comes from one of four places:

1. the angle convention between GMod and S&box,
2. the translated Lua math in `src/Wire.Core/SourceMath.cs`,
3. the spawn placement (`ENT:SpawnFunction` or the tool),
4. the converted model's geometry.

The 2026-12-03 audit measured all four in the editor. Only 4, the model geometry, was wrong. Tests: `src/Wire.Tests/Source/SourceMathRotationTests.cs`.

## 1. Convention

Both engines use the same frame:

- x forward, y left, z up;
- `Angle(pitch, yaw, roll)` in degrees, pitch positive looking down, yaw counter-clockwise seen from above, roll positive with the right side down.

S&box `Rotation.From(new Angles(p, y, r))` builds the same basis as Source `AngleMatrix(Angle(p, y, r))`: its columns are forward, left (= -`Angle:Right()`) and up. So `SboxConvert.Rot(Ang a) => Rotation.From(ToS(a))` and `ToS(Vec3)` / `ToW(Vector3)` copy the components with no swap or sign.

Measured in the editor on 2000 random angles:

- `Rotation.From` against `AngleMatrix`: largest difference 4e-7;
- `Rotation.Angles()` round trip: within 2e-5.

## 2. Lua call -> C#

| Lua (GMod) | C# (Wire.Core) | Source SDK function it translates |
|---|---|---|
| `Angle:Forward()` / `:Right()` / `:Up()` | `SourceMath.AngleVectors(a)` | `AngleVectors` (mathlib.cpp) |
| `Entity:GetForward()` / `GetRight()` / `GetUp()` | `Entity.GetForward()` ... via `AngleVectors(GetAngles())` | `CBaseEntity::GetVectors` |
| `Vector:Rotate(ang)` | `SourceMath.Rotate(v, a)` | `VectorRotate(v, AngleMatrix(a))` |
| `LocalToWorld(lpos, lang, opos, oang)` | `SourceMath.LocalToWorld` | `ConcatTransforms(AngleMatrix(oang, opos), AngleMatrix(lang, lpos))` -> `MatrixAngles` |
| `WorldToLocal(pos, ang, opos, oang)` | `SourceMath.WorldToLocal` | `ConcatTransforms(MatrixInvert(AngleMatrix(oang, opos)), AngleMatrix(ang, pos))` |
| `Entity:LocalToWorld(v)` / `WorldToLocal(v)` / `LocalToWorldAngles(a)` | `Entity.LocalToWorld` ... | the same, with the entity's `GetPos()` / `GetAngles()` |
| `Angle:RotateAroundAxis(axis, deg)` | `SourceMath.RotateAroundAxis` | `MatrixBuildRotationAboutAxis` (right-handed) then `ConcatTransforms` |
| `Vector:Angle()` | `SourceMath.VectorAngles(v)` | `VectorAngles`, pitch and yaw in [0, 360) |
| `Vector:AngleEx(up)` | `SourceMath.VectorAngles(f, up)` | `VectorAngles(forward, pseudoup)` |
| `Entity:SetPos` / `SetAngles` on a parented entity | `Entity` keeps `localPos` / local angle | `CBaseEntity::SetAbsOrigin` / `SetAbsAngles` through the parent's matrix |
| world pose -> engine | `SboxConvert.ToS(pos)`, `SboxConvert.Rot(ang)` | `GameObject.WorldTransform` |

The arithmetic is float, as in the SDK.

## 3. Spawn placement

- `ScriptedDevices.Stand(cls, pos, ang)` puts the root at exactly `pos` / `ang`. Measured: 33 classes at Angle(10, 30, 5), position and angles equal to the request to 0.01.
- The spawn menu (`CapCreator.CAP_Spawn_SENT`) calls the translated `ENT:SpawnFunction` through `scripted_ents.GetStored(class).SpawnFunction`, like the Lua. 42 classes register theirs (`GmodWorld.Register(cls, factory, X.SpawnFunction)`); `ents.Create` inside it stands the engine entity at once (`GmodWorld.StandOnCreate`), and the hosts book that entity instead of attaching a second one (`GmodWorld.MadeOn`). So `CartersRampsDHD` (DHD on a ramp) and the other special cases run as in GMod. Tests: `CapCreatorSpawnFunctionTests`.
- Every CAP class that places through a SpawnFunction runs its own translated ENT:SpawnFunction (cap_creator reads scripted_ents.GetStored); the `CapSpawn` rules table is gone. Every CAP class now has its own translated entity file (the spec shells chair_drone, gate_nuke_rings, kull_disruptor, shuttle_turret, tac_bomb, wraiths_grenade, minidrone_key_ent, sat_blast_wave, energy_pulse_stun, naquadah_bomb, wraith_harvester, supergate_dhd, goauld_dhd_prop, atlantis_light, horizon_missile, sg_turret_daedalus, sg_vehicle_daedalus were translated 1:1 on 2026-12-04).

## 4. Model geometry (the cause found)

- `tools/assets/srcmodel.py` writes the converted OBJ in the pose GMod draws: sequence 0, frame 0, by `idle_skin`. The axes go through `yup(p) = (p[1], p[2], p[0])`, which the S&box OBJ importer maps back.
- The VMDL is written with `import_rotation = [0, 0, 0]`.

Since commit 335461ab2 (2026-11-14), the converted models show the idle pose rather than the raw VVD bind pose. Many CAP, SBEP and Wire models have a root bone at -90 deg about z.

The live content addon was never redeployed after that commit. Measured on 2026-12-03: 612 of 6963 loaded models had bounds different from the GMod idle pose, and 516 of them were exactly -90 deg yaw.

How to check a model:

1. Take its idle-pose AABB from the VVD and bone data.
2. Read the engine bounds: `Model.Load(path).Bounds` in the editor.
3. Compare them. The scripts are `tools/assets/rotcheck/`.

Fixed on 2026-12-03:

- The 1330 changed models from the current converter output were copied into the live addon (.obj, .phys.obj, .mtl, .vmdl). Each replaced file was backed up first, nothing was deleted, and 265 missing materials were added.
- Those models, plus 7 whose `.vmdl_c` was older than their OBJ, were force-compiled with `Compile(true)`. Afterwards all 1337 match the source bounds.
- In the editor, 41 entity parts with converted models (CAP, SB, SBEP, Wire, SProps), stood at Angle(10, 30, 5), now match GMod. Before the fix, 19 of them were off.

Physics (2026-12-04): the converter now builds the collider the way Source does. `PhysModelCreate` (physics_shared.cpp, reached through VPhysicsInitNormal, `PhysicsInit(SOLID_VPHYSICS)` and prop_physics) takes solid 0 only and puts it in the entity frame with no bone transform. The old `srcphy.align` merged every solid and rotated them by a bounds guess. 47 colliders changed (player models with one solid per bone, plus props the guess had turned, e.g. f302/body, drone_chair, minidrone). They were deployed with backups (assets-backup-live-2026-12-04-phys0) and run through Compile(true). Engine physics bounds now match source solid 0 in 44 of 47 (before: 9). The last three, gateglider and the two pg_wraith models, are off by 2.1 to 2.4%. The daedalus turret was not changed: its own .phy lies about 2000 units from the mesh, and GMod places it the same way (the turret is parented to the ship).

Dev shapes (2026-12-04): the converter had built these models but they were never copied to the live addon, so the engine drew its error shape. This covered 150 models: 58 from HL2 (e.g. `props_c17/lampshade001a`, `props_lab/monitor01b`, `props_trainstation/trashcan_indoor001b`) and all 92 from the caexian gma. drone_launcher has no model of its own (its `SetModel` is commented out in the Lua). The drones stool gives it one from its HL2 list, with the trashcan as the default, and that model was one of the missing ones. The 588 files and 166 materials were copied with no overwrites and compiled with Compile(true). In the editor all 150 now load without error, all 12 drones-stool models load, and a drone_launcher spawned through the stool carries the trashcan or, when picked, the blue barrel.

Ramp drift (resolved 2026-12-04): the frozen ramp never moved. Entity:GetPos read the GameObject transform, which shows the physics body one step late; the DHD SpawnFunction placed off the falling ramp's previous pose. GetPos/GetAngles/LocalToWorld now read the body (SboxConvert.Pose, Source's VPhysicsUpdate), and the DHD lands exactly on the ramp.

Chevron glow (2026-12-04): the sprites were never drawn because the bare Lua EyePos() in a C# Entity subclass bound to Entity:EyePos (the gate's own origin), so StarGate.LOSVector started inside the ring and hit it. Fixed in 21 client files. effects/multi_purpose_noz is converted (tools/assets/sprites.py: glow04 from the GMod VPK plus the original vmt); its $spriterendermode 9 has no Z test (public/const.h) and is drawn in the Overlay layer. SpriteRenderer's Overlay layer is OverlayWithDepth (measured: the glow showed only above the chevron's edge), so no-Z sprites are points of one SceneCustomObject drawn by sbox/Assets/shaders/gmod_sprite_glow.shader (view-parallel quad, texture * color, src*a+dest, depth test off); verified in the editor, the glow lies over the chevron face. The dynamic light follows cl_stargate_dynlights, which CAP defaults to 0, so by default there is none, as in the original.

Still open:

- Colliders of gateglider and the two pg_wraith models are 2.1 to 2.4% off source solid 0.

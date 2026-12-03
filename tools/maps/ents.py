#!/usr/bin/env python3
"""Writes what the map entity loader (sbox/Code/Game/MapLoader.cs) reads, from a map's BSP:

  python3 -I tools/maps/ents.py <map .gma or .bsp> <out dir>

  <out dir>/<map>.ents   the entity lump (lump 0) as the engine reads it (MapEntity_ParseAllEntities), byte for byte
  <out dir>/<map>.props  the static props of the sprp game lump, one per line, tab separated:
                         model  origin(x y z)  angles(p y r)  skin  solid  flags
  <out dir>/<map>.models the brush models of the model lump (lump 14, dmodel_t), one per line, tab separated, line N is "*N":
                         mins(x y z)  maxs(x y z)  origin(x y z)
                         what modelinfo->GetModelBounds gives SetModel( "*N" ) for the collision bounds (CollisionProp()->OBBSize())
Static props are not entities in Source (the engine draws them and gives them collision); the loader stands them as plain
scene objects that ents.* does not return. Versions 4 to 6 of the sprp lump are read (sb_caexian is 6)."""
import os, struct, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gmaindex

MAP, OUT = sys.argv[1], sys.argv[2]
name = os.path.splitext(os.path.basename(MAP))[0]
if MAP.lower().endswith(".gma"):
    f = open(MAP, "rb"); assert f.read(4) == b"GMAD"; ver = f.read(1)[0]; f.read(16)
    if ver > 1:
        while gmaindex.cstr(f): pass
    for _ in range(3): gmaindex.cstr(f)
    f.read(4); files = []
    while True:
        n = struct.unpack("<I", f.read(4))[0]
        if n == 0: break
        fn = gmaindex.cstr(f); size, crc = struct.unpack("<qI", f.read(12)); files.append((fn, size))
    pos = f.tell()
    for fn, size in files:
        if fn.lower().endswith(".bsp"):
            f.seek(pos); bsp = f.read(size); name = os.path.splitext(os.path.basename(fn))[0]; break
        pos += size
    else:
        sys.exit("no .bsp in " + MAP)
else:
    bsp = open(MAP, "rb").read()
assert bsp[:4] == b"VBSP", "not a VBSP file"

def lump(i):
    ofs, ln = struct.unpack_from("<ii", bsp, 8 + 16 * i)
    return bsp[ofs:ofs + ln]

os.makedirs(OUT, exist_ok=True)
ents = lump(0).rstrip(b"\0")
open(os.path.join(OUT, name + ".ents"), "wb").write(ents)

g = lump(35); props = []
for i in range(struct.unpack_from("<i", g, 0)[0]):
    gid, flags, gver, gofs, glen = struct.unpack_from("<4sHHii", g, 4 + 16 * i)
    if gid != b"prps": continue
    assert 4 <= gver <= 6, "sprp version %d" % gver
    d = bsp[gofs:gofs + glen]
    k = struct.unpack_from("<i", d, 0)[0]
    names = [d[4 + 128 * j:4 + 128 * (j + 1)].split(b"\0")[0].decode("latin-1") for j in range(k)]
    o = 4 + 128 * k
    o += 4 + 2 * struct.unpack_from("<i", d, o)[0]
    cnt = struct.unpack_from("<i", d, o)[0]; o += 4
    size = {4: 56, 5: 60, 6: 64}[gver]
    assert len(d) - o == cnt * size, "sprp size %d for %d props" % (len(d) - o, cnt)
    for j in range(cnt):
        x, y, z, p, yw, r, ptype, fl, lc, solid, pflags, skin = struct.unpack_from("<6fHHHBBi", d, o + j * size)
        props.append("%s\t%g %g %g\t%g %g %g\t%d\t%d\t%d" % (names[ptype], x, y, z, p, yw, r, skin, solid, pflags))
open(os.path.join(OUT, name + ".props"), "w").write("".join(l + "\n" for l in props))
m = lump(14); models = []
assert len(m) % 48 == 0, "dmodel_t lump size %d" % len(m)
for j in range(len(m) // 48):
    v = struct.unpack_from("<9f", m, j * 48)
    models.append("%g %g %g\t%g %g %g\t%g %g %g" % v)
open(os.path.join(OUT, name + ".models"), "w").write("".join(l + "\n" for l in models))
print("%s: %d bytes of entities, %d static props, %d brush models" % (name, len(ents), len(props), len(models)))

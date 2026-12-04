#!/usr/bin/env python3
"""Writes what the map entity loader (sbox/Code/Game/MapLoader.cs) reads, from a map's BSP:

  python3 -I tools/maps/ents.py <map .gma or .bsp> <out dir>

  <out dir>/<map>.ents   the entity lump (lump 0) as the engine reads it (MapEntity_ParseAllEntities), byte for byte
  <out dir>/<map>.props  the static props of the sprp game lump, one per line, tab separated:
                         model  origin(x y z)  angles(p y r)  skin  solid  flags
  <out dir>/<map>.models the brush models of the model lump (lump 14, dmodel_t), one per line, tab separated, line N is "*N":
                         mins(x y z)  maxs(x y z)  origin(x y z)
                         what modelinfo->GetModelBounds gives SetModel( "*N" ) for the collision bounds (CollisionProp()->OBBSize())
  <out dir>/<map>.collision  the collision data the client engine trace answers from (Source/ClientEngineTrace.cs), little endian:
                         "KCOL", u32 nodes, u32 leafs, u32 models; nodes (f32 nx ny nz dist, i32 child0 child1; the world tree
                         from dmodel 0's headnode, a negative child is -1-leaf); leaf contents (i32 each); per model (the brush models of
                         the entities that call UTIL_TraceModel on themselves: func_precipitation): u32 model, u32 brushes, per brush
                         i32 contents, u32 sides, per side f32 nx ny nz dist (the brush's planes, the leaf brushes of the model's tree)
Static props are not entities in Source (the engine draws them and gives them collision); the loader stands them as plain
scene objects that ents.* does not return. Versions 4 to 6 of the sprp lump are read (sb_caexian is 6)."""
import os, re, struct, sys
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

# the world tree and the brushes of the precipitation volumes
def arr(i, sz, fmt):
    d = lump(i); return [struct.unpack_from(fmt, d, k * sz) for k in range(len(d) // sz)]
planes = arr(1, 20, "<4fi"); nodes = arr(5, 32, "<3i6hHHhh"); leafs = arr(10, 32, "<ihh3h3hHHHHhh")
leafbrushes = [v[0] for v in arr(17, 2, "<H")]; brushes = arr(18, 12, "<3i"); sides = arr(19, 8, "<Hhhh")
mdl = arr(14, 48, "<9f3i")
hits = set()
for blk in ents.decode("latin-1").split("}"):
    kv = dict(re.findall(r'"([^"]+)"\s+"([^"]*)"', blk))
    if kv.get("classname") == "func_precipitation" and kv.get("model", "").startswith("*"):
        hits.add(int(kv["model"][1:]))
def brushes_of(head):
    seen, st, out = set(), [head], []
    while st:
        c = st.pop()
        if c >= 0:
            st += [nodes[c][2], nodes[c][1]]
        else:
            l = leafs[-1 - c]
            for k in range(l[11], l[11] + l[12]):
                b = leafbrushes[k]
                if b not in seen: seen.add(b); out.append(b)
    return out
order = {}
st = [mdl[0][9]]
while st:
    c = st.pop()
    if c >= 0 and c not in order:
        order[c] = len(order); st += [nodes[c][2], nodes[c][1]]
def ref(c): return order[c] if c >= 0 else c
col = bytearray(b"KCOL") + struct.pack("<3I", len(order), len(leafs), len(hits))
for c in sorted(order, key=order.get):
    pl = planes[nodes[c][0]]
    col += struct.pack("<4f2i", pl[0], pl[1], pl[2], pl[3], ref(nodes[c][1]), ref(nodes[c][2]))
for l in leafs: col += struct.pack("<i", l[0])
for n in sorted(hits):
    bl = brushes_of(mdl[n][9]); col += struct.pack("<2I", n, len(bl))
    for b in bl:
        fs, ns, ct = brushes[b]; col += struct.pack("<iI", ct, ns)
        for sd in sides[fs:fs + ns]:
            pl = planes[sd[0]]; col += struct.pack("<4f", pl[0], pl[1], pl[2], pl[3])
open(os.path.join(OUT, name + ".collision"), "wb").write(col)
print("%s: %d bytes of entities, %d static props, %d brush models, %d bytes of collision (%d nodes, %d leafs, models %s)" % (name, len(ents), len(props), len(models), len(col), len(order), len(leafs), sorted(hits)))

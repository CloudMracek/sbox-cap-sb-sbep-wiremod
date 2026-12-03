#!/usr/bin/env python3
"""Copies a map .gma with the non-finite displacement alphas of its BSP set to 0, so S&box's Source 1 mount accepts it:

  python3 -I tools/maps/bsppatch.py <map .gma> <out .gma>

S&box's BSP reader (Source1.BspFile.ValidateGeometry) rejects the whole map when any CDispVert float is not finite. sb_caexian has
159 dispverts (9 displacements, power 4) whose m_flAlpha is NaN; their m_vVector and m_flDist are finite. Source draws such a map:
the alpha only weights the WorldVertexTransition blend. GAP: the Source engine's displacement code is not in the SDK, so what it
does with a NaN alpha is not readable; on x86 a C cast of NaN to an integer gives 0x80000000, whose low byte is 0, which is why 0
is written. Positions or distances that are not finite are not patched: the script stops, because no value would be faithful.
The rest of the file is copied byte for byte (the GMA's per-file and trailing CRCs are left as they were; the mount does not read them)."""
import math, os, struct, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gmaindex

SRC, OUT = sys.argv[1], sys.argv[2]
data = bytearray(open(SRC, "rb").read())
f = open(SRC, "rb"); assert f.read(4) == b"GMAD"; ver = f.read(1)[0]; f.read(16)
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
    if fn.lower().endswith(".bsp"): break
    pos += size
else:
    sys.exit("no .bsp in " + SRC)
assert data[pos:pos + 4] == b"VBSP"
LUMP_DISP_VERTS = 33
ofs, ln = struct.unpack_from("<ii", data, pos + 8 + 16 * LUMP_DISP_VERTS)
patched = 0
for k in range(ln // 20):
    o = pos + ofs + 20 * k
    x, y, z, dist, alpha = struct.unpack_from("<5f", data, o)
    if not all(math.isfinite(v) for v in (x, y, z, dist)):
        sys.exit("dispvert %d has a non-finite position or distance" % k)
    if not math.isfinite(alpha):
        struct.pack_into("<f", data, o + 16, 0.0); patched += 1
open(OUT, "wb").write(data)
print("%s: %d dispvert alphas set to 0" % (fn, patched))

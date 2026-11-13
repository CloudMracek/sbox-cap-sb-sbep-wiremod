"""Source 1 .phy (VPhysics / IVP compact surface) reader -> list of convex pieces (each a vertex list + triangles), in inches."""
import struct, re

IVP2HL = 1.0 / 0.0254

def read_phy(path):
    b = open(path, "rb").read()
    hsize, _, nsolid, _ = struct.unpack_from("<iiii", b, 0)
    off = hsize
    pieces = []
    for s in range(nsolid):
        size, = struct.unpack_from("<i", b, off)
        st = off + 4
        if b[st:st + 4] != b"VPHY": break
        surf = st + 28
        root, = struct.unpack_from("<i", b, surf + 32)
        stack = [surf + root]
        while stack:
            n = stack.pop()
            right, ledge_off = struct.unpack_from("<ii", b, n)
            if right == 0:
                led = n + ledge_off
                pieces.append(_ledge(b, led))
            else:
                stack.append(n + right); stack.append(n + 28)
        off = st + size
    # trailing keyvalues text: surfaceprop
    tail = b[off:].decode("latin-1", "replace")
    m = re.search(r'"surfaceprop"\s+"([^"]+)"', tail, re.I)
    surf = m.group(1).lower() if m else "default"
    return [p for p in pieces if p[1]], surf

def _ledge(b, led):
    cpoint, _, flags, ntri = struct.unpack_from("<iiIh", b, led)
    pts_base = led + cpoint
    verts, idx = [], {}
    tris = []
    for t in range(ntri):
        to = led + 16 + t * 16
        ids = []
        for e in range(3):
            p, = struct.unpack_from("<H", b, to + 4 + e * 4)
            if p not in idx:
                x, y, z = struct.unpack_from("<3f", b, pts_base + p * 16)
                idx[p] = len(verts)
                verts.append((x * IVP2HL, z * IVP2HL, -y * IVP2HL))
            ids.append(idx[p])
        tris.append(tuple(ids))
    return verts, tris

def _ext(pts):
    lo = [min(p[i] for p in pts) for i in range(3)]; hi = [max(p[i] for p in pts) for i in range(3)]
    return lo, hi

# yaw turns (and a mirror) tried to bring the physics into the render mesh's frame
_ROTS = [lambda v: (v[0], v[1], v[2]), lambda v: (-v[1], v[0], v[2]), lambda v: (-v[0], -v[1], v[2]), lambda v: (v[1], -v[0], v[2])]

def align(pieces, render_pts):
    """The .phy frame of some models differs from the render mesh frame by a yaw; pick the turn whose bounds fit the render bounds best.
    The collider is written in S&box axes directly (the physics OBJ import does not rotate, unlike the render OBJ)."""
    rlo, rhi = _ext(render_pts)
    allv = [v for vs, _ in pieces for v in vs]
    best = None
    for r in _ROTS:
        lo, hi = _ext([r(v) for v in allv])
        err = sum(abs(lo[i] - rlo[i]) + abs(hi[i] - rhi[i]) for i in range(3))
        if best is None or err < best[0] - 1e-6: best = (err, r)
    return best[1]

def write_obj(path, pieces, rot=None):
    rot = rot or _ROTS[0]
    lines = []; base = 1
    for i, (verts, tris) in enumerate(pieces):
        lines.append("o piece_%d" % i)
        lines += ["v %.5f %.5f %.5f" % rot(v) for v in verts]
        for a, b, c in tris:
            lines.append("f %d %d %d" % (a + base, b + base, c + base))
        base += len(verts)
    open(path, "w").write("\n".join(lines) + "\n")

"""Source 1 .phy (VPhysics / IVP compact surface) reader -> list of convex pieces (each a vertex list + triangles), in inches.

The collider a model gets is the one Source builds for it: PhysModelCreate (game/shared/physics_shared.cpp, through VPhysicsInitNormal, which
ENT:PhysicsInit(SOLID_VPHYSICS) and prop_physics use) parses the first "solid" block (PhysModelParseSolidByIndex with -1, index 0) and calls
CreatePolyObject(solids[0], ..., origin, angles): solid 0 only, its vertices in the entity's own frame, no bone transform. The other solids of a
jointed model are prop_ragdoll's (one per bone), not the prop's."""
import struct, re

IVP2HL = 1.0 / 0.0254

def read_phy(path):
    b = open(path, "rb").read()
    hsize, _, nsolid, _ = struct.unpack_from("<iiii", b, 0)
    off = hsize
    pieces = []; first = []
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
        if s == 0: first = list(pieces)  # solids[0]: the prop's collider (see above); the loop goes on to find the keyvalues text
    # trailing keyvalues text: surfaceprop
    tail = b[off:].decode("latin-1", "replace")
    m = re.search(r'"surfaceprop"\s+"([^"]+)"', tail, re.I)
    surf = m.group(1).lower() if m else "default"
    return [p for p in first if p[1]], surf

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

def write_obj(path, pieces):
    # the importer treats OBJ as Y-up and turns it (x,y,z)->(z,x,y), for the collider as for the render mesh: pre-apply the inverse (same as srcmodel.yup)
    rot = lambda q: (q[1], q[2], q[0])
    lines = []; base = 1
    for i, (verts, tris) in enumerate(pieces):
        lines.append("o piece_%d" % i)
        lines += ["v %.5f %.5f %.5f" % rot(v) for v in verts]
        for a, b, c in tris:
            lines.append("f %d %d %d" % (a + base, b + base, c + base))
        base += len(verts)
    open(path, "w").write("\n".join(lines) + "\n")

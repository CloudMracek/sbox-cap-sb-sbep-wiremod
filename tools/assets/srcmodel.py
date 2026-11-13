"""Source 1 model reader: .mdl + .vvd + .dx90.vtx (LOD0) -> meshes per material, and .phy -> convex pieces.
Pure python, no dependencies. Static reference pose only (no skeleton/animation)."""
import struct, os

class ModelError(Exception): pass

def _cstr(b, off):
    e = b.index(b"\0", off)
    return b[off:e].decode("latin-1")

def read_vvd(path):
    b = open(path, "rb").read()
    if b[:4] != b"IDSV": raise ModelError("bad vvd")
    # header: id ver checksum numLODs numLODVertexes[8] numFixups fixupTableStart vertexDataStart tangentDataStart
    numLods = struct.unpack_from("<i", b, 12)[0]
    nfix, fixoff, vtxoff, _ = struct.unpack_from("<iiii", b, 16 + 32)
    def vert(i):
        o = vtxoff + i * 48
        f = struct.unpack_from("<3f3B B 3f 3f 2f", b, o)
        return f[7:10], f[10:13], f[13:15], f[3:6], f[0:3], f[6]
    nverts = (len(b) - vtxoff) // 48
    if nfix:
        ids = []
        for k in range(nfix):
            lod, src, n = struct.unpack_from("<iii", b, fixoff + k * 12)
            if lod >= 0: ids.extend(range(src, src + n))
    else:
        ids = list(range(struct.unpack_from("<i", b, 16)[0]))
    return [vert(i) for i in ids]

def read_vtx(path):
    """-> bodyparts[ models[ meshes[ list of triangles (orig vertex ids, relative to mesh vertexoffset) ] ] ] for LOD0"""
    b = open(path, "rb").read()
    ver, = struct.unpack_from("<i", b, 0)
    nbp, bpo = struct.unpack_from("<ii", b, 28)
    res = []
    for bp in range(nbp):
        o = bpo + bp * 8
        nm, mo = struct.unpack_from("<ii", b, o); o_bp = o
        models = []
        for m in range(nm):
            o = o_bp + mo + m * 8
            nl, lo = struct.unpack_from("<ii", b, o)
            o_m = o
            o = o_m + lo  # lod 0
            nmesh, meshoff, _ = struct.unpack_from("<iif", b, o)
            o_l = o
            meshes = []
            for me in range(nmesh):
                o = o_l + meshoff + me * 9
                nsg, sgo = struct.unpack_from("<ii", b, o)
                o_me = o
                tris = []
                for sg in range(nsg):
                    o = o_me + sgo + sg * 25
                    nv, vo, ni, io, ns, so = struct.unpack_from("<iiiiii", b, o)
                    o_sg = o
                    sgtris = []
                    verts = [struct.unpack_from("<H", b, o_sg + vo + i * 9 + 4)[0] for i in range(nv)]
                    idx = [struct.unpack_from("<H", b, o_sg + io + i * 2)[0] for i in range(ni)]
                    for s in range(ns):
                        so2 = o_sg + so + s * 27
                        sni, sio = struct.unpack_from("<ii", b, so2)
                        sflags = b[so2 + 18]
                        sidx = idx[sio:sio + sni]
                        if sflags & 2:  # strip
                            for i in range(len(sidx) - 2):
                                a, bb, c = sidx[i], sidx[i+1], sidx[i+2]
                                sgtris.append((a, bb, c) if i % 2 == 0 else (bb, a, c))
                        else:
                            for i in range(0, len(sidx) - 2, 3):
                                sgtris.append((sidx[i], sidx[i+1], sidx[i+2]))
                    # translate strip-group local indices to orig mesh vertex ids
                    tris.extend(tuple(verts[i] for i in t) for t in sgtris)
                meshes.append(tris)
            models.append(meshes)
        res.append(models)
    return res

def read_mdl(path):
    b = open(path, "rb").read()
    if b[:4] != b"IDST": raise ModelError("bad mdl")
    ver, = struct.unpack_from("<i", b, 4)
    name = b[12:76].split(b"\0")[0].decode("latin-1")
    ntex, texoff, ndir, diroff, nskinref, nskinfam, skinoff, nbp, bpo = struct.unpack_from("<iiiiiiiii", b, 204)
    texs = []
    for i in range(ntex):
        o = texoff + i * 64
        texs.append(_cstr(b, o + struct.unpack_from("<i", b, o)[0]))
    dirs = [_cstr(b, struct.unpack_from("<i", b, diroff + i * 4)[0]) for i in range(ndir)]
    skin = [list(struct.unpack_from("<%dh" % nskinref, b, skinoff + f * nskinref * 2)) for f in range(nskinfam)]
    bps = []
    for i in range(nbp):
        o = bpo + i * 16
        sn, nm, base, mi = struct.unpack_from("<iiii", b, o)
        models = []
        for m in range(nm):
            mo = o + mi + m * 148
            nmesh, meshidx, nvert, vertidx = struct.unpack_from("<iiii", b, mo + 72)
            meshes = []
            for k in range(nmesh):
                eo = mo + meshidx + k * 116
                mat, _, mnv, mvo = struct.unpack_from("<iiii", b, eo)
                meshes.append((mat, mnv, mvo))
            models.append((nvert, vertidx // 48, meshes))
        bps.append((_cstr(b, o + sn) if sn else "", models))
    return dict(version=ver, name=name, textures=texs, cdmaterials=dirs, skin=skin, bodyparts=bps)

def load_model(mdlpath):
    """-> dict(info, groups={texture_name: (verts, tris)}) merged over all bodyparts (first model of each bodypart)."""
    base = mdlpath[:-4]
    info = read_mdl(mdlpath)
    vvd = read_vvd(base + ".vvd")
    vtxp = base + ".dx90.vtx"
    if not os.path.exists(vtxp): vtxp = base + ".dx80.vtx"
    if not os.path.exists(vtxp): vtxp = base + ".sw.vtx"
    vtx = read_vtx(vtxp)
    groups = {}
    for bi, (bname, models) in enumerate(info["bodyparts"]):
        mi = next((k for k in range(len(models)) if any(vtx[bi][k])), 0)  # first non-empty alternative of the bodypart
        nvert, vstart, meshes = models[mi]
        vtxmeshes = vtx[bi][mi]
        for (mat, mnv, mvo), tris in zip(meshes, vtxmeshes):
            tex = info["textures"][info["skin"][0][mat]] if info["skin"] and mat < len(info["skin"][0]) else "missing"
            g = groups.setdefault(tex, [])
            for t in tris:
                g.append(tuple(vstart + mvo + i for i in t))
    return info, vvd, groups

def yup(p):
    """The importer treats OBJ as Y-up and rotates it (x,y,z)->(z,x,y) into S&box; write the inverse so the model keeps Source axes."""
    return (p[1], p[2], p[0])

def write_obj(path, info, vvd, groups, mtlname=None):
    """OBJ keeps y/z as-is (Source: x fwd, y left, z up == S&box). Winding flipped for handedness? Source is clockwise front faces."""
    lines = []
    mtlname = os.path.basename(path)[:-4] + ".mtl"
    open(path[:-4] + ".mtl", "w").write("".join("newmtl %s\nKd 1 1 1\n\n" % t.replace(" ", "_") for t in groups))
    lines.append("mtllib " + mtlname)
    remap = {}
    out_v, out_n, out_t = [], [], []
    for tex, tris in groups.items():
        lines_g = []
        for t in tris:
            for vi in t:
                if vi not in remap:
                    remap[vi] = len(remap) + 1
                    p, n, uv = vvd[vi][0], vvd[vi][1], vvd[vi][2]
                    out_v.append("v %.5f %.5f %.5f" % yup(p))
                    out_n.append("vn %.5f %.5f %.5f" % yup(n))
                    out_t.append("vt %.5f %.5f" % (uv[0], 1 - uv[1]))
    lines += out_v + out_t + out_n
    for tex, tris in groups.items():
        lines.append("g " + tex.replace(" ", "_"))
        lines.append("usemtl " + tex.replace(" ", "_"))
        for t in tris:
            a, b_, c = (remap[i] for i in t)
            # Source winds clockwise; OBJ expects counter-clockwise -> reverse
            lines.append("f %d/%d/%d %d/%d/%d %d/%d/%d" % (c, c, c, b_, b_, b_, a, a, a))
    open(path, "w").write("\n".join(lines) + "\n")


def write_smd(path, vvd, groups):
    """Reference SMD: one root bone, Source axes/units kept as they are."""
    L = ["version 1", "nodes", '0 "root" -1', "end", "skeleton", "time 0", "0 0 0 0 0 0 0", "end", "triangles"]
    for tex, tris in groups.items():
        m = tex.replace(" ", "_")
        for t in tris:
            L.append(m)
            for vi in t:
                p, n, uv = vvd[vi][0], vvd[vi][1], vvd[vi][2]
                L.append("0 %.5f %.5f %.5f %.5f %.5f %.5f %.5f %.5f" % (p + n + (uv[0], 1 - uv[1])))
    L.append("end")
    open(path, "w").write("\n".join(L) + "\n")

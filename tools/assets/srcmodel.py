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


# ---- the pose the engine shows: sequence 0 ("idle"), frame 0 ----
# VVD vertices are the bind pose; the engine draws boneToWorld(anim frame) * poseToBone * v. A model whose idle animation differs from
# its bind pose (the CAP gate models: Bone01 is bound at -90 deg about z, idle is the identity) is drawn turned in the game; converting
# the raw VVD would turn it back (the gate would lie 90 deg off its own forward, chevron rolls and ring spin about the wrong axis).

import math

def _qmat(q):
    x, y, z, w = q
    return ((1 - 2*y*y - 2*z*z, 2*x*y - 2*z*w, 2*x*z + 2*y*w),
            (2*x*y + 2*z*w, 1 - 2*x*x - 2*z*z, 2*y*z - 2*x*w),
            (2*x*z - 2*y*w, 2*y*z + 2*x*w, 1 - 2*x*x - 2*y*y))

def _euler_q(r):
    """Source AngleQuaternion(RadianEuler(roll=x, pitch=y, yaw=z))"""
    sr, cr = math.sin(r[0] * .5), math.cos(r[0] * .5)
    sp, cp = math.sin(r[1] * .5), math.cos(r[1] * .5)
    sy, cy = math.sin(r[2] * .5), math.cos(r[2] * .5)
    return (sr*cp*cy - cr*sp*sy, cr*sp*cy + sr*cp*sy, cr*cp*sy - sr*sp*cy, cr*cp*cy + sr*sp*sy)

def _mmul(a, b):
    """3x4 (rotation rows + translation) product a*b"""
    return tuple(tuple(sum(a[i][k] * b[k][j] for k in range(3)) + (a[i][3] if j == 3 else 0) for j in range(4)) for i in range(3))

def _q48(w):
    x = (w[0] - 32768) / 32768.0; y = (w[1] - 32768) / 32768.0; z = ((w[2] & 0x7fff) - 16384) / 16384.0
    ww = math.sqrt(max(0.0, 1 - x*x - y*y - z*z))
    return (x, y, z, -ww if (w[2] >> 15) & 1 else ww)

def _q64(w):
    x = ((w & 0x1fffff) - 1048576) / 1048576.5; y = (((w >> 21) & 0x1fffff) - 1048576) / 1048576.5; z = (((w >> 42) & 0x1fffff) - 1048576) / 1048576.5
    ww = math.sqrt(max(0.0, 1 - x*x - y*y - z*z))
    return (x, y, z, -ww if (w >> 63) & 1 else ww)

IDLE_UNREAD = []  # models whose idle pose could not be read (kept in the bind pose)

def idle_world(mdlpath):
    """-> (bones, world): the bones of the .mdl (parent, pos, quat, rot, posscale, rotscale, poseToBone) and the 3x4 boneToWorld of each in the idle
    pose (sequence 0, frame 0); None when the pose cannot be read (animation in an external .ani, delta animation): the bind pose then."""
    b = open(mdlpath, "rb").read()
    nb, bi = struct.unpack_from("<ii", b, 156)
    nla, lai = struct.unpack_from("<ii", b, 180)
    nseq, sqi = struct.unpack_from("<ii", b, 188)
    if nb == 0 or nseq == 0 or nla == 0: return None
    bones = []
    for i in range(nb):
        o = bi + i * 216
        par, = struct.unpack_from("<i", b, o + 4)
        pos = struct.unpack_from("<3f", b, o + 32); q = struct.unpack_from("<4f", b, o + 44); rot = struct.unpack_from("<3f", b, o + 60)
        ps = struct.unpack_from("<3f", b, o + 72); rs = struct.unpack_from("<3f", b, o + 84)
        ptb = struct.unpack_from("<12f", b, o + 96)
        bones.append((par, pos, q, rot, ps, rs, tuple(tuple(ptb[r * 4:r * 4 + 4]) for r in range(3))))
    o = sqi
    nbl, aii = struct.unpack_from("<ii", b, o + 56)
    if nbl < 1: return None
    idx, = struct.unpack_from("<h", b, o + aii)
    ad = lai + idx * 100
    nfr, = struct.unpack_from("<i", b, ad + 16)
    animblock, animindex = struct.unpack_from("<ii", b, ad + 52)
    aflags, = struct.unpack_from("<i", b, ad + 12)
    if aflags & 0x0020: return None  # STUDIO_ALLZEROS: every bone stays at its bind pose
    if aflags & 0x0044: IDLE_UNREAD.append(mdlpath); return None  # STUDIO_DELTA / STUDIO_FRAMEANIM: not a pose
    secidx, secframes = struct.unpack_from("<ii", b, ad + 84)
    if secidx and secframes > 0 and nfr > secframes + 2:
        animblock, animindex = struct.unpack_from("<ii", b, ad + secidx)  # section 0 holds frame 0
    if animblock != 0 or animindex == 0: IDLE_UNREAD.append(mdlpath); return None  # animation in an external .ani
    local = {}
    p = ad + animindex
    while True:
        bone, fl, nxt = struct.unpack_from("<BBH", b, p)
        if bone == 255: break  # end marker: no (more) animated bones, the rest stay at the bind pose
        if bone >= nb: IDLE_UNREAD.append(mdlpath); return None
        d = p + 4
        rot = pos = None
        bn = bones[bone]
        if fl & 0x20: rot = _q64(struct.unpack_from("<Q", b, d)[0]); d += 8
        if fl & 0x02: rot = _q48(struct.unpack_from("<3H", b, d)); d += 6
        if fl & 0x01: pos = struct.unpack_from("<3e", b, d); d += 6
        base = p + 4
        if fl & 0x08:  # ANIMROT: RLE values, frame 0
            vp = struct.unpack_from("<3h", b, d); e = []
            for k in range(3):
                v = 0.0
                if vp[k] > 0:
                    valid, total = struct.unpack_from("<BB", b, d + vp[k])
                    if valid > 0: v = struct.unpack_from("<h", b, d + vp[k] + 2)[0]
                e.append(bn[3][k] + v * bn[5][k])
            d += 6; rot = _euler_q(e)
        if fl & 0x04:
            pv = struct.unpack_from("<3h", b, d); e = []
            for k in range(3):
                v = 0.0
                if pv[k] > 0:
                    valid, total = struct.unpack_from("<BB", b, d + pv[k])
                    if valid > 0: v = struct.unpack_from("<h", b, d + pv[k] + 2)[0]
                e.append(bn[1][k] + v * bn[4][k])
            pos = tuple(e)
        local[bone] = (rot, pos)
        if nxt == 0: break
        p += nxt
    world = []
    for i, bn in enumerate(bones):
        rot, pos = local.get(i, (None, None))
        m = _qmat(rot if rot is not None else bn[2])
        t = pos if pos is not None else bn[1]
        lm = tuple(tuple(m[r]) + (t[r],) for r in range(3))
        world.append(lm if bn[0] < 0 else _mmul(world[bn[0]], lm))
    return bones, world

def _bind_world(mdlpath):
    b = open(mdlpath, "rb").read()
    nb, bi = struct.unpack_from("<ii", b, 156)
    world = []
    for i in range(nb):
        o = bi + i * 216
        par, = struct.unpack_from("<i", b, o + 4)
        t = struct.unpack_from("<3f", b, o + 32); m = _qmat(struct.unpack_from("<4f", b, o + 44))
        lm = tuple(tuple(m[r]) + (t[r],) for r in range(3))
        world.append(lm if par < 0 else _mmul(world[par], lm))
    return world

def idle_skin(mdlpath):
    """-> per bone skin matrix (3x4: boneToWorld(idle frame 0) * poseToBone), or None when the idle pose is the bind pose or cannot be read."""
    iw = idle_world(mdlpath)
    if iw is None: return None
    bones, world = iw
    nb = len(bones)
    skin = [_mmul(world[i], bones[i][6]) for i in range(nb)]
    ident = all(abs(sk[r][c] - (1.0 if r == c else 0.0)) < 1e-3 for sk in skin for r in range(3) for c in range(4))
    return None if ident else skin

def _apply_skin(vvd, skin):
    def xf(m, v, w): return tuple(m[r][0] * v[0] + m[r][1] * v[1] + m[r][2] * v[2] + m[r][3] * w for r in range(3))
    out = []
    for pos, nrm, uv, ids, wts, nbn in vvd:
        n = max(1, min(3, nbn))
        tp = [0.0, 0.0, 0.0]; tn = [0.0, 0.0, 0.0]
        for k in range(n):
            m = skin[ids[k]] if ids[k] < len(skin) else skin[0]
            w = wts[k] if n > 1 else 1.0
            a = xf(m, pos, 1.0); c = xf(m, nrm, 0.0)
            for r in range(3): tp[r] += a[r] * w; tn[r] += c[r] * w
        out.append((tuple(tp), tuple(tn), uv, ids, wts, nbn))
    return out

def load_model(mdlpath):
    """-> dict(info, groups={texture_name: (verts, tris)}) merged over all bodyparts (first model of each bodypart)."""
    base = mdlpath[:-4]
    info = read_mdl(mdlpath)
    vvd = read_vvd(base + ".vvd")
    skin = idle_skin(mdlpath)
    if skin: vvd = _apply_skin(vvd, skin)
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


# ---- skeleton and sequences: models whose Lua plays a sequence (Fire("SetAnimation", name), ResetSequence) ----
# The static path above bakes the idle pose into an OBJ; an animated model is written by srcdmx.py as a skinned reference DMX (all bones, VVD
# bone weights, the bind pose) plus one DMX per local animation, every frame decoded the way bone_setup.cpp CalcBoneQuaternion/CalcBonePosition
# does (RAWROT/RAWROT2/RAWPOS constants, ANIMROT/ANIMPOS run-length values times rotscale/posscale added to the bone's own rot/pos).

def read_bones(mdlpath):
    """-> [(name, parent, pos, quat, rot, posscale, rotscale)] of mstudiobone_t (v44-49, 216 bytes)"""
    b = open(mdlpath, "rb").read()
    nb, bi = struct.unpack_from("<ii", b, 156)
    out = []
    for i in range(nb):
        o = bi + i * 216
        out.append((_cstr(b, o + struct.unpack_from("<i", b, o)[0]), struct.unpack_from("<i", b, o + 4)[0],
                    struct.unpack_from("<3f", b, o + 32), struct.unpack_from("<4f", b, o + 44), struct.unpack_from("<3f", b, o + 60),
                    struct.unpack_from("<3f", b, o + 72), struct.unpack_from("<3f", b, o + 84)))
    return out

def _animvalue(b, off, k):
    """ExtractAnimValue: the k-th value of a run-length mstudioanimvalue_t list"""
    while True:
        valid, total = b[off], b[off + 1]
        if total == 0: return 0
        if total <= k:
            k -= total; off += (valid + 1) * 2; continue
        return struct.unpack_from("<h", b, off + ((k + 1) if valid > k else valid) * 2)[0]

def read_sequences(mdlpath):
    """-> [(label, anim index, fadein, fadeout, looping)] of mstudioseqdesc_t (first blend only)"""
    b = open(mdlpath, "rb").read()
    ns, si = struct.unpack_from("<ii", b, 188)
    out = []
    for i in range(ns):
        o = si + i * 212
        fl, = struct.unpack_from("<i", b, o + 12)
        nbl, aii = struct.unpack_from("<ii", b, o + 56)
        fi, fo = struct.unpack_from("<2f", b, o + 104)
        out.append((_cstr(b, o + struct.unpack_from("<i", b, o + 4)[0]), struct.unpack_from("<h", b, o + aii)[0], fi, fo, bool(fl & 1)))
    return out

def read_anims(mdlpath):
    """-> [(name, fps, frames)] of the local animations; frames[f][bone] = (pos, quat) local to the parent. None when one is not readable here
    (external .ani block, delta, frame animation)."""
    b = open(mdlpath, "rb").read()
    bones = read_bones(mdlpath)
    nb = len(bones)
    na, ai = struct.unpack_from("<ii", b, 180)
    out = []
    for a in range(na):
        ad = ai + a * 100
        name = _cstr(b, ad + struct.unpack_from("<i", b, ad + 4)[0])
        fps, aflags, nfr = struct.unpack_from("<fii", b, ad + 8)
        animblock, animindex = struct.unpack_from("<ii", b, ad + 52)
        secidx, secframes = struct.unpack_from("<ii", b, ad + 80)
        if aflags & 0x0054: return None  # STUDIO_DELTA / STUDIO_FRAMEANIM / STUDIO_LOOPING handled? delta+frameanim are not poses
        frames = []
        for f in range(nfr):
            blk, idx, k = animblock, animindex, f
            if secframes:
                s = f // secframes
                blk, idx = struct.unpack_from("<ii", b, ad + secidx + s * 8)
                k = f - s * secframes
            if blk != 0: return None
            pose = [(bn[2], bn[3]) for bn in bones]
            if not (aflags & 0x0020) and idx:  # STUDIO_ALLZEROS: bind pose
                p = ad + idx
                while True:
                    bone, fl, nxt = struct.unpack_from("<BBH", b, p)
                    if bone == 255 or bone >= nb: break
                    bn = bones[bone]
                    d = p + 4
                    rot, pos = bn[3], bn[2]
                    if fl & 0x20: rot = _q64(struct.unpack_from("<Q", b, d)[0]); d += 8
                    if fl & 0x02: rot = _q48(struct.unpack_from("<3H", b, d)); d += 6
                    if fl & 0x08:
                        vp = struct.unpack_from("<3h", b, d)
                        rot = _euler_q([bn[4][c] + (_animvalue(b, d + vp[c], k) if vp[c] > 0 else 0) * bn[6][c] for c in range(3)])
                        d += 6
                    if fl & 0x01: pos = struct.unpack_from("<3e", b, d); d += 6
                    if fl & 0x04:
                        vp = struct.unpack_from("<3h", b, d)
                        pos = tuple(bn[2][c] + (_animvalue(b, d + vp[c], k) if vp[c] > 0 else 0) * bn[5][c] for c in range(3))
                    pose[bone] = (tuple(pos), tuple(rot))
                    if nxt == 0: break
                    p += nxt
            frames.append(pose)
        out.append((name, fps, frames))
    return out

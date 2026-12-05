"""DMX (keyvalues2 text) writer for skinned Source 1 models: ModelDoc in S&box imports FBX, DMX, OBJ and VOX, not SMD (measured 2026-12-05,
ModelDocCompiler "Unknown/unsupported geometry/model format"). Same data as srcmodel.write_skinned_smd / write_anim_smd: the skeleton in its bind
pose (mstudiobone_t pos/quat), the mesh in model space with the VVD bone weights, and per animation every frame's local pos/quat of every bone.
Element layout as Blender Source Tools writes it (DmeModel with jointList/baseStates, DmeDag+DmeMesh+DmeVertexData+DmeFaceSet,
DmeAnimationList of DmeChannelsClip with one position and one orientation DmeChannel per joint)."""
import uuid

HEAD = "<!-- dmx encoding keyvalues2 1 format model 18 -->\n"

class _W:
    def __init__(self, seed):
        self.els = []
        self.seed = seed

    def el(self, cls, name, attrs):
        i = str(uuid.uuid5(uuid.NAMESPACE_URL, "%s#%d" % (self.seed, len(self.els))))  # stable ids: a rebuild writes the same bytes
        self.els.append((cls, i, name, attrs))
        return i

    def text(self):
        out = [HEAD]
        for cls, i, name, attrs in self.els:
            out.append('"%s"\n{\n\t"id" "elementid" "%s"\n\t"name" "string" "%s"\n' % (cls, i, name))
            for k, t, v in attrs:
                if t.endswith("_array"):
                    if t == "element_array": items = ['\t\t"element" "%s"' % x for x in v]
                    else: items = ['\t\t"%s"' % x for x in v]
                    out.append('\t"%s" "%s"\n\t[\n%s\n\t]\n' % (k, t, ",\n".join(items)))
                else:
                    out.append('\t"%s" "%s" "%s"\n' % (k, t, v))
            out.append("}\n\n")
        return "".join(out)

def _f(x): return "%.6f" % x
def _v(t): return " ".join(_f(x) for x in t)

def _skeleton(w, bones, name, pose=None):
    """DmeJoints (children by parent) and the DmeModel holding them; -> (model id, [transform id per bone])"""
    tr, joints = [], []
    for i, bn in enumerate(bones):
        pos, q = pose[i] if pose else (bn[2], bn[3])
        tr.append(w.el("DmeTransform", bn[0], [("position", "vector3", _v(pos)), ("orientation", "quaternion", _v(q))]))
    kids = {i: [] for i in range(len(bones))}
    roots = []
    for i, bn in enumerate(bones): (kids[bn[1]] if bn[1] >= 0 else roots).append(i)
    jid = [None] * len(bones)
    def make(i):
        for c in kids[i]: make(c)
        jid[i] = w.el("DmeJoint", bones[i][0], [("transform", "element", tr[i]), ("shape", "element", ""), ("visible", "bool", "1"),
                                                ("children", "element_array", [jid[c] for c in kids[i]])])
    for r in roots: make(r)
    base = w.el("DmeTransformList", "base", [("transforms", "element_array", tr)])
    return roots, jid, tr, base

def write_mesh(path, bones, vvd, groups, name):
    """Reference DMX: skeleton in bind pose + one mesh, groups = {material: [(vi, vi, vi)]} (Source clockwise winding)."""
    w = _W(path)
    root = w.el("DmElement", "root", [])
    roots, jid, tr, base = _skeleton(w, bones, name)
    used = sorted({vi for tris in groups.values() for t in tris for vi in t})
    idx = {vi: k for k, vi in enumerate(used)}
    pos, nrm, uv, bw, bi = [], [], [], [], []
    for vi in used:
        p, n, t, ids, wts, nbn = vvd[vi]
        nbn = max(1, min(3, nbn))
        pos.append(_v(p)); nrm.append(_v(n)); uv.append("%s %s" % (_f(t[0]), _f(1 - t[1])))
        for k in range(3):
            bw.append(_f((wts[k] if nbn > 1 else 1.0) if k < nbn else 0.0))
            bi.append(str(ids[k] if k < nbn else 0))
    order = list(range(len(used)))
    fsets = []
    for mat, tris in groups.items():
        m = w.el("DmeMaterial", mat, [("mtlName", "string", mat)])
        faces = []
        for a, b, c in tris:
            faces += [str(idx[c]), str(idx[b]), str(idx[a]), "-1"]  # Source winds clockwise, DMX counter-clockwise
        fsets.append(w.el("DmeFaceSet", mat, [("material", "element", m), ("faces", "int_array", faces)]))
    ind = [str(k) for k in order]
    vd = w.el("DmeVertexData", "bind", [
        ("vertexFormat", "string_array", ["position$0", "normal$0", "texcoord$0", "blendweights$0", "blendindices$0"]),
        ("jointCount", "int", "3"), ("flipVCoordinates", "bool", "0"),
        ("position$0", "vector3_array", pos), ("position$0Indices", "int_array", ind),
        ("normal$0", "vector3_array", nrm), ("normal$0Indices", "int_array", ind),
        ("texcoord$0", "vector2_array", uv), ("texcoord$0Indices", "int_array", ind),
        ("blendweights$0", "float_array", bw), ("blendindices$0", "int_array", bi)])
    mesh = w.el("DmeMesh", name, [("visible", "bool", "1"), ("bindState", "element", vd), ("currentState", "element", vd),
                                  ("baseStates", "element_array", [vd]), ("deltaStates", "element_array", []), ("faceSets", "element_array", fsets)])
    mt = w.el("DmeTransform", name, [("position", "vector3", "0 0 0"), ("orientation", "quaternion", "0 0 0 1")])
    dag = w.el("DmeDag", name, [("transform", "element", mt), ("shape", "element", mesh), ("visible", "bool", "1"), ("children", "element_array", [])])
    mtr = w.el("DmeTransform", name, [("position", "vector3", "0 0 0"), ("orientation", "quaternion", "0 0 0 1")])
    model = w.el("DmeModel", name, [("transform", "element", mtr), ("shape", "element", ""), ("visible", "bool", "1"),
                                    ("children", "element_array", [jid[r] for r in roots] + [dag]), ("jointList", "element_array", jid),
                                    ("baseStates", "element_array", [base]), ("upAxis", "string", "Z")])
    w.els[0] = ("DmElement", root, "root", [("skeleton", "element", model), ("model", "element", model)])
    open(path, "w").write(w.text())

def write_anim(path, bones, frames, fps, name):
    """Animation DMX: the skeleton and one clip with a position and an orientation log per joint, one key per frame."""
    w = _W(path)
    root = w.el("DmElement", "root", [])
    roots, jid, tr, base = _skeleton(w, bones, name, frames[0])
    mtr = w.el("DmeTransform", name, [("position", "vector3", "0 0 0"), ("orientation", "quaternion", "0 0 0 1")])
    model = w.el("DmeModel", name, [("transform", "element", mtr), ("shape", "element", ""), ("visible", "bool", "1"),
                                    ("children", "element_array", [jid[r] for r in roots]), ("jointList", "element_array", jid),
                                    ("baseStates", "element_array", [base]), ("upAxis", "string", "Z")])
    times = [_f(f / fps) for f in range(len(frames))]
    chans = []
    for i, bn in enumerate(bones):
        for attr, typ, k in (("position", "vector3", 0), ("orientation", "quaternion", 1)):
            cap = "Vector3" if typ == "vector3" else "Quaternion"
            layer = w.el("Dme%sLogLayer" % cap, "%s_%s" % (bn[0], attr), [("times", "time_array", times), ("curvetypes", "int_array", []),
                                                                          ("values", typ + "_array", [_v(fr[i][k]) for fr in frames])])
            log = w.el("Dme%sLog" % cap, "%s_%s" % (bn[0], attr), [("layers", "element_array", [layer]), ("curveinfo", "element", ""),
                                                                   ("usedefaultvalue", "bool", "0"),
                                                                   ("defaultvalue", typ, "0 0 0" if typ == "vector3" else "0 0 0 1")])
            chans.append(w.el("DmeChannel", "%s_%s" % (bn[0], "p" if k == 0 else "o"), [
                ("fromElement", "element", tr[i]), ("fromAttribute", "string", attr), ("fromIndex", "int", "0"),
                ("toElement", "element", tr[i]), ("toAttribute", "string", attr), ("toIndex", "int", "0"),
                ("mode", "int", "3"), ("log", "element", log)]))
    tf = w.el("DmeTimeFrame", "timeframe", [("start", "time", "0"), ("duration", "time", _f((len(frames) - 1) / fps)),
                                            ("offset", "time", "0"), ("scale", "float", "1")])
    clip = w.el("DmeChannelsClip", name, [("timeFrame", "element", tf), ("color", "color", "0 0 0 0"), ("text", "string", ""),
                                          ("mute", "bool", "0"), ("trackGroups", "element_array", []), ("displayScale", "float", "1"),
                                          ("channels", "element_array", chans), ("frameRate", "int", str(int(round(fps))))])
    al = w.el("DmeAnimationList", "animationList", [("animations", "element_array", [clip])])
    w.els[0] = ("DmElement", root, "root", [("skeleton", "element", model), ("model", "element", model), ("animationList", "element", al)])
    open(path, "w").write(w.text())

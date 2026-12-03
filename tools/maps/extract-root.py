#!/usr/bin/env python3
"""Extracts what a map needs into one converter root (models/, materials/) for tools/assets/build.py.

  python3 -I tools/maps/extract-root.py <work dir> <map .gma or .bsp> <out root> [--models-all]

<work dir> is the tools/maps output (inventory.tsv, vpk-index.tsv, gma-index.tsv). Every model row of inventory.tsv that has no
S&box path yet (or all with --models-all) and every material row is looked up and written to <out root> with what it pulls in:
the model's .vvd/.vtx/.phy, the materials its cdmaterials+textures name, each .vmt's textures and its patch include.

Lookup order is the order GMod mounts content for a map (gameinfo.txt SearchPaths, cfg/mount.cfg empty):
  1. the map's BSP pakfile   2. garrysmod.vpk   3. hl2_textures, hl2_misc (sourceengine)   4. fallbacks, content_hl2,
  content_cstrike   5. ep2_pak   6. workshop GMAs and cap_resources (addons a server may or may not have; used only when 1-5 miss).
Writes <out root>/extract-report.json: per wanted file the source it came from, or "missing"."""
import io, json, os, re, struct, sys, zipfile
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.join(HERE, "..", "assets"))
import gmaindex, vpkget, srcmodel, srcmat

W, MAP, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ALL = "--models-all" in sys.argv
REPO = os.path.normpath(os.path.join(HERE, "..", ".."))
VPK_ORDER = ["garrysmod_dir", "hl2_textures_dir", "hl2_misc_dir", "fallbacks_dir", "content_hl2_dir", "content_cstrike_dir", "ep2_pak_dir"]

def gma_files(path):
    """-> (list of (name, size), data offset) of a GMAD file"""
    f = open(path, "rb")
    assert f.read(4) == b"GMAD"; ver = f.read(1)[0]; f.read(16)
    if ver > 1:
        while gmaindex.cstr(f): pass
    for _ in range(3): gmaindex.cstr(f)
    f.read(4); files = []
    while True:
        n = struct.unpack("<I", f.read(4))[0]
        if n == 0: break
        fn = gmaindex.cstr(f); size, crc = struct.unpack("<qI", f.read(12)); files.append((fn, size))
    return files, f.tell()

def gma_read(path, want):
    files, pos = gma_files(path)
    with open(path, "rb") as f:
        for fn, size in files:
            if fn.lower() == want:
                f.seek(pos); return f.read(size)
            pos += size
    return None

# 1. BSP pakfile
if MAP.lower().endswith(".gma"):
    files, base = gma_files(MAP)
    bsp = open(MAP, "rb"); bsp.seek(base); bspdata = bsp.read(files[0][1])
else:
    bspdata = open(MAP, "rb").read()
ofs, ln = struct.unpack_from("<ii", bspdata, 8 + 16 * 40)
pak = zipfile.ZipFile(io.BytesIO(bspdata[ofs:ofs + ln]))
pakidx = {i.filename.lower().replace("\\", "/"): i for i in pak.infolist()}

# 2-5. VPKs (entries cached per vpk)
vpkidx = {}
for line in open(os.path.join(W, "vpk-index.tsv")):
    p, src = line.rstrip("\n").split("\t")
    vpkidx.setdefault(p, []).append(src)
vpkent = {}
def vpk_read(vpk, want):
    if vpk not in vpkent:
        items = list(vpkget.entries(vpk)); start = items[-1][1]
        vpkent[vpk] = ({e[0].lower(): e for e in items[:-1]}, start)
    ents, start = vpkent[vpk]
    full, arc, off, ln, pre = ents[want]
    if arc == 0x7FFF: src, pos = vpk, start + off
    else: src, pos = "%s_%03d.vpk" % (vpk[:-len("_dir.vpk")], arc), off
    with open(src, "rb") as f:
        f.seek(pos); return pre + f.read(ln)

# 6. workshop GMAs and cap_resources
gmaidx = {}
for line in open(os.path.join(W, "gma-index.tsv")):
    p, name, src = line.rstrip("\n").split("\t"); gmaidx.setdefault(p, []).append(src)
CAPRES = os.path.join(REPO, "sources", "RafaelDeJongh_cap_resources")
capidx = {}
for dp, _, fs in os.walk(CAPRES):
    for fn in fs:
        capidx[os.path.relpath(os.path.join(dp, fn), CAPRES).lower().replace("\\", "/")] = os.path.join(dp, fn)

report = {}
def fetch(rel):
    """rel: lowercase game path. Writes it under OUT; -> source label or None"""
    rel = rel.lower().replace("\\", "/").lstrip("/")
    rel = re.sub(r"/+", "/", rel)
    if rel in report: return report[rel] if report[rel] != "missing" else None
    data = src = None
    if rel in pakidx: data, src = pak.read(pakidx[rel]), "map BSP pakfile"
    if data is None and rel in vpkidx:
        for name in VPK_ORDER:
            hit = next((v for v in vpkidx[rel] if os.path.basename(v).startswith(name)), None)
            if hit: data, src = vpk_read(hit, rel), os.path.basename(hit); break
    if data is None and rel in gmaidx:
        g = sorted(gmaidx[rel])[0]; data, src = gma_read(g, rel), "workshop " + os.path.basename(g)[:-4] if g.endswith(".gma") and "/cache/" in g else "workshop " + g.split("/")[-2]
    if data is None and rel in capidx:
        data, src = open(capidx[rel], "rb").read(), "cap_resources"
    report[rel] = src or "missing"
    if data is None: return None
    dst = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    open(dst, "wb").write(data)
    return src

TEXKEYS = ("$basetexture", "$basetexture2", "$bumpmap", "$bumpmap2", "$normalmap", "$detail", "$envmapmask", "$selfillummask",
           "$blendmodulatetexture", "$phongexponenttexture", "$lightwarptexture", "%tooltexture")
def material(m, depth=0):
    """m: path under materials/ without extension. -> True when the vmt was found"""
    m = re.sub(r"\.vmt$", "", m.lower().replace("\\", "/").strip("/"))
    if not fetch("materials/" + m + ".vmt"): return False
    shader, kv = srcmat.vmt_parse(open(os.path.join(OUT, "materials", m + ".vmt"), encoding="latin-1").read())
    if shader == "patch" and depth < 4:
        inc = kv.get("include")
        if isinstance(inc, str): material(re.sub(r"^materials/", "", inc.lower().replace("\\", "/")), depth + 1)
        for blk in ("replace", "insert"):
            if isinstance(kv.get(blk), dict): kv.update(kv[blk])
    for k in TEXKEYS:
        v = kv.get(k)
        if isinstance(v, str) and v and not v.startswith("_rt_") and not v.startswith("["):
            fetch("materials/" + re.sub(r"\.vtf$", "", v.lower().replace("\\", "/").strip("/")) + ".vtf")
    return True

rows = [l.rstrip("\n").split("\t") for l in open(os.path.join(W, "inventory.tsv"))]
models = [r[1] for r in rows if r[0] == "model" and (ALL or not r[3])]
mats = [r[1] for r in rows if r[0] == "material"]
res = {"models": {}, "materials": {}}
for mdl in models:
    src = fetch(mdl)
    if not src: res["models"][mdl] = "missing"; continue
    b = mdl[:-4]
    for ext in (".vvd", ".dx90.vtx", ".dx80.vtx", ".sw.vtx", ".phy"):
        if b + ext in pakidx or b + ext in vpkidx or b + ext in gmaidx or b + ext in capidx: fetch(b + ext)
    info = srcmodel.read_mdl(os.path.join(OUT, mdl))
    dirs = [d.replace("\\", "/").strip("/") for d in info["cdmaterials"]] or [""]
    miss = []
    for tex in info["textures"]:
        if not any(material((d + "/" if d else "") + tex) for d in dirs): miss.append(tex)
    res["models"][mdl] = dict(source=src, missing_materials=miss)
for m in mats:
    res["materials"][m] = "ok" if material(m) else "missing"
res["files"] = report
json.dump(res, open(os.path.join(OUT, "extract-report.json"), "w"), indent=1, sort_keys=True)
print("models %d (missing %d), materials %d (missing %d), files %d (missing %d)" % (
    len(models), sum(1 for v in res["models"].values() if v == "missing"),
    len(mats), sum(1 for v in res["materials"].values() if v == "missing"),
    len(report), sum(1 for v in report.values() if v == "missing")))

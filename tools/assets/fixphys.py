"""Rewrites the .phys.obj of every converted model so the collider is in the render mesh's frame (srcphy.align).
usage: fixphys.py OUT_ASSETS_DIR ROOT_DIR...   (OUT is the folder holding gmod/models/...; roots are dirs with models/)"""
import os, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import srcmodel, srcphy
from build import san

out = sys.argv[1]
index = {}
for root in sys.argv[2:]:
    md = os.path.join(root, "models")
    for dp, _, fs in os.walk(md):
        for f in fs:
            if f.lower().endswith(".mdl"):
                full = os.path.join(dp, f)
                index.setdefault(san(os.path.relpath(full, root).replace("\\", "/")), full)
man = json.load(open(os.environ.get("MANIFEST", "/home/kompatiq/work/assets-out/asset-manifest.json")))
n = bad = miss = 0
for key, v in man.items():
    if v.get("status") != "ok" or not v.get("phys"): continue
    mdl = index.get(san(key))
    if not mdl: miss += 1; continue
    path = os.path.join(out, v["sbox"][:-5] + ".phys.obj")
    if not os.path.exists(path): continue
    try:
        pieces, _ = srcphy.read_phy(mdl[:-4] + ".phy")
        _, vvd, groups = srcmodel.load_model(mdl)
        rpts = [vvd[i][0] for tris in groups.values() for t in tris for i in t]
        srcphy.write_obj(path, pieces, srcphy.align(pieces, rpts))
        n += 1
    except Exception as e:
        bad += 1; print(key, e)
print("rewritten", n, "failed", bad, "no source", miss)

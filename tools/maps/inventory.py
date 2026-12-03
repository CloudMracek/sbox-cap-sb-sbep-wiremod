import json, os, re, sys
from collections import defaultdict
W, REPO, LIVE = sys.argv[1], sys.argv[2], sys.argv[3]
v = json.load(open(f"{W}/vmf.json"))
idx = defaultdict(set)
for line in open(f"{W}/bsp/pak-list.txt"):
    if line.strip(): idx[line.strip()].add("map BSP pakfile")
for line in open(f"{W}/vpk-index.tsv"):
    p, src = line.rstrip("\n").split("\t"); idx[p].add(os.path.basename(src).replace("_dir.vpk", ".vpk"))
import itertools
for line in itertools.chain(open(f"{W}/gma-index.tsv"), open(f"{W}/bin-index.tsv")):
    p, name, src = line.rstrip("\n").split("\t"); idx[p].add("workshop " + src.split("/")[-2] if "content/4000" in src else "workshop cache")
for root, label in [("/home/kompatiq/work/gma-src", None), (f"{REPO}/sources/RafaelDeJongh_cap_resources", "cap_resources")]:
    for dp, _, fs in os.walk(root):
        for fn in fs:
            rel = os.path.relpath(os.path.join(dp, fn), root).lower()
            if label is None:
                a, rel = rel.split("/", 1) if "/" in rel else ("", rel); idx[rel].add("gma-src/" + a)
            else: idx[rel].add(label)
man = {}
for m in re.finditer(r'\["([^"]+)"\] = "([^"]+)"', open(f"{REPO}/src/Wire.Core/Menu/AssetManifest.cs").read().split("Addons =")[0]):
    man[m.group(1).lower()] = m.group(2)
rows = []
for mdl, n in sorted(v["models"].items()):
    mdl = mdl.replace("\\", "/")
    s = man.get(mdl)
    dep = s is not None and os.path.exists(os.path.join(LIVE, s[len("gmod/"):] + "_c"))
    rows.append(("model", mdl, n, s or "", "yes" if dep else "no", ", ".join(sorted(idx.get(mdl, ()))) or "NOT FOUND"))
mats = defaultdict(int)
for m, n in v["brush_materials"].items(): mats[m.lower()] += n
for k, c in v["other_keys"].items():
    cls, key = k.split(" ", 1)
    if key.lower() in ("material", "overlaymaterial", "texture", "smokematerial", "ropematerial"):
        for val, n in c.items(): mats[re.sub(r"\.vmt$", "", val.lower())] += n
for face in ("bk", "dn", "ft", "lf", "rt", "up"): mats["skybox/caexian_skybox_" + face] += 1
mats["detail/detailsprites"] += 1
for m, n in sorted(mats.items()):
    vmt = "materials/" + m + ".vmt"
    dep = os.path.exists(os.path.join(LIVE, "materials", m + ".vmat_c"))
    rows.append(("material", m, n, "", "yes" if dep else "no", ", ".join(sorted(idx.get(vmt, ()))) or "NOT FOUND"))
with open(f"{W}/inventory.tsv", "w") as f:
    for r in rows: f.write("\t".join(map(str, r)) + "\n")
from collections import Counter
print(Counter((r[0], r[4], r[5] == "NOT FOUND", bool(r[3])) for r in rows))

import json, sys
W = sys.argv[1]
rows = [l.rstrip("\n").split("\t") for l in open(f"{W}/inventory.tsv")]
def esc(s): return s.replace("|", "\\|")
for kind in ("model", "material"):
    out = open(f"{W}/out/{kind}s.md", "w")
    if kind == "model":
        out.write("| model | uses | S&box path in AssetManifest | deployed | found in |\n|---|---:|---|---|---|\n")
    else:
        out.write("| material | uses | deployed | found in |\n|---|---:|---|---|\n")
    for t, p, n, man, dep, src in rows:
        if t != kind: continue
        if kind == "model": out.write(f"| {esc(p)} | {n} | {man or '-'} | {dep} | {esc(src)} |\n")
        else: out.write(f"| {esc(p)} | {n} | {dep} | {esc(src)} |\n")
from collections import Counter
for kind in ("model", "material"):
    r = [x for x in rows if x[0] == kind]
    print(kind, len(r), "manifest", sum(1 for x in r if x[3]), "deployed", sum(1 for x in r if x[4] == "yes"), "notfound", sum(1 for x in r if x[5] == "NOT FOUND"),
          "pak-only", sum(1 for x in r if x[5] == "map BSP pakfile"))
    c = Counter()
    for x in r:
        s = x[5]
        c["hl2/ep" if any(k in s for k in ("hl2_", "ep2", "episodic", "content_hl2")) else "css" if "cstrike" in s else "gmod vpk" if "garrysmod.vpk" in s else "cap_resources" if "cap_resources" in s else "pak" if "pakfile" in s else "workshop" if "workshop" in s else s] += 1
    print(" first-source", dict(c))

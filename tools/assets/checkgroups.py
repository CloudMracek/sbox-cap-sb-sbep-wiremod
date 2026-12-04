"""Checks the material groups of converted models: ModelDoc matches a non-default group's "from" against the material the
default group resolved, so every "from" must be one of the default group's "to" values, else that skin silently draws skin 0.
usage: checkgroups.py ASSETS_DIR   (exit 1 and the offending models when any group remap matches nothing)"""
import os, re, sys

bad = n = 0
for dp, _, fs in os.walk(sys.argv[1]):
    for f in fs:
        if not f.endswith(".vmdl"): continue
        t = open(os.path.join(dp, f), encoding="utf-8", errors="replace").read()
        m = re.search(r'_class = "DefaultMaterialGroup"(.*?)\]', t, re.S)
        if not m: continue
        default_to = set(re.findall(r'to = "([^"]+)"', m.group(1)))
        for g in re.finditer(r'_class = "MaterialGroup"\s*name = "(\w+)"\s*remaps =\s*\[(.*?)\]', t, re.S):
            n += 1
            dead = [x for x in re.findall(r'from = "([^"]+)"', g.group(2)) if x not in default_to]
            if dead:
                bad += 1
                if bad <= 10: print(os.path.relpath(os.path.join(dp, f), sys.argv[1]), g.group(1), "from matches nothing:", dead[0])
print("groups", n, "dead", bad)
sys.exit(1 if bad else 0)

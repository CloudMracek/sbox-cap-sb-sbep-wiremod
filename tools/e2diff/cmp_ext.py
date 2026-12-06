# usage: cmp_ext.py [field...]  compares /tmp/e2diff/lua_ext.out with cs_ext.out per signature (fields: ret cost ext args attrs)
import re, sys
def load(p):
    d = {}
    for l in open(p):
        if not l.startswith("FUNC "): continue
        parts = l.rstrip("\n").split(" ", 2)
        d[parts[1]] = dict(x.split("=", 1) for x in re.findall(r"\w+=\S*", parts[2]))
    return d
L, C = load("/tmp/e2diff/lua_ext.out"), load("/tmp/e2diff/cs_ext.out")
for f in (sys.argv[1:] or ["ret", "cost", "attrs", "args", "ext"]):
    rows = [(s, L[s].get(f), C[s].get(f)) for s in sorted(L) if s in C and L[s].get(f) != C[s].get(f)]
    print(f"== {f}: {len(rows)} differ")
    for r in rows: print("  %-40s lua=%s cs=%s" % r)

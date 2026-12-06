# usage: python3 sum.py lua.out cs.out : per-tool field differences (limit/max only when the Lua file calls SetupMax)
import sys
def load(p):
    d = {}
    for l in open(p, errors='replace'):
        f = l.rstrip('\n').split('\t')
        if len(f) < 3 or '=' not in f[1]:
            if len(f) > 1 and f[1] in ('LOADERR', 'RUNERR'): print(f[0], f[1], f[2][:100])
            continue
        d[f[0]] = dict(x.split('=', 1) for x in f[1:] if '=' in x)
    return d
lua, cs = load(sys.argv[1]), load(sys.argv[2])
for m in sorted(lua):
    if m not in cs: print('MISSING-CS', m); continue
    for k, v in lua[m].items():
        if k == 'multi' and v == '': continue
        if k in ('limit', 'max') and lua[m]['max'] == 'nil': continue
        if k == 'linked' and v == 'nil': continue
        if k == 'single' and v == 'nil' and cs[m].get(k) == 'false': continue  # SetupLinking() without args: nil and false both mean several linked ents
        if cs[m].get(k) != v: print('DIFF', m, k, 'LUA=' + v[:150], 'CS=' + str(cs[m].get(k))[:150])
for m in sorted(cs):
    if m not in lua: print('ONLY-CS', m)

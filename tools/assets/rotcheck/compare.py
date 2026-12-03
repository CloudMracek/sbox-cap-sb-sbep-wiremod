#!/usr/bin/env python3
"""Compare engine model bounds (engine_bounds.cs output) with the source idle-pose AABBs (srcbounds.py output).
usage: compare.py SRC.json ENGINE_BOUNDS.txt [BAD_OUT.txt]   A model is bad when a bound differs by 2% of its largest extent."""
import sys, json, collections
d = json.load(open(sys.argv[1]))
eng = {}
for l in open(sys.argv[2]):
    f = l.strip().split('|')
    eng[f[0]] = list(map(float, f[1].split(','))) + list(map(float, f[2].split(','))) if len(f) > 2 else None
c = collections.Counter(); bad = []; peradd = collections.Counter(); kind = collections.Counter()
for k, v in d.items():
    src = v['mn'] + v['mx']; e = eng.get(v['sbox'])
    if e is None: c['not loaded'] += 1; continue
    size = max(src[3 + i] - src[i] for i in range(3)) or 1
    if max(abs(x - y) for x, y in zip(e, src)) / size < 0.02: c['ok'] += 1; continue
    c['bad'] += 1; peradd[v['addon']] += 1; bad.append(k)
    m90 = [src[1], -src[3], src[2], src[4], -src[0], src[5]]    # (x,y) -> (y,-x)
    p90 = [-src[4], src[0], src[2], -src[1], src[3], src[5]]    # (x,y) -> (-y,x)
    if max(abs(x - y) for x, y in zip(e, m90)) / size < 0.02: kind['yawed -90'] += 1
    elif max(abs(x - y) for x, y in zip(e, p90)) / size < 0.02: kind['yawed +90'] += 1
    else: kind['other'] += 1
print(dict(c)); print(dict(peradd)); print(dict(kind))
if len(sys.argv) > 3: open(sys.argv[3], 'w').write('\n'.join(sorted(bad)))

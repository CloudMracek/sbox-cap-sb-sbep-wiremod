#!/usr/bin/env python3
"""Idle-pose AABB of every converted model, from the Source files: the bounds GMod draws (sequence 0 frame 0, srcmodel.load_model).
usage: srcbounds.py MANIFEST OUT.json SRC_ROOT...   (MANIFEST = asset-manifest.json of the conversion, SRC_ROOT = dirs holding models/*.mdl)"""
import sys, os, json
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import srcmodel
manifest, out_path, roots = sys.argv[1], sys.argv[2], sys.argv[3:]
m = json.load(open(manifest))
idx = {}
for r in roots:
    for d, _, fs in os.walk(r):
        for f in fs:
            if f.lower().endswith('.mdl'):
                p = os.path.join(d, f); l = p.lower().replace('\\', '/')
                idx.setdefault(l[l.rfind('/models/') + 1:], p)
out = {}
for k, v in m.items():
    if not k.endswith('.mdl') or v.get('status') != 'ok' or k not in idx: continue
    try: info, vvd, groups = srcmodel.load_model(idx[k])
    except Exception: continue
    used = set(i for g in groups.values() for t in g for i in t)
    if not used: continue
    ps = [vvd[i][0] for i in used]
    out[k] = dict(addon=v.get('addon'), sbox=v['sbox'], mn=[min(p[j] for p in ps) for j in range(3)], mx=[max(p[j] for p in ps) for j in range(3)])
json.dump(out, open(out_path, 'w'))
print(len(out), 'models')

import re, sys, json
from collections import Counter, defaultdict
tok = re.compile(r'"((?:[^"\\]|\\.)*)"|([{}])|([^\s{}"]+)')
def parse(path):
    text = open(path, encoding='utf-8', errors='replace').read()
    root = {'_name': 'root', 'kv': [], 'ch': []}
    stack = [root]; pending = []
    for m in tok.finditer(text):
        q, br, bare = m.groups()
        if br == '{':
            node = {'_name': pending.pop() if pending else '?', 'kv': [], 'ch': []}
            pending.clear()
            stack[-1]['ch'].append(node); stack.append(node)
        elif br == '}':
            pending.clear(); stack.pop()
        else:
            v = q if q is not None else bare
            pending.append(v)
            if len(pending) == 2 and q is not None and m.group(0).startswith('"'):
                # key value pair when both quoted
                stack[-1]['kv'].append((pending[0], pending[1])); pending.clear()
    hoist(root)
    return root
HOISTED = Counter()
def hoist(n):
    out = []
    for c in n['ch']:
        if c['_name'] == 'hidden':
            for x in c['ch']:
                HOISTED[(n['_name'], x['_name'])] += 1
                out.append(x)
        else:
            out.append(c)
    n['ch'] = out
    for c in out: hoist(c)
def kv(n, k):
    for a, b in n['kv']:
        if a == k: return b
if __name__ == '__main__':
    r = parse(sys.argv[1])
    top = Counter(c['_name'] for c in r['ch'])
    print('hoisted from hidden blocks', dict(HOISTED))
    print('top', dict(top))
    vi = [c for c in r['ch'] if c['_name']=='versioninfo'][0]; print('versioninfo', vi['kv'])
    world = [c for c in r['ch'] if c['_name']=='world'][0]
    ents = [c for c in r['ch'] if c['_name']=='entity']
    hidden = [c for c in r['ch'] if c['_name']=='hidden']
    hid_ents = [x for h in hidden for x in h['ch'] if x['_name']=='entity']
    hid_solids = [x for h in hidden for x in h['ch'] if x['_name']=='solid']
    print('hidden blocks', len(hidden), 'entities', len(hid_ents), 'world solids', len(hid_solids), Counter(x['_name'] for h in hidden for x in h['ch']))
    if '--with-hidden' in sys.argv:
        ents = ents + hid_ents; world['ch'] = world['ch'] + [{'_name':'solid','kv':[],'ch':s['ch']} for s in hid_solids]
    print('world kv', [x for x in world['kv'] if x[0] not in ('id',)])
    def sides(n):
        for s in n['ch']:
            if s['_name']=='solid':
                for sd in s['ch']:
                    if sd['_name']=='side': yield s, sd
    wsolids = [s for s in world['ch'] if s['_name']=='solid']
    mats = Counter(); dispn = 0
    for s, sd in sides(world):
        mats[kv(sd,'material').upper()] += 1
        if any(c['_name']=='dispinfo' for c in sd['ch']): dispn += 1
    emats = Counter(); esolids = 0
    for e in ents:
        for s, sd in sides(e):
            emats[kv(sd,'material').upper()] += 1
        esolids += sum(1 for s in e['ch'] if s['_name']=='solid')
    out = {'world_solids': len(wsolids), 'world_sides': sum(mats.values()), 'displacement_sides': dispn,
           'entities': len(ents), 'entity_solids': esolids,
           'classes': Counter(kv(e,'classname') for e in ents),
           'brush_classes': Counter(kv(e,'classname') for e in ents if any(s['_name']=='solid' for s in e['ch'])),
           'models': Counter(), 'model_by_class': defaultdict(Counter), 'brush_materials': mats + emats,
           'other_keys': defaultdict(Counter)}
    for e in ents:
        c = kv(e,'classname')
        for k, v in e['kv']:
            lk = k.lower()
            if lk == 'model' and not v.startswith('*'):
                out['models'][v.lower()] += 1; out['model_by_class'][c][v.lower()] += 1
            elif lk in ('texture','material','skyname','overlaymaterial','spritename','rendertexture','message','targetname','parentname','case01','case02','case03','case04','case05','case06','case07','case08','case09','case10','case11','case12','case13','case14','case15','case16') or 'sound' in lk or 'material' in lk or 'texture' in lk:
                out['other_keys'][c + ' ' + k][v] += 1
    json.dump(out, open(sys.argv[2],'w'), sort_keys=True, default=lambda o: dict(o) if isinstance(o,(Counter,defaultdict)) else str(o), indent=1)
    print({k: v for k, v in out.items() if isinstance(v, int)})

import sys
sys.path.insert(0, sys.argv[1])
import vmf
r = vmf.parse(sys.argv[2])
want = set(sys.argv[3].split(','))
for e in r['ch']:
    if e['_name'] != 'entity': continue
    c = vmf.kv(e, 'classname')
    if c in want:
        conns = [x for x in e['ch'] if x['_name'] == 'connections']
        print(c, [(k, v) for k, v in e['kv'] if k not in ('id',) and not k.startswith('editor')], [kv for x in conns for kv in x['kv']], 'solids', sum(1 for x in e['ch'] if x['_name']=='solid'))

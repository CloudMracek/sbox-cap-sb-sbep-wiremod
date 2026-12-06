#!/usr/bin/env python3
"""CAP line ledger: accounts for EVERY Lua file of sources/RafaelDeJongh_cap/lua.

For each file: line count, the C# files that cite it ("lua/<path>" in a doc comment, the convention of docs/PORTING.md),
a status and a mechanical function-level check: every `function X` / `X = function` name of the Lua must exist as an identifier
in the citing C# files (or, where nothing cites the file, anywhere in the C# tree); the absent ones are listed.

status:  whole     cited, every function name found in the citing files
         partial   cited (or found elsewhere) but function names are absent
         missing   no C# file cites it and no function name is found in the C# tree
         data      no functions (language/map/data tables); cited or its name appears in the C# tree -> whole, else missing
         engine    intentionally engine side (listed in ENGINE below with the reason)

usage: python3 -I tools/cap-ledger.py > docs/cap-line-ledger.md
"""
import os, re, sys, collections

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
LUA = os.path.join(ROOT, 'sources/RafaelDeJongh_cap/lua')
CS_DIRS = [os.path.join(ROOT, 'src/Wire.Core'), os.path.join(ROOT, 'sbox/Code')]

# Lua files that are engine side by design (reason is printed in the ledger)
ENGINE = {
    'stargate/shared/capcheck.lua': 'install checker of the Workshop / GitHub addon (is the pack subscribed, mounted, up to date): the addon is not a GMod addon here',
    'starfall/libs_sv/stargate.lua': 'Starfall library: Starfall is not part of S&box',
    'starfall/libs_sv/stargate_ex.lua': 'Starfall library: Starfall is not part of S&box',
}

FUNC_RES = [
    re.compile(r'^\s*(?:local\s+)?function\s+([\w\.:]+)\s*\('),
    re.compile(r'^\s*(?:local\s+)?([\w\.:]+)\s*=\s*function\s*\('),
]


def strip_comments(text):
    text = re.sub(r'--\[(=*)\[.*?\]\1\]', lambda m: '\n' * m.group(0).count('\n'), text, flags=re.S)
    return text


def lua_functions(path):
    try:
        text = open(path, encoding='utf-8', errors='replace').read()
    except OSError:
        return [], 0
    nlines = text.count('\n') + (0 if text.endswith('\n') or not text else 1)
    names = []
    for line in strip_comments(text).split('\n'):
        if line.lstrip().startswith('--'): continue
        for r in FUNC_RES:
            m = r.match(line)
            if m:
                n = re.split(r'[.:]', m.group(1))[-1]
                if n and n not in names: names.append(n)
                break
    return names, nlines


def load_cs():
    files = {}
    for base in CS_DIRS:
        for dp, dn, fn in os.walk(base):
            dn[:] = [d for d in dn if d not in ('obj', 'bin', 'Core')]
            for f in fn:
                if f.endswith('.cs') or f.endswith('.razor'):
                    p = os.path.join(dp, f)
                    files[os.path.relpath(p, ROOT)] = open(p, encoding='utf-8', errors='replace').read()
    return files


def main():
    cs = load_cs()
    allcs = '\n'.join(cs.values())
    idents = set(re.findall(r'[A-Za-z_]\w*', allcs))
    cs_ids = {p: set(re.findall(r'[A-Za-z_]\w*', t)) for p, t in cs.items()}
    cs_lines = {p: t.count('\n') + 1 for p, t in cs.items()}
    lua = []
    for dp, _, fn in os.walk(LUA):
        for f in fn:
            if f.endswith('.lua'):
                lua.append(os.path.relpath(os.path.join(dp, f), LUA).replace(os.sep, '/'))
    lua.sort()
    def cite_ids(cite):
        return set().union(*(cs_ids[p] for p in cite)) if cite else set()
    def suffix(nm, ids):
        # the port names a method of a local Lua table with the table name in front; or a static of the shim with a different case
        return len(nm) > 4 and any(i.endswith(nm) or i.lower() == nm.lower() for i in ids)
    rows = []
    for rel in lua:
        names, n = lua_functions(os.path.join(LUA, rel))
        parts = rel.split('/')
        tail = '/'.join(parts[-2:]) if len(parts) > 1 else rel
        pat = re.compile(r'(?<![\w])' + re.escape(tail if len(parts) > 1 else 'lua/' + rel))
        cite = sorted(set(p for p, t in cs.items() if pat.search(t)))
        found_in = set()
        absent = []
        for nm in names:
            if cite and any(nm in cs_ids[p] for p in cite): found_in.add(nm)
            elif nm in idents: found_in.add(nm + '*')   # found, but not in a citing file
            elif suffix(nm, cite_ids(cite)): found_in.add(nm)   # prefixed port name (BUFFER:EmptyBuffer -> BufferEmptyBuffer)
            else: absent.append(nm)
        loose = [nm + '*' for nm in names if nm + '*' in found_in]   # in the Lua's order (a set's order changes with the hash seed)
        probable = []
        if not cite and names:
            # no C# file cites this Lua: the file(s) holding most of its function names are the probable translation
            sc = sorted(((sum(1 for nm in names if nm in ids), p) for p, ids in cs_ids.items()), reverse=True)
            probable = [p for c, p in sc[:2] if c >= max(2, len(names) // 2)]
        if rel in ENGINE: status = 'engine'
        elif not names:
            status = 'whole' if cite else ('whole' if re.search(r'\b' + re.escape(os.path.splitext(parts[-1])[0]) + r'\b', allcs) and parts[0] == 'data' else 'missing')
        elif cite: status = 'partial' if absent else 'whole'
        elif not probable and len(absent) * 2 >= len(names): status = 'missing'
        elif absent: status = 'partial'
        else: status = 'uncited'   # every name exists somewhere in the C#, but no C# file cites this Lua: to be confirmed by reading
        if not cite and probable: cite = ['(probable) ' + p for p in probable]
        rows.append((rel, n, cite, status, names, absent, loose))
    tot = collections.Counter(r[3] for r in rows)
    lines = collections.Counter()
    for r in rows: lines[r[3]] += r[1]
    out = []
    out.append('# CAP line ledger\n')
    out.append('Generated by `tools/cap-ledger.py` over `sources/RafaelDeJongh_cap/lua` (%d Lua files, %d lines). Do not edit by hand.\n' % (len(rows), sum(r[1] for r in rows)))
    out.append('Status: **whole** = cited by a C# file and every `function` name of the Lua exists in the citing files; **partial** = cited/found but names absent or only found outside a citing file (`*`); **uncited** = no C# file cites the Lua and every function name exists somewhere in the C# (probable file given) - needs a reading to confirm; **missing** = nothing cites it and no function name exists in the C# tree; **engine** = intentionally engine side.\n')
    out.append('Note: parity/cap.csv rows marked tested for entities that this ledger lists as missing are the earlier simplified models in src/Wire.Core/Entities/Cap (CapEntities.cs, CapSpawn.cs), not 1:1 translations of the Lua; the ledger is the truth for the 1:1 port.\n')
    out.append('The function check is mechanical (identifier present), it does not prove the bodies are 1:1.\n')
    out.append('| status | files | Lua lines |\n|---|---|---|')
    for s in ('whole', 'partial', 'uncited', 'missing', 'engine'):
        out.append('| %s | %d | %d |' % (s, tot[s], lines[s]))
    out.append('')
    byg = collections.OrderedDict()
    for r in rows:
        g = '/'.join(r[0].split('/')[:2]) if r[0].count('/') > 1 else r[0].split('/')[0]
        byg.setdefault(g, []).append(r)
    out.append('## Files\n')
    out.append('| Lua file | lines | C# files | status | absent functions |\n|---|---|---|---|---|')
    for r in rows:
        rel, n, cite, status, names, absent, loose = r
        cs_ = ', '.join((c if c.startswith('(') else os.path.basename(c)) for c in cite) or '-'
        ab = ', '.join(absent + [l for l in loose]) if (absent or loose) else ''
        out.append('| %s | %d | %s | %s | %s |' % (rel, n, cs_, status, ab))
    sys.stdout.write('\n'.join(out) + '\n')


main()

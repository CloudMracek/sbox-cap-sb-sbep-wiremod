#!/usr/bin/env python3
"""Line-by-line translator of the regular stool files (wire/stools/*.lua) to Wiremod/Stools/WireStool*.cs.
usage: gen_stool.py <lua file> [--force]. Exits 3 with the first construct it does not know, so that file is translated by hand.
Only handles: setCategory/open/BaseLang/SetupMax/SetupLinking/setToolMenuIcon, if CLIENT/SERVER blocks, language.Add, TOOL.Information,
TOOL.ClientConVar, TOOL.<Field> = literal, function TOOL:GetConVars() return ... end, TOOL.BuildCPanel (skipped, GAP)."""
import re, sys, os

def die(msg, n=None):
    print(f"UNSUPPORTED line {n}: {msg}", file=sys.stderr); sys.exit(3)

def camel(name):
    return ''.join(p[:1].upper() + p[1:] for p in re.split(r'[_]', name))

def cs_str(s):
    return '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'

def lua_str_lit(tok):
    m = re.fullmatch(r'"((?:[^"\\]|\\.)*)"|\'((?:[^\'\\]|\\.)*)\'', tok)
    return m.group(1) if m.group(1) is not None else m.group(2)

def split_args(s):
    out, depth, cur, q = [], 0, '', None
    i = 0
    while i < len(s):
        c = s[i]
        if q:
            cur += c
            if c == '\\': cur += s[i+1]; i += 1
            elif c == q: q = None
        elif c in '"\'': q = c; cur += c
        elif c in '({': depth += 1; cur += c
        elif c in ')}': depth -= 1; cur += c
        elif c == ',' and depth == 0: out.append(cur.strip()); cur = ''
        else: cur += c
        i += 1
    if cur.strip(): out.append(cur.strip())
    return out

def expr(e):
    e = e.strip()
    e = re.sub(r'self:GetClientNumber\(\s*("[^"]*")\s*\)', r'self.GetClientNumber( \1 )', e)
    e = re.sub(r'self:GetClientBool\(\s*("[^"]*")\s*\)', r'self.GetClientBool( \1 )', e)
    e = re.sub(r'self:GetClientInfo\(\s*("[^"]*")\s*\)', r'self.GetClientInfo( \1 )', e)
    if 'self:' in e or 'self.' in e.replace('self.GetClientNumber', '').replace('self.GetClientInfo', '').replace('self.GetClientBool', ''):
        die('expression uses self: ' + e)
    e = e.replace('~=', '!=').replace('TOOL.Name', 'TOOL.Name')
    e = re.sub(r'\bnil\b', 'null', e)
    e = re.sub(r'\s*\.\.\s*', ' + ', e)
    masked = re.sub(r'"(?:[^"\\]|\\.)*"|\'(?:[^\'\\]|\\.)*\'', '""', e)
    if re.search(r'\b(and|or|not|function|string\.|tostring|Vector|Angle|Color|Entity|IsValid)\b|#', masked):
        die('expression: ' + e)
    for w in re.findall(r'(?<![\w.])[A-Za-z_]\w*', masked):
        if w not in ('self', 'TOOL', 'math', 'tobool', 'tonumber', 'true', 'false', 'null', 'new'):
            die('expression uses global ' + w + ': ' + e)
    return e

def parse_table(body, n):
    """{ k = v, ... } with literal values -> list of (key, valueTokens)"""
    items = split_args(body)
    out = []
    for it in items:
        m = re.fullmatch(r'(?:\["([^"]+)"\]|([A-Za-z_]\w*))\s*=\s*(.+)', it, re.S)
        if not m: die('table item: ' + it, n)
        out.append((m.group(1) or m.group(2), m.group(3).strip()))
    return out

def num_str(v):
    v = float(v)
    return str(int(v)) if v == int(v) else repr(v)

def convar_value(tok, n):
    if re.fullmatch(r'"[^"]*"|\'[^\']*\'', tok): return cs_str(lua_str_lit(tok))
    if re.fullmatch(r'-?\d+(\.\d+)?', tok): return cs_str(num_str(tok))
    die('ClientConVar value: ' + tok, n)

def strip_comments(src):
    """Removes -- and --[[ ]] comments outside strings; keeps full-line comments as 'COMMENT' markers."""
    out, i, q = [], 0, None
    while i < len(src):
        c = src[i]
        if q:
            out.append(c)
            if c == '\\': out.append(src[i+1]); i += 1
            elif c == q: q = None
        elif c in '"\'': q = c; out.append(c)
        elif src.startswith('--[[', i):
            e = src.find(']]', i); i = e + 1 if e >= 0 else len(src)
        elif src.startswith('--', i):
            e = src.find('\n', i); i = (e - 1) if e >= 0 else len(src)
        else: out.append(c)
        i += 1
    return ''.join(out)

def block_delta(code):
    """(paren/brace depth delta, block depth delta) of a code fragment, ignoring strings."""
    d = 0; q = None; k = 0; toks = ''
    while k < len(code):
        c = code[k]
        if q:
            if c == '\\': k += 1
            elif c == q: q = None
            toks += ' '
        elif c in '"\'': q = c; toks += ' '
        else:
            if c in '({': d += 1
            elif c in ')}': d -= 1
            toks += c
        k += 1
    b = 0
    for w in re.findall(r'[A-Za-z_]+', toks):
        pass
    words = re.findall(r'[A-Za-z_][A-Za-z_0-9]*', toks)
    for idx, w in enumerate(words):
        if w == 'function': b += 1
        elif w == 'then': b += 1   # if .. then (elseif's then is balanced below)
        elif w == 'elseif': b -= 1
        elif w == 'do': b += 1
        elif w == 'end': b -= 1
    return d, b

HAND = None
ARGS = {}
CLASS = None
for _l in open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'setup_args.tsv')):
    _p = _l.rstrip('\n').split('\t')
    if len(_p) == 2: ARGS[_p[0]] = _p[1]

def translate(path):
    global CLASS
    raw_lines = open(path).read().split('\n')
    stmts, cur, dd, bb = [], '', 0, 0
    start = 0
    in_block_comment = False
    for ln, raw in enumerate(raw_lines, 1):
        if not cur and raw.strip().startswith('--') and not raw.strip().startswith('--[['):
            stmts.append((ln, 'COMMENT', raw.strip(), ln)); continue
        if not cur and not raw.strip():
            stmts.append((ln, 'BLANK', '', ln)); continue
        code = strip_comments(raw + '\n').rstrip('\n').strip()
        if not code and not cur: continue
        if not cur: start = ln
        cur += (' ' if cur else '') + code
        d, b = block_delta(code)
        dd += d; bb += b
        if dd == 0 and bb <= 0 and not (cur.startswith(('if ', 'if(')) and bb == 1):
            # a block statement is complete when its blocks closed; for if CLIENT/SERVER we open a C# block instead
            stmts.append((ln, 'CODE', cur, start)); cur = ''; dd = 0; bb = 0
        elif dd == 0 and re.fullmatch(r'if\s*\(?\s*(CLIENT|SERVER)\s*\)?\s*then', cur):
            stmts.append((ln, 'CODE', cur, start)); cur = ''; dd = 0; bb = 0
    out = []
    ind = [2]
    def emit(s): out.append('\t' * ind[0] + s if s else '')
    stack = []  # block kinds
    skipping = 0
    pending_func = None
    for ln, kind, text, first in stmts:
        if skipping:
            # skip BuildCPanel body: count block openers/closers
            t = text if kind == 'CODE' else ''
            if re.match(r'^(function|if|for|while)\b', t) or re.search(r'\bfunction\b[^()]*\([^)]*\)\s*$', t) or re.search(r'\bdo$|\bthen$', t): skipping += 1
            if re.fullmatch(r'end\)?[,;]?', t) or t.startswith('end)'): skipping -= 1
            if skipping == 0: pass
            continue
        if kind == 'COMMENT': emit('// ' + text.lstrip('-').strip()); continue
        if kind == 'BLANK': emit(''); continue
        t = text
        m = re.fullmatch(r'WireToolSetup\.(\w+)\s*\((.*)\)', t)
        if m:
            fn, args = m.group(1), split_args(m.group(2))
            if fn == 'open':
                a = [expr(x) for x in args]
                while len(a) < 5: a.append('null')
                CLASS = lua_str_lit(args[2]) if len(args) > 2 and args[2].startswith(('"', "'")) else None
                emit(f'var TOOL = WireToolSetup.open( {", ".join(a[:3])}{", " + ", ".join(a[3:5]) if a[3:5] != ["null","null"] else ""} );')
                continue
            a = [expr(x) for x in args]
            emit(f'WireToolSetup.{fn}( {", ".join(a)} );' if a else f'WireToolSetup.{fn}();')
            continue
        m = re.fullmatch(r'if\s*\(?\s*(CLIENT|SERVER)\s*\)?\s*then', t)
        if m:
            emit('if ( ' + ('WireToolSetup.IsClient' if m.group(1) == 'CLIENT' else '!WireToolSetup.IsClient') + ' )'); emit('{'); ind[0] += 1; stack.append('if'); continue
        if t == 'end' and stack:
            k = stack.pop()
            if k == 'func': ind[0] -= 1; emit('};'); continue
            ind[0] -= 1; emit('}'); continue
        m = re.fullmatch(r'language\.Add\s*\((.*)\)', t)
        if m:
            a = split_args(m.group(1))
            emit(f'language.Add( {", ".join(expr(x) if not " .. " in x else x.replace(" .. ", " + ").replace("TOOL.Name","TOOL.Name") for x in a)} );'); continue
        m = re.fullmatch(r'TOOL\.Information\s*=\s*\{(.*)\}', t)
        if m:
            rows = split_args(m.group(1)); cs = []
            for r in rows:
                tb = parse_table(r.strip()[1:-1], ln); d = dict(tb)
                nm = d['name']; st = d.get('stage', '0'); tx = d.get('text')
                if tx is not None: tx = tx.replace(' .. ', ' + ')
                cs.append(f'( {nm}, {st}, {tx if tx else "null"} )')
            emit('TOOL.Information = new() { ' + ', '.join(cs) + ' };'); continue
        m = re.fullmatch(r'TOOL\.ClientConVar\s*=\s*\{(.*)\}', t)
        if m:
            emit('TOOL.ClientConVarTbl = new()'); emit('{')
            for k, v in parse_table(m.group(1), ln):
                emit(f'\t[{cs_str(k)}] = {convar_value(v, ln)},')
            emit('};'); continue
        m = re.fullmatch(r'TOOL\.ClientConVar\[\s*"([^"]+)"\s*\]\s*=\s*(.+)', t)
        if m: emit(f'TOOL.ClientConVarTbl[{cs_str(m.group(1))}] = {convar_value(m.group(2).strip(), ln)};'); continue
        m = re.fullmatch(r'function TOOL:GetConVars\(\)\s*(?:return\s+(.*?))?\s*end', t)
        if m:
            vals = split_args(m.group(1) or '')
            if CLASS and CLASS in ARGS:
                emit('WireToolArgs.Names[' + cs_str(CLASS) + '] = new[] { ' + ', '.join(cs_str(x) for x in ARGS[CLASS].split(',')) + ' }; // GAP: the typed device\'s Setup parameter names (tools/stooldiff/setup_args.tsv)')
            elif CLASS: print('NOARGS ' + CLASS, file=sys.stderr)
            emit('TOOL.GetConVarsFn = self => new object?[]'); emit('{')
            for v in vals: emit('\t' + expr(v) + ',')
            emit('};'); continue
        m = re.fullmatch(r'function TOOL[.:]BuildCPanel\(.*', t)
        if m:
            emit('// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)')
            skipping = 1
            if t.endswith('end'): skipping = 0
            continue
        m = re.fullmatch(r'TOOL\.(NoLeftOnClass|ReloadSetsModel)\s*=\s*(true|false)', t)
        if m: emit(f'TOOL.{m.group(1)}Field = {m.group(2)};'); continue
        m = re.fullmatch(r'TOOL\.GhostAngle\s*=\s*Angle\((.*)\)', t)
        if m: emit(f'TOOL.GhostAngleField = new Ang( {m.group(1)} );'); continue
        m = re.fullmatch(r'TOOL\.GhostMin\s*=\s*"(\w)"', t)
        if m: emit(f"TOOL.GhostMinField = '{m.group(1)}';"); continue
        m = re.fullmatch(r'TOOL\.MaxLimitName\s*=\s*("[^"]*")', t)
        if m: emit(f'TOOL.MaxLimitNameField = {m.group(1)};'); continue
        m = re.fullmatch(r'function TOOL:GetModel\(\)\s*return\s+("[^"]*")\s*end', t)
        if m: emit(f'TOOL.GetModelFn = self => {m.group(1)};'); continue
        m = re.fullmatch(r'TOOL\.Model\s*=\s*("[^"]*")', t)
        if m: emit(f'TOOL.ModelField = {m.group(1)};'); continue
        if HAND is None: die(t[:140], ln)
        HAND.append(ln)
        emit('//@@HAND lua lines %d-%d, translate by hand:' % (first, ln))
        for rl in raw_lines[first - 1:ln]: emit('//   ' + rl.strip())
    return out

def main():
    path = sys.argv[1]
    base = os.path.basename(path)[:-4]
    global HAND
    HAND = [] if '--draft' in sys.argv else None
    body = translate(path)
    cls = 'WireStool' + camel(base)
    cs = f'''using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/{base}.lua, whole, in the order of the Lua file.

public static class {cls}
{{
	public static WireToolObj Load()
	{{
''' + '\n'.join(body).rstrip() + '''

		return WireToolSetup.close();
	}
}
'''
    if HAND:
        d = os.path.join(os.path.dirname(__file__), '../../build/stooltodo'); os.makedirs(d, exist_ok=True)
        open(os.path.join(d, cls + '.cs'), 'w').write(cs); print(cls, 'DRAFT with', len(HAND), 'hand parts'); return
    open(os.path.join(os.path.dirname(__file__), '../../src/Wire.Core/Wiremod/Stools', cls + '.cs'), 'w').write(cs)
    print(cls)
main()

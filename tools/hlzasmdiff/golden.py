#!/usr/bin/env python3
"""Runs the ORIGINAL Lua HL-ZASM compiler (wire/client/hlzasm) under LuaJIT (lupa) on every source in a corpus and writes what it
produced as JSON: the bytes by address, or the error message and position. src/Wire.Tests/Wiremod/HlzasmTests.cs compiles the same
sources with the C# translation and compares.

  python3 tools/hlzasmdiff/golden.py > src/Wire.Tests/Wiremod/hlzasm_golden.json
Corpus: wiremod data_static cpuchip/gpuchip/spuchip examples + lib, and tools/hlzasmdiff/corpus/*.txt (name prefix cpu_/gpu_/spu_ = platform).
"""
import glob, json, os, re, sys
from lupa.luajit21 import LuaRuntime

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
LUA = os.path.join(ROOT, 'sources/wiremod_wire/lua')
DATA = os.path.join(ROOT, 'sources/wiremod_wire/data_static')
CORPUS = os.path.join(ROOT, 'tools/hlzasmdiff/corpus')


def read_data(path):
    """file.Read("data/<dir>/<file>", "GAME"): data_static, case-insensitive like the GMod filesystem."""
    p = path.replace('\\', '/')
    if not p.lower().startswith('data/'):
        return None
    rel = p[5:]
    cur = DATA
    for part in rel.split('/'):
        if part == '': continue
        if not os.path.isdir(cur): return None
        hit = [x for x in os.listdir(cur) if x.lower() == part.lower()]
        if not hit: return None
        cur = os.path.join(cur, hit[0])
    if not os.path.isfile(cur): return None
    return open(cur, encoding='latin-1').read()


def make_runtime():
    lua = LuaRuntime(unpack_returned_tuples=True, encoding='latin-1')
    lua.globals().__read_data = read_data
    lua.globals().__lua_root = LUA
    cpulib = open(os.path.join(LUA, 'wire/cpulib.lua'), encoding='latin-1').read().split('\n')
    start = next(i for i, l in enumerate(cpulib) if l.startswith('CPULib.InstructionTable = {}'))
    end = max(i for i, l in enumerate(cpulib) if re.match(r'^(CPU|GPU|VEX|SPU)\(', l))
    table_src = '\n'.join(cpulib[start:end + 1])
    lua.execute('''
CPULib = { RemoveInstructionHooks = {}, CreateInstructionHooks = {} }
''')
    lua.execute(table_src)
    lua.execute('''
function isnumber(v) return type(v) == "number" end
function istable(v) return type(v) == "table" end
function Color(r, g, b, a) return { r = r, g = g, b = b, a = a or 255 } end
draw = { WordBox = function() error("draw.WordBox") end }
timer = { Simple = function() error("timer.Simple") end }
WireLib = { Trim = function(s) return (string.gsub(s, "^%s*(.-)%s*$", "%1")) end }
WireTextEditor = { Modes = {} }
CPULib.Validate = function() end
function table.Copy(t) local c = {} for k, v in pairs(t) do if type(v) == "table" then c[k] = table.Copy(v) else c[k] = v end end return c end
function string.GetPathFromFilename(path) return string.match(path, "^(.*[/\\\\])[^/\\\\]-$") or "" end
file = { Read = function(p) return __read_data(p) end, Write = function() end }
print = function() end
function include(p) local f = assert(loadfile(__lua_root .. "/" .. p)) f() end
''')
    lua.execute('assert(loadfile(__lua_root .. "/wire/client/text_editor/modes/zcpu.lua"))()')
    lua.execute('include("wire/client/hlzasm/hc_compiler.lua")')
    lua.execute('''
function __compile(source, fileName, platform, location)
  local bytes = {}
  local warnings = HCOMP:StartCompile(source, fileName, function(caller, addr, value) bytes[#bytes + 1] = { addr, value } end, nil)
  HCOMP.Settings.CurrentPlatform = platform
  HCOMP.Location = location
  local ok, err = pcall(function() while HCOMP:Compile() do end end)
  return ok, ok and "" or (HCOMP.ErrorMessage or ("Internal error: " .. tostring(err))), bytes, HCOMP.ErrorPosition
end
''')
    return lua


def run(lua, name, source, platform, location):
    ok, err, bytes, pos = lua.globals().__compile(source, name, platform, location)
    out = {'name': name, 'platform': platform, 'location': location, 'ok': bool(ok)}
    if ok:
        d = {}
        for i in range(1, len(bytes) + 1):
            a, v = bytes[i][1], bytes[i][2]
            d[int(a)] = v
        out['bytes'] = [[a, d[a]] for a in sorted(d)]
    else:
        out['error'] = err
        if pos: out['pos'] = [pos['Line'], pos['Col'], pos['File']]
    return out


def main():
    lua = make_runtime()
    results = []
    plat = {'cpuchip': 'CPU', 'gpuchip': 'GPU', 'spuchip': 'SPU'}
    for d, p in plat.items():
        for f in sorted(glob.glob(os.path.join(DATA, d, 'examples', '*'))):
            name = '%s/examples/%s' % (d, os.path.basename(f))
            results.append(run(lua, name, open(f, encoding='latin-1').read(), p, d))
    for f in sorted(glob.glob(os.path.join(CORPUS, '*.txt'))):
        base = os.path.basename(f)
        p = {'cpu': 'CPU', 'gpu': 'GPU', 'spu': 'SPU'}[base[:3]]
        d = {'CPU': 'cpuchip', 'GPU': 'gpuchip', 'SPU': 'spuchip'}[p]
        results.append(run(lua, '%s/%s' % (d, base), open(f, encoding='latin-1').read(), p, d))
    json.dump(results, sys.stdout, indent=0)

main()

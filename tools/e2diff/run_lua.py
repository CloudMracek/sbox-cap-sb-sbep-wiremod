# usage: python3 -I run_lua.py <script.lua> <args...>   (needs lupa with LuaJIT: pip install lupa)
import sys
import lupa.luajit21 as l
r = l.LuaRuntime(encoding=None, unpack_returned_tuples=True)
script, args = sys.argv[1], sys.argv[2:]
t = r.table_from({0: script.encode(), **{i + 1: a.encode() for i, a in enumerate(args)}})
r.globals().arg = t
r.execute(b"dofile(arg[0])")

#!/bin/bash
# Runtime differential: the original extension function bodies under LuaJIT vs the C# registry, on cases from gen_cases.py.
# usage: tools/e2diff/run_call.sh [seed] [cases per signature] [type ids]   (needs /tmp/e2diff/lua_ext.out from run.sh ext, or this script makes it)
set -euo pipefail
cd "$(dirname "$0")/../.."
seed=${1:-1}; per=${2:-4}; types=${3:-n,s,c,q,xv2,xv4,xm2,m,xm4,r,v,a}
VENV=${E2DIFF_VENV:-/tmp/lv}
BASE=$PWD/sources/wiremod_wire/lua/entities/gmod_wire_expression2/
mkdir -p /tmp/e2diff
[ -s /tmp/e2diff/lua_ext.out ] || "$VENV/bin/python" -I tools/e2diff/run_lua.py tools/e2diff/lua_ext.lua "$BASE" x > /tmp/e2diff/lua_ext.out 2> /tmp/e2diff/lua_ext.err
python3 -I tools/e2diff/gen_cases.py /tmp/e2diff/lua_ext.out /tmp/e2diff/cases.txt "$seed" "$per" "$types"
"$VENV/bin/python" -I tools/e2diff/run_lua.py tools/e2diff/lua_ext.lua "$BASE" call:/tmp/e2diff/cases.txt > /tmp/e2diff/lua_call.out 2> /tmp/e2diff/lua_call.err
dotnet build ${E2DIFF_TREE:-.}/tools/e2diff/E2Dump -c Release -v q -nologo -o /tmp/e2diff/bin > /tmp/e2diff/build.log 2>&1 || { tail -20 /tmp/e2diff/build.log; exit 2; }
dotnet /tmp/e2diff/bin/E2Dump.dll call /tmp/e2diff/cases.txt > /tmp/e2diff/cs_call.out
if cmp -s /tmp/e2diff/lua_call.out /tmp/e2diff/cs_call.out; then echo "IDENTICAL: $(wc -l < /tmp/e2diff/lua_call.out) cases"; else
  diff /tmp/e2diff/lua_call.out /tmp/e2diff/cs_call.out > /tmp/e2diff/call.diff || true
  echo "DIFFERENT: $(grep -c '^<' /tmp/e2diff/call.diff) of $(wc -l < /tmp/e2diff/lua_call.out) cases differ"; exit 1; fi

#!/bin/bash
# Differential test: original Wiremod Lua (LuaJIT via lupa) vs src/Wire.Core/E2 on a corpus.
# usage: tools/e2diff/run.sh <tokens|parse|pp> [files-list]   (default list: tools/e2diff/corpus.sh output)
set -euo pipefail
cd "$(dirname "$0")/../.."
mode=$1
list=${2:-/tmp/e2diff/list.txt}
VENV=${E2DIFF_VENV:-/tmp/lv}
BASE=$PWD/sources/wiremod_wire/lua/entities/gmod_wire_expression2/
mkdir -p /tmp/e2diff
"$VENV/bin/python" -I tools/e2diff/run_lua.py tools/e2diff/lua_$mode.lua "$BASE" "$list" > /tmp/e2diff/lua_$mode.out
dotnet build ${E2DIFF_TREE:-.}/tools/e2diff/E2Dump -c Release -v q -nologo -o /tmp/e2diff/bin > /tmp/e2diff/build.log 2>&1 || { tail -20 /tmp/e2diff/build.log; exit 2; }
dotnet /tmp/e2diff/bin/E2Dump.dll $mode "$list" > /tmp/e2diff/cs_$mode.out
if cmp -s /tmp/e2diff/lua_$mode.out /tmp/e2diff/cs_$mode.out; then echo "IDENTICAL: $(grep -c '^##' /tmp/e2diff/lua_$mode.out) files"; else
  diff /tmp/e2diff/lua_$mode.out /tmp/e2diff/cs_$mode.out | head -${DIFFLINES:-40}; echo "DIFFERENT"; exit 1; fi

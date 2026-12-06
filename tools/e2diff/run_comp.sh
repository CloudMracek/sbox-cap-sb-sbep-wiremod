#!/bin/bash
# Differential test of the compiler: original base/compiler.lua (on the registry lua_ext.lua builds from the original extensions) vs E2Compiler
# on a corpus: warnings, the first error with its trace, global variables with types, user functions with return types, registered events.
# usage: tools/e2diff/run_comp.sh [files-list]
set -euo pipefail
cd "$(dirname "$0")/../.."
list=${1:-/tmp/e2diff/list.txt}
VENV=${E2DIFF_VENV:-/tmp/lv}
BASE=$PWD/sources/wiremod_wire/lua/entities/gmod_wire_expression2/
mkdir -p /tmp/e2diff
"$VENV/bin/python" -I tools/e2diff/run_lua.py tools/e2diff/lua_ext.lua "$BASE" "$list" > /tmp/e2diff/lua_comp.out 2> /tmp/e2diff/lua_comp.err
# compiler.lua:1964 prints tostring(arg) of a table (an address, different every run): the C# message says "table"
sed -i -E 's/of type table: 0x[0-9a-f]+/of type table/' /tmp/e2diff/lua_comp.out
dotnet build ${E2DIFF_TREE:-.}/tools/e2diff/E2Dump -c Release -v q -nologo -o /tmp/e2diff/bin > /tmp/e2diff/build.log 2>&1 || { tail -20 /tmp/e2diff/build.log; exit 2; }
dotnet /tmp/e2diff/bin/E2Dump.dll comp "$list" > /tmp/e2diff/cs_comp.out
if cmp -s /tmp/e2diff/lua_comp.out /tmp/e2diff/cs_comp.out; then echo "IDENTICAL: $(grep -c '^##' /tmp/e2diff/lua_comp.out) files"; else
  diff /tmp/e2diff/lua_comp.out /tmp/e2diff/cs_comp.out | head -${DIFFLINES:-40}; echo "DIFFERENT"; exit 1; fi

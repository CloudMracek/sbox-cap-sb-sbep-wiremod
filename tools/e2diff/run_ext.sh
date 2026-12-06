#!/bin/bash
# Differential test of the extension registry: what the original core/*.lua register (signatures, return types, costs, argnames,
# attributes, extension, types) under LuaJIT vs E2Registry.CreateStandard(). usage: tools/e2diff/run_ext.sh [difflines]
set -euo pipefail
cd "$(dirname "$0")/../.."
VENV=${E2DIFF_VENV:-/tmp/lv}
BASE=$PWD/sources/wiremod_wire/lua/entities/gmod_wire_expression2/
mkdir -p /tmp/e2diff
"$VENV/bin/python" -I tools/e2diff/run_lua.py tools/e2diff/lua_ext.lua "$BASE" x > /tmp/e2diff/lua_ext.out 2> /tmp/e2diff/lua_ext.err
dotnet build ${E2DIFF_TREE:-.}/tools/e2diff/E2Dump -c Release -v q -nologo -o /tmp/e2diff/bin > /tmp/e2diff/build.log 2>&1 || { tail -20 /tmp/e2diff/build.log; exit 2; }
dotnet /tmp/e2diff/bin/E2Dump.dll ext x > /tmp/e2diff/cs_ext.out
grep -c '^FUNC' /tmp/e2diff/lua_ext.out /tmp/e2diff/cs_ext.out || true
grep '^FUNC' /tmp/e2diff/lua_ext.out | awk '{print $2}' | sort > /tmp/e2diff/lua_sigs.txt
grep '^FUNC' /tmp/e2diff/cs_ext.out | awk '{print $2}' | sort > /tmp/e2diff/cs_sigs.txt
echo "only in Lua: $(comm -23 /tmp/e2diff/lua_sigs.txt /tmp/e2diff/cs_sigs.txt | wc -l), only in C#: $(comm -13 /tmp/e2diff/lua_sigs.txt /tmp/e2diff/cs_sigs.txt | wc -l)"

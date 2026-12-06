#!/bin/bash
# Differential test of the gates: original wire/gates/*.lua (LuaJIT via lupa, needs /tmp/lv: pip install lupa) vs src/Wire.Core/Gates.
# usage: tools/gatediff/run.sh   (prints the diff, IDENTICAL when none)
set -euo pipefail
cd "$(dirname "$0")/../.."
VENV=${E2DIFF_VENV:-/tmp/lv}
mkdir -p /tmp/gatediff
ls sources/wiremod_wire/lua/wire/gates | LC_ALL=C sort > /tmp/gatediff/list.txt
"$VENV/bin/python" -I tools/e2diff/run_lua.py tools/gatediff/gates.lua sources/wiremod_wire/lua/wire/gates /tmp/gatediff/list.txt | sed -E 's/table: 0x[0-9a-f]+/ENT/g' | LC_ALL=C sort > /tmp/gatediff/lua.out
dotnet build tools/gatediff/GateDump -c Release -v q -nologo -o /tmp/gatediff/bin > /tmp/gatediff/build.log 2>&1 || { grep error /tmp/gatediff/build.log | head -20; exit 2; }
dotnet /tmp/gatediff/bin/GateDump.dll | sed -E 's/(generatedProxy_[0-9]+|table: 0x[0-9a-f]+)/ENT/g' | LC_ALL=C sort > /tmp/gatediff/cs.out
if cmp -s /tmp/gatediff/lua.out /tmp/gatediff/cs.out; then echo "IDENTICAL: $(wc -l < /tmp/gatediff/lua.out) lines"; else
  diff /tmp/gatediff/lua.out /tmp/gatediff/cs.out | head -${DIFFLINES:-60}; echo "DIFFERENT"; exit 1; fi

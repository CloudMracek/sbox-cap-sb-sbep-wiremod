#!/bin/bash
# Differential test of the stool declarations: wire/stools/*.lua (LuaJIT via lupa, /tmp/lv) vs the typed tools of src/Wire.Core/Tools.
# Compares mode, names, class, category, multi categories, limit, linking, ClientConVar and the values of GetConVars() over the defaults.
# Known artefacts: CLIENT-only ClientConVar lines (dhdd, rom, gates), KEY_ enums, GetConVars that read the owner/entities (Lua ERR).
set -euo pipefail
cd "$(dirname "$0")/../.."
VENV=${E2DIFF_VENV:-/tmp/lv}
mkdir -p /tmp/stooldiff
ls sources/wiremod_wire/lua/wire/stools > /tmp/stooldiff/list.txt
"$VENV/bin/python" -I tools/e2diff/run_lua.py tools/stooldiff/stools.lua sources/wiremod_wire/lua/wire/stools /tmp/stooldiff/list.txt | LC_ALL=C sort > /tmp/stooldiff/lua.out
dotnet build tools/stooldiff/StoolDump -c Release -v q -nologo -o /tmp/stooldiff/bin > /tmp/stooldiff/build.log 2>&1 || { grep error /tmp/stooldiff/build.log | head -20; exit 2; }
dotnet /tmp/stooldiff/bin/StoolDump.dll | LC_ALL=C sort > /tmp/stooldiff/cs.out
python3 tools/stooldiff/sum.py /tmp/stooldiff/lua.out /tmp/stooldiff/cs.out | grep -v '^ONLY-CS'

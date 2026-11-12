#!/usr/bin/env bash
# The real engine check: the S&box dedicated server compiles Facepunch Sandbox + sbox/Code with its own
# pipeline (whitelist, codegen for [Sync]/RPC, Razor) and boots the scene. Headless, no client involved.
# Usage: tools/server-check.sh [seconds=150]   Log: build/server-game.log
set -uo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
secs=${1:-150}
game=$root/build/server-game
log=$root/build/server-game.log
"$root/tools/sync-core.sh" >/dev/null
rm -rf "$game" && mkdir -p "$game"
cp -r "$root/sources/Facepunch_sandbox/." "$game/" && rm -rf "$game/.git"
mkdir -p "$game/Code/GmodWire" && cp -r "$root/sbox/Code/." "$game/Code/GmodWire/"
(cd "$root/tools/sbox-server" && timeout "$secs" ./sbox-server +game "$game/sandbox.sbproj" > "$log" 2>&1)
if grep -q "Compile of '.*' Failed" "$log"; then
	grep -E "Compile of|Error \|" "$log" | head -20; echo "SERVER CHECK: compile failed"; exit 1
fi
grep -E "Error|Exception" "$log" | grep -v "Couldn't find mount" | head -20
echo "SERVER CHECK: no compile failure in ${secs}s (log $log, $(wc -l < "$log") lines)"

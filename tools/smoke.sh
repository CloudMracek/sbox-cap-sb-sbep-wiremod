#!/bin/bash
# In-editor smoke test: spawn every registered class (or one group) in the running play session the way a script does, then report per class:
# spawned, model resolves (not the error model), components, console warnings/errors it caused.
# usage: tools/smoke.sh [cap|sb|sbep|wire|all] [first-class-prefix]     (default: cap)   output: a table on stdout and /tmp/smoke-<group>.txt
# Evidence for "it works" is this table from a Play session, not the ledger. Needs tools/editor.sh (see there). Leaves the scene as it was (cleanup.cs).
set -o pipefail
cd "$(dirname "$0")/.." || exit 1
group=${1:-cap}; only=${2:-}
S=tools/smoke
run() { # run a smoke script file with substitutions in $2 (sed expr)
	local n; n=kq_smoke_$(basename "$1"); sed -e "${2:-s/^//}" "$S/$1" > "/mnt/f/$n" || return 1
	tools/editor.sh run_csharp "{\"path\":\"F:/$n\"}"
}
cursor() { tools/editor.sh read_console '{"limit":1}' | sed -n 's/^Cursor: *//p' | tail -1; }
all=$(run classes.cs) || { echo "classes.cs failed: $all" >&2; exit 1; }
classes=$(printf '%s\n' "$all" | grep -E "^(cap|sb|sbep|wire)\|" | { [ "$group" = all ] && cat || grep "^$group|"; } | cut -d'|' -f2 | { [ -n "$only" ] && grep "^$only" || cat; })
[ -n "$classes" ] || { echo "no classes for group '$group': $all" >&2; exit 1; }
spawned=""; inspected=""; con=""; batch=8
mapfile -t arr <<< "$classes"
for ((i = 0; i < ${#arr[@]}; i += batch)); do
	c0=$(cursor)
	list=$(IFS=,; echo "${arr[*]:i:batch}")
	out=$(run spawn.cs "s/KQ_CLASSES/$list/") || { echo "spawn batch failed: $out" >&2; exit 1; }
	spawned+="$out"$'\n'
	sleep 4
	inspected+=$(run inspect.cs)$'\n'
	run cleanup.cs > /dev/null
	con+=$(tools/editor.sh read_console "{\"since\":$c0,\"limit\":2000}")$'\n' # per batch: the console keeps only the last 500 entries
done
printf '%s\n' "$spawned" > /tmp/smoke-spawn.txt; printf '%s\n' "$inspected" > /tmp/smoke-inspect.txt; printf '%s\n' "$con" > /tmp/smoke-console.txt
python3 -I tools/smoke/report.py /tmp/smoke-spawn.txt /tmp/smoke-inspect.txt /tmp/smoke-console.txt | tee "/tmp/smoke-$group.txt"

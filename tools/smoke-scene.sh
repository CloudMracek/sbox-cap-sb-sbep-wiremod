#!/bin/bash
# In-editor CAP smoke in a throwaway Scene (never the active play scene): tools/smoke-scene.sh <shot-name> <class,class,...>
# Prints one row per class (spawned through cap_creator, devices, model ok/err/none, missing components, exception) and the console lines
# written between the class's marker and the next, then the screenshot path (/tmp/shots/cap/<shot-name>.png).
set -o pipefail
cd "$(dirname "$0")/.." || exit 1
shot=$1; list=$2
n=kq_smoke_scene_$shot.cs
{ cat /tmp/kq_patch.cs 2>/dev/null; sed -e "s/KQ_CLASSES/$list/" -e "s/KQ_SHOT/$shot/" tools/smoke/scene.cs; } > "/mnt/f/$n"
c0=$(tools/editor.sh read_console '{"limit":1}' | sed -n 's/^Cursor: *//p' | tail -1)
tools/editor.sh run_csharp "{\"path\":\"F:/$n\"}"
echo "--- console since $c0"
tools/editor.sh read_console "{\"since\":$c0,\"limit\":2000}" | grep -E "KQSMOKE|\] (Warn|Error|Warning):|Exception|Failed|rror|not found|Missing|missing" | cut -c1-240
mkdir -p /tmp/shots/cap; cp "/mnt/f/kq_smoke_$shot.png" "/tmp/shots/cap/$shot.png" 2>/dev/null && echo "shot /tmp/shots/cap/$shot.png"

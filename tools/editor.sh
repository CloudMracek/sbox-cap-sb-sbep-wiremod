#!/bin/bash
# Drive the running S&box editor on the Windows host via sbox-cli (WSL interop).
# usage: tools/editor.sh <tool> [json-args]      e.g. tools/editor.sh editor_status
# The editor is not elevated, WSL powershell is: a limited scheduled task bridges that (pipe owner check).
# Needs: F: mounted at /mnt/f (sudo mount -t drvfs F: /mnt/f), /mnt/f/lim.ps1, editor started by the launcher.
set -o pipefail
trap 'rm -f /mnt/f/cli_$$.ps1 /mnt/f/cli_$$.out' EXIT  # per-call files: parallel threads share the editor
P=/mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe
PID=$($P -NoProfile -Command "(Get-Process sbox-dev | Where-Object { \$_.Path } | Sort-Object StartTime | Select-Object -Last 1).Id" | tr -d '\r')
for p in $($P -NoProfile -Command "(Get-ChildItem \\\\.\\pipe\\ | Where-Object Name -like 'sbox-mcp-*').Name" | tr -d '\r'); do PID=${p#sbox-mcp-}; PID=${PID%%-*}; done
J=${2:-}
if [ -n "$J" ]; then ARGS="'$(printf %s "$J" | sed -e 's/ /\\u0020/g' -e "s/'/''/g" -e 's/"/\\"/g')'"; else ARGS=""; fi
printf '%s\n' "Set-Location F:\\gmod-sbox\\sbox" \
 "& 'F:\\SteamLibrary\\steamapps\\common\\sbox\\bin\\managed\\sbox-cli.exe' --connect $PID --call $1 $ARGS *> F:\\cli_$$.out 2>&1" > /mnt/f/cli_$$.ps1
rm -f /mnt/f/cli_$$.out
timeout 110 $P -NoProfile -ExecutionPolicy Bypass -File 'F:\lim.ps1' -Script "F:\\cli_$$.ps1" >/dev/null 2>&1
iconv -f UTF-16 -t UTF-8 /mnt/f/cli_$$.out 2>/dev/null | tr -d '\r' || cat /mnt/f/cli_$$.out

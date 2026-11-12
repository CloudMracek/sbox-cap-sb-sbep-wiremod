#!/usr/bin/env bash
# Build + test, then derive parity statuses from the code and print progress.
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet test -v q --nologo 2>&1 | grep -E 'error|Passed!|Failed!|Failed ' || true
dotnet test -v q --nologo >/dev/null 2>&1 || { echo "TESTS FAILED: statuses not synced"; exit 1; }
tools/addon-check.sh || { echo "ADDON CHECK FAILED: statuses not synced"; exit 1; }
python3 -I tools/sync-status.py
tools/progress.sh

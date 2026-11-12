#!/usr/bin/env bash
# Parity progress: rows per addon/kind/status from parity/*.csv.
# Usage: tools/progress.sh [addon]
set -euo pipefail
cd "$(dirname "$0")/.."
files=(parity/${1:-*}.csv)
python3 -I - "${files[@]}" <<'EOF'
import csv, sys, collections
order = ["todo", "ported", "compiled", "tested", "verified", "skip"]
tot = collections.Counter()
print(f"{'addon':<11}{'kind':<17}" + "".join(f"{s:>9}" for s in order) + f"{'total':>8}")
for path in sys.argv[1:]:
    by = collections.defaultdict(collections.Counter)
    for r in csv.DictReader(open(path, encoding="utf-8")):
        by[(r["addon"], r["kind"])][r["status"]] += 1
    for (addon, kind), c in sorted(by.items()):
        tot.update(c)
        print(f"{addon:<11}{kind:<17}" + "".join(f"{c[s]:>9}" for s in order) + f"{sum(c.values()):>8}")
done = sum(tot[s] for s in ("tested", "verified"))
print(f"{'ALL':<28}" + "".join(f"{tot[s]:>9}" for s in order) + f"{sum(tot.values()):>8}")
print(f"tested+verified: {done}/{sum(tot.values())}")
EOF

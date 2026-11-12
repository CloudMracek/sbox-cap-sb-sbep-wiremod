#!/usr/bin/env bash
# Shallow-clone every upstream into its own directory under sources/.
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p sources
for r in wiremod/wire spacebuild/spacebuild spacebuild/sbep RafaelDeJongh/cap RafaelDeJongh/cap_resources Facepunch/sbox-public Facepunch/sandbox; do
  n=$(echo "$r" | tr / _)
  if [ -d "sources/$n/.git" ]; then git -C "sources/$n" pull -q --ff-only; else git clone -q --depth 1 "https://github.com/$r.git" "sources/$n"; fi
  echo "$n $(git -C "sources/$n" rev-parse --short HEAD)"
done

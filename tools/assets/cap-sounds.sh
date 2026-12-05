#!/bin/bash
# Copies the CAP sound tree (sources/RafaelDeJongh_cap_resources/sound, all of it) to sbox/Assets/capsounds/<same relative path>,
# in the repo and in the Windows checkout (F:\gmod-sbox), so every Sound("...") path of the Lua finds its file as the mounted
# CAP content does in GMod. A hand-picked list missed stargate/sg1/open.mp3 (the SG1 gate's Sounds.Open), so the gate opened silent.
# Not committed (CAP is personal use only), see .gitignore. Never deletes: --ignore-existing only adds missing files.
set -e -o pipefail
cd "$(dirname "$0")/../.."
SRC=sources/RafaelDeJongh_cap_resources/sound
need=$(du -sm "$SRC" | cut -f1)
for dest in sbox/Assets/capsounds /mnt/f/gmod-sbox/sbox/Assets/capsounds; do
  [ -d "$(dirname "$dest")" ] || continue
  free=$(df -m --output=avail "$(dirname "$dest")" | tail -1)
  if [ "$free" -lt $((need + 3072)) ]; then echo "skip $dest: ${free}M free, need ${need}M + 3G reserve"; continue; fi
  mkdir -p "$dest"
  rsync -r --ignore-existing --chmod=F644,D755 "$SRC/" "$dest/"
  echo "$dest: $(find "$dest" -type f | wc -l) files"
done

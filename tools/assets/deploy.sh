#!/bin/bash
# Copies the converted assets (default /home/kompatiq/work/assets-out/Assets/gmod) to exactly ONE place on the Windows side
# (the same relative path in two asset roots makes the compiler fail with "resolves to a different file"):
#   (default) F:\gmod-sbox\sbox\Assets\gmod   the project; the editor registers a new Assets folder only when it starts
#   --live    the engine's content addon (addons\content\Assets\gmod), which the running editor already watches, so the assets
#             work without a restart; switch back to the default before/after the next editor restart.
# The other location is removed. usage: tools/assets/deploy.sh [--live]
set -e
SRC=${ASSETS_OUT:-/home/kompatiq/work/assets-out/Assets}/gmod
PROJ=/mnt/f/gmod-sbox/sbox/Assets/gmod
LIVE=/mnt/f/SteamLibrary/steamapps/common/sbox/addons/content/Assets/gmod
if [ "$1" = --live ]; then A=$LIVE; B=$PROJ; else A=$PROJ; B=$LIVE; fi
rm -rf "$B"; mkdir -p "$A"; rsync -a --delete "$SRC/" "$A/"; echo "deployed to $A (removed $B)"

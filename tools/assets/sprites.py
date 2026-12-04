#!/usr/bin/env python3
"""Converts Sprite-shader materials (render.SetMaterial + render.DrawSprite) to the texture the engine layer draws.

usage: python3 -I tools/assets/sprites.py OUT_ASSETS_DIR MATERIAL... -- ROOT_DIR...
Writes OUT/gmod/materials/<material>.png from the material's $basetexture, the texture Source draws for a Sprite, and copies
the original <material>.vmt beside it for $spriterendermode / $ignorez (GateClientSystem.SpriteMaterial reads both by the material name). Roots are dirs holding materials/ (addon content,
then base content extracted from the VPKs with vpkget.py). Fails when a material or its texture is missing."""
import os, sys, shutil
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import srcmat

out = sys.argv[1]
sep = sys.argv.index("--")
mats, roots = sys.argv[2:sep], sys.argv[sep + 1:]

def find(rel):
    for r in roots:
        p = os.path.join(r, "materials", rel)
        if os.path.exists(p): return p
    return None

bad = 0
for m in mats:
    vmt = find(m + ".vmt")
    if not vmt: print(m, "no vmt"); bad += 1; continue
    shader, kv = srcmat.vmt_parse(open(vmt, encoding="latin-1").read())
    tex = kv.get("$basetexture")
    vtf = find(tex.replace("\\", "/") + ".vtf") if tex else None
    if not vtf: print(m, shader, "no $basetexture", tex); bad += 1; continue
    dst = os.path.join(out, "gmod", "materials", m + ".png")
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    srcmat.vtf_load(open(vtf, "rb").read()).save(dst)
    shutil.copyfile(vmt, dst[:-4] + ".vmt")
    print(m, shader, "->", tex, dst)
sys.exit(1 if bad else 0)

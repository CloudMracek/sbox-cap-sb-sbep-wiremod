#!/usr/bin/env python3
"""CAP textures the event horizon / DHD UI need (not in the generic converter): eh_closing frames, establish, smoke, glyph fonts.
Output sbox/Assets/cap (+ the Windows checkout), never committed (CAP is personal use only)."""
import sys, os, struct, shutil
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "assets"))
import srcmat
from PIL import Image
R = "sources/RafaelDeJongh_cap_resources/materials/"
OUT = ["sbox/Assets/cap", "/mnt/f/gmod-sbox/sbox/Assets/cap"]
def frame(path, f):
    d = bytearray(open(R + path, "rb").read())
    hsize, w, h, flags, frames = struct.unpack_from("<IHHIH", d, 12)
    fmt, = struct.unpack_from("<i", d, 52); mips = d[56]
    # reuse vtf_load by moving the wanted frame to frame 0 of the largest mip: patch via a copy of the data with one frame
    lfmt, lw, lh = struct.unpack_from("<iBB", d, 57)
    def size(f_, mw, mh):
        if f_ in (13, 20): return max(1,(mw+3)//4)*max(1,(mh+3)//4)*8
        if f_ in (14, 15): return max(1,(mw+3)//4)*max(1,(mh+3)//4)*16
        return mw*mh*{0:4,1:4,2:3,3:3,5:1,12:4,11:4,23:4,24:8}[f_]
    off = hsize + (size(lfmt, lw, lh) if lfmt != -1 and lw and lh else 0)
    for m in range(mips - 1, 0, -1): off += size(fmt, max(1,w>>m), max(1,h>>m)) * frames
    sz = size(fmt, w, h)
    nd = bytes(d[:off]) + bytes(d[off + f * sz: off + (f + 1) * sz])
    nd = bytearray(nd)
    # one frame, one mip in the patched copy
    struct.pack_into("<H", nd, 24, 1); nd[56] = 1
    # strip the mip chain: the loop skips mips-1 levels, with mips=1 nothing is skipped; the data after the header+lowres is the big mip only
    nd = bytes(nd[:hsize + (size(lfmt, lw, lh) if lfmt != -1 and lw and lh else 0)]) + bytes(d[off + f * sz: off + (f + 1) * sz])
    return srcmat.vtf_load(nd)
for o in OUT:
    if not os.path.isdir(os.path.dirname(o)): continue
    os.makedirs(o, exist_ok=True)
    for i in range(18): frame("zup/stargate/eh_closing.vtf", i).save(f"{o}/eh_closing_{i:02d}.png")
    for i in range(46):
        im = frame("sgorlin/horizon_new.vtf", i).resize((512, 512), Image.LANCZOS).convert("RGBA")
        m = Image.new("L", (512, 512), 0); px = m.load()
        for y in range(512):
            for x in range(512):
                r = (((x + .5) / 256 - 1) ** 2 + ((y + .5) / 256 - 1) ** 2) ** .5
                px[x, y] = int(max(0, min(1, (0.985 - r) / 0.03)) * 255)
        im.putalpha(m); im.save(f"{o}/horizon_{i:02d}.png")
    im = srcmat.vtf_load(open(R + "zup/stargate/eventhorizon_establish.vtf", "rb").read()).resize((256, 256)).convert("RGBA")
    m = Image.new("L", (256, 256), 0); px = m.load()
    for y in range(256):
        for x in range(256):
            r = (((x + .5) / 128 - 1) ** 2 + ((y + .5) / 128 - 1) ** 2) ** .5
            px[x, y] = int(max(0, min(1, (0.985 - r) / 0.03)) * 255)
    im.putalpha(m); im.save(f"{o}/establish_disc.png")
    for n, p in [("establish", "zup/stargate/eventhorizon_establish.vtf"), ("smoke_l", "particle/smoke01_l.vtf"), ("smoke_u", "particle/smoke01_l_u.vtf"), ("smoke_g", "particle/smoke01_g.vtf")]:
        srcmat.vtf_load(open(R + p, "rb").read()).save(f"{o}/{n}.png")
# The originals themselves for GmodSourceMaterial (sbox/Code): the VMTs and every texture they name, copied byte for byte
VMTS = ["zup/stargate/effect_02", "zup/stargate/eventhorizon_establish", "zup/stargate/eh_closing", "sgorlin/effect_02", "sgorlin/effect_shock",
        "sgu/effect_02", "sgu/effect_shock", "particle/smoke01_l", "particle/smoke01_l_u", "particle/smoke01_g"]
VTFS = ["sgorlin/horizon_new", "sgorlin/horizon_shock", "sgu/horizon_new", "sgu/horizon_shock", "zup/stargate/eventhorizon_establish",
        "zup/stargate/eh_closing", "particle/smoke01_l", "particle/smoke01_l_u", "particle/smoke01_g", "particle/splash_normal"]
for o in OUT:
    if not os.path.isdir(os.path.dirname(o)): continue
    for n, ext in [(v, ".vmt") for v in VMTS] + [(v, ".vtf") for v in VTFS]:
        dst = f"{o}/materials/{n}{ext}"
        if os.path.exists(dst) and os.path.getsize(dst) == os.path.getsize(R + n + ext): continue
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copyfile(R + n + ext, dst)
print("ok")

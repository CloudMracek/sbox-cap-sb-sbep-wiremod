"""Source 1 material helpers: VTF -> PNG (Pillow, DXT through an in-memory DDS), VMT keyvalues parser."""
import struct, io, re
from PIL import Image

def vtf_load(data):
    """-> PIL RGBA image of the largest mip, frame 0, face 0."""
    if data[:4] != b"VTF\0": raise ValueError("not a vtf")
    ver = struct.unpack_from("<2I", data, 4)
    hsize, w, h, flags, frames = struct.unpack_from("<IHHIH", data, 12)
    fmt, = struct.unpack_from("<i", data, 52)
    mips = data[56]
    lfmt, lw, lh = struct.unpack_from("<iBB", data, 57)
    faces = 6 if flags & 0x4000 else 1
    if faces == 6 and ver[1] < 5: faces = 7
    depth = struct.unpack_from("<H", data, 63)[0] if ver[1] >= 2 else 1
    depth = max(depth, 1)
    def size(f, mw, mh):
        if f in (13, 20): return max(1, (mw + 3) // 4) * max(1, (mh + 3) // 4) * 8
        if f in (14, 15): return max(1, (mw + 3) // 4) * max(1, (mh + 3) // 4) * 16
        bpp = {0:4,1:4,2:3,3:3,4:2,5:1,6:2,7:1,8:1,9:3,10:3,11:4,12:4,16:4,17:2,18:2,19:2,21:2,22:2,23:4,24:8,25:8,26:4}[f]
        return mw * mh * bpp
    off = hsize
    if lfmt != -1 and lw and lh: off += size(lfmt, lw, lh)
    sizes = []
    for m in range(mips):
        mw, mh = max(1, w >> m), max(1, h >> m)
        sizes.append((mw, mh, size(fmt, mw, mh)))
    for m in range(mips - 1, 0, -1):
        off += sizes[m][2] * frames * faces * depth
    mw, mh, sz = sizes[0]
    raw = data[off:off + sz]
    if len(raw) < sz: raise ValueError("vtf truncated")
    if fmt in (13, 14, 15, 20):
        cc = b"DXT1" if fmt in (13, 20) else (b"DXT3" if fmt == 14 else b"DXT5")
        hdr = b"DDS " + struct.pack("<7I", 124, 0x81007, mh, mw, sz, 0, 0) + b"\0" * 44 \
            + struct.pack("<2I4s5I", 32, 4, cc, 0, 0, 0, 0, 0) + struct.pack("<5I", 0x1000, 0, 0, 0, 0)
        return Image.open(io.BytesIO(hdr + raw)).convert("RGBA")
    modes = {0:("RGBA","RGBA"),1:("RGBA","ABGR"),2:("RGB","RGB"),3:("RGB","BGR"),11:("RGBA","ARGB"),12:("RGBA","BGRA"),16:("RGBA","BGRX")}
    if fmt in modes:
        m, raw_mode = modes[fmt]
        return Image.frombuffer(m, (mw, mh), raw, "raw", raw_mode, 0, 1).convert("RGBA")
    if fmt == 5: return Image.frombuffer("L", (mw, mh), raw, "raw", "L", 0, 1).convert("RGBA")
    if fmt == 8: return Image.merge("RGBA", [Image.new("L", (mw, mh), 255)] * 3 + [Image.frombuffer("L", (mw, mh), raw, "raw", "L", 0, 1)])
    if fmt == 6:
        return Image.frombuffer("LA", (mw, mh), raw, "raw", "LA", 0, 1).convert("RGBA")
    if fmt in (4, 17, 19):
        px = struct.unpack("<%dH" % (mw * mh), raw)
        im = Image.new("RGBA", (mw, mh))
        if fmt == 4: im.putdata([(((p>>11)&31)*255//31, ((p>>5)&63)*255//63, (p&31)*255//31, 255) for p in px])
        elif fmt == 17: im.putdata([((p&31)*255//31, ((p>>5)&63)*255//63, ((p>>11)&31)*255//31, 255) for p in px])
        else: im.putdata([(((p>>8)&15)*17, ((p>>4)&15)*17, (p&15)*17, ((p>>12)&15)*17) for p in px])
        return im
    if fmt == 22:
        r, g = Image.frombuffer("LA", (mw, mh), raw, "raw", "LA", 0, 1).split()
        return Image.merge("RGBA", [r, g, Image.new("L", (mw, mh), 255), Image.new("L", (mw, mh), 255)])
    if fmt in (23, 26): return Image.frombuffer("RGBA", (mw, mh), raw, "raw", "RGBA", 0, 1)
    raise ValueError("unsupported vtf format %d" % fmt)

_tok = re.compile(r'"((?:[^"\\]|\\.)*)"|([{}])|([^\s{}"]+)')
def vmt_parse(text):
    """-> (shader, dict lowercased key -> str | dict). Handles // comments and nested blocks."""
    text = re.sub(r"//[^\n]*", "", text)
    toks = [(m.group(1) if m.group(1) is not None else (m.group(2) or m.group(3)), m.group(1) is not None) for m in _tok.finditer(text)]
    pos = 0
    def block():
        nonlocal pos
        d = {}
        while pos < len(toks):
            t, q = toks[pos]
            if t == "}" and not q: pos += 1; return d
            pos += 1
            if pos >= len(toks): break
            v, vq = toks[pos]
            if v == "{" and not vq:
                pos += 1; d[t.lower()] = block()
            else:
                pos += 1; d[t.lower()] = v
        return d
    if not toks: return "", {}
    shader = toks[0][0].lower(); pos = 1
    if pos < len(toks) and toks[pos][0] == "{": pos += 1
    return shader, block()

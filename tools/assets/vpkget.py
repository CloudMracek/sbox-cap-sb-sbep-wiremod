#!/usr/bin/env python3
"""Extract files from a Valve VPK (v1/v2) by path prefix.

usage: python3 -I tools/assets/vpkget.py <x_dir.vpk> <out dir> <prefix> [<prefix> ...]
Every file whose path starts with a prefix (e.g. materials/icon16/) is written to <out dir>/<path>.
Used for the GMod base content the addons reference (materials/icon16/*.png of Derma).
"""
import os
import struct
import sys


def read_cstr(f):
    b = bytearray()
    while True:
        c = f.read(1)
        if not c or c == b"\0":
            return b.decode("utf-8", "replace")
        b += c


def entries(path):
    with open(path, "rb") as f:
        sig, ver, tree = struct.unpack("<III", f.read(12))
        if sig != 0x55AA1234:
            raise SystemExit("not a vpk: " + path)
        if ver == 2:
            f.read(16)
        header = f.tell()
        while True:
            ext = read_cstr(f)
            if not ext:
                break
            while True:
                d = read_cstr(f)
                if not d:
                    break
                while True:
                    name = read_cstr(f)
                    if not name:
                        break
                    crc, pre, arc, off, ln, term = struct.unpack("<IHHIIH", f.read(18))
                    preload = f.read(pre)
                    full = ((d + "/") if d.strip() else "") + name + "." + ext
                    yield full, arc, off, ln, preload
        yield None, header + tree, 0, 0, b""


def main():
    vpk, out, prefixes = sys.argv[1], sys.argv[2], [p.lower() for p in sys.argv[3:]]
    base = vpk[: -len("_dir.vpk")]
    items = list(entries(vpk))
    data_start = items[-1][1]
    n = 0
    for full, arc, off, ln, preload in items[:-1]:
        if not any(full.lower().startswith(p) for p in prefixes):
            continue
        if arc == 0x7FFF:
            src, pos = vpk, data_start + off
        else:
            src, pos = "%s_%03d.vpk" % (base, arc), off
        with open(src, "rb") as f:
            f.seek(pos)
            body = f.read(ln)
        dst = os.path.join(out, full)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        with open(dst, "wb") as w:
            w.write(preload + body)
        n += 1
    print("%d files" % n)


if __name__ == "__main__":
    main()

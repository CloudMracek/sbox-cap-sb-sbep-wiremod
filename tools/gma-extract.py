#!/usr/bin/env python3
"""Extract a Garry's Mod .gma archive: gma-extract.py <file.gma> <outdir>"""
import struct, sys, os

def extract(path, out):
    with open(path, 'rb') as f:
        d = f.read()
    assert d[:4] == b'GMAD', 'not a gma'
    p = 4 + 1 + 8 + 8  # magic, version, steamid, timestamp
    if d[4] > 1:
        while d[p]: p = d.index(b'\0', p) + 1  # required content list
    p += 1
    def cstr():
        nonlocal p
        e = d.index(b'\0', p); s = d[p:e].decode('utf8', 'replace'); p = e + 1; return s
    name = cstr(); desc = cstr(); author = cstr(); p += 4
    files = []
    while True:
        idx = struct.unpack_from('<I', d, p)[0]; p += 4
        if idx == 0: break
        n = cstr(); size = struct.unpack_from('<q', d, p)[0]; p += 8 + 4
        files.append((n, size))
    base = p
    for n, size in files:
        dst = os.path.join(out, n)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        with open(dst, 'wb') as o: o.write(d[base:base + size])
        base += size
    print(f'{name}: {len(files)} files -> {out}')

extract(sys.argv[1], sys.argv[2])

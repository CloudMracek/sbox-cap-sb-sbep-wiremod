import struct, sys, io, zipfile
sys.path.insert(0, sys.argv[1]); import gmaindex
p = sys.argv[2]
with open(p, "rb") as f:
    assert f.read(4) == b"GMAD"; ver = f.read(1)[0]; f.read(16)
    if ver > 1:
        while gmaindex.cstr(f): pass
    for _ in range(3): gmaindex.cstr(f)
    f.read(4); files = []
    while True:
        n = struct.unpack("<I", f.read(4))[0]
        if n == 0: break
        fn = gmaindex.cstr(f); size, crc = struct.unpack("<qI", f.read(12)); files.append((fn, size))
    base = f.tell()
    assert len(files) == 1
    f.seek(base); hdr = f.read(8 + 64 * 16)
    ident, version = struct.unpack("<4si", hdr[:8]); print(ident, version)
    lumps = [struct.unpack("<iii4s", hdr[8 + 16 * i: 24 + 16 * i]) for i in range(64)]
    ofs, ln = lumps[40][0], lumps[40][1]; print("pak lump", ofs, ln)
    f.seek(base + ofs); data = f.read(ln)
    # entity lump too
    eofs, eln = lumps[0][0], lumps[0][1]; f.seek(base + eofs); ents = f.read(eln)
    open(sys.argv[3] + "/entities.txt", "wb").write(ents)
    # texdata string table: lump 43 (TEXDATA_STRING_DATA)
    so, sl = lumps[43][0], lumps[43][1]; f.seek(base + so); strs = f.read(sl)
    open(sys.argv[3] + "/texstrings.txt", "w").write("\n".join(sorted(set(s.decode("latin1").lower() for s in strs.split(b"\0") if s))) + "\n")
    # static props: game lump 35, sprp dict
    go, gl = lumps[35][0], lumps[35][1]; f.seek(base + go); g = f.read(gl)
    n = struct.unpack("<i", g[:4])[0]
    for i in range(n):
        gid, flags, gver, gofs, glen = struct.unpack("<4sHHii", g[4 + 16 * i: 20 + 16 * i])
        if gid == b"prps":
            f.seek(base + gofs if gofs > ln * 0 else gofs); d = f.read(glen)
            k = struct.unpack("<i", d[:4])[0]
            names = [d[4 + 128 * j: 4 + 128 * (j + 1)].split(b"\0")[0].decode().lower() for j in range(k)]
            open(sys.argv[3] + "/staticprop-dict.txt", "w").write("\n".join(names) + "\n"); print("static prop dict", k, "gamelump ver", gver)
z = zipfile.ZipFile(io.BytesIO(data))
open(sys.argv[3] + "/pak-list.txt", "w").write("\n".join(sorted(i.filename.lower() for i in z.infolist())) + "\n")
print("pak files", len(z.infolist()))

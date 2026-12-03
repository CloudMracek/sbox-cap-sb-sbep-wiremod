import lzma, os, sys, struct, io
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import gmaindex
out = open(sys.argv[1], "w"); ok = bad = 0
for dp, _, fs in os.walk(sys.argv[2]):
    for fn in fs:
        if not fn.endswith(".bin"): continue
        p = os.path.join(dp, fn)
        try:
            d = lzma.LZMADecompressor(format=lzma.FORMAT_ALONE)
            buf = b""
            with open(p, "rb") as f:
                while len(buf) < 4 << 20:
                    chunk = f.read(1 << 20)
                    if not chunk: break
                    buf += d.decompress(chunk, max_length=(4 << 20) - len(buf))
            tmp = io.BytesIO(buf)
            assert tmp.read(4) == b"GMAD"; ver = tmp.read(1)[0]; tmp.read(16)
            if ver > 1:
                while gmaindex.cstr(tmp): pass
            name = gmaindex.cstr(tmp); gmaindex.cstr(tmp); gmaindex.cstr(tmp); tmp.read(4)
            while True:
                n = struct.unpack("<I", tmp.read(4))[0]
                if n == 0: break
                x = gmaindex.cstr(tmp); tmp.read(12); out.write(f"{x.lower()}\t{name}\t{p}\n")
            ok += 1
        except Exception as e:
            bad += 1; print("fail", p, e)
print("ok", ok, "bad", bad)

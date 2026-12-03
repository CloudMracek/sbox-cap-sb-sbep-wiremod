import os, struct, sys
def cstr(f):
    b = bytearray()
    while True:
        c = f.read(1)
        if not c or c == b"\0": return b.decode("utf-8", "replace")
        b += c
def gma(path):
    with open(path, "rb") as f:
        if f.read(4) != b"GMAD": return None
        ver = f.read(1)[0]; f.read(16)
        if ver > 1:
            while cstr(f): pass
        name = cstr(f); cstr(f); cstr(f); f.read(4)
        out = []
        while True:
            n = struct.unpack("<I", f.read(4))[0]
            if n == 0: break
            fn = cstr(f); f.read(12); out.append(fn.lower())
        return name, out
if __name__ == "__main__":
    out = open(sys.argv[1], "w"); bad = 0
    for root in sys.argv[2:]:
        for dp, _, fs in os.walk(root):
            for fn in fs:
                p = os.path.join(dp, fn)
                try: r = gma(p)
                except Exception: r = None
                if r is None: bad += 1; continue
                for x in r[1]: out.write(f"{x}\t{r[0]}\t{p}\n")
    print("not gma:", bad)
    
import sys, struct
sys.path.insert(0, sys.argv[1])
import vpkget
out = open(sys.argv[2], "w")
for v in sys.argv[3:]:
    n = 0
    for e in vpkget.entries(v):
        p = e[0]
        if p is None: continue
        out.write(f"{str(p).lower()}\t{v}\n"); n += 1
    print(v, n)

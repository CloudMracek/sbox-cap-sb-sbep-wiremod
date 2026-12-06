# usage: python3 -I fuzz_mut.py <outdir> <count> <seed> <corpus list>  -> mutated copies of real E2 files (token deletes, swaps, duplicates, truncation)
import os, random, re, sys
out, count, seed, lst = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
rnd = random.Random(seed)
files = [open(l.strip(), "rb").read().decode("latin1") for l in open(lst) if l.strip()]
pieces = re.compile(r"\s+|[A-Za-z_][A-Za-z0-9_]*|\d+\.?\d*|\"(?:[^\"\\]|\\.)*\"|.", re.S)
junk = ["(", ")", "{", "}", "[", "]", ",", ":", ";", "?", "=", "+=", "++", "->", "$", "~", "!", "function", "return", "if", "else", "local", "switch", "case", "default", "foreach", "try", "catch", "event", "const", "#", "@inputs X", "\"", "X", "number", "..."]
os.makedirs(out, exist_ok=True)
paths = []
for i in range(count):
    src = rnd.choice(files)
    toks = pieces.findall(src)
    if len(toks) > 400:
        s = rnd.randrange(0, len(toks) - 300); toks = toks[s:s + rnd.randint(30, 300)]
    for _ in range(rnd.randint(1, 4)):
        if not toks: break
        k = rnd.randrange(len(toks)); op = rnd.randrange(5)
        if op == 0: del toks[k]
        elif op == 1: toks.insert(k, rnd.choice(junk))
        elif op == 2: toks[k] = rnd.choice(junk)
        elif op == 3: j = rnd.randrange(len(toks)); toks[k], toks[j] = toks[j], toks[k]
        else: toks = toks[:k + 1]
    code = "".join(toks)
    p = os.path.join(out, "%05d.txt" % i)
    open(p, "wb").write(code.encode("latin1")); paths.append(p)
open(os.path.join(out, "list.txt"), "w").write("\n".join(paths) + "\n")

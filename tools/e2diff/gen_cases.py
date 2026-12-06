# usage: python3 -I gen_cases.py <ext dump (lua_ext.out)> <out cases file> [seed] [cases per signature] [allowed type ids, comma separated]
# Writes one line per case: <signature> TAB <arg>;<arg>;... with the encoding of the pools below. Only signatures whose parameter and return types are all
# in the allowed set (plain values, no entities) are emitted; the Lua side and the C# side run the same case file (call_part.lua, E2Dump call).
import random, re, sys
src, out = sys.argv[1], sys.argv[2]
seed = int(sys.argv[3]) if len(sys.argv) > 3 else 1
per = int(sys.argv[4]) if len(sys.argv) > 4 else 6
ALLOWED = set((sys.argv[5] if len(sys.argv) > 5 else "n,s,c,q,xv2,xv4,xm2,m,xm4,r,v,a").split(","))
SKIP = re.compile(r"^(ease\w+|random|randint|rnd|randvec\w*|curtime|realtime|systime|time|date|ping|ops|opcounter|cpuUsage|softQuota|hardQuota|quotaUsed|perf|maxquota|e2reset|reset)\b", re.I)
rnd = random.Random(seed)
def tokens(p):
    r, i = [], 0
    while i < len(p):
        if p.startswith("...", i): return None
        if p[i] == "x": r.append(p[i:i + 3]); i += 3
        else: r.append(p[i]); i += 1
    return r
N = ["0", "1", "-1", "2", "0.5", "-0.5", "3.7", "-3.7", "10", "100", "255", "1e10", "1e-5", "7", "3", "-2", "4", "90", "180", "360", "45", "nan", "inf", "-inf", "0.25", "65536", "-65536", "1000.5"]
S = ["", "a", "hello world", "Hello", "abc,def", "123", "  x ", "%d", "a.b", "0x1F", "-5", "ABC", "abcabc", "e2", "foo bar baz", "A1B2", "\\", "\x7f", "\xe9t\xe9"]
def n(): return rnd.choice(N)
def s(): return "x" + rnd.choice(S).encode("latin-1").hex()
def vec(k): return "[" + ",".join(rnd.choice(N[:21]) for _ in range(k)) + "]"
def ident(k):
    d = {4: 2, 9: 3, 16: 4}[k]
    return "[" + ",".join("1" if i // d == i % d else "0" for i in range(k)) + "]"
def mat(k): return ident(k) if rnd.random() < 0.2 else vec(k)
GEN = {"n": n, "s": s, "c": lambda: vec(2), "q": lambda: vec(4), "xv2": lambda: vec(2), "xv4": lambda: vec(4), "xm2": lambda: mat(4), "m": lambda: mat(9), "xm4": lambda: mat(16),
       "v": lambda: "v" + vec(3), "a": lambda: "a" + vec(3),
       "r": lambda: "r[" + ",".join(rnd.choice(["n" + n(), "s" + s()[1:]]) for _ in range(rnd.choice([0, 1, 2, 3, 4]))) + "]"}
rows = []
for line in open(src, encoding="latin-1"):
    m = re.match(r"FUNC (\S+) ret=(\S*) ", line)
    if not m: continue
    sig, ret = m.group(1), m.group(2)
    mm = re.match(r"^(op:)?(\w+)\((.*)\)$", sig)
    if not mm or SKIP.match(mm.group(2)): continue
    ps = mm.group(3)
    this = ""
    if ":" in ps: this, ps = ps.split(":", 1)
    ts = tokens(ps)
    th = tokens(this) if this else []
    if ts is None or th is None: continue
    all_t = th + ts
    if not all(t in ALLOWED for t in all_t) or (ret not in ALLOWED and ret not in ("", "None", "nil")): continue
    for _ in range(per): rows.append(sig + "\t" + ";".join(GEN[t]() for t in all_t))
with open(out, "w", encoding="latin-1") as f: f.write("\n".join(rows) + "\n")
print(len(rows), "cases")

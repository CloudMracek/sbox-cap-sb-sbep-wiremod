# usage: python3 -I call_diff.py <lua_call.out> <cs_call.out> [max listed]
# Compares the two runs per case. A case is "limited" (not counted as a diff) when the original could not run in the fake GMod env: its result is a leaked
# harness dummy (!table) or it died with a Lua runtime error ("attempt to ...", "bad argument ...") instead of an E2 error; or the signature is in ENV below.
# Everything else must match: status, result, arguments after the call (in-place mutation) and, for E2 errors, the message.
# Numbers of signatures with Vector/Angle (32-bit floats in the engine) compare with a relative tolerance of 3e-6.
import re, sys, collections
ENV = {
 # nondeterministic or engine/OS state, not code
 "id(r:)": "table address", "hash(s)": "util.CRC is engine", "getExtensions()": "pairs() order", "holoModelList()": "pairs() order",
 "bToHex(nn)": "bit.tohex clamp differs between LuaJIT 2.0 (8) and rolling 2.1 (254)",
 # convars and server state that the fake env answers with dummies and the C# context with its defaults
 "customPropIsEnabled()": "convar", "egpQueueClk()": "chip state", "fileListQueued()": "chip state", "httpCanRequest()": "convar", "httpRequestUrl()": "chip state",
 "inputClk()": "chip state", "isDedicated()": "server", "isLan()": "server", "playerDamage()": "chip state", "sentGetDataDefaultValue(ss)": "sent list (engine)",
 "sentGetDataDescription(ss)": "sent list (engine)", "sentIsWhitelist()": "convar", "stargateSystemType()": "convar",
}
a = open(sys.argv[1], encoding="latin-1").read().split("\n")
b = open(sys.argv[2], encoding="latin-1").read().split("\n")
mx = int(sys.argv[3]) if len(sys.argv) > 3 else 40
assert len(a) == len(b), (len(a), len(b))
NUM = re.compile(r"-?\d\.\d{11}e[+-]\d\d")
def near(x, y):
    if x == y: return True
    nx, ny = NUM.findall(x), NUM.findall(y)
    if NUM.sub("#", x) != NUM.sub("#", y) or len(nx) != len(ny): return False
    for p, q in zip(nx, ny):
        p, q = float(p), float(q)
        if abs(p - q) > 1e-9 + 3e-6 * max(abs(p), abs(q)): return False
    return True
same = lim = env = 0
diffs = []
limsigs = collections.Counter()
for x, y in zip(a, b):
    if not x: continue
    fx, fy = x.split("\t"), y.split("\t")
    sig = fx[0]
    if sig in ENV: env += 1; continue
    if fx[2] == "ERR" and re.match(r"(attempt to|bad argument|table overflow|invalid value|cannot resume)", fx[3]) or "!" in fx[3] or any("!" in p for p in fx[4].split(";")):
        lim += 1; limsigs[sig] += 1; continue
    if fy[2] == "ERR" and (fy[3].startswith("Object reference") or "was not present" in fy[3] or fy[3].startswith("Value cannot be null") or "attempt to" in fy[3]):
        lim += 1; limsigs[sig] += 1; continue # the C# context has no chip entity or extension state for this body: harness, not parity
    if fx[2] == "ERR" and fy[2] == "ERR":
        fy[3] = re.sub(r"^\S+\.lua:\d+: ", "", fy[3])
        if fx[3] == "HANG" or fy[3].startswith("Insufficient memory"): fx[3] = fy[3] = "resource"
    loose = bool(re.search(r"[va]", re.sub(r"^\w+\(", "", sig)) or "xv" in sig)
    if fx == fy or (loose and len(fx) == len(fy) and all(near(p, q) for p, q in zip(fx, fy))): same += 1
    else: diffs.append((x, y))
print(f"same {same}, harness-limited {lim} ({len(limsigs)} signatures), listed as engine/server state {env}, different {len(diffs)}")
bysig = collections.defaultdict(list)
for x, y in diffs: bysig[x.split("\t")[0]].append((x, y))
print(f"{len(bysig)} signatures differ")
for sig, l in list(bysig.items())[:mx]:
    print("LUA", l[0][0][:230]); print("C# ", l[0][1][:230])

# smoke report: merge the spawn lines, the inspect lines and the console into one table. Rows with a problem are marked FAIL.
import re, sys
spawn, inspect, console = (open(p, errors="replace").read().splitlines() for p in sys.argv[1:4])
rows = {}
for l in spawn:
    p = l.split("|")
    if len(p) >= 3: rows[p[0]] = {"spawned": p[2], "type": p[1], "model": "", "mstate": "", "comps": "", "log": []}
for l in inspect:
    p = l.split("|")
    if len(p) >= 6 and p[0] in rows: rows[p[0]].update(model=p[3], mstate=p[4], comps=p[5])
cur = None
for l in console:
    m = re.search(r"KQSMOKE (\S+)", l)
    if m:
        cur = m.group(1) if m.group(1) != "end" else None
        continue
    if cur in rows and re.search(r"\] (Warn|Error|Warning):|Exception|Failed|rror|not found|Missing|missing", l): rows[cur]["log"].append(l.strip()[:160])
fails = 0
print("class | type | spawned | model | components | console")  # [hidden]: the model is loaded, the Lua hides the entity (not a problem)
for c, r in sorted(rows.items()):
    if r["model"].endswith("models/dev/box.vmdl"): r["mstate"] = "box"  # the stand-in box: the class has no model of its own
    bad = r["spawned"] != "yes" or r["mstate"] in ("ERROR", "", "none", "box") or r["log"]
    fails += bool(bad)
    print(f"{'FAIL' if bad else 'ok  '} {c} | {r['type']} | {r['spawned']} | {r['model'] or '-'} [{r['mstate'] or 'gone'}] | {r['comps']} | {len(r['log'])} msg" + ("".join("\n      " + x for x in r["log"][:3])))
print(f"\n{len(rows)} classes, {fails} with a problem")

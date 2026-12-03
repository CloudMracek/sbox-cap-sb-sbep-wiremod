#!/usr/bin/env python3
"""Port status image: writes docs/progress.svg. Measured counts only, no percent-complete figure.

Usage: python3 -I tools/progress-image.py --tests N [--date YYYY-MM-DD]
  N is the passed count of the last `dotnet test` run in src/Wire.Tests.

Shows: not play-tested, the test count, the smoke FAIL buckets of docs/smoke-classified.md, and per addon the
Lua files and lines in three classes as the docs record them:
  marked 1:1       CAP: ledger "whole" (a name check, not a body comparison); others: parity doc status "translated"
  partial          CAP: ledger partial + uncited; others: written by reading or partly translated
  missing          nothing yet
Files marked n/a (empty or comment only) are left out. The "Known missing" list at the bottom is kept by hand.

Inputs:
  CAP        docs/cap-line-ledger.md   summary table: whole = 1:1; partial + uncited = by reading; missing
  Spacebuild docs/spacebuild-parity.md per-file table, status "translated ..."
  SBEP       docs/sbep-parity.md       per-file table, status "translated ..."
  Wiremod    docs/wiremod-parity.md    per-file table, status "translated ..."
"""
import datetime, glob, os, re, sys
from xml.sax.saxutils import escape

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def cells(line):
    return [c.strip() for c in line.strip().strip("|").split("|")]


def parity_table(path):
    """Per-file table with header 'Lua file | lines | ... | status'. Returns ([1:1], [by reading], [missing]) as (files, lines) pairs."""
    done = [0, 0]
    read = [0, 0]
    miss = [0, 0]
    header = None
    for line in open(path, encoding="utf-8"):
        if not line.startswith("|"):
            continue
        c = cells(line)
        if c[0] == "Lua file":
            header = len(c)
            continue
        if header is None or set(c[0]) <= set("-:") or len(c) != header:
            continue
        lines = int(c[1].replace(",", ""))
        status = c[-1].lower()
        if status.startswith("n/a"):
            continue
        if status.startswith("translated"):
            k = done
        elif status.startswith(("by-reading", "written-by-reading", "partial")):
            k = read
        elif status.startswith("missing"):
            k = miss
        else:
            raise SystemExit(f"{path}: unknown status {c[-1]!r}")
        k[0] += 1
        k[1] += lines
    return done, read, miss


def cap_ledger(path):
    rows = {}
    for line in open(path, encoding="utf-8"):
        c = cells(line) if line.startswith("|") else []
        if len(c) == 3 and c[0] in ("whole", "partial", "uncited", "missing", "engine"):
            rows[c[0]] = (int(c[1]), int(c[2]))
    # "engine" files are intentionally engine side: not part of the denominator
    read = [rows["partial"][i] + rows["uncited"][i] for i in (0, 1)]
    return list(rows["whole"]), read, list(rows["missing"])


def smoke_counts(path):
    """Bucket table of docs/smoke-classified.md: {'a': total, 'b': ..., 'c': ..., 'all': ...}."""
    out = {}
    for line in open(path, encoding="utf-8"):
        c = cells(line) if line.startswith("|") else []
        if len(c) == 6 and c[0] in ("a", "b", "c", "all"):
            out[c[0]] = int(c[5])
    if set(out) != {"a", "b", "c", "all"}:
        raise SystemExit(f"{path}: bucket table not found")
    return out


def main():
    date = datetime.date.today().isoformat()
    if "--date" in sys.argv:
        date = sys.argv[sys.argv.index("--date") + 1]
    if "--tests" not in sys.argv:
        raise SystemExit("usage: progress-image.py --tests N [--date YYYY-MM-DD]  (N = passed count of the last dotnet test run)")
    tests = int(sys.argv[sys.argv.index("--tests") + 1])
    d = lambda n: os.path.join(ROOT, "docs", n)
    addons = [
        ("CAP", cap_ledger(d("cap-line-ledger.md")), "docs/cap-line-ledger.md: name check (file cited, every function name present), not a body comparison"),
        ("Spacebuild", parity_table(d("spacebuild-parity.md")), "docs/spacebuild-parity.md status column, audited by script in docs/audit-spacebuild-sbep.md"),
        ("SBEP", parity_table(d("sbep-parity.md")), "docs/sbep-parity.md status column, audited by script in docs/audit-spacebuild-sbep.md"),
        ("Wiremod", parity_table(d("wiremod-parity.md")), "docs/wiremod-parity.md status column"),
    ]
    smoke = smoke_counts(d("smoke-classified.md"))

    W, H = 800, 770
    x0, bw = 40, 720
    out = []
    a = out.append
    a(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" role="img" aria-labelledby="t">')
    a('<title id="t">Port status: measured counts, not play-tested</title>')
    a('<style>text{font-family:-apple-system,"Segoe UI",Helvetica,Arial,sans-serif;fill:#e6edf3}'
      '.m{fill:#8b949e}.s{font-size:13px}.n{font-size:15px;font-weight:600}.w{fill:#f0883e}</style>')
    a(f'<rect width="{W}" height="{H}" rx="14" fill="#0d1117"/>')
    a(f'<text x="{x0}" y="50" class="n" style="font-size:20px">GMod to S&amp;box: port status, measured counts only</text>')
    a(f'<text x="{x0}" y="76" class="n w">Not play-tested. No behaviour has been verified in an S&amp;box play session.</text>')
    a(f'<text x="{x0}" y="98" class="s m">Unit tests: {tests:,} passing (dotnet test, src/Wire.Tests). They test the C# against the Lua as read, not the game.</text>')
    a(f'<text x="{x0}" y="118" class="s m">Editor spawn smoke (docs/smoke-classified.md): {smoke["all"]} FAIL rows = {smoke["a"]} by design (Lua sets no model or hides it),</text>')
    a(f'<text x="{x0}" y="136" class="s m">{smoke["b"]} models missing or not deployed, {smoke["c"]} port bugs. Smoke checks spawn, model and console, not behaviour.</text>')

    def bar(y, h, done, read, total):
        a(f'<rect x="{x0}" y="{y}" width="{bw}" height="{h}" rx="{h/2}" fill="#30363d"/>')
        wd = bw * done[1] / total[1]
        wr = bw * (done[1] + read[1]) / total[1]
        a(f'<clipPath id="c{y}"><rect x="{x0}" y="{y}" width="{bw}" height="{h}" rx="{h/2}"/></clipPath>')
        a(f'<g clip-path="url(#c{y})">')
        a(f'<rect x="{x0}" y="{y}" width="{wr:.1f}" height="{h}" fill="{LIGHT}"/>')
        a(f'<rect x="{x0}" y="{y}" width="{wd:.1f}" height="{h}" fill="{SOLID}"/>')
        a('</g>')

    SOLID, LIGHT = "#3fb950", "#2d6a3e"
    a(f'<text x="{x0}" y="172" class="s m">Lua lines of each addon by status (files in brackets). The status is a document claim with the source named below each bar.</text>')
    y = 205
    for name, (done, read, miss), src in addons:
        total = [done[i] + read[i] + miss[i] for i in (0, 1)]
        a(f'<text x="{x0}" y="{y}" class="n">{name}</text>')
        a(f'<text x="{x0+bw}" y="{y}" class="s m" text-anchor="end">{total[1]:,} Lua lines, {total[0]:,} files</text>')
        bar(y + 10, 12, done, read, total)
        a(f'<text x="{x0}" y="{y+42}" class="s">marked 1:1 {done[1]:,} ({done[0]:,})<tspan class="m" dx="10">partial / by reading {read[1]:,} ({read[0]:,})</tspan><tspan class="m" dx="10">missing {miss[1]:,} ({miss[0]:,})</tspan></text>')
        a(f'<text x="{x0}" y="{y+60}" class="s m">{escape(src)}</text>')
        y += 90
    ly = y + 4
    a(f'<rect x="{x0}" y="{ly-10}" width="12" height="12" rx="2" fill="{SOLID}"/>')
    a(f'<text x="{x0+18}" y="{ly}" class="s m">marked 1:1</text>')
    a(f'<rect x="{x0+130}" y="{ly-10}" width="12" height="12" rx="2" fill="{LIGHT}"/>')
    a(f'<text x="{x0+148}" y="{ly}" class="s m">partial, uncited or written by reading</text>')
    a(f'<rect x="{x0+430}" y="{ly-10}" width="12" height="12" rx="2" fill="#30363d"/>')
    a(f'<text x="{x0+448}" y="{ly}" class="s m">missing</text>')
    gy = ly + 34
    a(f'<text x="{x0}" y="{gy}" class="n">Known missing</text>')
    for i, t in enumerate(MISSING):
        a(f'<text x="{x0}" y="{gy+22+18*i}" class="s m">- {escape(t)}</text>')
    a(f'<text x="{x0}" y="{H-18}" class="s m">Generated {escape(date)} by tools/progress-image.py. Details in README.md and docs/.</text>')
    a("</svg>")
    path = os.path.join(ROOT, "docs", "progress.svg")
    open(path, "w", encoding="utf-8").write("\n".join(out) + "\n")

    print(f"tests {tests} smoke FAIL {smoke}")
    for name, (done, read, miss), _ in addons:
        total = [done[i] + read[i] + miss[i] for i in (0, 1)]
        print(f"{name:<11}marked 1:1 {done[1]}/{done[0]}  partial/by reading {read[1]}/{read[0]}  missing {miss[1]}/{miss[0]}  total {total[1]}/{total[0]}")


# Gaps known from the docs; each line names where it is recorded. Edit by hand when one closes.
MISSING = [
    "CAP content-pack models (madman07, zup, micropro, markjaw): 10 paths, not on disk (tools/smoke/cap-missing-models.txt)",
    "Ring platform up/down animation sequences: rings are static models (docs/cap-stargate-parity.md)",
    "45 CAP classes run only as simplified data shells, no translated Lua entity (src/Wire.Core/Entities/Cap/CapEntities.cs)",
    "sg_vehicle_daedalus: Box3D assert det >= 0 on the converted physics hull (docs/smoke-classified.md)",
    "Converted HL2/GMod models in AssetManifest but not deployed to the content addon (docs/smoke-classified.md, bucket b)",
]


main()

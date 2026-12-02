#!/usr/bin/env python3
"""Translation progress image: writes docs/progress.svg.

Usage: python3 -I tools/progress-image.py [--date YYYY-MM-DD]

Metric: Lua files and Lua lines of the original addons that are translated 1:1 into C#.
Only whole translations count. By-reading ports, partial, uncited and missing files do
not. Files marked n/a (empty or comment only) are left out of the denominator.

Inputs:
  CAP        docs/cap-line-ledger.md   summary table, row "whole"
  Spacebuild docs/spacebuild-parity.md per-file table, status "translated ..."
  SBEP       docs/sbep-parity.md       per-file table, status "translated ..."
  Wiremod    docs/wiremod-parity.md    per-file table, status "translated ..."
  parity/*.csv                         item matrix, shown as a footnote only
"""
import csv, datetime, glob, os, re, sys
from xml.sax.saxutils import escape

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def cells(line):
    return [c.strip() for c in line.strip().strip("|").split("|")]


def parity_table(path):
    """Per-file table with header 'Lua file | lines | ... | status'. Returns (done, total) as (files, lines) pairs."""
    done = [0, 0]
    total = [0, 0]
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
        total[0] += 1
        total[1] += lines
        if status.startswith("translated"):
            done[0] += 1
            done[1] += lines
    return done, total


def cap_ledger(path):
    rows = {}
    for line in open(path, encoding="utf-8"):
        c = cells(line) if line.startswith("|") else []
        if len(c) == 3 and c[0] in ("whole", "partial", "uncited", "missing", "engine"):
            rows[c[0]] = (int(c[1]), int(c[2]))
    total = [sum(v[0] for v in rows.values()), sum(v[1] for v in rows.values())]
    # "engine" files are intentionally engine side: not part of the denominator
    total[0] -= rows["engine"][0]
    total[1] -= rows["engine"][1]
    return list(rows["whole"]), total


def matrix(addon_files):
    done = total = 0
    for f in addon_files:
        for r in csv.DictReader(open(f, encoding="utf-8")):
            total += 1
            done += r["status"] in ("tested", "verified")
    return done, total


def main():
    date = datetime.date.today().isoformat()
    if "--date" in sys.argv:
        date = sys.argv[sys.argv.index("--date") + 1]
    d = lambda n: os.path.join(ROOT, "docs", n)
    addons = [
        ("CAP", cap_ledger(d("cap-line-ledger.md")), ["cap"]),
        ("Spacebuild", parity_table(d("spacebuild-parity.md")), ["spacebuild"]),
        ("SBEP", parity_table(d("sbep-parity.md")), ["sbep"]),
        ("Wiremod", parity_table(d("wiremod-parity.md")), ["wire"]),
    ]
    all_done = [sum(a[1][0][i] for a in addons) for i in (0, 1)]
    all_total = [sum(a[1][1][i] for a in addons) for i in (0, 1)]
    pct = lambda done, total: 100.0 * done / total if total else 0.0

    W, H = 800, 520
    x0, bw = 40, 720
    out = []
    a = out.append
    a(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" role="img" aria-labelledby="t">')
    a('<title id="t">Translation progress: Lua lines translated 1:1 into C#</title>')
    a('<style>text{font-family:-apple-system,"Segoe UI",Helvetica,Arial,sans-serif;fill:#e6edf3}'
      '.m{fill:#8b949e}.s{font-size:13px}.n{font-size:15px;font-weight:600}.big{font-size:44px;font-weight:700}</style>')
    a(f'<rect width="{W}" height="{H}" rx="14" fill="#0d1117"/>')
    a(f'<text x="{x0}" y="50" class="n" style="font-size:20px">GMod to S&amp;box: translation progress</text>')
    a(f'<text x="{x0}" y="72" class="s m">Lua lines translated 1:1 into C#, of all Lua lines in the original addons</text>')

    def bar(y, h, done, total, color, label, big=False):
        p = pct(done[1], total[1])
        a(f'<rect x="{x0}" y="{y}" width="{bw}" height="{h}" rx="{h/2}" fill="#21262d"/>')
        w = bw * p / 100
        if w > 0:
            w = max(w, h)
            a(f'<rect x="{x0}" y="{y}" width="{w:.1f}" height="{h}" rx="{h/2}" fill="{color}"/>')
        return p

    # overall
    p = pct(all_done[1], all_total[1])
    a(f'<text x="{x0}" y="135" class="big">{p:.1f}%</text>')
    a(f'<text x="{x0+170}" y="115" class="n">Overall</text>')
    a(f'<text x="{x0+170}" y="135" class="s m">{all_done[1]:,} of {all_total[1]:,} Lua lines</text>')
    a(f'<text x="{x0+170}" y="153" class="s m">{all_done[0]:,} of {all_total[0]:,} Lua files</text>')
    bar(170, 22, all_done, all_total, "#3fb950", "Overall")

    colors = {"CAP": "#58a6ff", "Spacebuild": "#d29922", "SBEP": "#bc8cff", "Wiremod": "#f0883e"}
    y = 225
    for name, (done, total), _ in addons:
        p = pct(done[1], total[1])
        a(f'<text x="{x0}" y="{y}" class="n">{name}</text>')
        a(f'<text x="{x0+bw}" y="{y}" class="n" text-anchor="end">{p:.1f}%</text>')
        bar(y + 10, 12, done, total, colors[name], name)
        a(f'<text x="{x0}" y="{y+42}" class="s m">{done[1]:,} of {total[1]:,} lines, {done[0]:,} of {total[0]:,} files</text>')
        y += 62
    a(f'<text x="{x0}" y="{H-42}" class="s m">Counted: whole 1:1 translations only. By-reading ports, partial files and missing files count as not translated.</text>')
    a(f'<text x="{x0}" y="{H-24}" class="s m">Empty and comment-only files are excluded. Not play-tested. Generated {escape(date)} by tools/progress-image.py.</text>')
    a("</svg>")
    path = os.path.join(ROOT, "docs", "progress.svg")
    open(path, "w", encoding="utf-8").write("\n".join(out) + "\n")

    print(f"overall {pct(all_done[1], all_total[1]):.1f}% lines {all_done[1]}/{all_total[1]} files {all_done[0]}/{all_total[0]}")
    for name, (done, total), keys in addons:
        files = [os.path.join(ROOT, "parity", k + ".csv") for k in keys]
        md, mt = matrix(files)
        print(f"{name:<11}{pct(done[1], total[1]):5.1f}% lines {done[1]}/{total[1]} files {done[0]}/{total[0]}   (matrix rows tested {md}/{mt})")


main()

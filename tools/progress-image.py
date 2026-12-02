#!/usr/bin/env python3
"""Translation progress image: writes docs/progress.svg.

Usage: python3 -I tools/progress-image.py [--date YYYY-MM-DD]

Metric: Lua files and Lua lines of the original addons, in three classes:
  translated 1:1   whole translation of the Lua file (headline percent)
  by reading       C# exists but was written from reading the Lua, or is only partly translated
  missing          nothing yet
Files marked n/a (empty or comment only) are left out of the denominator.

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
    sums = lambda cls, i: sum(a[1][cls][i] for a in addons)
    all_done = [sums(0, i) for i in (0, 1)]
    all_read = [sums(1, i) for i in (0, 1)]
    all_total = [sum(sums(c, i) for c in (0, 1, 2)) for i in (0, 1)]
    pct = lambda done, total: 100.0 * done / total if total else 0.0

    W, H = 800, 560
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

    def bar(y, h, done, read, total):
        a(f'<rect x="{x0}" y="{y}" width="{bw}" height="{h}" rx="{h/2}" fill="#30363d"/>')
        wd = bw * done[1] / total[1]
        wr = bw * (done[1] + read[1]) / total[1]
        a(f'<clipPath id="c{y}"><rect x="{x0}" y="{y}" width="{bw}" height="{h}" rx="{h/2}"/></clipPath>')
        a(f'<g clip-path="url(#c{y})">')
        a(f'<rect x="{x0}" y="{y}" width="{wr:.1f}" height="{h}" fill="{LIGHT}"/>')
        a(f'<rect x="{x0}" y="{y}" width="{wd:.1f}" height="{h}" fill="{SOLID}"/>')
        a('</g>')

    def figures(done, read, total):
        d, r = pct(done[1], total[1]), pct(read[1], total[1])
        return d, d + r

    SOLID, LIGHT = "#3fb950", "#2d6a3e"
    d, impl = figures(all_done, all_read, all_total)
    a(f'<text x="{x0}" y="135" class="big">{d:.1f}%</text>')
    a(f'<text x="{x0+170}" y="115" class="n">Overall, translated 1:1</text>')
    a(f'<text x="{x0+170}" y="135" class="s m">{impl:.1f}% implemented (1:1 plus by reading)</text>')
    a(f'<text x="{x0+170}" y="153" class="s m">{all_done[1]:,} of {all_total[1]:,} Lua lines, {all_done[0]:,} of {all_total[0]:,} files translated 1:1</text>')
    bar(170, 22, all_done, all_read, all_total)

    y = 225
    for name, (done, read, miss), _ in addons:
        total = [done[i] + read[i] + miss[i] for i in (0, 1)]
        d, impl = figures(done, read, total)
        a(f'<text x="{x0}" y="{y}" class="n">{name}</text>')
        a(f'<text x="{x0+bw}" y="{y}" class="n" text-anchor="end">{d:.1f}% 1:1<tspan class="m" font-weight="400" dx="8">{impl:.1f}% implemented</tspan></text>')
        bar(y + 10, 12, done, read, total)
        a(f'<text x="{x0}" y="{y+42}" class="s m">1:1 {done[1]:,} lines / {done[0]:,} files, by reading {read[1]:,} / {read[0]:,}, missing {miss[1]:,} / {miss[0]:,}</text>')
        y += 62
    ly = H - 68
    a(f'<rect x="{x0}" y="{ly-10}" width="12" height="12" rx="2" fill="{SOLID}"/>')
    a(f'<text x="{x0+18}" y="{ly}" class="s m">translated 1:1 from the Lua</text>')
    a(f'<rect x="{x0+230}" y="{ly-10}" width="12" height="12" rx="2" fill="{LIGHT}"/>')
    a(f'<text x="{x0+248}" y="{ly}" class="s m">implemented by reading, or partly translated</text>')
    a(f'<rect x="{x0+520}" y="{ly-10}" width="12" height="12" rx="2" fill="#30363d"/>')
    a(f'<text x="{x0+538}" y="{ly}" class="s m">missing, not started</text>')
    a(f'<text x="{x0}" y="{H-42}" class="s m">Metric: Lua lines of the original addons (files in the second figure). The by-reading part works in tests but is not a 1:1 translation.</text>')
    a(f'<text x="{x0}" y="{H-24}" class="s m">Empty and comment-only files are excluded. Not play-tested. Generated {escape(date)} by tools/progress-image.py.</text>')
    a("</svg>")
    path = os.path.join(ROOT, "docs", "progress.svg")
    open(path, "w", encoding="utf-8").write("\n".join(out) + "\n")

    print(f"overall 1:1 {pct(all_done[1], all_total[1]):.1f}% impl {pct(all_done[1]+all_read[1], all_total[1]):.1f}% lines {all_done[1]}+{all_read[1]}/{all_total[1]} files {all_done[0]}+{all_read[0]}/{all_total[0]}")
    for name, (done, read, miss), keys in addons:
        total = [done[i] + read[i] + miss[i] for i in (0, 1)]
        print(f"{name:<11}1:1 {pct(done[1], total[1]):5.1f}% impl {pct(done[1]+read[1], total[1]):5.1f}% lines {done[1]}+{read[1]}+{miss[1]}={total[1]} files {done[0]}+{read[0]}+{miss[0]}={total[0]}")


main()

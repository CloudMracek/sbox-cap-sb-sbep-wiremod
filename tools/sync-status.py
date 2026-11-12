#!/usr/bin/env python3
"""Derive parity statuses from the code, so the matrix can't claim more than exists.

Rules (only ever raises todo/ported/tested; compiled/verified/skip set by hand are kept,
unless the code they point at disappeared, which drops the row back to todo):
  gate     ported  when src/**/Gates/*.cs contains  Key = "<key>" or g.Add( Helper( "<key>"
           tested  when additionally a test file in src/*Tests*/ contains "<key>" as a string literal
Run through tools/check.sh, which only syncs after `dotnet test` passed.
Usage: python3 -I tools/sync-status.py [--check]
"""
import csv
import glob
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def read(p):
    with open(p, encoding="utf-8") as fh:
        return fh.read()


def main():
    check = "--check" in sys.argv
    gate_keys = set()
    for p in glob.glob(os.path.join(ROOT, "src/*/Gates/*.cs")):
        gate_keys |= set(re.findall(r'Key\s*=\s*"([^"]+)"', read(p)))
        # Gates built by a helper whose first argument is the key: g.Add( Unary( "sin", ...
        gate_keys |= set(re.findall(r'g\.Add\(\s*\w+\(\s*"([^"]+)"', read(p)))
    test_text = "".join(read(p) for p in glob.glob(os.path.join(ROOT, "src/*Tests*/**/*.cs"), recursive=True))
    tested_keys = {k for k in gate_keys if f'"{k}"' in test_text}

    changed = 0
    for path in sorted(glob.glob(os.path.join(ROOT, "parity/*.csv"))):
        with open(path, newline="", encoding="utf-8") as fh:
            rows = list(csv.DictReader(fh))
            fields = rows[0].keys() if rows else []
        for r in rows:
            if r["addon"] != "wire" or r["kind"] != "gate":
                continue
            key = r["name"]
            if key in tested_keys:
                new = "tested" if r["status"] in ("todo", "ported", "tested") else r["status"]
            elif key in gate_keys:
                new = "ported" if r["status"] in ("todo", "ported", "tested") else r["status"]
            else:
                new = "todo" if r["status"] != "skip" else "skip"
            if new != r["status"]:
                changed += 1
                r["status"] = new
                r["port"] = "src/Wire.Core/Gates" if new != "todo" else ""
        if not check:
            with open(path, "w", newline="", encoding="utf-8") as fh:
                w = csv.DictWriter(fh, fields)
                w.writeheader()
                w.writerows(rows)
    extra = gate_keys - {r["name"] for p in glob.glob(os.path.join(ROOT, "parity/wire.csv"))
                         for r in csv.DictReader(open(p, encoding="utf-8")) if r["kind"] == "gate"}
    if extra:
        print("gate keys in C# that upstream doesn't have:", sorted(extra))
    print(f"{changed} rows changed" + (" (check only)" if check else ""))
    return 1 if check and changed else 0


if __name__ == "__main__":
    sys.exit(main())

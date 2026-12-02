#!/usr/bin/env python3
"""Derive parity statuses from the code, so the matrix can't claim more than exists.

Rules (only ever raises todo/ported/tested; compiled/verified/skip set by hand are kept,
unless the code they point at disappeared, which drops the row back to todo):
  gate     ported  when src/**/Gates/*.cs contains  Key = "<key>" or g.Add( Helper( "<key>"
           tested  when additionally a test file in src/*Tests*/ contains "<key>" as a string literal
  e2func   ported  when a library in src/Wire.Core/E2/Lib/*.cs registers the verbatim signature (the wire.csv
                   `name`, i.e. the e2function header whitespace-collapsed as tools/inventory.py extracts it)
                   through r.Def( "<signature>", ... )
           tested  when additionally a test file in src/*Tests*/ contains "<signature>" as a string literal,
                   or the signature is listed in parity/e2-corpus-coverage.txt (written by the corpus test
                   CorpusTests.CorpusRunsLikeE2Tests: headers resolved by upstream corpus scripts that pass;
                   that test fails on any corpus mismatch, and statuses are only synced after tests pass)
  entity   ported  when a C# class under src/Wire.Core declares  ClassName => "<entity class name>"  (e.g. gmod_wire_button;
                   the wire.csv `name`), which is how the registry and the engine layer identify the device; a translated entity
                   (src/Wire.Core/Wiremod/Entities) counts by its duplicator.RegisterEntityClass("<entity class name>", ...)
           tested  when additionally a test file in src/*Tests*/ contains "<entity class name>" as a string literal
  stool    ported  when a C# class under src/Wire.Core declares  ToolName => "<stool name>"  (the wire.csv `name`: the file name in
                   lua/wire/stools, or wire_adv / wire_debugger / wire_namer for the toolgun's own stools)
           tested  when additionally a test file in src/*Tests*/Tools/ contains "<stool name>" as a string literal
  effect   (addon cap) ported  when src/Wire.Core/Entities/Cap declares  Fx( "<effect name>"  (the lua/effects file name)
           tested  when additionally a test file in src/*Tests*/ contains "<effect name>" as a string literal
  weapon   (addon cap) ported  when src/Wire.Core/Entities/Cap declares  Define( "<weapon name>"  (the lua/weapons file name)
           tested  when additionally a test file in src/*Tests*/ contains "<weapon name>" as a string literal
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

    e2_sigs = {}  # signature -> port path
    for p in sorted(glob.glob(os.path.join(ROOT, "src/Wire.Core/E2/Lib/*.cs"))):
        for m in re.finditer(r'\br\.Def\(\s*"((?:[^"\\]|\\.)*)"', read(p)):
            sig = re.sub(r"\s+", " ", m.group(1).replace('\\"', '"')).strip()
            e2_sigs.setdefault(sig, os.path.relpath(p, ROOT))
    cov_path = os.path.join(ROOT, "parity/e2-corpus-coverage.txt")
    corpus = set()
    if os.path.exists(cov_path):
        corpus = {l.strip() for l in read(cov_path).splitlines() if l.strip() and not l.startswith("#")}
    e2_tested = {s for s in e2_sigs if f'"{s}"' in test_text or s in corpus}

    entity_names = set()
    for p in glob.glob(os.path.join(ROOT, "src/Wire.Core/**/*.cs"), recursive=True):
        entity_names |= set(re.findall(r'ClassName\s*=>\s*"([^"]+)"', read(p)))
    # translated lua/entities files (on BaseWireEntity, hosted by Wiremod/WireEntHost.cs): the file level's duplicator.RegisterEntityClass
    ent_dirs = {}
    for p in glob.glob(os.path.join(ROOT, "src/Wire.Core/Wiremod/Entities/*.cs")):
        for n in re.findall(r'duplicator\.RegisterEntityClass\(\s*"([^"]+)"', read(p)):
            entity_names.add(n); ent_dirs[n] = "src/Wire.Core/Wiremod/Entities"

    tool_names = set()
    for p in glob.glob(os.path.join(ROOT, "src/Wire.Core/**/*.cs"), recursive=True):
        tool_names |= set(re.findall(r'ToolName\s*=>\s*"([^"]+)"', read(p)))
    tool_test_text = "".join(read(p) for p in glob.glob(os.path.join(ROOT, "src/*Tests*/Tools/*.cs")))

    fx_names, wp_names = set(), set()
    for p in glob.glob(os.path.join(ROOT, "src/Wire.Core/Entities/Cap/*.cs")):
        fx_names |= set(re.findall(r'\bFx\(\s*"([^"]+)"', read(p)))
        wp_names |= set(re.findall(r'\bDefine\(\s*"([^"]+)"', read(p)))

    changed = 0
    for path in sorted(glob.glob(os.path.join(ROOT, "parity/*.csv"))):
        with open(path, newline="", encoding="utf-8") as fh:
            rows = list(csv.DictReader(fh))
            fields = rows[0].keys() if rows else []
        for r in rows:
            cap_kind = r["addon"] == "cap" and r["kind"] in ("effect", "weapon")
            if r["addon"] not in ("wire", "spacebuild", "sbep", "cap") or (r["kind"] not in ("gate", "e2func", "entity", "stool") and not cap_kind):
                continue
            key = r["name"]
            if r["kind"] == "effect":
                ported = key in fx_names; tested, port = ported and f'"{key}"' in test_text, "src/Wire.Core/Entities/Cap"
            elif r["kind"] == "weapon":
                ported = key in wp_names; tested, port = ported and f'"{key}"' in test_text, "src/Wire.Core/Entities/Cap"
            elif r["kind"] == "stool":
                ported = key in tool_names; tested, port = ported and f'"{key}"' in tool_test_text, "src/Wire.Core/Tools"
            elif r["kind"] == "entity":
                ported = key in entity_names; tested, port = ported and f'"{key}"' in test_text, ent_dirs.get(key, "src/Wire.Core/Entities")
            elif r["kind"] == "gate":
                tested, ported, port = key in tested_keys, key in gate_keys, "src/Wire.Core/Gates"
            else:
                tested, ported, port = key in e2_tested, key in e2_sigs, e2_sigs.get(key, "")
            if tested:
                new = "tested" if r["status"] in ("todo", "ported", "tested") else r["status"]
            elif ported:
                new = "ported" if r["status"] in ("todo", "ported", "tested") else r["status"]
            else:
                new = "todo" if r["status"] != "skip" else "skip"
            if new != r["status"]:
                changed += 1
                r["status"] = new
                r["port"] = port if new != "todo" else ""
            elif r["kind"] == "entity" and key in ent_dirs and new in ("ported", "tested") and r["port"] != port:
                changed += 1  # the class moved (a legacy typed entity translated onto BaseWireEntity)
                r["port"] = port
        if not check:
            with open(path, "w", newline="", encoding="utf-8") as fh:
                w = csv.DictWriter(fh, fields)
                w.writeheader()
                w.writerows(rows)
    extra = gate_keys - {r["name"] for p in glob.glob(os.path.join(ROOT, "parity/*.csv"))
                         for r in csv.DictReader(open(p, encoding="utf-8")) if r["kind"] == "gate"}
    if extra:
        print("gate keys in C# that upstream doesn't have:", sorted(extra))
    e2_extra = set(e2_sigs) - {r["name"] for q in glob.glob(os.path.join(ROOT, "parity/*.csv"))
                               for r in csv.DictReader(open(q, encoding="utf-8")) if r["kind"] == "e2func"}
    if e2_extra:
        print("e2function signatures in C# that upstream doesn't have:", sorted(e2_extra))
    print(f"{changed} rows changed" + (" (check only)" if check else ""))
    return 1 if check and changed else 0


if __name__ == "__main__":
    sys.exit(main())

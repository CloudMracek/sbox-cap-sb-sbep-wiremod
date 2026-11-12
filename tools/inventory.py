#!/usr/bin/env python3
"""Build the parity matrix from the original GMod addon sources.

Writes parity/<addon>.csv with one row per portable item. The status column
is preserved across reruns, so the CSVs are the progress record:
    todo      not started
    ported    C# exists in the repo
    compiled  builds against the real S&box assemblies
    tested    exercised by a test or a run on the dedicated server
    verified  checked in-game against the original behaviour
    skip      intentionally not ported (reason in notes)

Usage: python3 -I tools/inventory.py <sources_dir> <parity_dir>
"""
import csv
import os
import re
import sys

ASSET_ROOTS = {"cap": ["RafaelDeJongh_cap_resources"]}
ADDONS = {
    "wire": "wiremod_wire",
    "spacebuild": "spacebuild_spacebuild",
    "sbep": "spacebuild_sbep",
    "cap": "RafaelDeJongh_cap",
}
FIELDS = ["id", "addon", "kind", "name", "source", "status", "port", "notes"]
STATUSES = {"todo", "ported", "compiled", "tested", "verified", "skip"}


def rel(path, root):
    return os.path.relpath(path, root)


def lua_files(base):
    for dirpath, _, files in os.walk(base):
        for f in sorted(files):
            if f.endswith(".lua"):
                yield os.path.join(dirpath, f)


def read(path):
    with open(path, encoding="utf-8", errors="replace") as fh:
        return fh.read()


def scan(addon, root):
    lua = os.path.join(root, "lua")
    items = []

    def add(kind, name, src):
        items.append({"id": f"{addon}:{kind}:{name}", "addon": addon, "kind": kind,
                      "name": name, "source": rel(src, root)})

    ents = os.path.join(lua, "entities")
    if os.path.isdir(ents):
        for e in sorted(os.listdir(ents)):
            add("entity", e[:-4] if e.endswith(".lua") else e, os.path.join(ents, e))

    effects = os.path.join(lua, "effects")
    if os.path.isdir(effects):
        for e in sorted(os.listdir(effects)):
            add("effect", e[:-4] if e.endswith(".lua") else e, os.path.join(effects, e))

    weps = os.path.join(lua, "weapons")
    if os.path.isdir(weps):
        for w in sorted(os.listdir(weps)):
            if w == "gmod_tool":
                continue
            add("weapon", w[:-4] if w.endswith(".lua") else w, os.path.join(weps, w))

    for dirpath, _, files in os.walk(lua):
        if "stools" not in dirpath.split(os.sep):
            continue
        for f in sorted(files):
            if f.endswith(".lua"):
                sub = os.path.relpath(dirpath, lua).split(os.sep)
                group = sub[-1] if sub[-1] != "stools" else ""
                name = (group + "/" if group else "") + f[:-4]
                add("stool", name, os.path.join(dirpath, f))

    # E2 functions: one row per signature, keyed by the declaration text.
    e2re = re.compile(r"^\s*e2function\s+(.+?)\s*$", re.M)
    seen = set()
    for path in lua_files(lua):
        for m in e2re.finditer(read(path)):
            sig = re.sub(r"\s+", " ", m.group(1)).strip()
            if sig in seen:
                continue
            seen.add(sig)
            add("e2func", sig, path)

    gates = os.path.join(lua, "wire", "gates")
    if os.path.isdir(gates):
        gre = re.compile(r'^\s*GateActions\["([^"]+)"\]\s*=', re.M)
        # Keys built in a loop: `for v, _ in pairs( T ) do ... GateActions["prefix" .. v] = {` (array.lua).
        loop = re.compile(r'for\s+(\w+)\s*,\s*\w+\s+in\s+pairs\(\s*(\w+)\s*\)')
        for path in lua_files(gates):
            text = re.sub(r"--\[(=*)\[.*?\]\1\]", "", read(path), flags=re.S)  # Lua block comments
            for m in gre.finditer(text):
                add("gate", m.group(1), path)
            for var, table in loop.findall(text):
                body = re.search(r"local\s+" + table + r"\s*=\s*\{(.*?)\n\}", text, re.S)
                keys = re.findall(r"^\s*(\w+)\s*=", body.group(1), re.M) if body else []
                for prefix in re.findall(r'GateActions\["([^"]+)"\s*\.\.\s*' + var + r"\s*\]", text):
                    for k in keys:
                        add("gate", prefix + k, path)

    # Assets are tracked as counts per top-level folder, not per file.
    return items


def scan_assets(addon, root, items):
    def add(kind, name, src):
        items.append({"id": f"{addon}:{kind}:{name}", "addon": addon, "kind": kind,
                      "name": name, "source": src})
    for kind, ext in (("models", ".mdl"), ("materials", ".vmt"), ("sounds", None)):
        base = os.path.join(root, "sound" if kind == "sounds" else kind)
        if not os.path.isdir(base):
            continue
        counts = {}
        for dirpath, _, files in os.walk(base):
            for f in files:
                if (ext and f.endswith(ext)) or (not ext and f.endswith((".wav", ".mp3", ".ogg"))):
                    top = os.path.relpath(dirpath, base).split(os.sep)[0]
                    counts[top] = counts.get(top, 0) + 1
        for top, n in sorted(counts.items()):
            add("asset-" + kind, top, f"{os.path.relpath(base, os.path.dirname(root))}/{top} ({n} files)")
    return items


def main():
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    for addon, folder in ADDONS.items():
        root = os.path.join(src, folder)
        path = os.path.join(out, addon + ".csv")
        old = {}
        if os.path.exists(path):
            with open(path, newline="", encoding="utf-8") as fh:
                old = {r["id"]: r for r in csv.DictReader(fh)}
        rows = []
        found = scan(addon, root)
        for extra in [folder] + ASSET_ROOTS.get(addon, []):
            scan_assets(addon, os.path.join(src, extra), found)
        # Later definitions override earlier ones in Lua (GateActions["x"] = ...).
        found = list({it["id"]: it for it in found}.values())
        for it in found:
            prev = old.get(it["id"], {})
            status = prev.get("status") or "todo"
            if status not in STATUSES:
                sys.exit(f"bad status {status!r} for {it['id']}")
            rows.append({**it, "status": status, "port": prev.get("port", ""),
                         "notes": prev.get("notes", "")})
        dropped = set(old) - {r["id"] for r in rows}
        if dropped:
            sys.exit(f"{addon}: {len(dropped)} rows would vanish, e.g. {sorted(dropped)[:3]}")
        with open(path, "w", newline="", encoding="utf-8") as fh:
            w = csv.DictWriter(fh, FIELDS)
            w.writeheader()
            w.writerows(rows)
        print(f"{addon}: {len(rows)} rows")


if __name__ == "__main__":
    main()

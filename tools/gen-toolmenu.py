#!/usr/bin/env python3 -I
"""Generates src/Wire.Core/Menu/ToolMenuData.cs from the Wiremod stool Lua sources:
TOOL.Name / category / multi categories / icon / description / ClientConVar defaults and the controls of TOOL.BuildCPanel
(CheckBox, NumSlider, ComboBox/ListBox, TextEntry, Help, Numpad, Color, Button, preset bar, model select).
usage: tools/gen-toolmenu.py [sources/wiremod_wire]   (re-run after changing; the output is committed)"""
import os, re, sys

root = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "sources", "wiremod_wire")
out_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "Wire.Core", "Menu", "ToolMenuData.cs")

# ---------------------------------------------------------------- Lua value parser
class Raw(str): pass

def skip_ws(s, i):
    while i < len(s):
        if s[i].isspace(): i += 1
        elif s.startswith("--[[", i):
            j = s.find("]]", i); i = len(s) if j < 0 else j + 2
        elif s.startswith("--", i):
            j = s.find("\n", i); i = len(s) if j < 0 else j
        else: break
    return i

def parse_string(s, i):
    q = s[i]; i += 1; buf = []
    while i < len(s) and s[i] != q:
        if s[i] == "\\" and i + 1 < len(s):
            c = s[i + 1]; buf.append({"n": "\n", "t": "\t"}.get(c, c)); i += 2
        else: buf.append(s[i]); i += 1
    return "".join(buf), i + 1

def parse_primary(s, i):
    i = skip_ws(s, i)
    if i >= len(s): return None, i
    c = s[i]
    if c in "\"'": return parse_string(s, i)
    if s.startswith("[[", i):
        j = s.find("]]", i); return s[i + 2:j], j + 2
    if c == "{": return parse_table(s, i)
    m = re.compile(r"-?\d+\.?\d*(?:[eE][-+]?\d+)?|-?\.\d+").match(s, i)
    if m and not (s[m.end():m.end() + 1].isalnum() or s[m.end():m.end() + 1] == "_"):
        t = m.group(0); return (float(t) if ("." in t or "e" in t.lower()) else int(t)), m.end()
    return parse_raw(s, i)

def parse_raw(s, i):
    start = i; depth = 0
    while i < len(s):
        c = s[i]
        if c in "\"'": _, i = parse_string(s, i); continue
        if c in "({[": depth += 1
        elif c in ")}]":
            if depth == 0: break
            depth -= 1
        elif c == "," and depth == 0: break
        elif c == "\n" and depth == 0 and i > start and re.match(r"\s*(local|end|if|for|panel|Panel|CPanel|function|return)\b", s[i + 1:i + 20]): break
        i += 1
    return Raw(s[start:i].strip()), i

def parse_value(s, i):
    v, i = parse_primary(s, i)
    while True:
        j = skip_ws(s, i)
        if s.startswith("..", j) and not s.startswith("...", j):
            w, k = parse_primary(s, j + 2)
            v = (v + w) if isinstance(v, str) and not isinstance(v, Raw) and isinstance(w, str) and not isinstance(w, Raw) else Raw(f"{v}..{w}")
            i = k
        elif isinstance(v, Raw) and j < len(s) and s[j] not in ",)}]":
            # an expression the raw reader stopped inside of
            w, k = parse_raw(s, j); v = Raw(f"{v} {w}"); i = k
        else: return v, i

class LuaTable(list):  # list of (key, value); key None for positional
    def get(self, key, default=None):
        for k, v in self:
            if isinstance(k, str) and k.lower() == key.lower(): return v
        return default
    def positional(self): return [v for k, v in self if k is None]

def parse_table(s, i):
    assert s[i] == "{"; i += 1; t = LuaTable()
    while True:
        i = skip_ws(s, i)
        if i >= len(s) or s[i] == "}": return t, i + 1
        if s[i] in ",;": i += 1; continue
        m = re.compile(r"([A-Za-z_]\w*)\s*=(?!=)").match(s, i)
        if m: v, i = parse_value(s, m.end()); t.append((m.group(1), v)); continue
        if s[i] == "[":
            k, j = parse_value(s, i + 1); j = skip_ws(s, j)
            if s[j] == "]":
                j = skip_ws(s, j + 1)
                if s[j] == "=": v, i = parse_value(s, j + 1); t.append((k, v)); continue
        v, i = parse_value(s, i); t.append((None, v))

def parse_args(s, i):
    """i just after '('; returns (args, index after ')')"""
    args = []
    while True:
        i = skip_ws(s, i)
        if i >= len(s): return args, i
        if s[i] == ")": return args, i + 1
        if s[i] == ",": i += 1; continue
        v, i = parse_value(s, i); args.append(v)

# ---------------------------------------------------------------- language tokens
lang = {}
lang_re = re.compile(r"language\.Add\(\s*([\"'])(.*?)\1\s*,\s*([\"'])(.*?)\3\s*\)")
for d, _, files in os.walk(os.path.join(root, "lua")):
    for f in files:
        if f.endswith(".lua"):
            for m in lang_re.finditer(open(os.path.join(d, f), encoding="utf-8", errors="replace").read()):
                lang.setdefault(m.group(2).lower(), m.group(4).replace("\\n", "\n"))
lang.update({"default": "Default", "presets": "Presets", "wire_model": "Model:"})
BUILTIN = {"spawnmenu.quick_filter_tool": "Filter"}

def tr(text):
    if not isinstance(text, str): return ""
    if text.startswith("#"):
        k = text[1:].lower()
        return lang.get(k) or BUILTIN.get(k) or text[1:].replace("_", " ")
    return text

# ---------------------------------------------------------------- per stool extraction
def find_function_body(src, header_re):
    m = re.search(header_re, src)
    if not m: return None
    # match function ... end by tracking block keywords
    i = m.end(); depth = 1
    tok = re.compile(r"\b(function|if|for|while|do|repeat|end|until)\b|\"(?:\\.|[^\"\\])*\"|'(?:\\.|[^'\\])*'|--\[\[.*?\]\]|--[^\n]*", re.S)
    pending_loop_do = 0
    for t in tok.finditer(src, i):
        w = t.group(1)
        if not w: continue
        if w in ("function", "if"): depth += 1
        elif w in ("for", "while"): depth += 1; pending_loop_do += 1
        elif w == "do":
            if pending_loop_do: pending_loop_do -= 1
            else: depth += 1
        elif w == "repeat": depth += 1
        elif w in ("end", "until"):
            depth -= 1
            if depth == 0: return m.group(1), src[i:t.start()]
    return None

def convar_short(mode, name):
    p = mode + "_"
    return name[len(p):] if name.lower().startswith(p.lower()) else name

models_re = re.compile(r"[\"'](models/[^\"']+?\.mdl)[\"']", re.I)

def extract_controls(src, mode, body, recv, defaults):
    controls = []
    models_in_file = []
    for m in models_re.finditer(src):
        if m.group(1) not in models_in_file: models_in_file.append(m.group(1))
    names = r"(?:%s)" % "|".join(sorted({recv, "panel", "Panel", "CPanel"}))
    call_re = re.compile(
        r"(?:local\s+(\w+)\s*=\s*)?(?:(?P<recv>%s):(?P<m>\w+)|(?P<helper>WireToolHelpers\.\w+|ModelPlug_AddToCPanel(?:_Multi)?|WireDermaExts\.ModelSelect))\s*\(" % names)
    var_combo = {}
    local_tables = {}
    for lm in re.finditer(r"local\s+(\w+)\s*=\s*\{", body):
        try: local_tables[lm.group(1)] = parse_table(body, lm.end() - 1)[0]
        except Exception: pass
    def T(x):
        if isinstance(x, LuaTable): return x
        return local_tables.get(str(x), LuaTable())
    i = 0
    unhandled = []
    choice_re = re.compile(r"(\w+):AddChoice\s*\(")
    pos = []
    for m in call_re.finditer(body): pos.append(("call", m))
    for m in choice_re.finditer(body): pos.append(("choice", m))
    pos.sort(key=lambda p: p[1].start())
    end_of_last = 0
    cv = lambda n: convar_short(mode, n)
    for kind, m in pos:
        if m.start() < end_of_last: continue
        args, end = parse_args(body, m.end())
        end_of_last = end
        if kind == "choice":
            v = var_combo.get(m.group(1))
            if v is not None and args:
                val = args[1] if len(args) > 1 else args[0]
                v["Options"].append({"Text": tr(args[0]) if isinstance(args[0], str) else str(args[0]), "Values": [(v["ConVar"], str(val))]})
            continue
        args = [T(a) if isinstance(a, Raw) and str(a) in local_tables else a for a in args]
        meth = m.group("m"); helper = m.group("helper")
        var = m.group(1)
        if helper:
            h = helper.split(".")[-1]
            if h == "MakePresetControl": controls.append({"Kind": "Preset", "Label": "Presets", "ConVar": mode})
            elif h == "MakeModelSizer":
                controls.append({"Kind": "Combo", "Label": "Model Size", "ConVar": cv(args[1]) if len(args) > 1 and isinstance(args[1], str) else "",
                                 "Options": [{"Text": t, "Values": [(cv(args[1]) if len(args) > 1 and isinstance(args[1], str) else "", v)]} for t, v in (("normal", ""), ("mini", "mini"), ("nano", "nano"))]})
            elif h in ("MakeModelSel",): controls.append({"Kind": "Model", "Label": "Model", "ConVar": "model", "Models": [defaults.get("model")] if defaults.get("model") else []})
            elif h.startswith("ModelPlug_AddToCPanel") or h == "ModelSelect":
                mdl = defaults.get("model"); ml = [mdl] if mdl else []
                for x in models_in_file:
                    if x not in ml: ml.append(x)
                controls.append({"Kind": "Model", "Label": "Model", "ConVar": "model", "Models": ml})
            else: unhandled.append(helper)
            continue
        if meth == "CheckBox" or (meth == "AddControl" and args and str(args[0]).lower() == "checkbox"):
            if meth == "AddControl":
                t = T(args[1]) if len(args) > 1 else LuaTable(); controls.append({"Kind": "Check", "Label": tr(t.get("Label", "")), "ConVar": cv(str(t.get("Command", t.get("ConVar", ""))))})
            else: controls.append({"Kind": "Check", "Label": tr(args[0]), "ConVar": cv(str(args[1]))})
        elif meth == "NumSlider" or (meth == "AddControl" and args and str(args[0]).lower() == "slider"):
            if meth == "AddControl":
                t = T(args[1]) if len(args) > 1 else LuaTable(); mn = t.get("Min", 0); mx = t.get("Max", 100); dec = t.get("Type", None)
                controls.append({"Kind": "Slider", "Label": tr(t.get("Label", "")), "ConVar": cv(str(t.get("Command", t.get("ConVar", "")))),
                                 "Min": mn, "Max": mx, "Decimals": 0 if str(dec).lower().startswith("int") else 2})
            else:
                dec = args[4] if len(args) > 4 and isinstance(args[4], (int, float)) else 2
                controls.append({"Kind": "Slider", "Label": tr(args[0]), "ConVar": cv(str(args[1])),
                                 "Min": args[2] if len(args) > 2 else 0, "Max": args[3] if len(args) > 3 else 100, "Decimals": int(dec)})
        elif meth == "Help" or meth == "ControlHelp":
            controls.append({"Kind": "Help", "Label": tr(args[0]) if args else ""})
        elif meth == "AddControl" and args and str(args[0]).lower() in ("label",):
            controls.append({"Kind": "Help", "Label": tr(args[1].get("Text", "")) if len(args) > 1 and isinstance(args[1], LuaTable) else ""})
        elif meth == "AddControl" and args and str(args[0]).lower() == "header":
            t = T(args[1]) if len(args) > 1 else LuaTable(); txt = t.get("Description", t.get("Text", ""))
            controls.append({"Kind": "Help", "Label": tr(txt)})
        elif meth in ("TextEntry",) or (meth == "AddControl" and args and str(args[0]).lower() == "textbox"):
            if meth == "AddControl": t = T(args[1]) if len(args) > 1 else LuaTable(); controls.append({"Kind": "Text", "Label": tr(t.get("Label", "")), "ConVar": cv(str(t.get("Command", "")))})
            elif len(args) > 1: controls.append({"Kind": "Text", "Label": tr(args[0]), "ConVar": cv(str(args[1]))})
        elif meth == "ComboBox" and len(args) >= 2 and isinstance(args[1], str):
            c = {"Kind": "Combo", "Label": tr(args[0]), "ConVar": cv(args[1]), "Options": []}
            controls.append(c)
            if var: var_combo[var] = c
        elif meth == "AddControl" and args and str(args[0]).lower() in ("combobox", "listbox"):
            t = T(args[1]) if len(args) > 1 else LuaTable(); opts = T(t.get("Options")); c = {"Kind": "Combo", "Label": tr(t.get("Label", "")), "ConVar": "", "Options": []}
            if isinstance(opts, LuaTable):
                for k, v in opts:
                    if isinstance(v, LuaTable) and isinstance(k, str):
                        vals = [(cv(kk), str(vv)) for kk, vv in v if isinstance(kk, str)]
                        c["Options"].append({"Text": tr(k), "Values": vals})
                    elif isinstance(v, str) and isinstance(k, str):
                        c["Options"].append({"Text": tr(k), "Values": [("", v)]})
                if c["Options"] and c["Options"][0]["Values"]: c["ConVar"] = c["Options"][0]["Values"][0][0]
            if str(args[0]).lower() == "combobox" and t.get("MenuButton") is not None and not c["Options"]:
                c = {"Kind": "Preset", "Label": "Presets", "ConVar": mode}
            if str(args[0]).lower() == "combobox" and t.get("MenuButton") is not None and c["Kind"] == "Combo":
                c["Kind"] = "Preset"
            controls.append(c)
        elif meth == "AddControl" and args and str(args[0]).lower() == "numpad":
            t = args[1]
            controls.append({"Kind": "Numpad", "Label": tr(t.get("Label", "")), "ConVar": cv(str(t.get("Command", ""))),
                             "Label2": tr(t.get("Label2", "")), "ConVar2": cv(str(t.get("Command2", ""))) if t.get("Command2") else ""})
        elif meth == "AddControl" and args and str(args[0]).lower() == "color":
            t = args[1]
            controls.append({"Kind": "Color", "Label": tr(t.get("Label", "")), "ConVar": cv(str(t.get("Red", ""))),
                             "Green": cv(str(t.get("Green", ""))), "Blue": cv(str(t.get("Blue", ""))),
                             "Alpha": cv(str(t.get("Alpha", ""))) if t.get("Alpha") else ""})
        elif meth == "ColorPicker" and len(args) >= 4:
            controls.append({"Kind": "Color", "Label": tr(args[0]), "ConVar": cv(str(args[1])), "Green": cv(str(args[2])), "Blue": cv(str(args[3])),
                             "Alpha": cv(str(args[4])) if len(args) > 4 else ""})
        elif meth == "Button":
            controls.append({"Kind": "Button", "Label": tr(args[0]) if args else "", "ConVar": str(args[1]) if len(args) > 1 else ""})
        elif meth == "MatSelect" and args:
            controls.append({"Kind": "Text", "Label": "Material", "ConVar": cv(str(args[0]))})
        elif meth == "AddControl" and len(args) > 1 and (T(args[1]).get("ConVar") or T(args[1]).get("Command") or T(args[1]).get("convar")):
            t = T(args[1]); controls.append({"Kind": "Text", "Label": tr(t.get("Label", "")), "ConVar": cv(str(t.get("ConVar", t.get("Command", t.get("convar", "")))))})
        elif meth in ("AddItem", "AddPanel", "ClearControls", "SetName", "SetSpacing", "InvalidateLayout", "InvalidateChildren", "Dock", "GetWide", "GetSize", "GetValue", "SetTall", "SetSize"):
            pass
        else:
            unhandled.append(f"{recv}:{meth}" if meth else helper)
    return controls, unhandled

tools = []
unhandled_all = {}
dirs = [os.path.join(root, "lua", "wire", "stools"), os.path.join(root, "lua", "weapons", "gmod_tool", "stools")]
for d in dirs:
    for f in sorted(os.listdir(d)):
        if not f.endswith(".lua"): continue
        src = open(os.path.join(d, f), encoding="utf-8", errors="replace").read()
        m_open = re.search(r"WireToolSetup\.open\(\s*\"([^\"]+)\"\s*,\s*\"([^\"]*)\"", src)
        if m_open:
            short, name = m_open.group(1), m_open.group(2)
            mode = "wire_" + short
            # category in effect at the open() call = the last setCategory before it
            cats = list(re.finditer(r"WireToolSetup\.setCategory\(([^)]*)\)", src[:m_open.start()]))
            if not cats: print("no category", f); continue
            catargs = [a for a in parse_args(cats[-1].group(1) + ")", 0)[0]]
            category, multi = catargs[0], catargs[1:]
        else:
            m_cat = re.search(r"TOOL\.Category\s*=\s*\"([^\"]+)\"", src); m_name = re.search(r"TOOL\.Name\s*=\s*\"([^\"]+)\"", src)
            if not m_cat or not m_name: continue
            short = f[:-4]; mode = f[:-4]; category, multi, name = m_cat.group(1), [], m_name.group(1)
        m_ic = re.search(r"WireToolSetup\.setToolMenuIcon\(\s*\"([^\"]+)\"", src)
        icon = os.path.basename(m_ic.group(1))[:-4] if m_ic else ""
        desc = lang.get(f"tool.{mode}.desc", "")
        title = lang.get(f"tool.{mode}.name", name + " (Wire)")
        defaults = {}
        mcv = re.search(r"TOOL\.ClientConVar\s*=\s*\{", src)
        if mcv:
            t, _ = parse_table(src, mcv.end() - 1)
            defaults = {k: (v if isinstance(v, str) else str(v)) for k, v in t if isinstance(k, str)}
        for am in re.finditer(r"TOOL\.ClientConVar\s*\[\s*\"([^\"]+)\"\s*\]\s*=\s*(?:\"([^\"]*)\"|([-\d.]+))", src): defaults.setdefault(am.group(1), am.group(2) if am.group(2) is not None else am.group(3))
        fb = find_function_body(src, r"function\s+TOOL[.:]BuildCPanel\(\s*(\w*)\s*\)")
        controls, unh = ([], [])
        if fb:
            controls, unh = extract_controls(src, mode, fb[1], fb[0] or "panel", defaults)
            if unh: unhandled_all[mode] = unh
        tools.append({"Mode": mode, "Short": short, "Name": name, "Title": title, "Category": category, "Multi": list(multi), "Icon": icon, "Desc": desc,
                      "Controls": controls, "HasPanel": fb is not None, "Defaults": defaults})

# ---------------------------------------------------------------- emit C#
def cs(s): return '"' + str(s).replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n").replace("\r", "") + '"'
def num(v): return repr(float(v)) if not isinstance(v, int) else str(v)

lines = ["// <auto-generated> by tools/gen-toolmenu.py from the Wiremod stool Lua sources (TOOL.Name, setCategory, BuildCPanel). Do not edit. </auto-generated>",
         "using System.Collections.Generic;", "", "namespace Wire.Menu;", "",
         "public static partial class ToolMenuData", "{", "\tpublic static readonly ToolMenuEntry[] Tools = new ToolMenuEntry[]", "\t{"]
for t in sorted(tools, key=lambda t: t["Mode"]):
    ctrls = []
    for c in t["Controls"]:
        if c["Kind"] == "Combo" and not c["Options"]: continue
        if c["Kind"] == "Preset" and any(x["Kind"] == "Preset" for x in t["Controls"][:t["Controls"].index(c)]): continue
        parts = [f"Kind = ControlKind.{c['Kind']}"]
        if c.get("Label"): parts.append(f"Label = {cs(c['Label'])}")
        if c.get("ConVar"): parts.append(f"ConVar = {cs(c['ConVar'])}")
        if c["Kind"] == "Slider":
            parts += [f"Min = {num(c['Min']) if not isinstance(c['Min'], str) else 0}", f"Max = {num(c['Max']) if not isinstance(c['Max'], str) else 100}", f"Decimals = {c['Decimals']}"]
        if c.get("Label2"): parts.append(f"Label2 = {cs(c['Label2'])}")
        if c.get("ConVar2"): parts.append(f"ConVar2 = {cs(c['ConVar2'])}")
        if c["Kind"] == "Color":
            parts += [f"ConVarG = {cs(c['Green'])}", f"ConVarB = {cs(c['Blue'])}"]
            if c.get("Alpha"): parts.append(f"ConVarA = {cs(c['Alpha'])}")
        if c.get("Models") is not None and c["Kind"] == "Model":
            parts.append("Models = new string[] { " + ", ".join(cs(x) for x in c["Models"]) + " }")
        if c["Kind"] == "Combo":
            opts = ", ".join("new ComboOption(%s, new (string, string)[] { %s })" % (cs(o["Text"]), ", ".join(f"({cs(k)}, {cs(v)})" for k, v in o["Values"])) for o in c["Options"])
            parts.append("Options = new ComboOption[] { " + opts + " }")
        ctrls.append("new ToolControl { " + ", ".join(parts) + " }")
    lines.append(f"\t\tnew ToolMenuEntry {{ Mode = {cs(t['Mode'])}, Short = {cs(t['Short'])}, Name = {cs(t['Name'])}, Title = {cs(t['Title'])}, Category = {cs(t['Category'])}, "
                 f"MultiCategories = new string[] {{ {', '.join(cs(x) for x in t['Multi'])} }}, Icon = {cs(t['Icon'])}, Description = {cs(t['Desc'])}, "
                 f"Defaults = new (string, string)[] {{ {', '.join(f'({cs(k)}, {cs(v)})' for k, v in t['Defaults'].items())} }}, "
                 f"Controls = new ToolControl[] {{ {', '.join(ctrls)} }} }},")
lines += ["\t};", "}", ""]
os.makedirs(os.path.dirname(out_path), exist_ok=True)
open(out_path, "w", encoding="utf-8").write("\n".join(lines))
print(f"{len(tools)} tools, {sum(len(t['Controls']) for t in tools)} controls, {sum(1 for t in tools if not t['Controls'])} without controls")
for k, v in unhandled_all.items(): print("  unhandled", k, sorted(set(v)))

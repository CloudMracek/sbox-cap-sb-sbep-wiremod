# usage: python3 -I fuzz_comp.py <outdir> <count> [seed]  -> writes <outdir>/NNNN.txt and <outdir>/list.txt
# Random E2 programs that parse and mostly preprocess, aimed at the compiler: typed variables, operators on mixed types, function and method calls,
# user functions and methods, events, switch/foreach/try, lambdas, constants, directives. Wrong types are picked on purpose so errors and warnings fire.
import os, random, sys
out, count = sys.argv[1], int(sys.argv[2])
rnd = random.Random(int(sys.argv[3]) if len(sys.argv) > 3 else 1)
TY = ["number", "string", "vector", "angle", "array", "table", "entity", "vector2", "quaternion", "complex", "matrix", "wirelink", "ranger", "function"]
SHORT = {"number": "n", "string": "s", "vector": "v", "angle": "a", "array": "r", "table": "t", "entity": "e", "vector2": "xv2", "quaternion": "q", "complex": "c", "matrix": "m", "wirelink": "xwl", "ranger": "xrd", "function": "f"}
LIT = {
 "number": ["1", "0", "-3", "2.5", "0x10", "1e3", "5j", "1i"], "string": ['"a"', '"hello"', '""'], "vector": ["vec(1,2,3)", "vec()", "vec(1)"],
 "angle": ["ang(1,2,3)", "ang()"], "array": ["array(1,2)", "array()", "array(\"a\")"], "table": ["table(1,2)", "table()", "table(\"a\"=1)"],
 "entity": ["entity(1)", "owner()", "noentity()", "entity()"], "vector2": ["vec2(1,2)", "vec2()"], "quaternion": ["quat(1,2,3,4)", "quat()"],
 "complex": ["comp(1,2)", "comp()"], "matrix": ["matrix()"], "wirelink": ["entity():wirelink()"], "ranger": ["rangerOffset(100, vec(), vec(0,0,1))"],
 "function": ["function(){ return 1 }", "function(A:number){ return A }"],
}
OPS = ["+", "-", "*", "/", "%", "^", "==", "!=", ">", "<", ">=", "<=", "&", "|", "&&", "||", "^^", ">>", "<<"]
FN = ["toString", "toNumber", "floor", "sin", "abs", "length", "vec", "ang", "array", "table", "entity", "owner", "toVector", "pos", "inrange", "clamp", "random", "round", "sqrt", "min", "max", "print", "concat", "typeid", "type", "select", "findByClass", "findResult", "format", "sort", "vec2", "quat", "toChar", "toByte"]
METH = ["length", "toString", "pos", "x", "y", "z", "ang", "normalized", "dot", "cross", "toNumber", "number", "string", "entity", "vector", "setNumber", "setString", "pushNumber", "popNumber", "sub", "upper", "lower", "find", "replace", "explode", "count", "id", "isValid", "setPos", "clear", "keys", "values", "type", "isPlayer", "min", "max", "sum"]
TPL = {
 "number": ["floor({n})", "sin({n})", "{n} + {n}", "{n} * {n}", "{v}:length()", "{v}:x()", "{s}:length()", "{r}:count()", "{t}:count()", "{s}:toNumber()", "{n} > {n}", "{s} == {s}", "{v} == {v}", "{r}[{n}, number]", "{t}[{s}, number]", "min({n}, {n})", "random()", "{e}:isValid()", "{v}:dot({v})", "!{n}", "-{n}", "{n} ? {n} : {n}", "{n} ?: {n}", "{n} & {n}"],
 "string": ["toString({n})", "{s} + {s}", "{s}:upper()", "{s}:sub({n})", "{s}:left({n})", "{s} + {n}", "{r}[{n}, string]", "{t}[{s}, string]", "{e}:name()", "format(\"%d\", {n})", "{n} ? {s} : {s}"],
 "vector": ["vec({n}, {n}, {n})", "{v} + {v}", "{v} * {n}", "{v}:normalized()", "{v}:cross({v})", "{e}:pos()", "{a}:forward()", "{r}[{n}, vector]", "-{v}", "{v} / {n}"],
 "angle": ["ang({n}, {n}, {n})", "{a} + {a}", "{e}:angles()", "{v}:toAngle()", "{a} * {n}"],
 "array": ["array({n}, {n})", "array({s})", "{s}:explode(\",\")", "{r}", "findByClass(\"prop\")", "array()"],
 "table": ["table({n}, {n})", "table(\"a\" = {n})", "{t}", "table()"],
 "entity": ["owner()", "entity()", "entity({n})", "noentity()", "{r}[{n}, entity]", "{e}:owner()", "findPlayerByName({s})"],
 "vector2": ["vec2({n}, {n})", "{x} + {x}", "{x} * {n}"],
 "quaternion": ["quat({n}, {n}, {n}, {n})", "{q} * {q}", "{q} + {q}"],
 "complex": ["comp({n}, {n})", "{c} * {c}", "{c} + {c}"],
 "matrix": ["matrix()", "{m} * {m}", "{m} + {m}"],
 "wirelink": ["entity():wirelink()", "{e}:wirelink()"],
 "ranger": ["rangerOffset({n}, {v}, {v})", "rangerOffset({n}, {v}, {v})"],
 "function": ["function(A:number) { return A }", "function() { }", "function(A:string) { }"],
}
PV = {"n": "number", "s": "string", "v": "vector", "a": "angle", "r": "array", "t": "table", "e": "entity", "x": "vector2", "q": "quaternion", "c": "complex", "m": "matrix"}
PFX = {"number": "N", "string": "S", "vector": "V", "angle": "G", "array": "Y", "table": "T", "entity": "E", "vector2": "W", "quaternion": "Q", "complex": "C", "matrix": "M", "wirelink": "L", "ranger": "K", "function": "F"}
POOL = {t: ["%s%d" % (PFX[t], i) for i in (1, 2)] for t in TY}
def typed(t, d):
    if d > 2 or t not in TPL or rnd.random() < 0.4: return rnd.choice(POOL[t] + LIT[t][:1])
    tpl = rnd.choice(TPL[t])
    import re
    return "(" + re.sub(r"\{(\w)\}", lambda m: typed(PV[m.group(1)], d + 1), tpl) + ")"
def var(t=None):
    return rnd.choice("ABCDEFGH")
class G:
    def __init__(s):
        s.vars = {}
        s.lines = []
        s.depth = 0
    def anyvar(s, t=None):
        c = [v for v, vt in s.vars.items() if t is None or vt == t]
        return rnd.choice(c) if c else None
    def expr(s, t=None, d=0):
        if t is None: t = rnd.choice(TY)
        if t in TPL and rnd.random() < 0.95: return typed(t, d)
        r = rnd.random()
        if d > 2 or r < 0.3:
            v = s.anyvar(t) if rnd.random() < 0.6 else None
            return v if v else rnd.choice(LIT[t])
        if r < 0.5:
            return "(" + s.expr(None, d + 1) + " " + rnd.choice(OPS) + " " + s.expr(None, d + 1) + ")"
        if r < 0.65:
            return rnd.choice(FN) + "(" + ", ".join(s.expr(None, d + 1) for _ in range(rnd.choice([0, 1, 1, 2, 3]))) + ")"
        if r < 0.78:
            return s.expr(None, d + 1) + ":" + rnd.choice(METH) + "(" + ", ".join(s.expr(None, d + 1) for _ in range(rnd.choice([0, 0, 1, 2]))) + ")"
        if r < 0.86:
            return s.expr(None, d + 1) + "[" + s.expr(None, d + 1) + (", " + rnd.choice(TY) if rnd.random() < 0.5 else "") + "]"
        if r < 0.9:
            return "(" + s.expr(None, d + 1) + " ? " + s.expr(None, d + 1) + " : " + s.expr(None, d + 1) + ")"
        if r < 0.93:
            return rnd.choice(["!", "-", "~", "$", "->"]) + (s.anyvar() or "A") if rnd.random() < 0.5 else rnd.choice(["!", "-"]) + s.expr(None, d + 1)
        if r < 0.96:
            return s.expr(None, d + 1) + "?:" + s.expr(None, d + 1)
        return rnd.choice(["" , "uf", "um"]) + "(" + s.expr(None, d + 1) + ")" if False else rnd.choice(LIT[t])
    def stmt(s, d=0):
        r = rnd.random()
        ind = "  " * d
        if r < 0.22:
            t = rnd.choice(TY)
            v = var()
            loc = "local " if rnd.random() < 0.5 else ""
            s.vars[v] = t
            s.emit(ind + loc + v + " = " + s.expr(t if rnd.random() < 0.7 else None))
        elif r < 0.3:
            v = s.anyvar() or "A"
            s.emit(ind + v + rnd.choice([" += ", " -= ", " *= ", " /= ", " = "]) + s.expr())
        elif r < 0.36:
            s.emit(ind + s.expr() + "")
        elif r < 0.44 and d < 3:
            s.emit(ind + "if (" + s.expr() + ") {"); s.body(d + 1)
            if rnd.random() < 0.4: s.emit(ind + "} elseif (" + s.expr() + ") {"); s.body(d + 1)
            if rnd.random() < 0.4: s.emit(ind + "} else {"); s.body(d + 1)
            s.emit(ind + "}")
        elif r < 0.5 and d < 3:
            if rnd.random() < 0.5: s.emit(ind + "while(" + s.expr() + ") {")
            else: s.emit(ind + "for(" + rnd.choice("IJK") + "=" + s.expr() + "," + s.expr() + (", " + s.expr() if rnd.random() < 0.3 else "") + ") {")
            s.body(d + 1, loop=True); s.emit(ind + "}")
        elif r < 0.55 and d < 3:
            k, v = var(), var()
            s.emit(ind + "foreach(" + k + (":" + rnd.choice(TY) if rnd.random() < 0.6 else "") + ", " + v + ":" + rnd.choice(TY) + " = " + s.expr(None) + ") {"); s.body(d + 1, loop=True); s.emit(ind + "}")
        elif r < 0.58 and d < 3:
            s.emit(ind + "switch (" + s.expr() + ") {")
            for _ in range(rnd.choice([1, 2, 3])): s.emit(ind + "  case " + s.expr() + ",\n" + ind + "    " + rnd.choice(["break", "print(1)", s.expr()]))
            if rnd.random() < 0.5: s.emit(ind + "  default,\n" + ind + "    print(2)")
            s.emit(ind + "}")
        elif r < 0.61 and d < 3:
            s.emit(ind + "try {"); s.body(d + 1); s.emit(ind + "} catch (" + var() + ") {"); s.body(d + 1); s.emit(ind + "}")
        elif r < 0.65:
            s.emit(ind + rnd.choice(["break", "continue", "return", "return " + s.expr()]))
        elif r < 0.68:
            s.emit(ind + rnd.choice(["A", "B", "C"]) + rnd.choice(["++", "--"]))
        elif r < 0.72:
            s.emit(ind + "const " + rnd.choice(["KX", "KY", "KZ"]) + " = " + s.expr())
        elif r < 0.76:
            t = rnd.choice(TY); s.emit(ind + "local " + var() + " = " + s.expr(t) + ", " + var() + " = " + s.expr())
        elif r < 0.8:
            s.emit(ind + rnd.choice(["A", "B"]) + "[" + s.expr() + (", " + rnd.choice(TY) if rnd.random() < 0.5 else "") + "] = " + s.expr())
        elif r < 0.84:
            s.emit(ind + "uf(" + ", ".join(s.expr() for _ in range(rnd.choice([0, 1, 2]))) + ")")
        elif r < 0.87:
            s.emit(ind + s.expr() + ":um(" + ", ".join(s.expr() for _ in range(rnd.choice([0, 1]))) + ")")
        elif r < 0.9:
            s.emit(ind + "let " + var() + " = " + s.expr())
        elif r < 0.93:
            s.emit(ind + var() + "(" + ", ".join(s.expr() for _ in range(rnd.choice([0, 1]))) + ")")
        elif r < 0.96:
            s.emit(ind + "local F = " + rnd.choice(LIT["function"]) + "\n" + ind + "F(" + s.expr() + ")")
        else:
            s.emit(ind + "print(" + s.expr() + ")")
    def body(s, d, loop=False):
        for _ in range(rnd.choice([1, 2, 3])): s.stmt(d)
    def emit(s, l): s.lines.append(l)
def program():
    g = G()
    head = []
    if rnd.random() < 0.5: head.append("@name Fuzz")
    if rnd.random() < 0.5: head.append("@strict")
    for d in ("inputs", "outputs", "persist"):
        if rnd.random() < 0.5:
            vs = rnd.sample("ABCDEFGH", rnd.choice([1, 2, 3]))
            decl = []
            for v in vs:
                t = rnd.choice(TY); decl.append(v + ":" + t); g.vars[v] = t
            head.append("@" + d + " " + " ".join(decl))
    if rnd.random() < 0.3: head.append("@trigger " + rnd.choice(["all", "none", "A B"]))
    if True:
        for t in TY:
            if t == "function": continue
            for v in POOL[t]: g.emit(v + " = " + (rnd.choice(LIT[t]) if rnd.random() < 0.97 else rnd.choice(LIT[rnd.choice(TY)])))
    for _ in range(rnd.choice([0, 0, 1, 2])):
        rt = rnd.choice(["", "number ", "string ", "vector ", "void "])
        mt = rnd.choice(["", "", "", "entity:", "number:", "string:", "table:"])
        nm = rnd.choice(["uf", "um"]) if mt == "" else "um"
        ps = ", ".join(v + ":" + rnd.choice(TY[:-1]) for v in rnd.sample(["PA", "PB", "PC"], rnd.choice([0, 1, 2])))
        if rnd.random() < 0.2: ps = (ps + ", " if ps else "") + "..." + rnd.choice(["", "A:array", "A:table"]) if False else ps
        g.emit("function " + rt + mt + nm + "(" + ps + ") {"); g.body(1); g.emit("  return " + g.expr() if rt.strip() not in ("", "void") else "  return"); g.emit("}")
    if rnd.random() < 0.4:
        ev = rnd.choice(["tick", "chat", "keyPressed", "tick", "tick", "chat", "tick"])
        sig = {"tick": "", "chat": "Player:entity, Message:string, Team:number", "keyPressed": "Player:entity, Key:string, Down:number, KeyBind:string"}[ev]
        if rnd.random() < 0.15: sig = rnd.choice(["", "Ply:entity, Msg:string, Tm:number"])
        g.emit("event " + ev + "(" + sig + ") {"); g.body(1); g.emit("}")
    for _ in range(rnd.choice([2, 3, 4, 5, 6])): g.stmt(0)
    if rnd.random() < 0.15: g.emit("#include \"x\"")
    return "\n".join(head + g.lines) + "\n"
os.makedirs(out, exist_ok=True)
paths = []
for i in range(count):
    p = os.path.join(out, "%05d.txt" % i)
    with open(p, "w", encoding="latin-1") as f: f.write(program())
    paths.append(os.path.abspath(p))
with open(os.path.join(out, "list.txt"), "w") as f: f.write("\n".join(paths) + "\n")

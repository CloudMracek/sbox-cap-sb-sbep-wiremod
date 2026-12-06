#!/usr/bin/env python3
"""Translates a Lua file statement by statement into C# on the Wire.Lx runtime (src/Wire.Core/Wiremod/Hlzasm/LuaRt.cs).

Used for the HL-ZASM compiler (wire/client/hlzasm): same function names, order, constants, control flow and comments as the Lua.

  python3 tools/lua2cs.py <lua file> <C# class name> <Lua include path> > out.cs
"""
import sys, re
from luaparser import ast, astnodes as A

KEYWORDS = set("""abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum
event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object
operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this
throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while var dynamic value get set a G""".split())


def cs_string(b):
    s = b.decode('latin-1') if isinstance(b, bytes) else b
    out = ['"']
    for ch in s:
        o = ord(ch)
        if ch == '"': out.append('\\"')
        elif ch == '\\': out.append('\\\\')
        elif ch == '\n': out.append('\\n')
        elif ch == '\r': out.append('\\r')
        elif ch == '\t': out.append('\\t')
        elif o < 32 or o > 126: out.append('\\u%04x' % o)
        else: out.append(ch)
    out.append('"')
    return ''.join(out)


def scan_comments(src):
    """[(line, text, standalone)] for every Lua comment, outside strings."""
    res = []
    i, n, line = 0, len(src), 1
    line_start = 0
    while i < n:
        c = src[i]
        if c == '\n':
            line += 1; line_start = i + 1; i += 1; continue
        if c in '"\'':
            q = c; i += 1
            while i < n and src[i] != q:
                if src[i] == '\\': i += 1
                if i < n and src[i] == '\n': line += 1; line_start = i + 1
                i += 1
            i += 1; continue
        if c == '[':
            m = re.match(r'\[(=*)\[', src[i:])
            if m:
                close = ']' + m.group(1) + ']'
                j = src.find(close, i)
                j = n if j < 0 else j + len(close)
                line += src.count('\n', i, j); 
                k = src.rfind('\n', i, j)
                if k >= 0: line_start = k + 1
                i = j; continue
        if src.startswith('--', i):
            standalone = src[line_start:i].strip() == ''
            m = re.match(r'--\[(=*)\[', src[i:])
            if m:
                close = ']' + m.group(1) + ']'
                j = src.find(close, i)
                j = n if j < 0 else j + len(close)
                text = src[i:j]
                for k, part in enumerate(text.split('\n')):
                    res.append((line + k, part.rstrip('\r'), standalone or k > 0))
                line += text.count('\n')
                k = src.rfind('\n', i, j)
                if k >= 0: line_start = k + 1
                i = j; continue
            j = src.find('\n', i)
            j = n if j < 0 else j
            res.append((line, src[i:j].rstrip('\r'), standalone))
            i = j; continue
        i += 1
    return res


class Gen:
    def __init__(self, src):
        self.src = src
        self.comments = scan_comments(src)
        self.ci = 0
        self.used = set()
        self.scopes = [{}]
        self.tmp = 0
        self.lines = []
        self.ind = 2
        self.vararg_n = []  # fixed-arg counts of the enclosing functions

    # ---------------------------------------------------------------- scopes
    def declare(self, name):
        base = name if name not in KEYWORDS else name + '_'
        cs = base
        k = 1
        while cs in self.used:
            k += 1; cs = '%s_%d' % (base, k)
        self.used.add(cs)
        self.scopes[-1][name] = cs
        return cs

    def lookup(self, name):
        for s in reversed(self.scopes):
            if name in s: return s[name]
        return None

    def newtmp(self):
        self.tmp += 1
        return '_t%d' % self.tmp

    def emit(self, text):
        self.lines.append('\t' * self.ind + text)

    # ---------------------------------------------------------------- comments
    def flush_before(self, line):
        while self.ci < len(self.comments) and self.comments[self.ci][0] < line:
            self.emit('//' + self.comments[self.ci][1][2:])
            self.ci += 1

    def trailing(self, line):
        out = ''
        while self.ci < len(self.comments) and self.comments[self.ci][0] == line and not self.comments[self.ci][2]:
            out += ' //' + self.comments[self.ci][1][2:]
            self.ci += 1
        return out

    # ---------------------------------------------------------------- expressions
    def is_multi(self, e):
        return (isinstance(e, (A.Call, A.Invoke, A.Varargs)) or type(e).__name__ == 'Dots') and not getattr(e, 'wrapped', False)

    def single(self, e):
        c, k = self.expr(e)
        if k == 'multi': return 'Lx.First(%s)' % c
        return c

    def args_list(self, es):
        """C# expression of an object?[] for a list of expressions (the last one may expand)."""
        if not es: return 'Lx.None'
        if self.is_multi(es[-1]):
            head = ', '.join(self.single(e) for e in es[:-1])
            tail = self.expr(es[-1])[0]
            if not head: return tail
            return 'Lx.Cat(new object?[] { %s }, %s)' % (head, tail)
        return 'new object?[] { %s }' % ', '.join(self.single(e) for e in es)

    def cond(self, e):
        if isinstance(e, A.ULNotOp): return '!(%s)' % self.cond(e.operand)
        if isinstance(e, A.AndLoOp): return '(%s && %s)' % (self.cond(e.left), self.cond(e.right))
        if isinstance(e, A.OrLoOp): return '(%s || %s)' % (self.cond(e.left), self.cond(e.right))
        if isinstance(e, A.TrueExpr): return 'true'
        if isinstance(e, (A.FalseExpr, A.Nil)): return 'false'
        c, k = self.expr(e)
        if k == 'bool': return c
        if k == 'multi': c = 'Lx.First(%s)' % c
        return 'Lx.Truthy(%s)' % c

    def expr(self, e):
        """(code, kind): kind 'obj' (object?), 'bool' (C# bool) or 'multi' (object?[])."""
        t = type(e)
        if t is A.Nil: return 'null', 'obj'
        if t is A.TrueExpr: return 'true', 'bool'
        if t is A.FalseExpr: return 'false', 'bool'
        if t is A.Number:
            v = float(e.n)
            return repr(v) if v == v and abs(v) != float('inf') else ('double.PositiveInfinity' if v > 0 else 'double.NaN'), 'obj'
        if t is A.String: return cs_string(e.s), 'obj'
        if t is A.Varargs or t.__name__ == 'Dots': return 'Lx.Rest(__a, %d)' % self.vararg_n[-1], 'multi'
        if t is A.Name:
            cs = self.lookup(e.id)
            if cs is not None: return cs, 'obj'
            return 'Lx.G[%s]' % cs_string(e.id), 'obj'
        if t is A.Index:
            o = self.single(e.value)
            if e.notation == A.IndexNotation.DOT: k = cs_string(e.idx.id)
            else: k = self.single(e.idx)
            return 'Lx.Index(%s, %s)' % (o, k), 'obj'
        if t is A.Call:
            return self.call(e), 'multi'
        if t is A.Invoke:
            args = e.args
            o = self.single(e.source)
            name = cs_string(e.func.id)
            if args and self.is_multi(args[-1]):
                return 'Lx.CallMA(%s, %s, %s)' % (o, name, self.args_list(args)), 'multi'
            return 'Lx.CallM(%s, %s%s)' % (o, name, ''.join(', ' + self.single(a) for a in args)), 'multi'
        if t is A.AnonymousFunction:
            return self.function(e.args, e.body, False), 'obj'
        if t is A.Table:
            return self.table(e), 'obj'
        if t is A.AndLoOp:
            return 'Lx.And(%s, () => %s)' % (self.single(e.left), self.single(e.right)), 'obj'
        if t is A.OrLoOp:
            return 'Lx.Or(%s, () => %s)' % (self.single(e.left), self.single(e.right)), 'obj'
        if t is A.ULNotOp: return '!(%s)' % self.cond(e.operand), 'bool'
        if t is A.UMinusOp: return 'Lx.Unm(%s)' % self.single(e.operand), 'obj'
        if t is A.ULengthOP: return 'Lx.Len(%s)' % self.single(e.operand), 'obj'
        bin_ops = {A.AddOp: 'Add', A.SubOp: 'Sub', A.MultOp: 'Mul', A.FloatDivOp: 'Div', A.ModOp: 'Mod', A.ExpoOp: 'Pow', A.Concat: 'Concat'}
        if t in bin_ops:
            return 'Lx.%s(%s, %s)' % (bin_ops[t], self.single(e.left), self.single(e.right)), 'obj'
        cmp_ops = {A.EqToOp: 'Lx.Eq(%s, %s)', A.NotEqToOp: '!Lx.Eq(%s, %s)', A.LessThanOp: 'Lx.Lt(%s, %s)', A.LessOrEqThanOp: 'Lx.Le(%s, %s)',
                   A.GreaterThanOp: 'Lx.Gt(%s, %s)', A.GreaterOrEqThanOp: 'Lx.Ge(%s, %s)'}
        if t in cmp_ops:
            return cmp_ops[t] % (self.single(e.left), self.single(e.right)), 'bool'
        raise Exception('expr ' + t.__name__ + ' line ' + str(getattr(getattr(e, 'first_token', None), 'line', '?')))

    def call(self, e):
        f = self.single(e.func)
        if e.args and self.is_multi(e.args[-1]):
            return 'Lx.CallA(%s, %s)' % (f, self.args_list(e.args))
        return 'Lx.Call(%s%s)' % (f, ''.join(', ' + self.single(a) for a in e.args))

    def table(self, e):
        kv = []
        pos = 0
        tail = None
        n = len(e.fields)
        for i, f in enumerate(e.fields):
            if f.key is None:
                pos += 1
                if i == n - 1 and self.is_multi(f.value):
                    tail = (self.expr(f.value)[0], pos)
                else:
                    kv.append('(%s.0, %s)' % (pos, self.single(f.value)))
            else:
                if isinstance(f.key, A.Name) and not f.between_brackets: k = cs_string(f.key.id)
                else: k = self.single(f.key)
                kv.append('(%s, %s)' % (k, self.single(f.value)))
        if tail: return 'Lx.TblM(%s, %d%s)' % (tail[0], tail[1], ''.join(', ' + x for x in kv))
        if not kv: return 'new LuaT()'
        return 'Lx.Tbl(%s)' % ', '.join(kv)

    def function(self, args, body, is_method):
        names = [a.id for a in args if isinstance(a, A.Name)]
        has_va = any(isinstance(a, A.Varargs) for a in args)
        if is_method: names = ['self'] + names
        self.scopes.append({})
        self.vararg_n.append(len(names))
        saved, self.lines = self.lines, []
        saved_ind = self.ind
        self.ind += 1
        for i, nm in enumerate(names):
            cs = self.declare(nm)
            self.emit('object? %s = Lx.Arg(__a, %d);' % (cs, i))
        self.block(body)
        self.emit('return Lx.None;')
        inner = self.lines
        self.lines = saved
        self.ind = saved_ind
        self.vararg_n.pop()
        self.scopes.pop()
        return 'new LuaFn( __a =>\n' + '\n'.join(['\t' * self.ind + '{'] + inner + ['\t' * self.ind + '} )'])

    # ---------------------------------------------------------------- statements
    def block(self, b):
        while not isinstance(b, list): b = b.body
        for s in b:
            self.stmt(s)

    def scoped(self, b):
        self.scopes.append({})
        self.ind += 1
        self.block(b)
        self.ind -= 1
        self.scopes.pop()

    def line_of(self, s):
        return s.first_token.line if getattr(s, 'first_token', None) else 0

    def emit_stmt(self, line, text):
        """Emit text (may be multi-line) with the trailing comment of its first line."""
        tr = self.trailing(line)
        parts = text.split('\n')
        parts[0] += tr
        for p in parts: self.emit(p)

    def target_set(self, tg, val):
        if isinstance(tg, A.Name):
            cs = self.lookup(tg.id)
            if cs is not None: return '%s = %s;' % (cs, val)
            return 'Lx.G[%s] = %s;' % (cs_string(tg.id), val)
        if isinstance(tg, A.Index):
            o = self.single(tg.value)
            k = cs_string(tg.idx.id) if tg.notation == A.IndexNotation.DOT else self.single(tg.idx)
            return 'Lx.SetIndex(%s, %s, %s);' % (o, k, val)
        raise Exception('target')

    def stmt(self, s):
        if type(s).__name__ == 'SemiColon': return
        line = self.line_of(s)
        self.flush_before(line)
        t = type(s)
        if t is A.Assign:
            if len(s.targets) == 1 and len(s.values) == 1:
                self.emit_stmt(line, self.target_set(s.targets[0], self.single(s.values[0])))
            else:
                tmp = self.newtmp()
                self.emit_stmt(line, 'var %s = %s;' % (tmp, self.args_list(s.values)))
                for i, tg in enumerate(s.targets):
                    self.emit(self.target_set(tg, 'Lx.At(%s, %d)' % (tmp, i)))
        elif t is A.LocalAssign:
            if len(s.targets) == 1 and len(s.values) == 1:
                v = self.single(s.values[0])
                cs = self.declare(s.targets[0].id)
                self.emit_stmt(line, 'object? %s = %s;' % (cs, v))
            elif not s.values:
                parts = [self.declare(tg.id) for tg in s.targets]
                self.emit_stmt(line, 'object? %s;' % ', '.join(p + ' = null' for p in parts))
            else:
                tmp = self.newtmp()
                self.emit_stmt(line, 'var %s = %s;' % (tmp, self.args_list(s.values)))
                for i, tg in enumerate(s.targets):
                    cs = self.declare(tg.id)
                    self.emit('object? %s = Lx.At(%s, %d);' % (cs, tmp, i))
        elif t is A.LocalFunction:
            cs = self.declare(s.name.id)
            self.emit_stmt(line, 'object? %s = null;' % cs)
            self.emit('%s = %s;' % (cs, self.function(s.args, s.body, False)))
        elif t is A.Function:
            fn = self.function(s.args, s.body, False)
            self.emit_stmt(line, self.target_set(s.name, fn))
        elif t is A.Method:
            fn = self.function(s.args, s.body, True)
            name = A.Index(idx=A.Name(s.name.id), value=s.source, notation=A.IndexNotation.DOT)
            self.emit_stmt(line, self.target_set(name, fn))
        elif t in (A.Call, A.Invoke):
            c = self.expr(s)[0]
            self.emit_stmt(line, c + ';')
        elif t is A.Return:
            vals = s.values if isinstance(s.values, list) else ([s.values] if s.values else [])
            if not vals: self.emit_stmt(line, 'return Lx.None;')
            elif len(vals) == 1 and self.is_multi(vals[0]): self.emit_stmt(line, 'return %s;' % self.expr(vals[0])[0])
            else: self.emit_stmt(line, 'return %s;' % self.args_list(vals))
        elif t is A.Break:
            self.emit_stmt(line, 'break;')
        elif t is A.Do:
            self.emit_stmt(line, '{')
            self.scoped(s.body)
            self.emit('}')
        elif t is A.While:
            self.emit_stmt(line, 'while ( %s )' % self.cond(s.test))
            self.emit('{')
            self.scoped(s.body)
            self.emit('}')
        elif t is A.Repeat:
            self.emit_stmt(line, 'while ( true )')
            self.emit('{')
            self.scopes.append({}); self.ind += 1
            self.block(s.body)
            self.emit('if ( %s ) break;' % self.cond(s.test))
            self.ind -= 1; self.scopes.pop()
            self.emit('}')
        elif t is A.If:
            self.if_chain(s, line, False)
        elif t is A.Fornum:
            a, b = self.single(s.start), self.single(s.stop)
            st = self.single(s.step) if not isinstance(s.step, int) else '%d.0' % s.step
            i, e, step = self.newtmp(), self.newtmp(), self.newtmp()
            self.emit_stmt(line, '{')
            self.emit('\tdouble %s = Lx.N(%s), %s = Lx.N(%s), %s = Lx.N(%s);' % (i, a, e, b, step, st))
            self.emit('\tfor ( ; %s > 0 ? %s <= %s : %s >= %s; %s += %s )' % (step, i, e, i, e, i, step))
            self.emit('\t{')
            self.scopes.append({}); self.ind += 2
            cs = self.declare(s.target.id)
            self.emit('object? %s = %s;' % (cs, i))
            self.block(s.body)
            self.ind -= 2; self.scopes.pop()
            self.emit('\t}')
            self.emit('}')
        elif t is A.Forin:
            names = [x.id for x in s.targets]
            it = self.args_list(s.iter)
            tmp = self.newtmp()
            self.emit_stmt(line, 'foreach ( var %s in Lx.ForIn(%s, %d) )' % (tmp, it, len(names)))
            self.emit('{')
            self.scopes.append({}); self.ind += 1
            for i, nm in enumerate(names):
                cs = self.declare(nm)
                self.emit('object? %s = %s[%d];' % (cs, tmp, i))
            self.block(s.body)
            self.ind -= 1; self.scopes.pop()
            self.emit('}')
        else:
            raise Exception('stmt ' + t.__name__ + ' line ' + str(line))

    def if_chain(self, s, line, is_else_if):
        self.emit_stmt(line, ('else if' if is_else_if else 'if') + ' ( %s )' % self.cond(s.test))
        self.emit('{')
        self.scoped(s.body)
        self.emit('}')
        o = s.orelse
        if o is None or (isinstance(o, list) and not o): return
        if isinstance(o, (A.If, A.ElseIf)):
            self.flush_before(self.line_of(o))
            self.if_chain(o, self.line_of(o), True)
        else:
            self.emit('else')
            self.emit('{')
            self.scoped(o)
            self.emit('}')


def main():
    path, cls, inc = sys.argv[1], sys.argv[2], sys.argv[3]
    src = open(path, encoding='latin-1').read()
    tree = ast.parse(src)
    g = Gen(src)
    g.vararg_n.append(0)
    g.block(tree.body)
    g.flush_before(10 ** 9)
    out = ['// Translated from %s by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).' % inc,
           '// Regenerate with the script instead of editing this file.',
           '#nullable enable',
           'namespace Wire;', '',
           'public static class %s' % cls, '{',
           '\tpublic static void Load()', '\t{']
    out += g.lines
    out += ['\t}', '}', '']
    sys.stdout.write('\n'.join(out))

main()

# usage: python3 -I fuzz.py <outdir> <count> [seed]  -> writes <outdir>/NNNN.txt and <outdir>/list.txt
# Random E2-ish snippets from fragments that hit tokenizer/parser/preprocessor edge cases.
import os, random, sys
out, count = sys.argv[1], int(sys.argv[2])
rnd = random.Random(int(sys.argv[3]) if len(sys.argv) > 3 else 1)
frags = [
 "0x", "0xFF", "0xZ", "0b", "0b101", "0b2", "0b1x", "12", "1.", "1.5", "1.5e3", "1e", "1e+", "1e5", "12j", "3i", "3.5k", "3ja", "4ib", "0x1G", "99999999999",
 "\"", "\"abc\"", "\"a\\n\"", "\"\\q\"", "\"\\ \"", "\"\\G\"", "\"\\u{41}\"", "\"\\u{}\"", "\"\\u41\"", "\"\\u{4G}\"", "\"\\u{110000}\"", "\"\\u{123456789}\"", "\"\\x4\"", "\"\\x41\"", "\"\\\\\"", "\"\n\"", "\"\\", "\xe9", "\xc3\xa9",
 "#", "#foo", "#include", "#include \"a\"", "#ifdef x", "#else", "#endif", "#ifndef y", "#error", "#define foo(x) x",
 "@name x", "@inputs A:number B:string", "@outputs O:number", "@persist P:array", "@trigger all", "@trigger none", "@model x.mdl", "@strict", "@autoupdate", "@name", "@bogus",
 "if", "elseif", "else", "while", "for", "foreach", "break", "continue", "return", "local", "let", "const", "switch", "case", "default", "function", "event", "try", "catch", "do", "true", "false", "void",
 "X", "Foo", "_", "_X", "_FOO_1", "foo", "number", "string", "array", "table", "vector", "normal", "Var", "A", "B", "Z",
 "(", ")", "{", "}", "[", "]", ",", ";", ":", "?", "?:", ".", "..", "...", "=", "==", "!=", "!", "~", "$", "->", "+", "++", "+=", "-", "--", "-=", "*", "*=", "/", "/=", "^", "%", "<", "<=", "<<", ">", ">=", ">>", "&", "&&", "|", "||", "^^", "&&&",
 " ", " ", " ", "\n", "\t", "\n\n", "\r", "\r\n", "\x01", "`", "'", "\\", "@", "\xff",
 "# line comment", "#[ block ]#", "#[ unterminated", "]#", "#[\n multi \n]#",
 "foo()", "Foo()", "foo(1,2)", "X:foo()", "X[1]", "X[1,number]", "X=5", "local X=5", "X=Y=Z=5", "if(1){}", "while(1){break}", "for(I=1,10){}", "foreach(K,V:number=T){}", "function f(){}", "function number f(N:number){return N}",
 "event tick(){}", "switch(1){case 1,break default,break}", "try{}catch(E){}", "array(1,2)", "table(1=2)", "function(){}", "function(X:number){}", "_FOO", "~X", "$X", "->X", "-X", "!X", "X?Y:Z", "X?:Y", "(X)", "\"s\"", "X++", "X--", "X +=1", "X ++", "return", "return void", "return 1", "A.B", "A[B,C]=D", "Ä",
]
os.makedirs(out, exist_ok=True)
paths = []
for i in range(count):
    n = rnd.randint(1, 14)
    seps = ["", " ", "\n", ","]
    code = "".join(rnd.choice(frags) + rnd.choice(seps) for _ in range(n))
    p = os.path.join(out, "%05d.txt" % i)
    with open(p, "wb") as f: f.write(code.encode("latin1"))
    paths.append(p)
with open(os.path.join(out, "list.txt"), "w") as f: f.write("\n".join(paths) + "\n")

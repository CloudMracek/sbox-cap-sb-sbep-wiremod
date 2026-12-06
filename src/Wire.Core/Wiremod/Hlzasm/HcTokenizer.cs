// Translated from wire/client/hlzasm/hc_tokenizer.lua by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).
// Regenerate with the script instead of editing this file.
#nullable enable
namespace Wire;

public static class HcTokenizer
{
	public static void Load()
	{
		//------------------------------------------------------------------------------
		// HCOMP / HL-ZASM compiler
		//
		// Tokenizer
		//------------------------------------------------------------------------------
		//------------------------------------------------------------------------------
		// All symbols (tokens) recognized by parser
		Lx.SetIndex(Lx.G["HCOMP"], "TOKEN_TEXT", new LuaT());
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "IDENT", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, new LuaT()))); // ABCDEFGHIJKLMNOPQRSTUVWXYZ abcdefghijklmnopqrstuvwxyz _
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "NUMBER", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, new LuaT()))); // 0123456789
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "LPAREN", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "(")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "RPAREN", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, ")")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "LBRACKET", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "{")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "RBRACKET", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "}")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "LSUBSCR", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "[")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "RSUBSCR", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "]")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "COLON", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, ";")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "DCOLON", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, ":")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "HASH", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "#")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "TIMES", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "*")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "SLASH", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "/")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "MODULUS", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "%")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "PLUS", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "+")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "MINUS", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "-")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "AND", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "&")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "OR", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "|")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "XOR", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "^")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "POWER", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "^^")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "INC", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "++")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "DEC", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "--")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "SHL", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "<<")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "SHR", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, ">>")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "EQL", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "==")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "NEQ", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "!=")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "LEQ", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "<=")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "LSS", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "<")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "GEQ", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, ">=")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "GTR", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, ">")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "NOT", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "!")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "EQUAL", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "=")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "LAND", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "&&")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "LOR", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "||")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "EQLADD", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "+=")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "EQLSUB", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "-=")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "EQLMUL", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "*=")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "EQLDIV", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "/=")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "COMMA", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, ",")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "DOT", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, ".")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "GOTO", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "GOTO")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "FOR", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "FOR")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "IF", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "IF")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "ELSE", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "ELSE")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "WHILE", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "WHILE")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "DO", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "DO")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "SWITCH", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "SWITCH")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "CASE", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "CASE")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "CONST", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "CONST")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "RETURN", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "RETURN")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "BREAK", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "BREAK")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "CONTINUE", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "CONTINUE")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "EXPORT", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "EXPORT")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "INLINE", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "INLINE")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "FORWARD", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "FORWARD")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "LREGISTER", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "REGISTER")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "STRUCT", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "STRUCT")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "DB", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "DB")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "ALLOC", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "ALLOC")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "VECTOR", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "SCALAR"), (2.0, "VECTOR1F"), (3.0, "VECTOR2F"), (4.0, "UV"), (5.0, "VECTOR3F"), (6.0, "VECTOR4F"), (7.0, "COLOR"), (8.0, "VEC1F"), (9.0, "VEC2F"), (10.0, "VEC3F"), (11.0, "VEC4F"), (12.0, "MATRIX")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "STRALLOC", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "STRING")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "DB", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "DB")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "DEFINE", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "DEFINE")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "CODE", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "CODE")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "DATA", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "DATA")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "ORG", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "ORG")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "OFFSET", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "OFFSET")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "TYPE", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "VOID"), (2.0, "FLOAT"), (3.0, "CHAR"), (4.0, "INT48"), (5.0, "VECTOR")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "USERTYPE", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, new LuaT())));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "PRESERVE", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "PRESERVE")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "ZAP", Lx.Tbl((1.0, Lx.Tbl((1.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "ZAP")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "REGISTER", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "EAX"), (2.0, "EBX"), (3.0, "ECX"), (4.0, "EDX"), (5.0, "ESI"), (6.0, "EDI"), (7.0, "ESP"), (8.0, "EBP")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "SEGMENT", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "CS"), (2.0, "SS"), (3.0, "DS"), (4.0, "ES"), (5.0, "GS"), (6.0, "FS"), (7.0, "KS"), (8.0, "LS")))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "OPCODE", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, new LuaT()))); // mov, cmp, etc...
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "COMMENT1", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "//"))))); // comment 1
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "COMMENT2", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "/*"))))); // comment 2
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "COMMENT3", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, Lx.Tbl((1.0, "*/"))))); // comment 3
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "MACRO", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, new LuaT()))); // preprocessor macro
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "STRING", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, new LuaT()))); // buffer of chars
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "CHAR", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, new LuaT()))); // single character
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "EOF", Lx.Tbl((1.0, Lx.Tbl((1.0, "ZASM"), (2.0, "HLZASM"))), (2.0, new LuaT()))); // end of file
		// Add ZCPU ports
		{
			double _t1 = Lx.N(0.0), _t2 = Lx.N(1023.0), _t3 = Lx.N(1.0);
			for ( ; _t3 > 0 ? _t1 <= _t2 : _t1 >= _t2; _t1 += _t3 )
			{
				object? port = _t1;
				Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "REGISTER"), 2.0), Lx.Add(1024.0, port), Lx.Concat("PORT", port));
			}
		}
		// Add extended registers
		{
			double _t4 = Lx.N(0.0), _t5 = Lx.N(31.0), _t6 = Lx.N(1.0);
			for ( ; _t6 > 0 ? _t4 <= _t5 : _t4 >= _t5; _t4 += _t6 )
			{
				object? reg = _t4;
				Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "REGISTER"), 2.0), Lx.Add(96.0, reg), Lx.Concat("R", reg));
			}
		}
		//------------------------------------------------------------------------------
		// Generate table of all possible tokens
		Lx.SetIndex(Lx.G["HCOMP"], "TOKEN", new LuaT());
		Lx.SetIndex(Lx.G["HCOMP"], "TOKENSET", new LuaT()); // Manuallly defined sets of tokens
		Lx.SetIndex(Lx.G["HCOMP"], "TOKEN_NAME", new LuaT());
		Lx.SetIndex(Lx.G["HCOMP"], "TOKEN_NAME2", new LuaT());
		object? IDX = 1.0;
		foreach ( var _t7 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT")), 2) )
		{
			object? tokenName = _t7[0];
			object? tokenData = _t7[1];
			Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN"), tokenName, IDX);
			Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_NAME"), IDX, tokenName);
			Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKEN_NAME2"), IDX, new LuaT());
			foreach ( var _t8 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(tokenData, 2.0)), 2) )
			{
				object? k = _t8[0];
				object? v = _t8[1];
				Lx.SetIndex(Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN_NAME2"), IDX), k, v);
			}
			IDX = Lx.Add(IDX, 1.0);
		}
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKENSET"), "OPERATORS", Lx.Tbl((1.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "LPAREN")), (2.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "RPAREN")), (3.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "LSUBSCR")), (4.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "RSUBSCR")), (5.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "TIMES")), (6.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "SLASH")), (7.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "MODULUS")), (8.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "PLUS")), (9.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "MINUS")), (10.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "AND")), (11.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "OR")), (12.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "XOR")), (13.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "POWER")), (14.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "INC")), (15.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "DEC")), (16.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "SHL")), (17.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "SHR")), (18.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQL")), (19.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "NEQ")), (20.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "LEQ")), (21.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "LSS")), (22.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "GEQ")), (23.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "GTR")), (24.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "NOT")), (25.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQUAL")), (26.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "LAND")), (27.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "LOR")), (28.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQLADD")), (29.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQLSUB")), (30.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQLMUL")), (31.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQLDIV")), (32.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "DOT"))));
		Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "TOKENSET"), "ASSIGNMENT", Lx.Tbl((1.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQUAL")), (2.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQLADD")), (3.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQLSUB")), (4.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQLMUL")), (5.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "EQLDIV"))));
		// Create lookup tables for faster parsing
		Lx.SetIndex(Lx.G["HCOMP"], "PARSER_LOOKUP", new LuaT());
		foreach ( var _t9 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT")), 2) )
		{
			object? symID = _t9[0];
			object? symList = _t9[1];
			foreach ( var _t10 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(symList, 1.0)), 2) )
			{
				object? _ = _t10[0];
				object? languageName = _t10[1];
				Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "PARSER_LOOKUP"), languageName, Lx.Or(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_LOOKUP"), languageName), () => new LuaT()));
				foreach ( var _t11 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(symList, 2.0)), 2) )
				{
					object? symSubID = _t11[0];
					object? symText = _t11[1];
					if ( Lx.Eq(symID, "VECTOR") ) // Special case for vector symbols
					{
						Lx.SetIndex(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_LOOKUP"), languageName), symText, Lx.Tbl((1.0, symText), (2.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), symID))));
					}
					else
					{
						Lx.SetIndex(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_LOOKUP"), languageName), symText, Lx.Tbl((1.0, symSubID), (2.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), symID))));
					}
				}
			}
		}
		// Create lookup table for symbols and double-character tokens
		Lx.SetIndex(Lx.G["HCOMP"], "PARSER_SYMBOLS", new LuaT());
		Lx.SetIndex(Lx.G["HCOMP"], "PARSER_DBCHAR", new LuaT());
		foreach ( var _t12 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT")), 2) )
		{
			object? symID_2 = _t12[0];
			object? symList_2 = _t12[1];
			object? languages = Lx.Index(symList_2, 1.0);
			object? symText_2 = Lx.Or(Lx.Index(Lx.Index(symList_2, 2.0), 1.0), () => "");
			if ( Lx.Eq(Lx.Len(symText_2), 2.0) )
			{
				object? char1 = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), symText_2, 1.0, 1.0));
				object? char2 = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), symText_2, 2.0, 2.0));
				foreach ( var _t13 in Lx.ForIn(Lx.Call(Lx.G["pairs"], languages), 2) )
				{
					object? __2 = _t13[0];
					object? lang = _t13[1];
					Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "PARSER_DBCHAR"), lang, Lx.Or(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_DBCHAR"), lang), () => new LuaT()));
					Lx.SetIndex(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_DBCHAR"), lang), char1, Lx.Or(Lx.Index(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_DBCHAR"), lang), char1), () => new LuaT()));
					Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_DBCHAR"), lang), char1), char2, true);
				}
			}
			if ( Lx.Eq(Lx.Len(symText_2), 1.0) )
			{
				foreach ( var _t14 in Lx.ForIn(Lx.Call(Lx.G["pairs"], languages), 2) )
				{
					object? __3 = _t14[0];
					object? lang_2 = _t14[1];
					Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "PARSER_SYMBOLS"), lang_2, Lx.Or(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_SYMBOLS"), lang_2), () => new LuaT()));
					Lx.SetIndex(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_SYMBOLS"), lang_2), symText_2, true);
				}
			}
		}
		Lx.SetIndex(Lx.G["HCOMP"], "RemoveTokenizerOpcodes", new LuaFn( __a =>
				{
					object? self = Lx.Arg(__a, 0);
					object? indexes = Lx.Arg(__a, 1);
					// Remove opcodes from the lookup table
					foreach ( var _t15 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.Index(Lx.Index(self, "TOKEN_TEXT"), "OPCODE"), 1.0)), 2) )
					{
						object? __4 = _t15[0];
						object? languageName_2 = _t15[1];
						Lx.SetIndex(Lx.Index(self, "PARSER_LOOKUP"), languageName_2, Lx.Or(Lx.Index(Lx.Index(self, "PARSER_LOOKUP"), languageName_2), () => new LuaT()));
						foreach ( var _t16 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], indexes), 2) )
						{
							object? __5 = _t16[0];
							object? index = _t16[1];
							Lx.SetIndex(Lx.Index(Lx.Index(self, "PARSER_LOOKUP"), languageName_2), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), Lx.Index(Lx.Index(Lx.Index(Lx.G["CPULib"], "InstructionTable"), index), "Mnemonic"))), null);
						}
					}
					return Lx.None;
				} ));
		Lx.SetIndex(Lx.G["HCOMP"], "RegenerateTokenizerOpcodes", new LuaFn( __a =>
				{
					object? self_2 = Lx.Arg(__a, 0);
					// Add opcodes to the lookup table
					foreach ( var _t17 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN_TEXT"), "OPCODE"), 1.0)), 2) )
					{
						object? __6 = _t17[0];
						object? languageName_3 = _t17[1];
						Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "PARSER_LOOKUP"), languageName_3, Lx.Or(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_LOOKUP"), languageName_3), () => new LuaT()));
						foreach ( var _t18 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.G["HCOMP"], "OpcodeNumber")), 2) )
						{
							object? opcodeName = _t18[0];
							object? opcodeNo = _t18[1];
							Lx.SetIndex(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_LOOKUP"), languageName_3), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), opcodeName)), Lx.Tbl((1.0, opcodeName), (2.0, Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN"), "OPCODE"))));
						}
					}
					return Lx.None;
				} ));
		Lx.CallM(Lx.G["HCOMP"], "RegenerateTokenizerOpcodes");
		//------------------------------------------------------------------------------
		// Skip a single file in input
		Lx.SetIndex(Lx.G["HCOMP"], "nextFile", new LuaFn( __a =>
				{
					object? self_3 = Lx.Arg(__a, 0);
					Lx.Call(Lx.Index(Lx.G["table"], "remove"), Lx.Index(self_3, "Code"), 1.0);
					if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_3, "Code"), 1.0))) )
					{
						Lx.SetIndex(Lx.Index(self_3, "Code"), 1.0, Lx.Tbl(("Text", ""), ("Line", 1.0), ("Col", 1.0), ("File", "internal error"), ("NextCharPos", 1.0)));
					}
					return Lx.None;
				} ));
		// Return next character
		Lx.SetIndex(Lx.G["HCOMP"], "getChar", new LuaFn( __a =>
				{
					object? self_4 = Lx.Arg(__a, 0);
					object? pos = Lx.Index(Lx.Index(Lx.Index(self_4, "Code"), 1.0), "NextCharPos");
					object? char_ = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), Lx.Index(Lx.Index(Lx.Index(self_4, "Code"), 1.0), "Text"), pos, pos));
					if ( Lx.Eq(char_, "") )
					{
						Lx.CallM(self_4, "nextFile");
						char_ = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), Lx.Index(Lx.Index(Lx.Index(self_4, "Code"), 1.0), "Text"), pos, pos));
					}
					return new object?[] { char_ };
					return Lx.None;
				} ));
		// Skip current char
		Lx.SetIndex(Lx.G["HCOMP"], "nextChar", new LuaFn( __a =>
				{
					object? self_5 = Lx.Arg(__a, 0);
					object? code = Lx.Index(Lx.Index(self_5, "Code"), 1.0);
					object? pos_2 = Lx.Index(code, "NextCharPos");
					if ( Lx.Gt(pos_2, Lx.Len(Lx.Index(code, "Text"))) )
					{
						Lx.CallM(self_5, "nextFile");
					}
					else
					{
						object? char__2 = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), Lx.Index(code, "Text"), pos_2, pos_2));
						if ( Lx.Eq(char__2, "\n") )
						{
							Lx.SetIndex(code, "Line", Lx.Add(Lx.Index(code, "Line"), 1.0));
							Lx.SetIndex(code, "Col", 1.0);
						}
						else
						{
							Lx.SetIndex(code, "Col", Lx.Add(Lx.Index(code, "Col"), 1.0));
						}
						Lx.SetIndex(code, "NextCharPos", Lx.Add(pos_2, 1.0));
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Tokenize the code
		Lx.SetIndex(Lx.G["HCOMP"], "Tokenize", new LuaFn( __a =>
				{
					object? self_6 = Lx.Arg(__a, 0);
					object? TOKEN = Lx.Index(self_6, "TOKEN");
					// Skip whitespaces
					while ( (((Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), " ") || Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "\t")) || Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "\n")) || Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "\r")) )
					{
						Lx.CallM(self_6, "nextChar");
					}
					// Read token position
					object? tokenPosition = Lx.Tbl(("Line", Lx.Index(Lx.Index(Lx.Index(self_6, "Code"), 1.0), "Line")), ("Col", Lx.Index(Lx.Index(Lx.Index(self_6, "Code"), 1.0), "Col")), ("File", Lx.Index(Lx.Index(Lx.Index(self_6, "Code"), 1.0), "File")), ("ParentFile", Lx.Index(Lx.Index(Lx.Index(self_6, "Code"), 1.0), "ParentFile")));
					// Check for end of file
					if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "") )
					{
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_6, "Tokens"), Lx.Tbl(("Type", Lx.Index(TOKEN, "EOF")), ("Data", null), ("Position", tokenPosition)));
						return new object?[] { false };
					}
					// Is it a preprocessor macro
					if ( (Lx.Eq(Lx.Index(Lx.Index(Lx.Index(self_6, "Code"), 1.0), "Col"), 1.0) && Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "#")) )
					{
						object? macroLine = "";
						while ( (!Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "") && !Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "\n")) )
						{
							macroLine = Lx.Concat(macroLine, Lx.First(Lx.CallM(self_6, "getChar")));
							Lx.CallM(self_6, "nextChar");
						}
						// Parse it
						Lx.CallM(self_6, "ParsePreprocessMacro", macroLine, tokenPosition);
						return new object?[] { true };
					}
					// If still inside IFDEF, do not parse what follows
					if ( Lx.Eq(Lx.Index(Lx.Index(self_6, "IFDEFLevel"), Lx.Len(Lx.Index(self_6, "IFDEFLevel"))), true) )
					{
						Lx.CallM(self_6, "nextChar");
						return new object?[] { true };
					}
					// Is it a string
					if ( (Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "'") || Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "\"")) )
					{
						object? stringType = Lx.First(Lx.CallM(self_6, "getChar"));
						Lx.CallM(self_6, "nextChar"); // Skip leading character
						object? fetchString = "";
						while ( (Lx.Le(Lx.Index(Lx.Index(Lx.Index(self_6, "Code"), 1.0), "NextCharPos"), Lx.Len(Lx.Index(Lx.Index(Lx.Index(self_6, "Code"), 1.0), "Text"))) && !Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), stringType)) )
						{
							if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "\\") )
							{
								Lx.CallM(self_6, "nextChar");
								if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "'") )
								{
									fetchString = Lx.Concat(fetchString, "'");
								}
								else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "\"") )
								{
									fetchString = Lx.Concat(fetchString, "\"");
								}
								else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "a") )
								{
									fetchString = Lx.Concat(fetchString, "\u0007");
								}
								else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "b") )
								{
									fetchString = Lx.Concat(fetchString, "\u0008");
								}
								//        elseif self:getChar() == "c"  then fetchString = fetchString .. "\c"
								else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "f") )
								{
									fetchString = Lx.Concat(fetchString, "\u000c");
								}
								else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "r") )
								{
									fetchString = Lx.Concat(fetchString, "\r");
								}
								else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "n") )
								{
									fetchString = Lx.Concat(fetchString, "\n");
								}
								else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "t") )
								{
									fetchString = Lx.Concat(fetchString, "\t");
								}
								else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "v") )
								{
									fetchString = Lx.Concat(fetchString, "\u000b");
								}
								else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "0") )
								{
									fetchString = Lx.Concat(fetchString, "\u0000");
								}
								Lx.CallM(self_6, "nextChar");
							}
							else if ( Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "\n") )
							{
								Lx.CallM(self_6, "Error", Lx.Concat("Missing terminating ", Lx.Concat(stringType, " character")), Lx.Index(tokenPosition, "Line"), Lx.Index(tokenPosition, "Col"), Lx.Index(tokenPosition, "File"));
							}
							else
							{
								fetchString = Lx.Concat(fetchString, Lx.First(Lx.CallM(self_6, "getChar")));
								Lx.CallM(self_6, "nextChar");
							}
						}
						Lx.CallM(self_6, "nextChar"); // Skip trailing character
						if ( (Lx.Eq(stringType, "'") && Lx.Eq(Lx.Len(fetchString), 1.0)) )
						{
							Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_6, "Tokens"), Lx.Tbl(("Type", Lx.Index(TOKEN, "CHAR")), ("Data", Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "byte"), fetchString))), ("Position", tokenPosition)));
						}
						else
						{
							//if stringType == "'" then
							//  self:Warning("Using character definition syntax for defining a string - might cause problems")
							//end
							Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_6, "Tokens"), Lx.Tbl(("Type", Lx.Index(TOKEN, "STRING")), ("Data", fetchString), ("Position", tokenPosition)));
						}
						return new object?[] { true };
					}
					// Fetch entire token
					object? token = "";
					while ( Lx.Truthy(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), Lx.First(Lx.CallM(self_6, "getChar")), "[%w_.@]"))) )
					{
						token = Lx.Concat(token, Lx.First(Lx.CallM(self_6, "getChar")));
						Lx.CallM(self_6, "nextChar");
					}
					// Check if token was redefined
					if ( (!Lx.Eq(token, "") && Lx.Truthy(Lx.Index(Lx.Index(self_6, "Defines"), token))) )
					{
						if ( Lx.Eq(token, "__FILE__") )
						{
							Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_6, "Tokens"), Lx.Tbl(("Type", Lx.Index(TOKEN, "STRING")), ("Data", Lx.Index(tokenPosition, "File")), ("Position", tokenPosition)));
							return new object?[] { true };
						}
						else if ( Lx.Eq(token, "__LINE__") )
						{
							Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_6, "Tokens"), Lx.Tbl(("Type", Lx.Index(TOKEN, "STRING")), ("Data", Lx.First(Lx.Call(Lx.G["tostring"], Lx.Index(tokenPosition, "Line")))), ("Position", tokenPosition)));
							return new object?[] { true };
						}
						else
						{
							token = Lx.Index(Lx.Index(self_6, "Defines"), token);
						}
					}
					object? is_symbol = false;
					// If no alphanumeric token fetched, try to fetch the special-character ones
					if ( Lx.Eq(token, "") )
					{
						token = Lx.First(Lx.CallM(self_6, "getChar"));
						Lx.CallM(self_6, "nextChar");
						if ( (Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_DBCHAR"), Lx.Index(Lx.Index(self_6, "Settings"), "CurrentLanguage")), token)) && Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_DBCHAR"), Lx.Index(Lx.Index(self_6, "Settings"), "CurrentLanguage")), token), Lx.First(Lx.CallM(self_6, "getChar"))))) )
						{
							object? curChar = Lx.First(Lx.CallM(self_6, "getChar"));
							token = Lx.Concat(token, curChar);
							Lx.CallM(self_6, "nextChar");
							if ( Lx.Eq(token, "//") ) // Line comment
							{
								while ( (!Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "") && !Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "\n")) )
								{
									Lx.CallM(self_6, "nextChar");
								}
								return new object?[] { true };
							}
							else if ( Lx.Eq(token, "/*") ) // Block comment open
							{
								while ( !Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "") )
								{
									object? curChar_2 = Lx.First(Lx.CallM(self_6, "getChar"));
									Lx.CallM(self_6, "nextChar");
									if ( (Lx.Eq(curChar_2, "*") && Lx.Eq(Lx.First(Lx.CallM(self_6, "getChar")), "/")) )
									{
										Lx.CallM(self_6, "nextChar");
										return new object?[] { true };
									}
								}
								// Error in tokenizing
								Lx.CallM(self_6, "Error", "Comment block not closed (reached end of file)", Lx.Index(tokenPosition, "Line"), Lx.Index(tokenPosition, "Col"), Lx.Index(tokenPosition, "File"));
								return new object?[] { true };
							}
							else if ( Lx.Eq(token, "*/") ) // Block comment end (returns error token)
							{
								Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_6, "Tokens"), Lx.Tbl(("Type", Lx.Index(TOKEN, "COMMENT3")), ("Position", tokenPosition)));
								return new object?[] { true };
							}
							// Else it's a two-character symbol token
							is_symbol = true;
						}
						else if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(Lx.G["HCOMP"], "PARSER_SYMBOLS"), Lx.Index(Lx.Index(self_6, "Settings"), "CurrentLanguage")), token)) )
						{
							// It's a one-character symbol token
							is_symbol = true;
						}
						else
						{
							// We have no idea what this is (it's not an identifier character, nor a recognized symbol)
							Lx.CallM(self_6, "Error", Lx.Concat("Unknown character '", Lx.Concat(token, "'")), Lx.Index(tokenPosition, "Line"), Lx.Index(tokenPosition, "Col"), Lx.Index(tokenPosition, "File"));
						}
					}
					Lx.Call(Lx.G["assert"], !Lx.Eq(token, ""));
					// Determine which token it is
					object? tokenLookupTable = Lx.Index(Lx.Index(Lx.Index(self_6, "PARSER_LOOKUP"), Lx.Index(Lx.Index(self_6, "Settings"), "CurrentLanguage")), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), token)));
					if ( Lx.Truthy(tokenLookupTable) )
					{
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_6, "Tokens"), Lx.Tbl(("Type", Lx.Index(tokenLookupTable, 2.0)), ("Data", Lx.Index(tokenLookupTable, 1.0)), ("Position", tokenPosition)));
						return new object?[] { true };
					}
					if ( Lx.Truthy(is_symbol) )
					{
						// If we get here something is weird, because why would a symbol be in PARSER_DBCHARS or PARSER_SYMBOLS but not in PARSER_LOOKUP?
						Lx.CallM(self_6, "Error", Lx.Concat("Unknown symbol '", Lx.Concat(token, "'")), Lx.Index(tokenPosition, "Line"), Lx.Index(tokenPosition, "Col"), Lx.Index(tokenPosition, "File"));
					}
					// Maybe its a number
					if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["tonumber"], token))) )
					{
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_6, "Tokens"), Lx.Tbl(("Type", Lx.Index(TOKEN, "NUMBER")), ("Data", Lx.First(Lx.Call(Lx.G["tonumber"], token))), ("Position", tokenPosition)));
						return new object?[] { true };
					}
					// Wow it must have been ident afterall
					Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_6, "Tokens"), Lx.Tbl(("Type", Lx.Index(TOKEN, "IDENT")), ("Data", token), ("Position", tokenPosition)));
					return new object?[] { true };
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Print a string of tokens as an expression
		Lx.SetIndex(Lx.G["HCOMP"], "PrintTokens", new LuaFn( __a =>
				{
					object? self_7 = Lx.Arg(__a, 0);
					object? tokenList = Lx.Arg(__a, 1);
					object? text = "";
					if ( !(Lx.Truthy(Lx.First(Lx.Call(Lx.G["istable"], tokenList)))) )
					{
						Lx.Call(Lx.G["error"], Lx.Concat("[global 1:1] Internal error 516 (", Lx.Concat(tokenList, ")")));
					}
					foreach ( var _t19 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], tokenList), 2) )
					{
						object? __7 = _t19[0];
						object? token_2 = _t19[1];
						if ( (Lx.Eq(Lx.Index(token_2, "Type"), Lx.Index(Lx.Index(self_7, "TOKEN"), "NUMBER")) || Lx.Eq(Lx.Index(token_2, "Type"), Lx.Index(Lx.Index(self_7, "TOKEN"), "OPCODE"))) )
						{
							text = Lx.Concat(text, Lx.Index(token_2, "Data"));
						}
						else if ( Lx.Eq(Lx.Index(token_2, "Type"), Lx.Index(Lx.Index(self_7, "TOKEN"), "IDENT")) )
						{
							if ( Lx.Truthy(Lx.Index(Lx.Index(self_7, "Settings"), "GenerateLibrary")) )
							{
								if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_7, "LabelLookup"), Lx.Index(token_2, "Data")))) )
								{
									Lx.SetIndex(Lx.Index(self_7, "LabelLookup"), Lx.Index(token_2, "Data"), Lx.Concat("_", Lx.Index(self_7, "LabelLookupCounter")));
									Lx.SetIndex(self_7, "LabelLookupCounter", Lx.Add(Lx.Index(self_7, "LabelLookupCounter"), 1.0));
								}
								text = Lx.Concat(text, Lx.Index(Lx.Index(self_7, "LabelLookup"), Lx.Index(token_2, "Data")));
							}
							else
							{
								text = Lx.Concat(text, Lx.Index(token_2, "Data"));
							}
						}
						else if ( Lx.Eq(Lx.Index(token_2, "Type"), Lx.Index(Lx.Index(self_7, "TOKEN"), "STRING")) )
						{
							text = Lx.Concat(text, Lx.Concat("\"", Lx.Concat(Lx.Index(token_2, "Data"), "\"")));
						}
						else if ( Lx.Eq(Lx.Index(token_2, "Type"), Lx.Index(Lx.Index(self_7, "TOKEN"), "CHAR")) )
						{
							if ( Lx.Ge(Lx.Index(token_2, "Data"), 32.0) )
							{
								text = Lx.Concat(text, Lx.Concat("'", Lx.Concat(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "char"), Lx.Index(token_2, "Data"))), "'")));
							}
							else
							{
								text = Lx.Concat(text, Lx.Concat("'\\", Lx.Concat(Lx.Index(token_2, "Data"), "'")));
							}
						}
						else
						{
							text = Lx.Concat(text, Lx.Or(Lx.Index(Lx.Index(Lx.Index(self_7, "TOKEN_NAME2"), Lx.Index(token_2, "Type")), Lx.Or(Lx.Index(token_2, "Data"), () => 1.0)), () => "<?>"));
						}
					}
					return new object?[] { text };
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Expects next token to be tok, otherwise will raise an error
		Lx.SetIndex(Lx.G["HCOMP"], "ExpectToken", new LuaFn( __a =>
				{
					object? self_8 = Lx.Arg(__a, 0);
					object? tok = Lx.Arg(__a, 1);
					if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_8, "Tokens"), Lx.Index(self_8, "CurrentToken")))) )
					{
						if ( Lx.Eq(tok, Lx.Index(Lx.Index(self_8, "TOKEN"), "EOF")) )
						{
							Lx.CallM(self_8, "Error", Lx.Concat("Expected ", Lx.Concat(Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN_NAME"), tok), Lx.Concat(", got ", Lx.Concat(Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN_NAME"), Lx.Index(Lx.Index(self_8, "TOKEN"), "EOF")), " instead")))));
						}
					}
					if ( Lx.Eq(Lx.Index(Lx.Index(Lx.Index(self_8, "Tokens"), Lx.Index(self_8, "CurrentToken")), "Type"), tok) )
					{
						Lx.SetIndex(self_8, "TokenType", Lx.Index(Lx.Index(Lx.Index(self_8, "Tokens"), Lx.Index(self_8, "CurrentToken")), "Type"));
						Lx.SetIndex(self_8, "TokenData", Lx.Index(Lx.Index(Lx.Index(self_8, "Tokens"), Lx.Index(self_8, "CurrentToken")), "Data"));
						Lx.SetIndex(self_8, "CurrentToken", Lx.Add(Lx.Index(self_8, "CurrentToken"), 1.0));
					}
					else
					{
						Lx.CallM(self_8, "Error", Lx.Concat("Expected ", Lx.Concat(Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN_NAME"), tok), Lx.Concat(", got ", Lx.Concat(Lx.Index(Lx.Index(Lx.G["HCOMP"], "TOKEN_NAME"), Lx.Index(Lx.Index(Lx.Index(self_8, "Tokens"), Lx.Index(self_8, "CurrentToken")), "Type")), " instead")))));
					}
					return Lx.None;
				} ));
		// Returns true and skips a token if it matches this one
		Lx.SetIndex(Lx.G["HCOMP"], "MatchToken", new LuaFn( __a =>
				{
					object? self_9 = Lx.Arg(__a, 0);
					object? tok_2 = Lx.Arg(__a, 1);
					if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["istable"], tok_2))) ) // Match against a table of tokens
					{
						foreach ( var _t20 in Lx.ForIn(Lx.Call(Lx.G["pairs"], tok_2), 2) )
						{
							object? __8 = _t20[0];
							object? token_3 = _t20[1];
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_9, "MatchToken", token_3))) )
							{
								return new object?[] { true };
							}
						}
						return new object?[] { false };
					}
					if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_9, "Tokens"), Lx.Index(self_9, "CurrentToken")))) )
					{
						return new object?[] { Lx.Eq(tok_2, Lx.Index(Lx.Index(self_9, "TOKEN"), "EOF")) };
					}
					if ( Lx.Eq(Lx.Index(Lx.Index(Lx.Index(self_9, "Tokens"), Lx.Index(self_9, "CurrentToken")), "Type"), tok_2) )
					{
						Lx.SetIndex(self_9, "TokenType", Lx.Index(Lx.Index(Lx.Index(self_9, "Tokens"), Lx.Index(self_9, "CurrentToken")), "Type"));
						Lx.SetIndex(self_9, "TokenData", Lx.Index(Lx.Index(Lx.Index(self_9, "Tokens"), Lx.Index(self_9, "CurrentToken")), "Data"));
						Lx.SetIndex(self_9, "CurrentToken", Lx.Add(Lx.Index(self_9, "CurrentToken"), 1.0));
						return new object?[] { true };
					}
					else
					{
						return new object?[] { false };
					}
					return Lx.None;
				} ));
		// Go to next token
		Lx.SetIndex(Lx.G["HCOMP"], "NextToken", new LuaFn( __a =>
				{
					object? self_10 = Lx.Arg(__a, 0);
					Lx.SetIndex(self_10, "CurrentToken", Lx.Add(Lx.Index(self_10, "CurrentToken"), 1.0));
					return Lx.None;
				} ));
		// Go to previous token
		Lx.SetIndex(Lx.G["HCOMP"], "PreviousToken", new LuaFn( __a =>
				{
					object? self_11 = Lx.Arg(__a, 0);
					Lx.SetIndex(self_11, "CurrentToken", Lx.Sub(Lx.Index(self_11, "CurrentToken"), 1.0));
					return Lx.None;
				} ));
		// Returns next token type. Looks forward into stream if offset is specified
		Lx.SetIndex(Lx.G["HCOMP"], "PeekToken", new LuaFn( __a =>
				{
					object? self_12 = Lx.Arg(__a, 0);
					object? offset = Lx.Arg(__a, 1);
					object? extended = Lx.Arg(__a, 2);
					if ( Lx.Truthy(Lx.Index(Lx.Index(self_12, "Tokens"), Lx.Add(Lx.Index(self_12, "CurrentToken"), Lx.Or(offset, () => 0.0)))) )
					{
						if ( Lx.Truthy(extended) )
						{
							return new object?[] { Lx.Index(Lx.Index(Lx.Index(self_12, "Tokens"), Lx.Add(Lx.Index(self_12, "CurrentToken"), Lx.Or(offset, () => 0.0))), "Type"), Lx.Index(Lx.Index(Lx.Index(self_12, "Tokens"), Lx.Add(Lx.Index(self_12, "CurrentToken"), Lx.Or(offset, () => 0.0))), "Data") };
						}
						else
						{
							return new object?[] { Lx.Index(Lx.Index(Lx.Index(self_12, "Tokens"), Lx.Add(Lx.Index(self_12, "CurrentToken"), Lx.Or(offset, () => 0.0))), "Type") };
						}
					}
					else
					{
						return new object?[] { Lx.Index(Lx.Index(self_12, "TOKEN"), "EOF") };
					}
					return Lx.None;
				} ));
		// Store current parser state (so code could be reparsed again later)
		Lx.SetIndex(Lx.G["HCOMP"], "SaveParserState", new LuaFn( __a =>
				{
					object? self_13 = Lx.Arg(__a, 0);
					Lx.SetIndex(self_13, "SavedToken", Lx.Index(self_13, "CurrentToken"));
					return Lx.None;
				} ));
		// Get all tokens between saved state and current state. This is used for
		// reparsing expressions during resolve stage.
		Lx.SetIndex(Lx.G["HCOMP"], "GetSavedTokens", new LuaFn( __a =>
				{
					object? self_14 = Lx.Arg(__a, 0);
					object? firstToken = Lx.Arg(__a, 1);
					object? savedTokens = new LuaT();
					{
						double _t21 = Lx.N(Lx.Or(firstToken, () => Lx.Index(self_14, "SavedToken"))), _t22 = Lx.N(Lx.Sub(Lx.Index(self_14, "CurrentToken"), 1.0)), _t23 = Lx.N(1.0);
						for ( ; _t23 > 0 ? _t21 <= _t22 : _t21 >= _t22; _t21 += _t23 )
						{
							object? tokenIdx = _t21;
							Lx.Call(Lx.Index(Lx.G["table"], "insert"), savedTokens, Lx.Index(Lx.Index(self_14, "Tokens"), tokenIdx));
						}
					}
					Lx.SetIndex(savedTokens, "TokenList", true);
					return new object?[] { savedTokens };
					return Lx.None;
				} ));
		// Restore parser state. Can accept a list of tokens and restore state to that
		// (see GetSavedTokens())
		Lx.SetIndex(Lx.G["HCOMP"], "RestoreParserState", new LuaFn( __a =>
				{
					object? self_15 = Lx.Arg(__a, 0);
					object? tokenList_2 = Lx.Arg(__a, 1);
					if ( Lx.Truthy(tokenList_2) )
					{
						Lx.SetIndex(self_15, "Tokens", tokenList_2);
						Lx.SetIndex(self_15, "CurrentToken", 1.0);
					}
					else
					{
						Lx.SetIndex(self_15, "CurrentToken", Lx.Index(self_15, "SavedToken"));
					}
					return Lx.None;
				} ));
		// Returns current position in source file
		Lx.SetIndex(Lx.G["HCOMP"], "CurrentSourcePosition", new LuaFn( __a =>
				{
					object? self_16 = Lx.Arg(__a, 0);
					if ( Lx.Truthy(Lx.Index(self_16, "CurrentToken")) )
					{
						if ( Lx.Truthy(Lx.Index(Lx.Index(self_16, "Tokens"), Lx.Sub(Lx.Index(self_16, "CurrentToken"), 1.0))) )
						{
							return new object?[] { Lx.Index(Lx.Index(Lx.Index(self_16, "Tokens"), Lx.Sub(Lx.Index(self_16, "CurrentToken"), 1.0)), "Position") };
						}
					}
					else if ( Lx.Truthy(Lx.Index(self_16, "FileName")) )
					{
						return new object?[] { Lx.Tbl(("Line", 1.0), ("Col", 1.0), ("File", Lx.Index(self_16, "FileName")), ("ParentFile", "HL-ZASM")) };
					}
					return new object?[] { Lx.Tbl(("Line", 1.0), ("Col", 1.0), ("File", "HL-ZASM"), ("ParentFile", "HL-ZASM")) };
					return Lx.None;
				} ));
	}
}

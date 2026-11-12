using System;
using System.Collections.Generic;

namespace Wire.E2;

/// <summary>E2Lib.Keyword (core/e2lib.lua). Values match upstream.</summary>
public enum Keyword
{
	If = 1, Elseif = 2, Else = 3, Local = 4, Let = 5, Const = 6, While = 7, For = 8, Break = 9, Continue = 10,
	Switch = 11, Case = 12, Default = 13, Foreach = 14, Function = 15, Return = 16,
	/// <summary>["#Include"]</summary>
	Include = 17,
	Try = 18, Catch = 19, Do = 20, Event = 21,
}

/// <summary>E2Lib.Grammar</summary>
public enum Grammar { LCurly = 1, RCurly = 2, LParen = 3, RParen = 4, LSquare = 5, RSquare = 6, Comma = 7 }

/// <summary>
/// E2Lib.Operator. <see cref="None"/> stands for the nil value a token gets for "." and ".." (prefixes of
/// "..." that the operator trie walks into but that are not operators themselves).
/// </summary>
public enum Operator
{
	None = 0,
	Add = 1, Sub = 2, Mul = 3, Div = 4, Mod = 5, Exp = 6, Ass = 7, Aadd = 8, Asub = 9, Amul = 10, Adiv = 11,
	Inc = 12, Dec = 13, Eq = 14, Neq = 15, Lth = 16, Geq = 17, Leq = 18, Gth = 19, Band = 20, Bor = 21, Bxor = 22,
	Bshr = 23, Bshl = 24, Not = 25, And = 26, Or = 27, Qsm = 28, Col = 29, Def = 30, Dlt = 31, Trg = 32, Imp = 33,
	Spread = 34,
}

/// <summary>The lookup tables of core/e2lib.lua (KeywordLookup, KeywordNames, GrammarLookup, OperatorLookup, optable...).</summary>
public static class E2Lexicon
{
	/// <summary>E2Lib.KeywordLookup: lower-cased keyword names.</summary>
	public static readonly IReadOnlyDictionary<string, Keyword> KeywordLookup = new Dictionary<string, Keyword>
	{
		["if"] = Keyword.If, ["elseif"] = Keyword.Elseif, ["else"] = Keyword.Else, ["local"] = Keyword.Local,
		["let"] = Keyword.Let, ["const"] = Keyword.Const, ["while"] = Keyword.While, ["for"] = Keyword.For,
		["break"] = Keyword.Break, ["continue"] = Keyword.Continue, ["switch"] = Keyword.Switch, ["case"] = Keyword.Case,
		["default"] = Keyword.Default, ["foreach"] = Keyword.Foreach, ["function"] = Keyword.Function,
		["return"] = Keyword.Return, ["#include"] = Keyword.Include, ["try"] = Keyword.Try, ["catch"] = Keyword.Catch,
		["do"] = Keyword.Do, ["event"] = Keyword.Event,
	};

	/// <summary>E2Lib.KeywordNames</summary>
	public static string KeywordName( Keyword k ) => k == Keyword.Include ? "#Include" : k.ToString();

	/// <summary>E2Lib.GrammarLookup</summary>
	public static Grammar? GrammarOf( char c ) => c switch
	{
		'{' => Grammar.LCurly, '}' => Grammar.RCurly, '(' => Grammar.LParen, ')' => Grammar.RParen,
		'[' => Grammar.LSquare, ']' => Grammar.RSquare, ',' => Grammar.Comma, _ => null,
	};

	/// <summary>E2Lib.GrammarNames</summary>
	public static string GrammarName( Grammar g ) => g.ToString();

	/// <summary>E2Lib.OperatorNames (null for the nil operator value).</summary>
	public static string? OperatorName( Operator o ) => o == Operator.None ? null : o.ToString();

	/// <summary>E2Lib.OperatorLookup</summary>
	public static readonly IReadOnlyDictionary<string, Operator> OperatorLookup = new Dictionary<string, Operator>
	{
		["+"] = Operator.Add, ["-"] = Operator.Sub, ["*"] = Operator.Mul, ["/"] = Operator.Div,
		["%"] = Operator.Mod, ["^"] = Operator.Exp, ["="] = Operator.Ass, ["+="] = Operator.Aadd,
		["-="] = Operator.Asub, ["*="] = Operator.Amul, ["/="] = Operator.Adiv, ["++"] = Operator.Inc,
		["--"] = Operator.Dec, ["=="] = Operator.Eq, ["!="] = Operator.Neq, ["<"] = Operator.Lth,
		[">="] = Operator.Geq, ["<="] = Operator.Leq, [">"] = Operator.Gth, ["&&"] = Operator.Band,
		["||"] = Operator.Bor, ["^^"] = Operator.Bxor, [">>"] = Operator.Bshr, ["<<"] = Operator.Bshl,
		["!"] = Operator.Not, ["&"] = Operator.And, ["|"] = Operator.Or, ["?"] = Operator.Qsm,
		[":"] = Operator.Col, ["?:"] = Operator.Def, ["$"] = Operator.Dlt, ["~"] = Operator.Trg,
		["->"] = Operator.Imp, ["..."] = Operator.Spread,
	};

	/// <summary>A node of E2Lib.optable: [1] is the operator ending here (None if none), [2] the continuations.</summary>
	public sealed class OpNode
	{
		public Operator Op;
		public Dictionary<char, OpNode>? Next;
	}

	/// <summary>E2Lib.optable, the operator prefix trie built from optable_inv.</summary>
	public static readonly IReadOnlyDictionary<char, OpNode> OpTable = BuildOpTable();

	static Dictionary<char, OpNode> BuildOpTable()
	{
		var root = new Dictionary<char, OpNode>();
		foreach ( var (text, op) in OperatorLookup )
		{
			var current = root;
			for ( int i = 0; i < text.Length; i++ )
			{
				if ( !current.TryGetValue( text[i], out var nxt ) ) current[text[i]] = nxt = new OpNode();
				if ( i == text.Length - 1 ) nxt.Op = op;
				else current = nxt.Next ??= new Dictionary<char, OpNode>();
			}
		}
		return root;
	}
}

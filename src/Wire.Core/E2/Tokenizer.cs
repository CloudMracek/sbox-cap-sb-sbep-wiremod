using System;
using System.Collections.Generic;
using System.Text;

namespace Wire.E2;

/// <summary>Tokenizer.Variant (base/tokenizer.lua). Values match upstream.</summary>
public enum TokenVariant
{
	/// <summary>Used internally, never given to the parser.</summary>
	Whitespace = 1,
	Hexadecimal = 2, Binary = 3, Decimal = 4,
	/// <summary>Quaternion literal (4j, 4k); the value is the matched text.</summary>
	Quat = 5,
	/// <summary>Complex literal (4i); the value is the matched text.</summary>
	Complex = 6,
	String = 7, Boolean = 8, Grammar = 9, Operator = 10, Keyword = 11, LowerIdent = 12, Ident = 13, Discard = 14,
	Constant = 15,
}

/// <summary>
/// A token. <see cref="Value"/> is a double (numbers), string (strings, identifiers, quat/complex text),
/// bool, <see cref="E2.Keyword"/>, <see cref="E2.Grammar"/> or <see cref="E2.Operator"/>. Mutable because the
/// parser rewrites tokens in place (Parser:Type turns "normal" into "number" and the function keyword into a
/// LowerIdent), which matters when it backtracks over them.
/// </summary>
public sealed class Token
{
	public TokenVariant Variant;
	public object? Value;
	public bool Whitespaced;
	public Trace Trace = null!;

	public Token( TokenVariant variant, object? value ) { Variant = variant; Value = value; }

	public string? Str => Value as string;

	/// <summary>Token:display(), the name shown to the user.</summary>
	public string Display() => Variant switch
	{
		TokenVariant.Operator => Value is Operator o ? E2Lexicon.OperatorName( o ) ?? "unknown?!" : "unknown?!",
		TokenVariant.Keyword => Value is Keyword k ? E2Lexicon.KeywordName( k ) : "unknown?!",
		TokenVariant.Grammar => Value is Grammar g ? E2Lexicon.GrammarName( g ) : "unknown?!",
		_ => Variant.ToString(),
	};

	public override string ToString()
	{
		var v = Variant switch
		{
			TokenVariant.Operator => Value is Operator o ? E2Lexicon.OperatorName( o ) ?? "nil" : "nil",
			TokenVariant.Keyword => Value is Keyword k ? E2Lexicon.KeywordName( k ) : "nil",
			_ => Value is double d ? Lua.Num( d ) : Value is bool b ? (b ? "true" : "false") : Value?.ToString() ?? "nil",
		};
		return $"Token {{ variant = {Variant}, value = {v}, trace = {Trace} }}";
	}
}

/// <summary>
/// base/tokenizer.lua. Code is a byte string (one char per byte, as Lua sees it); lines and columns count bytes.
/// Errors do not stop tokenizing; <see cref="Execute"/> fails if any were recorded.
/// </summary>
public sealed class Tokenizer
{
	// 0-based position into code; Lua's pos is this + 1.
	int pos, col, line;
	string code = "";
	// Start of the current token (the closure locals of Tokenizer:Process).
	int tokLine, tokCol;

	public List<E2Warning> Warnings { get; } = new();
	public List<E2Error> Errors { get; } = new();

	/// <summary>Tokenizer.Execute(code): ok, and the tokens (or <see cref="Errors"/> when not ok).</summary>
	public static (bool Ok, List<Token> Tokens, Tokenizer Self) Execute( string code )
	{
		var t = new Tokenizer();
		var tokens = t.Process( code );
		return (t.Errors.Count == 0, tokens, t);
	}

	Trace GetTrace() => new( tokLine, tokCol, line, col );

	bool Error( string message, Trace? trace = null, IReadOnlyList<QuickFix>? quickFix = null )
	{
		Errors.Add( new E2Error( message, trace ?? GetTrace(), quickFix ) );
		return false;
	}

	void Warning( string message, Trace? trace = null, IReadOnlyList<QuickFix>? quickFix = null )
		=> Warnings.Add( new E2Warning( message, trace ?? GetTrace(), quickFix ) );

	char At( int i ) => i < code.Length ? code[i] : '\0';
	bool Has( int i ) => i < code.Length;

	static bool IsDigit( char c ) => c >= '0' && c <= '9';
	static bool IsXDigit( char c ) => IsDigit( c ) || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
	static bool IsLower( char c ) => c >= 'a' && c <= 'z';
	static bool IsUpper( char c ) => c >= 'A' && c <= 'Z';
	static bool IsAlnum( char c ) => IsDigit( c ) || IsLower( c ) || IsUpper( c );
	static bool IsWord( char c ) => IsAlnum( c ) || c == '_';
	static bool IsSpace( char c ) => c == ' ' || (c >= '\t' && c <= '\r');

	/// <summary>ConsumePattern: takes code[pos, end) assuming it holds no newlines.</summary>
	string Consume( int end )
	{
		var m = code.Substring( pos, end - pos );
		col += end - pos;
		pos = end;
		return m;
	}

	/// <summary>ConsumePatternMulti: takes code[pos, end), tracking newlines.</summary>
	string ConsumeMulti( int end )
	{
		var m = code.Substring( pos, end - pos );
		int lastNl = -1, newlines = 0;
		for ( int i = pos; i < end; i++ ) if ( code[i] == '\n' ) { newlines++; lastNl = i; }
		if ( newlines != 0 )
		{
			col = end - lastNl;
			line += newlines;
		}
		else col += end - pos;
		pos = end;
		return m;
	}

	int Span( int i, Func<char, bool> f )
	{
		while ( i < code.Length && f( code[i] ) ) i++;
		return i;
	}

	/// <summary>End of "^[0-9]+%.?[0-9]*" at pos, or -1.</summary>
	int NumberBody()
	{
		int i = Span( pos, IsDigit );
		if ( i == pos ) return -1;
		if ( At( i ) == '.' && Has( i ) ) i++;
		return Span( i, IsDigit );
	}

	/// <summary>Tokenizer:Next(): a token, null for an unexpected character, or a token-less error (Lua's false).</summary>
	object? Next()
	{
		// ^%s+
		int e = Span( pos, IsSpace );
		if ( e > pos ) return new Token( TokenVariant.Whitespace, ConsumeMulti( e ) );

		if ( At( pos ) == '0' && At( pos + 1 ) == 'x' && Has( pos + 1 ) )
		{
			Consume( pos + 2 );
			e = Span( pos, IsXDigit );
			if ( e > pos ) return new Token( TokenVariant.Hexadecimal, ParseBase( Consume( e ), 16 ) );
			return Error( "Malformed hexadecimal number" );
		}

		if ( At( pos ) == '0' && At( pos + 1 ) == 'b' && Has( pos + 1 ) )
		{
			Consume( pos + 2 );
			e = Span( pos, c => c == '0' || c == '1' );
			if ( e > pos ) return new Token( TokenVariant.Binary, ParseBase( Consume( e ), 2 ) );
			e = Span( pos, IsAlnum );
			if ( e > pos )
			{
				Consume( e );
				return Error( "Malformed binary number" );
			}
			return Error( "No valid digits found for number" );
		}

		int body = NumberBody();
		if ( body != -1 )
		{
			// ^[0-9]+%.?[0-9]*[eE][+-]?[0-9]+ : decimal number with exponent part
			char c = At( body );
			if ( (c == 'e' || c == 'E') && Has( body ) )
			{
				int x = body + 1;
				if ( (At( x ) == '+' || At( x ) == '-') && Has( x ) ) x++;
				int digits = Span( x, IsDigit );
				if ( digits > x )
				{
					// Always a valid number (tonumber cannot fail here); "Malformed decimal number" is unreachable.
					return new Token( TokenVariant.Decimal, ParseDecimal( Consume( digits ) ) );
				}
			}

			// ^[0-9]+%.?[0-9]*[jk] : quaternion
			if ( (c == 'j' || c == 'k') && Has( body ) )
			{
				var m = Consume( body + 1 );
				if ( Has( pos ) && (IsLower( At( pos ) ) || IsUpper( At( pos ) ) || At( pos ) == '_') )
				{
					Consume( pos + 1 );
					Error( "Malformed quaternion literal" );
				}
				return new Token( TokenVariant.Quat, m );
			}

			// ^[0-9]+%.?[0-9]*i : complex
			if ( c == 'i' && Has( body ) )
			{
				var m = Consume( body + 1 );
				if ( Has( pos ) && (IsLower( At( pos ) ) || IsUpper( At( pos ) ) || At( pos ) == '_') )
				{
					Consume( pos + 1 );
					Error( "Malformed complex number literal" );
				}
				return new Token( TokenVariant.Complex, m );
			}

			// ^[0-9]+%.?[0-9]*
			{
				// tonumber of digits[.digits] never fails, so upstream's "Malformed decimal number" is unreachable.
				return new Token( TokenVariant.Decimal, ParseDecimal( Consume( body ) ) );
			}
		}

		// ^[a-z#][a-zA-Z0-9_]* : keyword / function / boolean
		if ( Has( pos ) && (IsLower( At( pos ) ) || At( pos ) == '#') )
		{
			var m = Consume( Span( pos + 1, IsWord ) );
			if ( E2Lexicon.KeywordLookup.TryGetValue( m, out var kw ) ) return new Token( TokenVariant.Keyword, kw );
			if ( m == "true" ) return new Token( TokenVariant.Boolean, true );
			if ( m == "false" ) return new Token( TokenVariant.Boolean, false );
			if ( m[0] != '#' ) return new Token( TokenVariant.LowerIdent, m );
			// "#foo" is consumed and the remaining rules run on what follows, as upstream.
		}

		// ^[A-Z][a-zA-Z0-9_]*
		if ( Has( pos ) && IsUpper( At( pos ) ) )
			return new Token( TokenVariant.Ident, Consume( Span( pos + 1, IsWord ) ) );

		// ^_[A-Z0-9_]+
		if ( At( pos ) == '_' && Has( pos ) )
		{
			e = Span( pos + 1, c => IsUpper( c ) || IsDigit( c ) || c == '_' );
			if ( e > pos + 1 ) return new Token( TokenVariant.Constant, Consume( e ) );
			// A discard: only allowed in signatures.
			Consume( pos + 1 );
			return new Token( TokenVariant.Ident, "_" );
		}

		if ( At( pos ) == '"' && Has( pos ) ) return String();

		if ( Has( pos ) && E2Lexicon.GrammarOf( At( pos ) ) is Grammar g )
		{
			Consume( pos + 1 );
			return new Token( TokenVariant.Grammar, g );
		}

		E2Lexicon.OpNode? op = Has( pos ) && E2Lexicon.OpTable.TryGetValue( At( pos ), out var o ) ? o : null;
		while ( op != null )
		{
			if ( op.Next != null && Has( pos + 1 ) && op.Next.TryGetValue( At( pos + 1 ), out var nx ) )
			{
				Consume( pos + 1 );
				op = nx;
			}
			else break;
		}
		pos++; col++; // SkipChar
		if ( op != null ) return new Token( TokenVariant.Operator, op.Op );
		return null;
	}

	/// <summary>
	/// tonumber(digits, base) as LuaJIT: strtoul, which saturates at ULONG_MAX. That is 2^32-1 on Windows and
	/// 32-bit srcds (what GMod servers run); only a Linux x86-64 build would keep 64 bits.
	/// </summary>
	public static double ParseBase( string digits, int b )
	{
		ulong v = 0;
		foreach ( var c in digits )
		{
			int d = c <= '9' ? c - '0' : (c | 0x20) - 'a' + 10;
			v = v * (ulong)b + (ulong)d;
			if ( v > uint.MaxValue ) return uint.MaxValue;
		}
		return v;
	}

	/// <summary>tonumber of "[0-9]+%.?[0-9]*([eE][+-]?[0-9]+)?": correctly rounded like lj_strscan.</summary>
	static double ParseDecimal( string s ) => double.Parse( s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture );

	static readonly Dictionary<char, string> Escapes = new()
	{
		['\\'] = "\\", ['"'] = "\"", ['a'] = "\a", ['b'] = "\b", ['f'] = "\f", ['n'] = "\n", ['r'] = "\r",
		['t'] = "\t", ['v'] = "\v", ['0'] = "\0",
	};

	/// <summary>UTF-8 bytes of a code point, as toUnicodeChar (no surrogate checks).</summary>
	static string ToUnicodeChar( int v )
	{
		if ( v < 0x80 ) return ((char)v).ToString();
		if ( v < 0x800 ) return new string( new[] { (char)(0xC0 | ((v >> 6) & 0x3F)), (char)(0x80 | (v & 0x3F)) } );
		if ( v < 0x10000 ) return new string( new[] { (char)(0xE0 | ((v >> 12) & 0x3F)), (char)(0x80 | ((v >> 6) & 0x3F)), (char)(0x80 | (v & 0x3F)) } );
		return new string( new[] { (char)(0xF0 | ((v >> 18) & 0x07)), (char)(0x80 | ((v >> 12) & 0x3F)), (char)(0x80 | ((v >> 6) & 0x3F)), (char)(0x80 | (v & 0x3F)) } );
	}

	object String()
	{
		Consume( pos + 1 );
		var buffer = new StringBuilder();
		while ( true )
		{
			// ^[^"\\]*["\\]
			int e = pos;
			while ( e < code.Length && code[e] != '"' && code[e] != '\\' ) e++;
			if ( e >= code.Length )
			{
				ConsumeMulti( code.Length );
				return Error( "Missing \" to end string" );
			}
			var m = ConsumeMulti( e + 1 );
			int ln = line, cl = col;
			buffer.Append( m, 0, m.Length - 1 );
			if ( m[^1] == '"' ) break;

			// Escape
			char ch = At( pos );
			bool atEnd = !Has( pos );
			string esc = "";
			string? err = null;
			if ( !atEnd && Escapes.TryGetValue( ch, out var simple ) )
			{
				Consume( pos + 1 );
				esc = simple;
			}
			else if ( !atEnd && ch == 'u' )
			{
				Consume( pos + 1 );
				if ( At( pos ) != '{' || !Has( pos ) ) err = "Unicode escape must begin with {";
				else
				{
					// %b{}
					int depth = 1, i = pos + 1;
					for ( ; i < code.Length; i++ )
					{
						if ( code[i] == '}' ) { if ( --depth == 0 ) break; }
						else if ( code[i] == '{' ) depth++;
					}
					if ( i >= code.Length ) err = "Unicode escape must end with }";
					else
					{
						var braced = ConsumeMulti( i + 1 );
						if ( braced.Length == 2 ) err = "Unicode escape cannot be empty";
						else if ( braced.Length > 8 ) err = "Unicode escape can only contain up to 6 characters";
						else
						{
							var hex = braced.Substring( 1, braced.Length - 2 );
							int illegal = -1;
							for ( int k = 0; k < hex.Length; k++ ) if ( !IsXDigit( hex[k] ) ) { illegal = k + 1; break; }
							if ( illegal != -1 )
							{
								err = "Unicode escape must contain hexadecimal digits";
								cl = cl + illegal + 1;
							}
							else
							{
								int num = Convert.ToInt32( hex, 16 );
								if ( num >= 0x10ffff ) err = "Unicode escape cannot be greater than 10ffff";
								else esc = ToUnicodeChar( num );
							}
						}
					}
				}
			}
			else if ( !atEnd && ch == 'x' )
			{
				Consume( pos + 1 );
				if ( Has( pos + 1 ) && IsXDigit( At( pos ) ) && IsXDigit( At( pos + 1 ) ) )
					esc = ((char)Convert.ToInt32( Consume( pos + 2 ), 16 )).ToString();
				else err = "Hexadecimal escape expects 2 hex digits";
			}
			else
			{
				esc = "\\";
				// string.gsub(char, "%G", " "): LuaJIT's %g is LJ_CHAR_GRAPH (alnum|punct, lj_char_bits), so controls, space,
				// DEL and every byte >= 128 (ident-only in that table) become a space.
				var shown = atEnd ? "" : (ch <= ' ' || ch >= '\x7f') ? " " : ch.ToString();
				Warning( "Invalid escape \\" + shown, new Trace( ln, cl, line, col ),
					new[] { new QuickFix( "", new Trace( line, col - 1, line, col ) ) } );
			}

			if ( err != null )
			{
				var tr = new Trace( ln, cl, line, col );
				ConsumeMulti( code.Length );
				return Error( err, tr );
			}
			buffer.Append( esc );
		}
		return new Token( TokenVariant.String, buffer.ToString() );
	}

	/// <summary>Tokenizer:Process(code)</summary>
	public List<Token> Process( string source )
	{
		pos = 0; col = 1; line = 1; code = source;
		Warnings.Clear(); Errors.Clear();
		var tokens = new List<Token>();
		var bad = new StringBuilder();
		int nbad = 0;
		tokLine = 1; tokCol = 1;
		bool whitespaced = false;

		while ( pos < code.Length )
		{
			var tok = Next();
			if ( tok == null )
			{
				// self:Prev(): "" when the scan ran past the end (after a trailing "#word").
				if ( pos - 1 < code.Length ) bad.Append( code[pos - 1] );
				nbad++;
			}
			else if ( tok is Token t )
			{
				if ( nbad != 0 )
				{
					Error( "Unexpected symbol '" + bad + "'", new Trace( tokLine, tokCol, tokLine, tokCol + nbad ) );
					bad.Clear();
					nbad = 0;
				}
				if ( t.Variant == TokenVariant.Whitespace )
				{
					tokLine = line; tokCol = col; whitespaced = true;
				}
				else
				{
					t.Trace = new Trace( tokLine, tokCol, line, col );
					t.Whitespaced = whitespaced;
					tokLine = line; tokCol = col;
					tokens.Add( t );
					whitespaced = false;
				}
			}
		}
		if ( nbad != 0 )
			Error( "Unexpected symbol '" + bad + "'", new Trace( tokLine, tokCol, tokLine, tokCol + nbad ) );
		return tokens;
	}
}

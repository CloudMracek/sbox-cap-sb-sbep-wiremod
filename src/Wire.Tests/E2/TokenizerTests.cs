using System.Linq;
using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

// Expectations worked out by hand from base/tokenizer.lua.
public class TokenizerTests
{
	static Token[] Lex( string code )
	{
		var (ok, tokens, self) = Tokenizer.Execute( code );
		Assert.True( ok, string.Join( "; ", self.Errors.Select( e => e.Display() ) ) );
		return tokens.ToArray();
	}

	static E2Error LexError( string code )
	{
		var (ok, _, self) = Tokenizer.Execute( code );
		Assert.False( ok );
		return self.Errors[0];
	}

	[Fact]
	public void TracesAndWhitespace()
	{
		var t = Lex( "1 + 2\nB" );
		Assert.Equal( 4, t.Length );
		Assert.Equal( TokenVariant.Decimal, t[0].Variant );
		Assert.Equal( 1.0, t[0].Value );
		Assert.Equal( new Trace( 1, 1, 1, 2 ), t[0].Trace );
		Assert.False( t[0].Whitespaced );
		Assert.Equal( TokenVariant.Operator, t[1].Variant );
		Assert.Equal( Operator.Add, t[1].Value );
		Assert.Equal( new Trace( 1, 3, 1, 4 ), t[1].Trace );
		Assert.True( t[1].Whitespaced );
		Assert.Equal( new Trace( 1, 5, 1, 6 ), t[2].Trace );
		Assert.Equal( TokenVariant.Ident, t[3].Variant );
		Assert.Equal( new Trace( 2, 1, 2, 2 ), t[3].Trace );
		Assert.True( t[3].Whitespaced );
	}

	[Fact]
	public void Numbers()
	{
		var t = Lex( "0xFF 0b101 4i 3.5j 2k 1.5e3 7." );
		Assert.Equal( (TokenVariant.Hexadecimal, (object)255.0), (t[0].Variant, t[0].Value!) );
		Assert.Equal( (TokenVariant.Binary, (object)5.0), (t[1].Variant, t[1].Value!) );
		Assert.Equal( (TokenVariant.Complex, (object)"4i"), (t[2].Variant, t[2].Value!) );
		Assert.Equal( (TokenVariant.Quat, (object)"3.5j"), (t[3].Variant, t[3].Value!) );
		Assert.Equal( (TokenVariant.Quat, (object)"2k"), (t[4].Variant, t[4].Value!) );
		Assert.Equal( (TokenVariant.Decimal, (object)1500.0), (t[5].Variant, t[5].Value!) );
		Assert.Equal( (TokenVariant.Decimal, (object)7.0), (t[6].Variant, t[6].Value!) );
	}

	[Fact]
	public void HexSaturatesLikeStrtoul()
	{
		Assert.Equal( 4294967295.0, Lex( "0xFFFFFFFFFF" )[0].Value );
	}

	[Theory]
	[InlineData( "0x", "Malformed hexadecimal number", 1, 3 )]
	[InlineData( "0b2", "Malformed binary number", 1, 4 )]
	[InlineData( "0b", "No valid digits found for number", 1, 3 )]
	[InlineData( "4ix", "Malformed complex number literal", 1, 4 )]
	[InlineData( "4jx", "Malformed quaternion literal", 1, 4 )]
	[InlineData( "\"abc", "Missing \" to end string", 1, 5 )]
	public void NumberAndStringErrors( string code, string message, int startCol, int endCol )
	{
		var e = LexError( code );
		Assert.Equal( message, e.Message );
		Assert.Equal( new Trace( 1, startCol, 1, endCol ), e.Trace );
	}

	[Fact]
	public void IdentifiersKeywordsBooleans()
	{
		var t = Lex( "if Abc abc _FOO _ true #include elseif" );
		Assert.Equal( (TokenVariant.Keyword, (object)Keyword.If), (t[0].Variant, t[0].Value!) );
		Assert.Equal( (TokenVariant.Ident, (object)"Abc"), (t[1].Variant, t[1].Value!) );
		Assert.Equal( (TokenVariant.LowerIdent, (object)"abc"), (t[2].Variant, t[2].Value!) );
		Assert.Equal( (TokenVariant.Constant, (object)"_FOO"), (t[3].Variant, t[3].Value!) );
		Assert.Equal( (TokenVariant.Ident, (object)"_"), (t[4].Variant, t[4].Value!) );
		Assert.Equal( (TokenVariant.Boolean, (object)true), (t[5].Variant, t[5].Value!) );
		Assert.Equal( (TokenVariant.Keyword, (object)Keyword.Include), (t[6].Variant, t[6].Value!) );
		Assert.Equal( (TokenVariant.Keyword, (object)Keyword.Elseif), (t[7].Variant, t[7].Value!) );
	}

	[Fact]
	public void Operators()
	{
		var t = Lex( "... -> += ?: >= $ ~" );
		Assert.Equal( new object[] { Operator.Spread, Operator.Imp, Operator.Aadd, Operator.Def, Operator.Geq, Operator.Dlt, Operator.Trg },
			t.Select( x => x.Value! ).ToArray() );
	}

	[Fact]
	public void UnknownSymbolsAccumulate()
	{
		var (ok, _, self) = Tokenizer.Execute( "1 `` 2" );
		Assert.False( ok );
		Assert.Equal( "Unexpected symbol '``'", self.Errors[0].Message );
		Assert.Equal( new Trace( 1, 3, 1, 5 ), self.Errors[0].Trace );
	}

	[Fact]
	public void UnknownHashWordFallsThroughToTheNextRules()
	{
		// "#foo" matches the keyword rule but is not a keyword; the rest of Next() runs from the space,
		// which the operator fallback skips as an unknown symbol, reported at the start of "#foo".
		var (ok, _, self) = Tokenizer.Execute( "#foo X" );
		Assert.False( ok );
		Assert.Equal( "Unexpected symbol ' '", self.Errors[0].Message );
		Assert.Equal( new Trace( 1, 1, 1, 2 ), self.Errors[0].Trace );
	}

	[Fact]
	public void StringEscapes()
	{
		var t = Lex( "\"a\\nb\\x41\\u{48}\\u{20AC}\\\"\"" );
		Assert.Equal( TokenVariant.String, t[0].Variant );
		Assert.Equal( "a\nbAH\u00E2\u0082\u00AC\"", t[0].Value );
	}

	[Fact]
	public void InvalidEscapeWarnsAndKeepsBackslash()
	{
		var (ok, tokens, self) = Tokenizer.Execute( "\"\\q\"" );
		Assert.True( ok );
		Assert.Equal( "\\q", tokens[0].Value );
		var w = Assert.Single( self.Warnings );
		Assert.Equal( "Invalid escape \\q", w.Message );
		Assert.Equal( new Trace( 1, 3, 1, 3 ), w.Trace );
		Assert.Equal( new Trace( 1, 2, 1, 3 ), w.QuickFix![0].At );
	}

	[Theory]
	[InlineData( "\"\\ \"", "Invalid escape \\ " )] // %G of LuaJIT: space is not graph
	[InlineData( "\"\\G\"", "Invalid escape \\G" )] // G is a plain graph char, not a literal %G
	public void InvalidEscapeShowsGraphCharsOnly( string code, string msg )
	{
		var (ok, _, self) = Tokenizer.Execute( code );
		Assert.True( ok );
		Assert.Equal( msg, Assert.Single( self.Warnings ).Message );
	}

	[Theory]
	[InlineData( "\"\\u{}\"", "Unicode escape cannot be empty" )]
	[InlineData( "\"\\u48\"", "Unicode escape must begin with {" )]
	[InlineData( "\"\\u{1234567}\"", "Unicode escape can only contain up to 6 characters" )]
	[InlineData( "\"\\u{zz}\"", "Unicode escape must contain hexadecimal digits" )]
	[InlineData( "\"\\u{110000}\"", "Unicode escape cannot be greater than 10ffff" )]
	[InlineData( "\"\\xZZ\"", "Hexadecimal escape expects 2 hex digits" )]
	public void BadEscapes( string code, string message )
	{
		Assert.Equal( message, LexError( code ).Message );
	}
}

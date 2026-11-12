using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class StringGateTests
{
	static string Lbl( string key, object o, params object[] a ) => GateActions.Get( key )!.Label!( o, a );

	[Fact]
	public void Category() => Assert.Equal( "String", GateActions.Get( "string_from_memory" )!.Group );

	[Theory]
	[InlineData( "string_ceq", "abc", "abc", 1 )]
	[InlineData( "string_ceq", "abc", "ABC", 0 )]
	[InlineData( "string_cineq", "abc", "abc", 0 )]
	[InlineData( "string_cineq", "a", "", 1 )]
	public void Compare( string key, string a, string b, double expected )
		=> Assert.Equal( expected, new GateHarness( key ).Set( "A", a ).Set( "B", b ).N() );

	[Fact]
	public void CompareLabel()
	{
		Assert.Equal( "(x == y) = 0", Lbl( "string_ceq", 0.0, "x", "y" ) );
		Assert.Equal( "(x != y) = 1", Lbl( "string_cineq", 1.0, "x", "y" ) );
	}

	[Theory]
	[InlineData( "hello", 1, "h" )]
	[InlineData( "hello", 5, "o" )]
	[InlineData( "hello", 6, "" )]
	[InlineData( "hello", -1, "o" )] // negative counts from the end
	[InlineData( "hello", 0, "" )]
	[InlineData( "hello", 2.9, "e" )] // truncated to 2
	public void Index( string a, double i, string expected )
		=> Assert.Equal( expected, new GateHarness( "string_index" ).Set( "A", a ).Set( "Index", i ).Out() );

	[Fact]
	public void IndexLabel() => Assert.Equal( "index(ab , 2) = \"b\"", Lbl( "string_index", "b", "ab", 2.0 ) );

	[Fact]
	public void Length()
	{
		var h = new GateHarness( "string_length" ).Set( "A", "four" );
		Assert.Equal( 4.0, h.Out() );
		Assert.Equal( "Length\nlength(Constant Value) = 4", h.Gate.OverlayText );
	}

	[Theory]
	[InlineData( "string_upper", "aBc1é", "ABC1é" )] // ASCII only
	[InlineData( "string_lower", "AbC1É", "abc1É" )]
	[InlineData( "string_reverse", "abc", "cba" )]
	[InlineData( "string_reverse", "", "" )]
	[InlineData( "string_trim", " \t\n x y \r\v\f", "x y" )]
	[InlineData( "string_trim", "   ", "" )]
	[InlineData( "string_ident", "same", "same" )]
	public void Unary( string key, string a, string expected )
		=> Assert.Equal( expected, new GateHarness( key ).Set( "A", a ).Out() );

	[Fact]
	public void UnaryLabels()
	{
		Assert.Equal( "upper(a) = \"A\"", Lbl( "string_upper", "A", "a" ) );
		Assert.Equal( "lower(A) = \"a\"", Lbl( "string_lower", "a", "A" ) );
		Assert.Equal( "reverse(ab) = \"ba\"", Lbl( "string_reverse", "ba", "ab" ) );
		Assert.Equal( "trim( a ) = \"a\"", Lbl( "string_trim", "a", " a " ) );
		Assert.Equal( "x = x", Lbl( "string_ident", "x", "x" ) );
	}

	[Theory]
	[InlineData( "hello", 2, 4, "ell" )]
	[InlineData( "hello", 2, -1, "ello" )]
	[InlineData( "hello", -3, -2, "ll" )]
	[InlineData( "hello", 0, 0, "" )] // unconnected default: sub(A,0,0)
	[InlineData( "hello", 4, 2, "" )]
	[InlineData( "hello", 1, 100, "hello" )]
	public void Sub( string a, double s, double e, string expected )
		=> Assert.Equal( expected, new GateHarness( "string_sub" ).Set( "A", a ).Set( "Start", s ).Set( "End", e ).Out() );

	[Fact]
	public void SubLabel() => Assert.Equal( "ab:sub(1 , 1) = \"a\"", Lbl( "string_sub", "a", "ab", 1.0, 1.0 ) );

	[Theory]
	[InlineData( "a,b", ",", new[] { "a", "b" } )]
	[InlineData( ",", ",", new[] { "", "" } )]
	[InlineData( "", ",", new[] { "" } )]
	[InlineData( "abc", "", new[] { "a", "b", "c" } )]
	[InlineData( "", "", new string[0] )]
	[InlineData( "a.b.c", ".", new[] { "a", "b", "c" } )] // plain find, "." is not a pattern
	[InlineData( "a::b::", "::", new[] { "a", "b", "" } )]
	[InlineData( "xyz", "q", new[] { "xyz" } )]
	public void Explode( string a, string sep, string[] expected )
	{
		var r = (List<object>)new GateHarness( "string_explode" ).Set( "A", a ).Set( "Separator", sep ).Out();
		Assert.Equal( expected, r.Cast<string>().ToArray() );
	}

	[Fact]
	public void ExplodeTooLong()
	{
		var h = new GateHarness( "string_explode" ).Set( "A", "a,b" ).Set( "Separator", "," );
		h.Set( "A", new string( 'x', 65536 ) ); // 65536 + 1 > MAX_LEN -> false -> empty array
		Assert.Empty( (List<object>)h.Out() );
		Assert.Equal( "explode(a , b)", Lbl( "string_explode", new List<object>(), "a", "b" ) );
	}

	[Theory]
	[InlineData( "hello", "l", 0, 3 )] // init 0 -> start of string
	[InlineData( "hello", "l", 4, 4 )]
	[InlineData( "hello", "l", 5, 0 )]
	[InlineData( "hello", "l", -2, 4 )] // -2 -> position 4
	[InlineData( "a.b", ".", 1, 2 )] // plain
	[InlineData( "hello", "", 3, 3 )]
	[InlineData( "hello", "", 99, 6 )] // clamped to len, empty match at len+1
	[InlineData( "hello", "z", 1, 0 )]
	public void Find( string a, string b, double start, double expected )
		=> Assert.Equal( expected, new GateHarness( "string_find" ).Set( "A", a ).Set( "B", b ).Set( "StartIndex", start ).N() );

	[Fact]
	public void FindLabel()
	{
		var h = new GateHarness( "string_find" ).Set( "A", "ab" ).Set( "B", "b" );
		Assert.Equal( "Find\nfind(Constant Value , Constant Value) = 2", h.Gate.OverlayText );
		Assert.Equal( "find(a , b) = 7", Lbl( "string_find", 7.0, "a", "b" ) );
	}

	[Fact]
	public void Concat()
	{
		var h = new GateHarness( "string_concat" ).Set( "A", "ab" ).Set( "C", "cd" ).Set( "H", "!" );
		Assert.Equal( "abcd!", h.Out() );
		Assert.Equal( "Concatenate\nconcat = \"abcd!\"", h.Gate.OverlayText );
		h.Set( "B", new string( 'x', 65536 - 5 ) ); // exactly MAX_LEN
		Assert.Equal( 65536, ((string)h.Out()).Length );
		h.Set( "B", new string( 'x', 65536 - 4 ) ); // MAX_LEN + 1 -> false -> ""
		Assert.Equal( "", h.Out() );
	}

	[Theory]
	[InlineData( "hello world", "o", "0", "hell0 w0rld" )]
	[InlineData( "hello world", "(%w+)", "<%1>", "<hello> <world>" )]
	[InlineData( "hello", "^h", "J", "Jello" )]
	[InlineData( "abc", "", "-", "-a-b-c-" )]
	[InlineData( "a.b", ".", "x", "xxx" )] // pattern, not plain
	[InlineData( "a.b", "%.", "%%", "a%b" )]
	[InlineData( "key = val", "(%w+) = (%w+)", "%2 = %1", "val = key" )]
	[InlineData( "abc", "%f[%w]%w", "X", "Xbc" )]
	[InlineData( "x(a(b)c)y", "%b()", "", "xy" )]
	[InlineData( "aaa", "a-", "!", "!a!a!a!" )]
	[InlineData( "abc", "b", "%0%0", "abbc" )]
	[InlineData( "abc", "()b", "%1", "a2c" )]
	public void Replace( string s, string p, string r, string expected )
		=> Assert.Equal( expected, new GateHarness( "string_replace" ).Set( "String", s ).Set( "ToBeReplaced", p ).Set( "Replacer", r ).Out() );

	[Fact]
	public void ReplaceErrorsAndLimits()
	{
		var errors = new List<string>();
		var h = new GateHarness( "string_replace" );
		h.World.OnError = ( _, m ) => errors.Add( m );
		h.Set( "String", "abc" ).Set( "ToBeReplaced", "b" ).Set( "Replacer", "x" );
		Assert.Equal( "axc", h.Out() );
		h.Set( "Replacer", "%2" ); // invalid capture index is a Lua error
		Assert.NotEmpty( errors );
		Assert.Equal( "axc", h.Out() );

		// CheckRegex: 6 quantifiers -> too complex -> false -> ""
		h.Set( "Replacer", "x" ).Set( "ToBeReplaced", "a*b*c*d*e*f*" );
		Assert.Equal( "", h.Out() );
		// 5 quantifiers, stripped "abcde" (len 5) + 0 - 5 + 0 = 0 -> allowed
		h.Set( "ToBeReplaced", "a*b*c*d*e*" );
		Assert.Equal( "xx", h.Out() ); // matches "abc", then the empty match at the end
		Assert.Equal( "a:replace(b , c) = \"d\"", Lbl( "string_replace", "d", "a", "b", "c" ) );
	}

	[Theory]
	[InlineData( "x", "", true )]
	[InlineData( "x", "a*b*c*d*e*f*", false )] // n = 6
	[InlineData( "xx", "abcdefghijklmnopqrstuvwxyz+", true )] // 2 * (27 - 1) = 52 <= 15000
	[InlineData( "xxx", "a+b+c+d+e+", true )] // 3 * (10 - 5) = 15 <= 40
	[InlineData( "xxxxxxxxx", "a+b+c+d+e+", false )] // 9 * 5 = 45 > 40
	[InlineData( "xxxxxxxx", "%a+%a+%a+%a+%a+", true )] // stripped "+++++" (5) + nrepl 5 - 5 = 5; 8 * 5 = 40
	[InlineData( "xxxxxxxxx", "[ab]+[ab]+[ab]+[ab]+[ab]+", false )] // stripped "+++++" (5) - 5 + nrepl2 5 = 5; 9 * 5 = 45
	public void CheckRegex( string data, string pattern, bool ok ) => Assert.Equal( ok, StringGates.CheckRegex( data, pattern ) );

	[Theory]
	[InlineData( "42", 42 )]
	[InlineData( " 0x10 ", 16 )]
	[InlineData( "1e2", 100 )]
	[InlineData( "abc", 0 )] // nil -> 0
	[InlineData( "", 0 )]
	public void ToNum( string a, double expected )
		=> Assert.Equal( expected, new GateHarness( "string_tonum" ).Set( "A", a ).N() );

	[Fact]
	public void ToNumLabel() => Assert.Equal( "tonumber(1.5) = 1", Lbl( "string_tonum", 1.5, "1.5" ) );

	[Theory]
	[InlineData( 1, "1" )]
	[InlineData( 0.5, "0.5" )]
	[InlineData( 1e20, "1e+20" )]
	public void ToStr( double a, string expected )
		=> Assert.Equal( expected, new GateHarness( "string_tostr" ).Set( "A", a ).Out() );

	[Fact]
	public void ToStrNegativeZero() // -0 == 0 does not retrigger the source, so go through 1 first
		=> Assert.Equal( "-0", new GateHarness( "string_tostr" ).Set( "A", 1.0 ).Set( "A", -0.0 ).Out() );

	[Fact]
	public void ToStrLabel() => Assert.Equal( "tostring(3) = \"3\"", Lbl( "string_tostr", "3", 3.0 ) );

	[Theory]
	[InlineData( "A", 65 )]
	[InlineData( "abc", 97 )]
	[InlineData( "", 0 )]
	public void ToByte( string a, double expected )
		=> Assert.Equal( expected, new GateHarness( "string_tobyte" ).Set( "A", a ).N() );

	[Theory]
	[InlineData( 65, "A" )]
	[InlineData( 97.9, "a" )] // truncated
	[InlineData( 256, "\0" )] // out of range -> 0
	[InlineData( -1, "\0" )]
	[InlineData( 255, "ÿ" )]
	public void ToChar( double a, string expected )
		=> Assert.Equal( expected, new GateHarness( "string_tochar" ).Set( "A", a ).Out() );

	[Fact]
	public void ByteCharLabelsAndNaN()
	{
		Assert.Equal( "tobyte(A) = 65", Lbl( "string_tobyte", 65.0, "A" ) );
		Assert.Equal( "tochar(66) = \"B\"", Lbl( "string_tochar", "B", 66.0 ) );
		var errors = new List<string>();
		var h = new GateHarness( "string_tochar" );
		h.World.OnError = ( _, m ) => errors.Add( m );
		h.Set( "A", double.NaN ); // NaN passes "A < 0 or A > 255", string.char errors
		Assert.Single( errors );
	}

	[Theory]
	[InlineData( "ab", 3, "ababab" )]
	[InlineData( "ab", 0, "" )]
	[InlineData( "ab", -2, "" )]
	[InlineData( "ab", 2.7, "abab" )]
	[InlineData( "", 1e9, "" )]
	[InlineData( "ab", 32768, null )] // 65536 -> allowed
	[InlineData( "ab", 32768.5, "" )] // 65537 > MAX_LEN -> false
	public void Repeat( string a, double n, string? expected )
	{
		var r = (string)new GateHarness( "string_repeat" ).Set( "A", a ).Set( "Num", n ).Out();
		if ( expected == null ) Assert.Equal( 65536, r.Length );
		else Assert.Equal( expected, r );
	}

	[Fact]
	public void RepeatLabel() => Assert.Equal( "repeat(ab) = \"abab\"", Lbl( "string_repeat", "abab", "ab", 2.0 ) );

	[Theory]
	[InlineData( 0, "a" )] // clamped to 1
	[InlineData( 1, "a" )]
	[InlineData( 3, "c" )]
	[InlineData( 8, "h" )]
	[InlineData( 20, "h" )]
	[InlineData( 2.5, "" )] // non-integer key -> nil -> ""
	public void Select( double choice, string expected )
	{
		var h = new GateHarness( "string_select" );
		foreach ( var c in "ABCDEFGH" ) h.Set( c.ToString(), char.ToLowerInvariant( c ).ToString() );
		Assert.Equal( expected, h.Set( "Choice", choice ).Out() );
		Assert.Equal( "select(2) = b", Lbl( "string_select", "b", 2.0 ) );
	}

	[Fact]
	public void ToMemory()
	{
		var h = new GateHarness( "string_to_memory" );
		Assert.Equal( 0.0, h.Gate.ReadCell( 0 ) );
		Assert.Equal( 0.0, h.Gate.ReadCell( 1 ) );

		h.Set( "A", "Hi" );
		Assert.Equal( 1.0, h.Gate.ReadCell( 0 ) ); // changed
		Assert.Equal( 2.0, h.Gate.ReadCell( 1 ) );
		Assert.Equal( 72.0, h.Gate.ReadCell( 2 ) ); // 'H'
		Assert.Equal( 105.0, h.Gate.ReadCell( 3 ) ); // 'i'
		Assert.Equal( 0.0, h.Gate.ReadCell( 4 ) ); // outside
		Assert.Equal( 72.0, h.Gate.ReadCell( 2.5 ) ); // string.byte(s, 1.5): index truncates to 1
		Assert.Equal( 0.0, h.Out( "Memory" ) );

		h.Set( "A", "Yo" ); // still unaccepted -> queued
		Assert.Equal( 72.0, h.Gate.ReadCell( 2 ) );
		Assert.False( h.Gate.WriteCell( 0, 1 ) );
		Assert.False( h.Gate.WriteCell( 5, 0 ) );
		Assert.True( h.Gate.WriteCell( 0, 0 ) ); // accept -> takes the queued string
		Assert.Equal( 1.0, h.Gate.ReadCell( 0 ) );
		Assert.Equal( 89.0, h.Gate.ReadCell( 2 ) ); // 'Y'
		Assert.True( h.Gate.WriteCell( 0, 0 ) );
		Assert.Equal( 0.0, h.Gate.ReadCell( 0 ) );
	}

	[Fact]
	public void FromMemory()
	{
		var h = new GateHarness( "string_from_memory" );
		Assert.Equal( "", h.Out() );
		Assert.True( h.Gate.WriteCell( 1, 3.9 ) ); // length 3
		Assert.Equal( 3.0, h.Gate.ReadCell( 1 ) );
		Assert.True( h.Gate.WriteCell( 2, 65.7 ) );
		Assert.True( h.Gate.WriteCell( 3, 66 ) );
		Assert.Equal( 65.0, h.Gate.ReadCell( 2 ) );
		Assert.Equal( 0.0, h.Gate.ReadCell( 4 ) );
		Assert.Equal( 0.0, h.Gate.ReadCell( 0 ) );
		Assert.False( h.Gate.WriteCell( 2, -1 ) );
		Assert.False( h.Gate.WriteCell( 0, 2 ) );
		Assert.True( h.Gate.WriteCell( 0, 1 ) ); // cell 3 missing -> "AB"
		Assert.Equal( "AB", h.Out() );
		Assert.True( h.Gate.WriteCell( 4, 67 ) );
		Assert.True( h.Gate.WriteCell( 0, 1 ) );
		Assert.Equal( "ABC", h.Out() );
		Assert.Equal( 0.0, h.Out( "Memory" ) );
	}
}

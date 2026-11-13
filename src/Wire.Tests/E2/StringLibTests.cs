using System.Collections.Generic;
using System.Linq;
using Wire.E2;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>core/string.lua, run as E2 code. Expectations are worked out by hand from the Lua source.</summary>
public class StringLibTests
{
	const string Prelude = "S = \"abc\"\nE = \"\"";

	public static readonly TheoryData<string, string, double> NumCases = new()
	{
		{ "number operator_is(string this)", "S ? 1 : 2", 1 },
		{ "number operator_is(string this)", "E ? 1 : 2", 2 },
		{ "number operator>=(string lhs, string rhs)", "\"b\" >= \"b\"", 1 },
		{ "number operator<=(string lhs, string rhs)", "\"b\" <= \"a\"", 0 },
		{ "number operator>(string lhs, string rhs)", "\"ab\" > \"a\"", 1 },
		// byte order: uppercase sorts before lowercase
		{ "number operator<(string lhs, string rhs)", "\"Z\" < \"a\"", 1 },
		{ "number string:toNumber()", "\"42\":toNumber()", 42 },
		{ "number string:toNumber()", "\" 1.5e2 \":toNumber()", 150 },
		{ "number string:toNumber()", "\"0x1F\":toNumber()", 31 },
		{ "number string:toNumber()", "\"-.5\":toNumber()", -0.5 },
		{ "number string:toNumber()", "\"1e\":toNumber()", 0 },
		{ "number string:toNumber()", "\"abc\":toNumber()", 0 },
		{ "number string:toNumber()", "E:toNumber()", 0 },
		{ "number string:toNumber()", "\"inf\":toNumber()", double.PositiveInfinity },
		{ "number string:toNumber(number base)", "\"ff\":toNumber(16)", 255 },
		{ "number string:toNumber(number base)", "\"0xff\":toNumber(16)", 255 },
		{ "number string:toNumber(number base)", "\" -101 \":toNumber(2)", -5 },
		{ "number string:toNumber(number base)", "\"z\":toNumber(36)", 35 },
		{ "number string:toNumber(number base)", "\"12\":toNumber(2)", 0 },
		{ "number string:toNumber(number base)", "\"1.5\":toNumber(16)", 0 },
		{ "number string:toNumber(number base)", "\"10\":toNumber(10)", 10 },
		{ "number string:toNumber(number base)", "\"12\":toNumber(37)", 0 },
		{ "number toByte(string c)", "toByte(\"A\")", 65 },
		{ "number toByte(string c)", "toByte(E)", -1 },
		{ "number toByte(string str, number idx)", "toByte(S, 2)", 98 },
		{ "number toByte(string str, number idx)", "toByte(S, -1)", 99 },
		{ "number toByte(string str, number idx)", "toByte(S, 2.9)", 98 },
		{ "number toByte(string str, number idx)", "toByte(S, 5)", -1 },
		{ "number toUnicodeByte(string c)", "toUnicodeByte(toUnicodeChar(8364))", 8364 },
		{ "number toUnicodeByte(string c)", "toUnicodeByte(E)", -1 },
		{ "number string:length()", "S:length()", 3 },
		{ "number string:length()", "toUnicodeChar(8364):length()", 3 },
		{ "number string:unicodeLength()", "(\"a\" + toUnicodeChar(233) + toUnicodeChar(8364)):unicodeLength()", 3 },
		{ "number string:unicodeLength(number startPos, number endPos)", "(\"a\" + toUnicodeChar(233)):unicodeLength(1, -1)", 2 },
		{ "number string:unicodeLength(number startPos, number endPos)", "toChar(255):unicodeLength(1, -1)", -1 },
		{ "number string:unicodeLength(number startPos, number endPos)", "S:unicodeLength(1, 9)", -1 },
		{ "number string:unicodeLength(number startPos, number endPos)", "E:unicodeLength(1, 1)", 0 },
		{ "number string:findRE(string pattern)", "\"abbc\":findRE(\"b+\")", 2 },
		{ "number string:findRE(string pattern)", "S:findRE(\"%d\")", 0 },
		{ "number string:findRE(string pattern)", "S:findRE(\"[\")", 0 },
		{ "number string:findRE(string pattern, start)", "\"a1b2\":findRE(\"%d\", 3)", 4 },
		{ "number string:findRE(string pattern, start)", "\"a1b2\":findRE(\"%d\", -2)", 4 },
		{ "number string:find(string needle)", "\"a.b\":find(\".\")", 2 },
		{ "number string:find(string needle)", "S:find(\"x\")", 0 },
		{ "number string:find(string needle)", "S:find(E)", 1 },
		{ "number string:find(string needle, start)", "\"abcb\":find(\"b\", 3)", 4 },
		{ "number string:find(string needle, start)", "\"abcb\":find(\"b\", -1)", 4 },
		{ "number string:find(string needle, start)", "\"abcb\":find(\"b\", 9)", 0 },
	};

	[Theory]
	[MemberData( nameof( NumCases ) )]
	public void EvaluatesNumber( string signature, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr, Prelude ) );
	}

	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "string operator+(string lhs, string rhs)", "\"a\" + \"b\"", "ab" },
		{ "string operator+(string lhs, number rhs)", "\"x\" + 0.5", "x0.5" },
		{ "string operator+(string lhs, number rhs)", "\"x\" + 1e15", "x1e+15" },
		{ "string operator+(number lhs, string rhs)", "1 + \"a\"", "1a" },
		{ "string toChar(number n)", "toChar(65)", "A" },
		{ "string toChar(number n)", "toChar(65.9)", "A" },
		{ "string toChar(number n)", "toChar(256)", "" },
		{ "string toUnicodeChar(number byte)", "toUnicodeChar(233)", "\u00C3\u00A9" },
		{ "string toUnicodeChar(number byte)", "toUnicodeChar(0)", "" },
		{ "string toUnicodeChar(...args)", "toUnicodeChar(72, 105)", "Hi" },
		// non-numbers and out of range code points are skipped
		{ "string toUnicodeChar(...args)", "toUnicodeChar(72, \"x\", -1, 105.7)", "Hi" },
		{ "string toUnicodeChar(...args)", "toUnicodeChar()", "" },
		{ "string toUnicodeChar(array args)", "toUnicodeChar(array(72, 105))", "Hi" },
		{ "string string:index(number idx)", "S:index(2)", "b" },
		{ "string string:index(number idx)", "S:index(-1)", "c" },
		{ "string string:index(number idx)", "S:index(0)", "" },
		{ "string string:index(number idx)", "S:index(4)", "" },
		{ "string string:left(number idx)", "S:left(2)", "ab" },
		{ "string string:left(number idx)", "S:left(-1)", "abc" },
		{ "string string:right(number idx)", "S:right(2)", "bc" },
		// string.sub(s, -0) is the whole string
		{ "string string:right(number idx)", "S:right(0)", "abc" },
		{ "string string:sub(number start, number finish)", "S:sub(2, 3)", "bc" },
		{ "string string:sub(number start, number finish)", "S:sub(0, 1)", "a" },
		{ "string string:sub(number start, number finish)", "S:sub(-10, 2)", "ab" },
		{ "string string:sub(number start, number finish)", "S:sub(-2, -1)", "bc" },
		{ "string string:sub(number start, number finish)", "S:sub(3, 2)", "" },
		{ "string string:sub(number start, number finish)", "S:sub(1.9, 2.9)", "ab" },
		{ "string string:sub(start)", "S:sub(2)", "bc" },
		{ "string string:sub(start)", "S:sub(-1)", "c" },
		{ "string string:upper()", "\"aBc1\":upper()", "ABC1" },
		{ "string string:lower()", "\"AbC1\":lower()", "abc1" },
		{ "string string:repeat(number times)", "\"ab\":repeat(3)", "ababab" },
		{ "string string:repeat(number times)", "\"ab\":repeat(2.7)", "abab" },
		{ "string string:repeat(number times)", "\"ab\":repeat(-1)", "" },
		{ "string string:trim()", "\" a b \\t\":trim()", "a b" },
		{ "string string:trimLeft()", "\" a b \":trimLeft()", "a b " },
		{ "string string:trimRight()", "\" a b \":trimRight()", " a b" },
		{ "string string:replace(string needle, string new)", "\"aXbXc\":replace(\"X\", \"--\")", "a--b--c" },
		{ "string string:replace(string needle, string new)", "\"a.b\":replace(\".\", \"%\")", "a%b" },
		{ "string string:replace(string needle, string new)", "S:replace(E, \"z\")", "abc" },
		{ "string string:replaceRE(string pattern, string new)", "\"hello world\":replaceRE(\"o\", \"0\")", "hell0 w0rld" },
		{ "string string:replaceRE(string pattern, string new)", "\"hello world\":replaceRE(\"(%w+)\", \"<%1>\")", "<hello> <world>" },
		// gsub never pushes the unfinished capture when the replacement has no %, so Lua 5.1 does not complain
		{ "string string:replaceRE(string pattern, string new)", "S:replaceRE(\"(\", \"x\")", "xaxbxcx" },
		{ "string string:replaceRE(string pattern, string new)", "S:replaceRE(\"(\", \"%1\")", "" },
		{ "string string:reverse()", "S:reverse()", "cba" },
		{ "string format(string fmt, ...args)", "format(\"%d-%s-%.2f\", 5, \"x\", 1.5)", "5-x-1.50" },
		{ "string format(string fmt, ...args)", "format(\"%5.1f|%-3d|%x|%X\", 3.14159, 7, 255, 255)", "  3.1|7  |ff|FF" },
		{ "string format(string fmt, ...args)", "format(\"%s %s\", 1, 0.5)", "1 0.5" },
		{ "string format(string fmt, ...args)", "format(\"%d\")", "" },
		// exact ties round half to even, as glibc
		{ "string format(string fmt, ...args)", "format(\"%.2f %.0f %.0f %.1e\", 0.125, 2.5, 3.5, 125)", "0.12 2 4 1.2e+02" },
		{ "string string:matchFirst(string pattern)", "\"ab12cd\":matchFirst(\"%d+\")", "12" },
		{ "string string:matchFirst(string pattern)", "\"k=v\":matchFirst(\"(%w)=(%w)\")", "k" },
		{ "string string:matchFirst(string pattern)", "S:matchFirst(\"%d\")", "" },
		{ "string string:matchFirst(string pattern, position)", "\"1a2b\":matchFirst(\"%d\", 2)", "2" },
		{ "string string:matchFirst(string pattern, position)", "\"1a2b\":matchFirst(\"%d\", 4)", "" },
		{ "string compress(string plaintext)", "compress(\"hello hello hello hello\"):left(4)", "LZMA" },
		{ "string compress(string plaintext)", "toString(compress(\"abc\"):length())", "25" },
		{ "string decompress(string compressed)", "decompress(compress(\"hello hello hello hello wire\"))", "hello hello hello hello wire" },
		{ "string decompress(string compressed)", "decompress(compress(\"\"))", "" },
		{ "string hashCRC(string text)", "hashCRC(\"hello\")", "907060870" },
		{ "string hashMD5(string text)", "hashMD5(\"hello\")", "5d41402abc4b2a76b9719d911017c592" },
		{ "string hashSHA1(string text)", "hashSHA1(\"hello\")", "aaf4c61ddcc5e8a2dabede0f3b482cd9aea9434d" },
		{ "string hashSHA256(string text)", "hashSHA256(\"hello\")", "2cf24dba5fb0a30e26e83b2ac5b9e29e1b161e5c1fa7425e73043362938b9824" },
		{ "string hashMD5(string text)", "hashMD5(E)", "d41d8cd98f00b204e9800998ecf8427e" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void EvaluatesString( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr, Prelude ) );
	}

	/// <summary>Array results, compared element by element.</summary>
	public static readonly TheoryData<string, string, object[]> ArrCases = new()
	{
		{ "array string:explode(string delim)", "\"a,b,,c\":explode(\",\")", new object[] { "a", "b", "", "c" } },
		{ "array string:explode(string delim)", "\"a.b\":explode(\".\")", new object[] { "a", "b" } },
		{ "array string:explode(string delim)", "S:explode(E)", new object[] { "a", "b", "c" } },
		{ "array string:explodeRE( string delim )", "\"a1b22c\":explodeRE(\"%d+\")", new object[] { "a", "b", "c" } },
		{ "array string:explodeRE( string delim )", "S:explodeRE(\"[\")", new object[0] },
		{ "array string:match(string pattern)", "\"key=val\":match(\"(%w+)=(%w+)\")", new object[] { "key", "val" } },
		{ "array string:match(string pattern)", "\"key=val\":match(\"%w+\")", new object[] { "key" } },
		{ "array string:match(string pattern)", "S:match(\"%d\")", new object[0] },
		// position captures are numbers
		{ "array string:match(string pattern)", "S:match(\"()b()\")", new object[] { 2.0, 3.0 } },
		{ "array string:match(string pattern, position)", "\"a1b2\":match(\"%a(%d)\", 2)", new object[] { "2" } },
		{ "array string:toUnicodeByte(number startPos, number endPos)", "(\"a\" + toUnicodeChar(8364)):toUnicodeByte(1, -1)", new object[] { 97.0, 8364.0 } },
		{ "array string:toUnicodeByte(number startPos, number endPos)", "S:toUnicodeByte(2, 2)", new object[] { 98.0 } },
		{ "array string:toUnicodeByte(number startPos, number endPos)", "S:toUnicodeByte(1, 9)", new object[0] },
		{ "array string:toUnicodeByte(number startPos, number endPos)", "E:toUnicodeByte(1, 1)", new object[0] },
	};

	[Theory]
	[MemberData( nameof( ArrCases ) )]
	public void EvaluatesArray( string signature, string expr, object[] expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Arr( expr, Prelude ).ToArray() );
	}

	static List<List<object?>> Rows( E2Table t )
	{
		var rows = new List<List<object?>>();
		for ( int i = 1; i <= t.Size; i++ )
		{
			Assert.Equal( "r", t.NTypes[i] );
			rows.Add( (List<object?>)t.N[i]! );
		}
		return rows;
	}

	[Fact]
	public void Gmatch()
	{
		var t = (E2Table)Persist( "table", "\"a1b2\":gmatch(\"%a(%d)\")" )!;
		Assert.Equal( 2, t.Size );
		var rows = Rows( t );
		Assert.Equal( new object?[] { "1" }, rows[0] );
		Assert.Equal( new object?[] { "2" }, rows[1] );
		Assert.Equal( "table string:gmatch(string pattern)", Wire.E2.E2Registry.Standard.Funcs["gmatch(s:s)"].Header );
	}

	[Fact]
	public void GmatchFromPosition()
	{
		// this:Right(-position - 1) is string.sub(this, position + 1): the match starts one past position.
		var t = (E2Table)Persist( "table", "\"1234\":gmatch(\"%d\", 2)" )!;
		var rows = Rows( t );
		Assert.Equal( new[] { "3", "4" }, rows.Select( r => (string)r[0]! ) );
		Assert.Equal( "table string:gmatch(string pattern, position)", Wire.E2.E2Registry.Standard.Funcs["gmatch(s:sn)"].Header );
	}

	[Fact]
	public void GmatchMalformedPatternIsEmpty()
	{
		var t = (E2Table)Persist( "table", "\"abc\":gmatch(\"%\")" )!;
		Assert.Equal( 0, t.Size );
	}

	[Fact]
	public void IndexOperator()
	{
		Assert.Equal( "b", Str( "S[2]", Prelude ) );
		Assert.Equal( "c", Str( "S[-1]", Prelude ) );
		Assert.Equal( "", Str( "S[0]", Prelude ) );
		Assert.Equal( "", Str( "S[9]", Prelude ) );
	}

	[Fact]
	public void Iteration()
	{
		Assert.Equal( "1a2b3c", Str( "R", Prelude + "\nR = \"\"\nforeach(K:number, C:string = S) { R += K + C }" ) );
		Assert.Equal( 97 + 98 + 99, Num( "R", Prelude + "\nR = 0\nforeach(K:number, B:number = S) { R += B }" ) );
	}

	[Theory]
	[InlineData( "toChar(256)", "Invalid argument (256) (must not be NaN and be between 0 and 255)" )]
	[InlineData( "toChar(0 / 0)", "Invalid argument (-nan) (must not be NaN and be between 0 and 255)" )]
	[InlineData( "toUnicodeChar(0)", "Invalid argument (0) (must not be NaN and be between 1 and 1,114,112)" )]
	[InlineData( "\"1\":toNumber(1)", "Base out of range" )]
	[InlineData( "hashMD5(\"a\":repeat(131073))", "Input string is too long!" )]
	public void StrictErrors( string expr, string message )
	{
		var err = StrictError( "X = " + expr );
		Assert.NotNull( err );
		Assert.Contains( "'" + message + "'", err );
	}

	[Theory]
	[InlineData( "S:findRE(\"[\")", "malformed pattern (missing ']')" )]
	[InlineData( "S:matchFirst(\"(\")", "unfinished capture" )]
	[InlineData( "S:findRE(\"a*b*c*d*e*f*\")", "Regex is too complex! too many extenders" )]
	public void PatternErrors( string expr, string message )
	{
		var err = StrictError( "S = \"abc\"\nX = " + expr );
		Assert.NotNull( err );
		Assert.Contains( message, err );
	}

	[Fact]
	public void HashLimitIsAHardError()
	{
		// forceThrow: errors without @strict too
		var err = Run( "X = hashMD5(\"a\":repeat(131073))" );
		Assert.NotNull( err );
		Assert.Contains( "Input string is too long!", err );
	}

	[Fact]
	public void RepeatOverQuotaIsPerf()
	{
		var err = Run( "X = \"a\":repeat(1e7)" );
		Assert.NotNull( err );
		Assert.StartsWith( "tick quota exceeded", err );
	}
}

using Wire.E2;
using Wire.E2.Lib;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/serialization.lua with lua/wire/von.lua and util.TableToJSON / JSONToTable; expectations derived by hand
/// (the vON and JSON strings of the upstream corpus file runtime/libraries/serialization.txt included).
/// </summary>
public class SerializationLibTests
{
	// E2 table of the corpus's vonEncode(table(...)) test, with numbers in place of noentity()
	const string VonT = "~'ntypes\\\":{'n\\\"'n\\\"'r\\\"}'s\\\":{}'n\\\":{n1;2;{n1;2;3}}'size\\\":n3;'stypes\\\":{}";

	public static readonly TheoryData<string, string, string, string> StrCases = new()
	{
		// ---- vON encoding ----
		// main chunk: no braces, every number ends in ";"; the type prefix only when the type changes
		{ "string vonEncode(array data)", "vonEncode(array(\"foo\", 2, \"qux\"))", "", "'foo\"n2;'qux\"" },
		{ "string vonEncode(array data)", "vonEncode(array(1, 2, 3))", "", "n1;2;3;" },
		{ "string vonEncode(array data)", "vonEncode(array())", "", "" },
		{ "string vonEncode(array data)", "vonEncode(array(vec(1, 2, 3), vec(4, 5, 6), ang(1, 2, 3), 1.5))", "", "v1,2,3;4,5,6;a1,2,3;n1.5;" },
		// a string ending in a backslash uses the old string form; quotes are escaped
		{ "string vonEncode(array data)", "vonEncode(array(\"a\\\\\", \"say \\\"hi\\\"\"))", "", "\"a\\v\"'say \\\"hi\\\"\"" },
		{ "string vonEncode(array data)", "vonEncode(array(1 / 0, -1 / 0))", "", "ninf;-inf;" },
		// the raw E2 table: fields in LuaJIT's order, size a number
		{ "string vonEncode(table data) = e2function string vonEncode(array data)", "vonEncode(table(1, 2, array(1, 2, 3)))", "", "~'ntypes\":{'n\"'n\"'r\"}'s\":{}'n\":{n1;2;{n1;2;3}}'size\":n3;'stypes\":{}" },
		{ "string vonEncode(table data) = e2function string vonEncode(array data)", "vonEncode(table(\"a\" = 1))", "", "~'ntypes\":{}'s\":{~'a\":n1}'n\":{}'size\":n1;'stypes\":{~'a\":'n\"}" },
		{ "string vonEncode(table data) = e2function string vonEncode(array data)", "vonEncode(table())", "", "~'ntypes\":{}'s\":{}'n\":{}'size\":n0;'stypes\":{}" },
		{ "string vonEncode(table data) = e2function string vonEncode(array data)", "vonEncode(T) + vonError()", "T = table() T[\"self\", table] = T",
			"entities/gmod_wire_expression2/core/serialization.lua:202: Cannot encode a table with cyclic references" },
		{ "string vonEncode(table data) = e2function string vonEncode(array data)", "vonEncode(table(1 = F)) + vonError()", "let F = function() {}",
			"wire/von.lua:207: vON: No serializer defined for type \"function\"!" },
		{ "string vonError()", "vonError()", "", "" },

		// ---- vON decoding (re-encoded) ----
		{ "array vonDecode(string data)", "vonEncode(vonDecode(\"'foo\\\"n2;'qux\\\"\"))", "", "'foo\"n2;'qux\"" },
		{ "array vonDecode(string data)", "vonDecode(\"'foo\\\"n2;'qux\\\"\")[3, string]", "", "qux" },
		{ "array vonDecode(string data)", "vonDecode(\"'a\\\\\\\"b\\\"\")[1, string]", "", "a\"b" },
		// the old string form drops the character before the closing quote
		{ "array vonDecode(string data)", "vonDecode(\"\\\"abv\\\"\")[1, string]", "", "ab" },
		// booleans are single characters without separators
		{ "array vonDecode(string data)", "vonEncode(vonDecode(\"b1;0\"))", "", "b10" },
		// a nested Lua table stays raw inside the array
		{ "array vonDecode(string data)", "vonEncode(vonDecode(\"{n1;}\"))", "", "{n1}" },
		{ "array vonDecode(string data)", "vonEncode(vonDecode(\"n1;@'x\\\"\"))", "", "n1;@'x\"" },
		// Entity(5) without such an entity is NULL, which encodes as e0
		{ "array vonDecode(string data)", "vonEncode(vonDecode(\"e5;\"))", "", "e0;" },
		// "nan" after a number is read as "an"
		{ "array vonDecode(string data)", "vonEncode(vonDecode(\"n1;nan;\"))", "", "n1;-nan;" },
		{ "array vonDecode(string data)", "vonEncode(vonDecode(\"\"))", "", "" },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"n1;2\")", "wire/von.lua:370: vON: Number definition started... Found no end." },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"x\")", "wire/von.lua:180: vON: Malformed data... Can't find a proper type definition. Char#1:x" },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"{n1;\")", "wire/von.lua:261: vON: Reached end of string, incomplete table definition." },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"~'a\\\"'b\\\"\")", "wire/von.lua:309: vON: Malformed table... Two keys declared successively? Char#5:'" },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"~@:n1;\")", "wire/von.lua:297: table index is nil" },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"$1;\")", "wire/von.lua:335: vON: Table reference does not point to a (yet) known table!" },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"bx\")", "wire/von.lua:390: vON: Invalid value on boolean type... Char#2: x" },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"v1,2;\")", "wire/von.lua:646: vON: Vector definition started... Found no end." },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"ex;\")", "bad argument #1 to 'Entity' (number expected, got nil)" },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"'abc\")", "wire/von.lua:431: vON: String definition started... Found no end." },
		{ "array vonDecode(string data)", "vonError()", "vonDecode(\"{#1#}{#1#}\")", "wire/von.lua:237: vON: There already is a table of reference #1! Missing an option maybe?" },
		{ "table vonDecodeTable(string data)", "vonError()", "vonDecodeTable(\"n\")", "wire/von.lua:84: vON: Reached end of string, cannot form proper variable." },
		// table references: the same raw table twice
		{ "array vonDecode(string data)", "vonEncode(vonDecode(\"{#1#n7}$1;\"))", "", "{n7}{n7}" },

		// ---- JSON ----
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table(1 = 1, 2 = 2))", "", "[1,2]" },
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table(\"foo\", \"bar\", 1, \"baz\", array(1.1, 2.2, 3.3)))", "", "[\"foo\",\"bar\",1,\"baz\",[1.1,2.2,3.3]]" },
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table(\"a\" = 1, \"b\" = \"x\"))", "", "{\"a\":1,\"b\":\"x\"}" },
		// mixed keys: an object; vectors and angles are strings
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table(1 = 5, \"k\" = vec(1, 2.5, -3), \"a\" = ang(0, 90, 0)))", "", "{\"1\":5,\"k\":\"[1 2.5 -3]\",\"a\":\"{0 90 0}\"}" },
		// arrays keep numbers and strings only, leaving holes
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table(array(1, vec(), 3)))", "", "[{\"1\":1,\"3\":3}]" },
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table())", "", "[]" },
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table(0.1, 1e-7, 1.5e300, -0.5, 123.456, 1e21, 2^63))", "", "[0.1,1e-7,1.5e300,-0.5,123.456,1e21,9223372036854776000.0]" },
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table(\"a\\\"\\\\\\n\" + toChar(1)))", "", "[\"a\\\"\\\\\\n\\u0001\"]" },
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table(comp(1, 2)))", "", "[[1,2]]" },
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(T) + jsonError()", "T = table() T[1, table] = T",
			"entities/gmod_wire_expression2/core/serialization.lua:202: Cannot encode a table with cyclic references" },
		// the same table twice is not a cycle
		{ "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", "jsonEncode(table(T, T))", "T = table(1)", "[[1],[1]]" },
		{ "string jsonEncode( table data, prettyprint ) return jsonEncode_start( self, data, prettyprint ) end", "jsonEncode(table(1 = 1, \"a\" = array(1, \"x\"), \"e\" = table()), 1)", "",
			"{\n\t\"1\": 1,\n\t\"a\": [\n\t\t1,\n\t\t\"x\"\n\t],\n\t\"e\": []\n}" },
		{ "string jsonEncode( table data, prettyprint ) return jsonEncode_start( self, data, prettyprint ) end", "jsonEncode(table(1, 2), 0)", "", "[1,2]" },
		{ "string jsonError()", "jsonError()", "", "" },
		{ "table jsonDecode( string data )", "T[1, string] + T[4, string] + T[5, table][2, number]", "T = jsonDecode(\"[\\\"foo\\\",\\\"bar\\\",1,\\\"baz\\\",[1.1,2.2,3.3]]\")", "foobaz2.2" },
		// keys that are numbers become numbers, true becomes 1, "[x y z]" is a vector
		{ "table jsonDecode( string data )", "T[3, number] + T[\"v\", vector]:y() + T[\"a\", table][2, number] + T:count() + \"\"",
			"T = jsonDecode(\"{\\\"a\\\": [1, 2], \\\"3\\\": true, \\\"v\\\": \\\"[1 2 3]\\\"}\")", "8" },
		{ "table jsonDecode( string data )", "T[3, number] + T:count() + jsonError()", "T = jsonDecode(\"[1,null,3]\")", "5" },
		// invalid JSON is an empty table and no error
		{ "table jsonDecode( string data )", "T:count() + jsonError()", "T = jsonDecode(\"{bad\")", "0" },
		{ "table jsonDecode( string data )", "T:count() + jsonError()", "T = jsonDecode(\"{\\\"nan\\\": 1}\")", "0table index is NaN" },
		{ "table jsonDecode( string data )", "jsonEncode(jsonDecode(\"{\\\"x\\\":{\\\"y\\\":[true,\\\"\\\\u00e9\\\"]}}\"))", "", "{\"x\":{\"y\":[1,\"Ã©\"]}}" },
	};

	public static readonly TheoryData<string, string, string, double> Cases = new()
	{
		// the corpus's vonDecodeTable string
		{ "table vonDecodeTable(string data)", "T[2, number] + T[3, array][3, number]", "T = vonDecodeTable(\"" + VonT + "\")", 5 },
		{ "table vonDecodeTable(string data)", "T:count()", "T = vonDecodeTable(\"\")", 0 },
		{ "table vonDecodeTable(string data)", "T[\"a\", string]:length()", "T = vonDecodeTable(\"~'s\\\":{~'a\\\":'hi\\\"}'stypes\\\":{~'a\\\":'s\\\"}\")", 2 },
		// a value that fails its type's check is dropped
		{ "table vonDecodeTable(string data)", "T:count()", "T = vonDecodeTable(\"~'s\\\":{~'a\\\":n5}'stypes\\\":{~'a\\\":'s\\\"}\")", 0 },
		// gtables are never deserialized
		{ "table vonDecodeTable(string data)", "T:count()", "T = vonDecodeTable(\"~'s\\\":{~'a\\\":{}}'stypes\\\":{~'a\\\":'xgt\\\"}\")", 0 },
		// pre-#2399 vectors were tables
		{ "table vonDecodeTable(string data)", "T[\"p\", vector]:z()", "T = vonDecodeTable(\"~'s\\\":{~'p\\\":{n1;2;3}}'stypes\\\":{~'p\\\":'v\\\"}\")", 3 },
		// numeric array types: tonumber of each slot, else the default
		{ "table vonDecodeTable(string data)", "real(T[\"c\", complex]) + imag(T[\"c\", complex]) * 10", "T = vonDecodeTable(\"~'s\\\":{~'c\\\":{n3;'x\\\"}}'stypes\\\":{~'c\\\":'c\\\"}\")", 3 },
		{ "table vonDecodeTable(string data)", "real(T[\"c\", complex]) + T:count()", "T = vonDecodeTable(\"~'s\\\":{~'c\\\":n7}'stypes\\\":{~'c\\\":'c\\\"}\")", 1 },
		// n keys must be numbers; s keys are tostring'd
		{ "table vonDecodeTable(string data)", "T[\"4\", number] + T:count()", "T = vonDecodeTable(\"~'s\\\":{n1;2;3;4}'stypes\\\":{~n4:'n\\\"}\")", 5 },
		{ "array vonDecode(string data)", "vonDecode(\"n1;2;3;\"):count()", "", 3 },
		// keys that are not positive integers are not kept in an array
		{ "array vonDecode(string data)", "vonDecode(\"n1;~n2.5:n1;'k\\\":n2;\"):count()", "", 1 },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Strings( string signature, string expr, string prelude, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr, prelude ) );
	}

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Numbers( string signature, string expr, string prelude, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr, prelude ) );
	}

	[Fact]
	public void UnknownTypeIdsAreALuaError() =>
		Assert.Contains( "serialization.lua:165: attempt to index field '?' (a nil value)", Run( "vonDecodeTable(\"~'s\\\":{~'a\\\":n1}'stypes\\\":{~'a\\\":'zz\\\"}\")" ) );

	[Theory]
	[InlineData( 0.1, "0.1" )]
	[InlineData( 5, "5" )]
	[InlineData( -0.0, "0" )]
	[InlineData( 1e-7, "1e-7" )]
	[InlineData( 1.25e-5, "0.0000125" )]
	[InlineData( 1.5e-300, "1.5e-300" )]
	[InlineData( 1e22, "1e22" )]
	[InlineData( 1.2345e25, "1.2345e25" )]
	[InlineData( double.NaN, "NaN" )]
	[InlineData( double.NegativeInfinity, "-Infinity" )]
	public void JsonNumbers( double v, string expected ) => Assert.Equal( expected, SerializationLib.JsonNumber( v ) );

	[Fact]
	public void ErrorsReachTheOwnerAtMostTwiceASecond()
	{
		var bob = new FakePlayer( 1, "Bob" );
		var world = new WireWorld { Game = new FakeWorld() };
		var chip = new E2Chip( world ) { Owner = bob };
		chip.Setup( "@persist T:table\nvonDecode(\"x\") vonDecodeTable(\"y\") jsonEncode(T)\nT[1, table] = T" );
		Assert.False( chip.HasError, chip.LastError );
		Assert.Equal( new[] { "vonDecode error: wire/von.lua:180: vON: Malformed data... Can't find a proper type definition. Char#1:x" }, bob.ClientErrors );
		for ( int i = 0; i < 40; i++ ) world.Tick();
		chip.Execute();
		Assert.Equal( 2, bob.ClientErrors.Count );
	}
}

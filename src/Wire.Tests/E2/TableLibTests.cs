using System.Collections.Generic;
using Wire.E2;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/table.lua run as E2 code; expectations derived by hand from the Lua (WireLib.E2Table:Unset/Remove,
/// LuaJIT 2.0 table.insert/remove, table_tostring's formatting). Rows whose signature is not an e2function header
/// ("indexget(tsn)", "pushNumber(t:n)", ...) cover the per-type postinit loop.
/// </summary>
public class TableLibTests
{
	public static readonly TheoryData<string, string, string, double> Cases = new()
	{
		{ "number operator_is(table this)", "table() ? 1 : 2", "", 2 },
		{ "number operator_is(table this)", "table(1) ? 1 : 2", "", 1 },
		// the builtin, reached through a string call (table(...) literals compile to a collection)
		{ "table table(...tbl)", "T:count()", "T = \"table\"(5, \"a\")[table]", 2 },
		{ "table table(...tbl)", "T[1, number]", "T = \"table\"(5, \"a\")[table]", 5 },
		{ "table table(...tbl)", "T:typeids()[2, string] == \"s\"", "T = \"table\"(5, \"a\")[table]", 1 },

		{ "void table:clear()", "T:count() * 10 + T:exists(1)", "T = table(1 = 1, \"a\" = 2)\nT:clear()", 0 },
		{ "number table:count()", "table(1 = 1, 2 = 2, \"a\" = 3):count()", "", 3 },
		{ "number table:ncount()", "table(1 = 1, 2 = 2, \"a\" = 3):ncount()", "", 2 },
		{ "number table:ncount()", "table(5 = 1):ncount()", "", 0 },
		{ "number table:exists( index )", "table(1, 2):exists(2)", "", 1 },
		{ "number table:exists( index )", "table(1, 2):exists(3)", "", 0 },
		{ "number table:exists( string index )", "table(\"a\" = 1):exists(\"a\")", "", 1 },
		{ "number table:exists( string index )", "table(\"a\" = 1):exists(\"b\")", "", 0 },

		{ "table table:flip()", "F[\"a\", number] * 10 + F[\"b\", number]", "F = table(1 = \"a\", 2 = \"b\", \"x\" = 5):flip()", 12 },
		// ret.size is never updated
		{ "table table:flip()", "F:count()", "F = table(1 = \"a\", 2 = \"b\", \"x\" = 5):flip()", 0 },
		{ "table table:typeids()", "table(1 = 1, 2 = \"a\", \"k\" = vec()):typeids():count()", "", 3 },

		{ "number table:remove( number index )", "T:remove(2)", "T = table(1, 2, 3)", 1 },
		{ "number table:remove( number index )", "T[2, number] * 10 + T:count()", "T = table(1, 2, 3)\nT:remove(2)", 32 },
		{ "number table:remove( number index )", "table():remove(1)", "", 0 },
		{ "number table:remove( number index )", "T:remove(5)", "T = table(1, 2)", 0 },
		// #ntypes is 2, so table.remove fails and the entry is unset in place
		{ "number table:remove( number index )", "T:remove(5) * 100 + T:count() * 10 + T:exists(5)", "T = table(1 = 1, 2 = 2, 5 = 5)", 120 },
		{ "number table:remove( string index )", "T:remove(\"a\")", "T = table(\"a\" = 1, \"b\" = 2)", 1 },
		{ "number table:remove( string index )", "T:count() * 10 + T:exists(\"a\")", "T = table(\"a\" = 1, \"b\" = 2)\nT:remove(\"a\")", 10 },
		{ "number table:remove( string index )", "table(1):remove(\"a\")", "", 0 },
		{ "number table:unset( index )", "X * 100 + T:count() * 10 + T:exists(2) + T[3, number]", "T = table(1, 2, 3)\nX = T:unset(2)", 123 },
		{ "number table:unset( index )", "table(1):unset(2)", "", 0 },
		{ "number table:unset( string index ) = e2function number table:remove( string index )", "T:unset(\"a\") * 10 + T:count()", "T = table(\"a\" = 1)", 10 },

		{ "table table:clipToTypeid( string typeid )", "C:count() * 100 + C[2, number] * 10 + C[\"k\", number]", "C = table(1 = 1, 2 = \"a\", 3 = 2, \"k\" = 3, \"j\" = \"s\"):clipToTypeid(\"n\")", 323 },
		{ "table table:clipFromTypeid( string typeid )", "C:count() * 10 + C:exists(1)", "C = table(1 = 1, 2 = \"a\", 3 = 2, \"k\" = 3):clipFromTypeid(\"n\")", 10 },

		{ "table table:clone()", "T[2, table][1, number]", "T = table(1, table(2))\nC = T:clone()\nX = C[2, table]\nX[1, number] = 5", 2 },
		{ "table table:clone()", "C[\"self\", table]:id() == C:id()", "T = table()\nT[\"self\", table] = T\nC = T:clone()", 1 },
		{ "table table:clone()", "C:id() != T:id()", "T = table()\nT[\"self\", table] = T\nC = T:clone()", 1 },
		{ "table table:copy()", "T[2, table][1, number]", "T = table(1, table(2))\nC = T:copy()\nX = C[2, table]\nX[1, number] = 5", 5 },
		{ "table table:copy()", "C:count()", "C = table(1 = 1, \"a\" = 2):copy()", 2 },

		{ "table table:add( table rv2 )", "T:count() * 100 + T[2, number] * 10 + T[\"a\", number]", "T = table(1 = 1, \"a\" = 1):add(table(1 = 2, \"a\" = 5, \"b\" = 6))", 421 },
		{ "table table:merge( table rv2 )", "T:count() * 100 + T[1, number] * 10 + T[\"a\", number]", "T = table(1 = 1, 2 = 2, \"a\" = 1):merge(table(1 = 9, \"a\" = 5, \"b\" = 6))", 495 },
		{ "table table:difference( table rv2 )", "D:count() * 100 + D[1, number] * 10 + D[2, number]", "D = table(1 = 1, 2 = 2, 3 = 3, \"a\" = 1, \"b\" = 2):difference(table(1 = 5, \"a\" = 0))", 323 },
		{ "table table:intersect( table rv2 )", "I:count() * 100 + I[2, number] * 10 + I[\"a\", number]", "I = table(1 = 1, 2 = 2, 3 = 3, \"a\" = 1, \"b\" = 2):intersect(table(1 = 5, 2 = 6, \"a\" = 0))", 321 },

		{ "number table:pop()", "T:pop()", "T = table(1, 2)", 1 },
		{ "number table:pop()", "T:count() * 10 + T:exists(2)", "T = table(1, 2)\nT:pop()", 10 },
		{ "number table:pop()", "table():pop()", "", 0 },
		{ "number table:shift()", "T:shift()", "T = table(1, 2, 3)", 1 },
		{ "number table:shift()", "T[1, number] * 10 + T:count()", "T = table(1, 2, 3)\nT:shift()", 22 },
		// the size is decremented even when nothing was removed
		{ "number table:shift()", "X * 10 + T:count()", "T = table()\nX = T:shift()", -1 },

		{ "number table:min()", "table(3, 1, \"a\", 2):min()", "", 1 },
		{ "number table:min()", "table():min()", "", 0 },
		{ "number table:max()", "table(3, 1, \"a\", 2):max()", "", 3 },
		{ "number table:max()", "table(\"a\"):max()", "", 0 },
		{ "number table:minIndex()", "table(3, 1, 1):minIndex()", "", 2 },
		{ "number table:minIndex()", "table(\"a\"):minIndex()", "", 0 },
		{ "number table:maxIndex()", "table(3, 7, 7):maxIndex()", "", 2 },
		{ "number table:maxIndex()", "table():maxIndex()", "", 0 },
		{ "array table:typeidsArray()", "table():typeidsArray():count()", "", 0 },
		{ "array table:toArray()", "table(1, table(), 3):toArray()[3, number]", "", 3 },
		{ "table findToTable()", "findToTable():count()", "", 0 },

		{ "table invert(array arr)", "invert(array(\"a\", \"b\", 5))[\"b\", number]", "", 2 },
		{ "table invert(array arr)", "invert(array(\"a\", \"b\", 5))[\"5\", number]", "", 3 },
		{ "table invert(array arr)", "invert(array(vec(1, 2.5, 3)))[\"[1,2.5,3]\", number]", "", 1 },
		// duplicates: the last index wins, the size counts both
		{ "table invert(array arr)", "I:count() * 10 + I[\"a\", number]", "I = invert(array(\"a\", \"a\"))", 22 },
		{ "table invert(table tbl)", "invert(table(1 = \"x\", \"k\" = \"y\"))[\"x\", number]", "", 1 },
		{ "table invert(table tbl)", "invert(table(ang(1, 2, 3)))[\"[1,2,3]\", number]", "", 1 },
		{ "table invert(table tbl)", "invert(table(table()))[table():id(), number]", "", 0 },
		{ "array table:keys()", "table(1 = 5, 2 = 6, \"a\" = 1):keys():count()", "", 3 },
		{ "array table:values()", "table(1 = 5, 2 = table(), \"a\" = \"x\"):values():count()", "", 2 },

		{ "indexget(tsn)", "table(\"a\" = 5)[\"a\", number]", "", 5 },
		{ "indexget(tsn)", "table(\"a\" = \"s\")[\"a\", number]", "", 0 },
		{ "indexget(tnn)", "table(5)[1, number]", "", 5 },
		{ "indexget(tnn)", "table(5)[2, number]", "", 0 },
		{ "indexset(tsn)", "T:count()", "T = table()\nT[\"a\", number] = 1\nT[\"a\", number] = 2", 1 },
		{ "indexset(tnn)", "T:count() * 10 + T[1, number]", "T = table()\nT[1, number] = 1\nT[1, number] = 2", 12 },
		{ "removeNumber(t:s)", "T:removeNumber(\"a\")", "T = table(\"a\" = 5)", 5 },
		{ "removeNumber(t:s)", "T:count()", "T = table(\"a\" = 5)\nT:removeNumber(\"a\")", 0 },
		{ "removeNumber(t:s)", "table(\"a\" = \"x\"):removeNumber(\"a\")", "", 0 },
		{ "removeNumber(t:n)", "T:removeNumber(1) * 10 + T[1, number]", "T = table(1, 2, 3)", 12 },
		{ "pushNumber(t:n)", "T[2, number] * 10 + T:count()", "T = table(1)\nT:pushNumber(5)", 52 },
		{ "popNumber(t:)", "table(1, 2):popNumber()", "", 2 },
		{ "popNumber(t:)", "table(1, \"a\"):popNumber()", "", 0 },
		// table.insert(t, 0, v): t[1] = t[0] (nil), v goes to t[0]
		{ "insertNumber(t:nn)", "T[0, number] * 100 + T[2, number] * 10 + T[3, number] + T:exists(1)", "T = table(1, 2)\nT:insertNumber(0, 9)", 912 },
		{ "iter(sn=t)", "S", "S = 0\nforeach(K:string, V:number = table(\"a\" = 1, \"b\" = \"x\", \"c\" = 2)) { S += V }", 3 },
		{ "iter(nn=t)", "S", "S = 0\nforeach(K:number, V:number = table(1, \"x\", 3)) { S += K * V }", 10 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Evaluates( string signature, string expr, string prelude, double expected )
	{
		_ = signature;
		Assert.Equal( expected, Num( expr, prelude ) );
	}

	public static readonly TheoryData<string, string, string, string> StrCases = new()
	{
		{ "table table:flip()", "table(1 = \"a\", \"x\" = 5):flip()[5, string]", "", "x" },
		{ "table table:typeids()", "table(1 = 1, 2 = \"a\", \"k\" = vec()):typeids()[\"k\", string]", "", "v" },
		{ "table table:clipFromTypeid( string typeid )", "table(1, \"a\", 2):clipFromTypeid(\"n\")[2, string]", "", "a" },
		{ "string table:toString()", "table(1 = 1, \"a\" = \"b\"):toString()", "", "1\t=\t1\na\t=\tb\n" },
		{ "string table:toString()", "table(\"t\" = table(1)):toString()", "", "t:\n\t\t1\t=\t1\n" },
		{ "string table:toString()", "table(array(1, 2)):toString()", "", "1:\n\t\t1\t=\t1\n\t\t2\t=\t2\n" },
		{ "string table:toString()", "table(vec(1, 2, 3), ang(4, 5, 6), vec2(7, 8)):toString()", "", "1\t=\t[1,2,3]\n2\t=\t[4,5,6]\n3\t=\t[7,8]\n" },
		{ "string table:toString()", "table():toString()", "", "" },
		{ "array table:typeidsArray()", "table(1, \"a\", vec()):typeidsArray():concat(\",\")", "", "n,s,v" },
		{ "array table:toArray()", "table(1, \"a\", 4):toArray():concat(\",\")", "", "1,a,4" },
		{ "string table:concat()", "table(1, 2, 3):concat()", "", "123" },
		{ "string table:concat(string delimiter)", "table(1, \"a\", 2.5):concat(\",\")", "", "1,a,2.5" },
		{ "string table:concat(string delimiter, startindex)", "table(1, 2, 3):concat(\",\", 2)", "", "2,3" },
		{ "string table:concat(string delimiter, startindex)", "table(1, 2, 3):concat(\",\", 4)", "", "" },
		{ "string table:concat(string delimiter, startindex, endindex)", "table(1, 2, 3):concat(\",\", 2, 2)", "", "2" },
		{ "string table:concat(string delimiter, startindex, endindex)", "table(1, 2, 3):concat(\",\", 2, 1)", "", "2" },
		{ "string table:concat(startindex)", "table(1, 2, 3):concat(2)", "", "23" },
		{ "string table:concat(startindex,endindex)", "table(1, 2, 3):concat(1, 2)", "", "12" },
		{ "table invert(table tbl)", "invert(table(1 = \"x\", \"k\" = \"y\"))[\"y\", string]", "", "k" },
		{ "array table:keys()", "table(1 = 5, 2 = 6, \"a\" = 1):keys():concat(\",\")", "", "1,2,a" },
		{ "array table:values()", "table(1 = 5, 2 = table(), \"a\" = \"x\"):values():concat(\",\")", "", "5,x" },
		{ "removeString(t:n)", "table(\"a\", \"b\"):removeString(1)", "", "a" },
		{ "insertNumber(t:nn)", "T:concat(\",\")", "T = table(1, 2)\nT:insertNumber(1, 9)", "9,1,2" },
		{ "unshiftNumber(t:n)", "T:concat(\",\")", "T = table(1)\nT:unshiftNumber(0)", "0,1" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void EvaluatesString( string signature, string expr, string prelude, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Str( expr, prelude ) );
	}

	[Fact]
	public void IdIsTheTableAddress()
	{
		// "string table:id()": tostring(this)
		var chip = Ok( "@persist A:string B:string C:string\nT = table()\nA = T:id()\nB = T:id()\nC = table():id()" );
		var a = (string)chip.GetVar( "A" )!;
		Assert.StartsWith( "table: 0x", a );
		Assert.Equal( a, chip.GetVar( "B" ) );
		Assert.NotEqual( a, chip.GetVar( "C" ) );
	}

	static FakePlayer RunOwned( string code )
	{
		var ply = new FakePlayer( 1, "Bob" );
		var chip = new E2Chip( new WireWorld() ) { Owner = ply };
		chip.Setup( code );
		Assert.False( chip.HasError, chip.LastError );
		return ply;
	}

	[Fact]
	public void PrintTableChatPrintsEachLine()
	{
		// "void printTable( table tbl )"
		Assert.Equal( new[] { "1\t=\t1", "a:", "\t\t1\t=\tx" }, RunOwned( "printTable(table(1 = 1, \"a\" = table(\"x\")))" ).Chat );
		var big = RunOwned( "T = table()\nfor (I = 1, 201) { T[I, number] = I }\nprintTable(T)" );
		Assert.Equal( new[] { "Table has more than 200 (201) elements. PrintTable cancelled to prevent lag" }, big.Chat );
		var wide = RunOwned( "printTable(table(\"" + new string( 'x', 260 ) + "\"))" );
		Assert.Equal( new[] { "PrintTable attempted to print too much. PrintTable was cancelled to prevent lag" }, wide.Chat );
		// no owner: nothing happens
		Ok( "printTable(table(1))" );
	}

	[Fact]
	public void InvertReportsInvalidTypes()
	{
		Assert.Equal( new[] { "E2: invert(R): Invalid type (Angle) in array. Ignored." }, RunOwned( "invert(array(ang()))" ).Chat );
		// functions are keyed by their tostring
		Assert.Empty( RunOwned( "let F = function() {}\nassert(invert(table(F))[\"function()\", number] == 1)" ).Chat );
	}

	[Fact]
	public void ClipFromTypeidWithTableValuesIsALuaError()
	{
		// prf_clone is an undefined global in table.lua
		Assert.Contains( "prf_clone", Run( "table(1, array()):clipFromTypeid(\"n\")" ) );
	}

	[Fact]
	public void InsertKeyChecks()
	{
		Assert.Contains( "Insert key cannot be negative!", StrictError( "T = table()\nT:insertNumber(-1, 1)" ) );
		Assert.Contains( "Insert key too large!", StrictError( "T = table()\nT:insertNumber(2^32, 1)" ) );
		Assert.Null( Run( "T = table()\nT:insertNumber(-1, 1)" ) );
	}

	[Fact]
	public void IndexSetNaNIsALuaError()
	{
		Assert.Contains( "table index is NaN", Run( "T = table()\nT[0 / 0, number] = 1" ) );
	}

	[Fact]
	public void PrfAccounting()
	{
		var reg = E2Registry.Standard;
		double Prf( string sig, string[] types, params object?[] args )
		{
			var ctx = new E2Context( reg );
			reg.GetFunction( sig )!.Op!( ctx, args, types );
			return ctx.Prf;
		}
		var none = new string[0];
		E2Table Make( int n, int s )
		{
			var t = new E2Table();
			for ( int i = 1; i <= n; i++ ) { t.N[i] = (double)i; t.NTypes[i] = "n"; }
			for ( int i = 1; i <= s; i++ ) { t.S["k" + i] = (double)i; t.STypes["k" + i] = "n"; }
			t.Size = n + s;
			return t;
		}
		Assert.Equal( 1.0, Prf( "table(...)", new[] { "n", "n", "n" }, 1.0, 2.0, 3.0 ), 10 ); // #tbl / 3
		Assert.Equal( 1.0, Prf( "clone(t:)", none, Make( 2, 1 ) ), 10 ); // size / 3
		Assert.Equal( 1.0, Prf( "copy(t:)", none, Make( 2, 1 ) ), 10 );
		Assert.Equal( 2.0, Prf( "intersect(t:t)", none, Make( 2, 1 ), Make( 0, 0 ) ), 10 ); // size / 3 + entries / 3
		Assert.Equal( 2.0, Prf( "add(t:t)", none, Make( 2, 1 ), Make( 2, 1 ) ), 10 ); // rv2 size / 3 + this size / 3
		// one entry "1\t=\t1\n": cost 1 + 6 * 0.05, times 1/3
		Assert.Equal( 1.3 / 3, Prf( "toString(t:)", none, Make( 1, 0 ) ), 10 );
		Assert.Equal( 1.0, Prf( "flip(t:)", none, Make( 2, 1 ) ), 10 );
		Assert.Equal( 2.0 / 3, Prf( "concat(t:)", none, Make( 3, 0 ) ), 10 ); // (end - start) / 3
		// a nested table: + TABLE_INIT_COST; a nested array: + 1 + #arr / 3
		var outer = Make( 0, 0 );
		outer.N[1] = Make( 3, 0 ); outer.NTypes[1] = "t";
		outer.N[2] = new List<object?> { 1.0, 2.0, 3.0 }; outer.NTypes[2] = "r";
		outer.Size = 2;
		Assert.Equal( 2.0 / 3 + (1 + 1) + (1 + 1), Prf( "clone(t:)", none, outer ), 10 );
	}

	[Fact]
	public void InPlaceChangesTriggerTheVariablesHoldingTheTable()
	{
		// the postexecute hook: vclk[tbl] marks every variable still assigned to it
		var reg = E2Registry.Standard;
		var ctx = new E2Context( reg );
		reg.CallHook( "construct", ctx );
		var tbl = new E2Table();
		ctx.GlobalScope["O"] = tbl;
		ctx.GlobalScope["Stale"] = new E2Table();
		ctx.GlobalScope.Lookup![tbl] = new HashSet<string> { "O", "Stale" };
		ctx.GlobalScope.Vclk.Add( tbl );
		reg.CallHook( "postexecute", ctx );
		Assert.Contains( "O", ctx.GlobalScope.Vclk );
		Assert.DoesNotContain( "Stale", ctx.GlobalScope.Vclk );
		Assert.Equal( new[] { "O" }, ctx.GlobalScope.Lookup[tbl] );
	}

	[Fact]
	public void BlockedTypesHaveNoTableFunctions()
	{
		var reg = E2Registry.Standard;
		Assert.NotNull( reg.GetFunction( "op:indexget(tst)" ) );
		Assert.NotNull( reg.GetFunction( "op:indexget(tnr)" ) );
		Assert.NotNull( reg.GetFunction( "pushTable(t:t)" ) );
		Assert.NotNull( reg.GetFunction( "op:iter(sf=t)" ) );
		Assert.Equal( 18, reg.GetFunction( "removeNumber(t:n)" )!.Cost ); // legacy: 8 + 10
	}
}

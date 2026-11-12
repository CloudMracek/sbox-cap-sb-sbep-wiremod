using System.Collections.Generic;
using Wire.E2;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/array.lua run as E2 code; expectations derived by hand from the Lua (LuaJIT 2.0 table.insert/remove,
/// tostring, tonumber). Rows whose signature is not an e2function header ("indexget(rnn)", "pushNumber(r:n)",
/// ...) cover the per-type postinit loop, which registers legacy-style functions.
/// </summary>
public class ArrayLibTests
{
	public static readonly TheoryData<string, string, string, double> Cases = new()
	{
		{ "array array(...args)", "array(1, 2, 3):count()", "", 3 },
		{ "array array(...args)", "array():count()", "", 0 },
		{ "number operator_is(array this)", "array() ? 1 : 2", "", 1 },
		{ "number operator_is(array this)", "array(1) ? 1 : 2", "", 1 },

		{ "number array:pop()", "R:pop()", "R = array(1, 2)", 1 },
		{ "number array:pop()", "R:pop()", "R = array()", 0 },
		{ "number array:pop()", "R:count()", "R = array(1, 2)\nR:pop()", 1 },
		{ "number array:shift()", "R:shift()", "R = array(1, 2, 3)", 1 },
		{ "number array:shift()", "R[1, number]", "R = array(1, 2, 3)\nR:shift()", 2 },
		{ "number array:shift()", "R:shift()", "R = array()", 0 },
		{ "number array:remove( index )", "R:remove(2)", "R = array(1, 2, 3)", 1 },
		{ "number array:remove( index )", "R[2, number] * 10 + R:count()", "R = array(1, 2, 3)\nR:remove(2)", 32 },
		{ "number array:remove( index )", "R:remove(4)", "R = array(1, 2, 3)", 0 },
		{ "number array:remove( index )", "R:remove(0)", "R = array(1, 2, 3)", 0 },
		// the position is truncated to an integer
		{ "number array:remove( index )", "R[1, number]", "R = array(1, 2, 3)\nR:remove(1.9)", 2 },
		{ "number array:remove( index )", "R:remove(-0.5)", "R = array(1, 2, 3)", 0 },
		{ "number array:unset( index )", "R:unset(2)", "R = array(1, 2, 3)", 1 },
		{ "number array:unset( index )", "R:count() * 10 + R:exists(2)", "R = array(1, 2, 3)\nR:unset(2)", 30 },
		{ "number array:unset( index )", "R:unset(1.5)", "R = array(1, 2, 3)", 0 },
		{ "number array:unset( index )", "R:unset(4)", "R = array(1, 2, 3)", 0 },
		{ "number array:unset( index )", "R:count()", "R = array(1, 2, 3)\nR:unset(3)", 2 },
		{ "number array:exists( index )", "array(1, 2):exists(2)", "", 1 },
		{ "number array:exists( index )", "array(1, 2):exists(3)", "", 0 },
		{ "number array:exists( index )", "array(1, 2):exists(1.5)", "", 0 },
		{ "number array:exists( index )", "array(1, 2):exists(0)", "", 0 },
		{ "number array:count()", "array(1, \"a\", vec()):count()", "", 3 },
		{ "void array:clear()", "R:count()", "R = array(1, 2)\nR:clear()", 0 },
		{ "array array:clone()", "R:count() * 10 + C:count()", "R = array(1, 2)\nC = R:clone()\nC:pushNumber(3)", 23 },

		// tonumber(v) or 0: numeric strings count, other types are 0
		{ "number array:sum()", "array(1, \"2\", vec(5, 5, 5), \"0x10\", \" 3 \"):sum()", "", 22 },
		{ "number array:sum()", "array():sum()", "", 0 },
		{ "number array:average()", "array(1, 2, \"x\"):average()", "", 1 },
		{ "number array:average()", "array():average()", "", double.NaN },
		{ "number array:min()", "array(3, 1, 2):min()", "", 1 },
		{ "number array:min()", "array():min()", "", 0 },
		{ "number array:min()", "array(\"a\", 5):min()", "", 0 },
		{ "number array:minIndex()", "array(3, 1, 1):minIndex()", "", 2 },
		{ "number array:minIndex()", "array():minIndex()", "", 0 },
		{ "number array:max()", "array(3, 7, 2):max()", "", 7 },
		{ "number array:max()", "array(-3, -7):max()", "", -3 },
		{ "number array:max()", "array():max()", "", 0 },
		{ "number array:maxIndex()", "array(3, 7, 7):maxIndex()", "", 2 },
		{ "number array:maxIndex()", "array():maxIndex()", "", 0 },
		{ "number array:maxIndex()", "R:maxIndex()", "R = array()\nR[3, number] = 4\nR[5, number] = 9", 5 },

		{ "array array:add( array other )", "array(1, 2):add(array(3)):count()", "", 3 },
		{ "array array:add( array other )", "array():add(array()):count()", "", 0 },
		// ret[#ret + 1] = other[i]: holes in other are skipped
		{ "array array:add( array other )", "R:count() * 10 + R[3, number]", "O = array()\nO[2, number] = 5\nR = array(1, 2):add(O)", 35 },
		{ "array array:merge( array other )", "M[1, number] * 100 + M[2, number] * 10 + M:count()", "M = array(1, 2, 3):merge(array(9))", 923 },
		{ "array array:merge( array other )", "array():merge(array()):count()", "", 0 },
		{ "array array:merge( array other )", "array():merge(array(4, 5)):count()", "", 2 },

		// the per-type loop
		{ "indexget(rnn)", "R[2, number]", "R = array(1, 2)", 2 },
		{ "indexget(rnn)", "R[2.7, number]", "R = array(1, 2)", 2 },
		{ "indexget(rnn)", "R[3, number]", "R = array(1, 2)", 0 },
		{ "indexget(rnn)", "R[1, number]", "R = array(\"a\")", 0 },
		{ "indexset(rnn)", "R[2, number]", "R = array(1, 2)\nR[2.9, number] = 7", 7 },
		{ "number(r:n)", "R:number(1)", "R = array(5)", 5 },
		{ "setNumber(r:nn)", "R:setNumber(2, 7) * 10 + R[2, number]", "R = array(1, 2)", 77 },
		{ "pushNumber(r:n)", "R:pushNumber(3) * 10 + R:count()", "R = array(1, 2)", 33 },
		{ "popNumber(r:)", "R:popNumber() * 10 + R:count()", "R = array(1, 2)", 21 },
		// the value is removed even when it has another type
		{ "popNumber(r:)", "R:popNumber() * 10 + R:count()", "R = array(1, \"a\")", 1 },
		{ "popNumber(r:)", "R:popNumber()", "R = array()", 0 },
		{ "shiftNumber(r:)", "R:shiftNumber() * 10 + R[1, number]", "R = array(1, 2)", 12 },
		{ "removeNumber(r:n)", "R:removeNumber(2) * 10 + R:count()", "R = array(1, 2, 3)", 22 },
		{ "removeNumber(r:n)", "R:removeNumber(9) * 10 + R:count()", "R = array(1, 2, 3)", 3 },
		{ "insertNumber(r:nn)", "R:insertNumber(-1, 9) * 10 + R:count()", "R = array(1, 2)", 2 },
		{ "insertNumber(r:nn)", "R:insertNumber(2, 9) + R:count()", "R = array(1, 2)", 12 },
		{ "unshiftNumber(r:n)", "R:unshiftNumber(9) + R[1, number] * 10", "R = array(1, 2)", 99 },
		{ "indexOf(r:n)", "array(1, 2, 3):indexOf(2)", "", 2 },
		{ "indexOf(r:n)", "array(1, 2, 3):indexOf(4)", "", 0 },
		// typecheck: the string "1" is skipped
		{ "indexOf(r:s)", "array(1, \"1\"):indexOf(\"1\")", "", 2 },
		{ "indexOf(r:v)", "array(1, vec(1, 2, 3)):indexOf(vec(1, 2, 3))", "", 2 },
		{ "indexOf(r:xv2)", "array(vec2(1, 2), vec4(1, 2, 3, 4)):indexOf(vec2(1, 2))", "", 1 },
		{ "indexOf(r:xv4)", "array(vec2(1, 2), vec4(1, 2, 3, 4)):indexOf(vec4(1, 2, 3, 4))", "", 2 },
		{ "indexget(rnv)", "R[1, vector]:x() + R[2, vector]:x()", "R = array(vec(5, 0, 0), 2)", 5 },
		// foreach stops at the first value of another type (or the first hole)
		{ "iter(nn=r)", "S", "S = 0\nR = array(1, 2, \"x\", 4)\nforeach(K:number, V:number = R) { S += V }", 3 },
		{ "iter(nn=r)", "S", "S = 0\nR = array(1 = 20, 50 = 200)\nforeach(K:number, V:number = R) { S += K * V }", 20 },
		{ "iter(ns=r)", "S", "S = 0\nR = array(\"a\", \"b\")\nforeach(K:number, V:string = R) { S += K }", 3 },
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
		{ "string array:concat()", "array(1, 2, 3):concat()", "", "123" },
		{ "string array:concat()", "array(vec(1, 2, 3)):concat()", "", "1.000000 2.000000 3.000000" },
		{ "string array:concat()", "array():concat()", "", "" },
		{ "string array:concat(string delimiter)", "array(1, \"a\", 2.5):concat(\",\")", "", "1,a,2.5" },
		{ "string array:concat(string delimiter, startindex)", "array(1, 2, 3):concat(\",\", 2)", "", "2,3" },
		{ "string array:concat(string delimiter, startindex)", "array(1, 2, 3):concat(\",\", 4)", "", "" },
		{ "string array:concat(string delimiter, startindex)", "array(1, 2, 3):concat(\",\", 0)", "", "nil,1,2,3" },
		// fractional start: tab[1.5], tab[2.5] are nil
		{ "string array:concat(string delimiter, startindex)", "array(1, 2, 3):concat(\",\", 1.5)", "", "nil,nil" },
		{ "string array:concat(string delimiter, startindex, endindex)", "array(1, 2, 3):concat(\",\", 2, 2)", "", "2" },
		// endindex is clamped to [startindex, #tab]
		{ "string array:concat(string delimiter, startindex, endindex)", "array(1, 2, 3):concat(\",\", 2, 1)", "", "2" },
		{ "string array:concat(string delimiter, startindex, endindex)", "array(1, 2, 3):concat(\",\", 1, 9)", "", "1,2,3" },
		{ "string array:concat(startindex)", "array(1, 2, 3):concat(2)", "", "23" },
		{ "string array:concat(startindex,endindex)", "array(1, 2, 3):concat(1, 2)", "", "12" },
		{ "string array:concat()", "R:concat(\",\")", "R = array(1)\nR[3, number] = 3", "1,nil,3" },
		{ "string toString(array array)", "toString(array(1, \"a\\\"b\", vec(1, 2.5, 3), ang(1, 2, 3)))", "", "array(1, \"a\\\"b\", vec(1,2.5,3), ang(1,2,3))" },
		{ "string toString(array array)", "toString(array())", "", "array()" },
		{ "string array:toString() = e2function string toString(array array)", "R:toString()", "R = array(1)\nR[3, number] = 3", "array(1, nil, 3)" },
		{ "insertNumber(r:nn)", "R:concat(\",\")", "R = array(1, 2)\nR:insertNumber(1, 9)", "9,1,2" },
		// table.insert(t, 0, v): t[1] = t[0] (nil), v goes to t[0]
		{ "insertNumber(r:nn)", "R:concat(\",\")", "R = array(1, 2)\nR:insertNumber(0.5, 9)", "nil,1,2" },
		{ "unshiftString(r:s)", "R:concat(\",\")", "R = array(\"b\")\nR:unshiftString(\"a\")", "a,b" },
		{ "pushString(r:s)", "R:pushString(\"z\") + R:concat()", "R = array(\"b\")", "zbz" },
		{ "string(r:n)", "R:string(1) + R[2, string]", "R = array(\"a\", 2)", "a" },
		{ "indexset(rns)", "R:concat(\",\")", "R = array()\nR[2, string] = \"x\"", "nil,x" },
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
		// "string array:id()": tostring(this)
		var chip = Ok( "@persist A:string B:string C:string\nR = array()\nA = R:id()\nB = R:id()\nC = array():id()" );
		var a = (string)chip.GetVar( "A" )!;
		Assert.StartsWith( "table: 0x", a );
		Assert.Equal( a, chip.GetVar( "B" ) );
		Assert.NotEqual( a, chip.GetVar( "C" ) );
	}

	[Fact]
	public void PrfAccounting()
	{
		var reg = E2Registry.Standard;
		double Prf( string sig, params object?[] args )
		{
			var ctx = new E2Context( reg );
			reg.GetFunction( sig )!.Op!( ctx, args, new string[0] );
			return ctx.Prf;
		}
		var six = new List<object?> { 1.0, 2.0, null, 4.0, 5.0, 6.0 };
		Assert.Equal( 2.5, Prf( "sum(r:)", six ) ); // 5 values / 2
		Assert.Equal( 2.0, Prf( "clone(r:)", six ) ); // #this / 3
		Assert.Equal( 2.0, Prf( "concat(r:s)", six, "," ) );
		Assert.Equal( 6.0, Prf( "toString(r)", six ) ); // #array
		Assert.Equal( 1.0, Prf( "array(...)", 1.0, 2.0, 3.0, 4.0 ) ); // #args / 4
		Assert.Equal( 2.0, Prf( "indexOf(r:n)", six, 2.0 ) ); // found at i
		Assert.Equal( 6.0, Prf( "indexOf(r:n)", six, 9.0 ) ); // #arr
		Assert.Equal( 1.0, Prf( "add(r:r)", new List<object?> { 1.0, 2.0 }, new List<object?> { 3.0 } ) ); // #ret / 3
	}

	[Fact]
	public void ToStringOverTheTickQuotaIsPerf()
	{
		var big = new List<object?>();
		for ( int i = 0; i < 30000; i++ ) big.Add( 1.0 );
		var ctx = new E2Context( E2Registry.Standard );
		var ex = Assert.Throws<E2RuntimeException>( () => E2Registry.Standard.GetFunction( "toString(r)" )!.Op!( ctx, new object?[] { big }, new string[0] ) );
		Assert.Equal( "perf", ex.Message );
	}

	[Fact]
	public void CorpusArrayScriptWithoutEntities()
	{
		// runtime/types/array.txt minus its entity() lines (entity.lua is not ported)
		Ok( """
			local A = array()
			A:pushNumber(55)
			assert(A[1, number] == 55)
			assert(A:count() == 1)
			assert(A:popNumber() == 55)
			assert(A:count() == 0)
			local KV = array(1 = 20, 50 = 200, 100 = 2000)
			assert(KV[1, number] == 20)
			assert(KV[50, number] == 200)
			assert(KV[100, number] == 2000)
			local Rec = 0
			foreach(I:number, V:number = KV) {
				Rec++
				assert(KV[I, number] == V)
			}
			assert(Rec == 1)
			A[1, vector] = vec()
			assert(A[1, vector] == vec())
			""" );
	}

	[Fact]
	public void IndexSetNaNIsALuaError()
	{
		Assert.Contains( "table index is NaN", Run( "R = array()\nR[0 / 0, number] = 1" ) );
	}

	[Fact]
	public void BlockedTypesHaveNoArrayFunctions()
	{
		var reg = E2Registry.Standard;
		Assert.Null( reg.GetFunction( "op:indexget(rnr)" ) );
		Assert.Null( reg.GetFunction( "op:indexget(rnt)" ) );
		Assert.NotNull( reg.GetFunction( "pushVector2(r:xv2)" ) );
		Assert.NotNull( reg.GetFunction( "op:iter(nf=r)" ) );
	}
}

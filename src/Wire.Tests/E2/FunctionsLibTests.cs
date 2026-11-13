using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>core/functions.lua; expectations derived by hand.</summary>
public class FunctionsLibTests
{
	const string Fns = "@persist Unset:function\nlet F = function(A:number, B:vector2, C:string) { return A }\nlet V = function() {}\n";

	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "number operator_is(function f)", "toString(F ? 1 : 2)", "1" },
		{ "number operator_is(function f)", "toString(Unset ? 1 : 2)", "2" },
		{ "array function:getParameterTypes()", "F:getParameterTypes():concat(\",\")", "n,xv2,s" },
		{ "array function:getParameterTypes()", "toString(V:getParameterTypes():count())", "0" },
		{ "string function:getReturnType()", "F:getReturnType()", "n" },
		{ "string function:getReturnType()", "V:getReturnType()", "" },
		{ "string toString(function func)", "toString(F)", "function(nxv2s): n" },
		{ "string toString(function func)", "toString(V)", "function()" },
		{ "string toString(function func)", "toString(Unset)", "nil" },
		{ "string function:toString() = e2function string toString(function func)", "V:toString()", "function()" },
		{ "string function:toString() = e2function string toString(function func)", "F:toString()", "function(nxv2s): n" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Strings( string signature, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr, Fns ) );
	}

	[Theory]
	[InlineData( "Unset:getParameterTypes()", "functions.lua:40: attempt to index local 'this' (a nil value)" )]
	[InlineData( "Unset:getReturnType()", "functions.lua:46: attempt to index local 'this' (a nil value)" )]
	public void NilLambdasAreLuaErrors( string expr, string error ) => Assert.Contains( error, Chip( Fns + "X = " + expr ).LastError );

	[Fact]
	public void FunctionsCannotBeOutputs() => Assert.Contains( "You may not output a function", Chip( "@outputs F:function\nF = function() {}" ).LastError ?? "" );
}

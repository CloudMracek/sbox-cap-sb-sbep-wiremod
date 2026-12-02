using System.Collections.Generic;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Wiremod;

/// <summary>wire/von.lua: the strings WireLib.von.serialize writes and the tables WireLib.von.deserialize reads back.</summary>
public class VonTests
{
	[Fact]
	public void TheMainChunkHasNoBracesAndTheLastNumberKeepsItsSemicolon()
	{
		Assert.Equal( "n1;2;3;", WireLib.von.serialize( new List<object?> { 1.0, 2.0, 3.0 } ) );
		Assert.Equal( "b10", WireLib.von.serialize( new List<object?> { true, false } ) );
		Assert.Equal( "v1,2,3;a4,5.5,6;", WireLib.von.serialize( new List<object?> { new Vec3( 1, 2, 3 ), new Ang( 4, 5.5, 6 ) } ) );
	}

	[Fact]
	public void NestedTablesAreBracedAndKeyValuesFollowTheTilde()
	{
		Assert.Equal( "{n1}{n2}", WireLib.von.serialize( new List<object?> { new List<object?> { 1.0 }, new List<object?> { 2.0 } } ) );
		Assert.Equal( "~'a\":'x\"", WireLib.von.serialize( new Dictionary<string, object?> { ["a"] = "x" } ) );
		Assert.Equal( "'q\\\"q\"", WireLib.von.serialize( new List<object?> { "q\"q" } ) );
		Assert.Equal( "\"end\\v\"", WireLib.von.serialize( new List<object?> { "end\\" } ) );
	}

	[Fact]
	public void DeserializeReadsBackNumbersStringsAndKeys()
	{
		var t = (Dictionary<object, object?>)WireLib.von.deserialize( "n1;2;3;~'a\":'x\"'b\":{n7}" )!;
		Assert.Equal( 1.0, t[1.0] );
		Assert.Equal( 3.0, t[3.0] );
		Assert.Equal( "x", t["a"] );
		Assert.Equal( 7.0, ((Dictionary<object, object?>)t["b"]!)[1.0] );
		var u = (Dictionary<object, object?>)WireLib.von.deserialize( "\"end\\v\"'q\\\"q\"ninf;-inf;nan;" )!;
		Assert.Equal( "end\\", u[1.0] );
		Assert.Equal( "q\"q", u[2.0] );
		Assert.Equal( double.PositiveInfinity, u[3.0] );
		Assert.Equal( double.NegativeInfinity, u[4.0] );
		Assert.True( double.IsNaN( (double)u[5.0]! ) );
	}

	[Fact]
	public void CheckRecursionWritesReferencesThatReadBackAsTheSameTable()
	{
		var t = new Dictionary<string, object?>();
		t["self"] = t;
		var s = WireLib.von.serialize( t, true );
		Assert.Equal( "#1#~'self\":$1;", s );
		var r = (Dictionary<object, object?>)WireLib.von.deserialize( s )!;
		Assert.Same( r, r["self"] );
	}

	[Fact]
	public void ErrorsCarryTheChunkAndLineOfTheLuaErrorCall()
	{
		Assert.Equal( "lua/wire/von.lua:793: vON: You must deserialize a string, not a number", Assert.Throws<LuaError>( () => WireLib.von.deserialize( 5.0 ) ).Message );
		Assert.Equal( "lua/wire/von.lua:810: vON: You must serialize a table, not a string", Assert.Throws<LuaError>( () => WireLib.von.serialize( "x" ) ).Message );
		Assert.Equal( "lua/wire/von.lua:207: vON: No serializer defined for type \"function\"!", Assert.Throws<LuaError>( () => WireLib.von.serialize( new List<object?> { (System.Action)(() => { }) } ) ).Message );
		Assert.Equal( "lua/wire/von.lua:261: vON: Reached end of string, incomplete table definition.", Assert.Throws<LuaError>( () => WireLib.von.deserialize( "{n1;" ) ).Message );
		Assert.Equal( "lua/wire/von.lua:335: vON: Table reference does not point to a (yet) known table!", Assert.Throws<LuaError>( () => WireLib.von.deserialize( "$4;" ) ).Message );
		Assert.Equal( "lua/wire/von.lua:237: vON: There already is a table of reference #1! Missing an option maybe?", Assert.Throws<LuaError>( () => WireLib.von.deserialize( "#1#{#1#}" ) ).Message );
		Assert.NotNull( WireLib.von.deserialize( "#1#{#1#}", true ) );
	}
}

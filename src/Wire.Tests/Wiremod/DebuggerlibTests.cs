using System.Collections.Generic;
using Wire.Gmod;
using Wire.Tests.Space;
using Xunit;

namespace Wire.Tests.Wiremod;

/// <summary>wire/server/debuggerlib.lua: WireLib.Debugger.formatPort and WireLib.registerDebuggerFormat, loaded by the world.</summary>
[Collection( "WireGlobals" )]
public class DebuggerlibTests
{
	static DebuggerFormatPort Load()
	{
		GmodWorld.For( Sp.W() ).Enter();
		return WireLib.DebuggerFormatPort!;
	}

	[Fact]
	public void ThePlainTypesFormatLikeStringFormat()
	{
		var f = Load();
		Assert.Equal( "1.500", f.Index( "NORMAL" )( 1.5, null ) );
		Assert.Equal( "\"hi\"", f.Index( "STRING" )( "hi", null ) );
		Assert.Equal( "(1.0,2.0,-3.2)", f.Index( "VECTOR" )( new Vec3( 1, 2, -3.25 ), null ) );
		Assert.Equal( "(4.0,5.0,6.0)", f.Index( "ANGLE" )( new Ang( 4, 5, 6 ), null ) );
		Assert.Equal( "(null)", f.Index( "ENTITY" )( null, null ) );
		Assert.Equal( "[11=1,12=2,21=3,22=4.5]", f.Index( "MATRIX2" )( new List<object?> { 1.0, 2.0, 3.0, 4.5 }, null ) );
	}

	[Fact]
	public void MissingTypesAnswerTheirOwnNameThroughIndex()
	{
		var f = Load();
		Assert.Equal( "WIRELINK", f.Index( "WIRELINK" )( null, null ) );
		Assert.Equal( "BONE", f.Index( "BONE" )( null, null ) ); // e2_tostring_bone is nil when debuggerlib.lua loads
		Assert.False( f.ContainsKey( "BONE" ) );
	}

	[Fact]
	public void ArrayListsTenElementsAndCutsTheLastSeparator()
	{
		var f = Load();
		var arr = new List<object?> { 1.0, "a", new Vec3( 1, 2, 3 ), new List<object?> { 1.0, 2.0 }, new List<object?> { 1.0, 2.0, 3.0 }, true };
		Assert.Equal( "{1=1.000, 2=\"a\", 3=(1.0,2.0,3.0), 4=VECTOR2, 5=(1.0,2.0,3.0), 6=No Display for boolean}", f.Index( "ARRAY" )( arr, null ) );
		Assert.Equal( "{1=1.000,\n2=2.000}", f.Index( "ARRAY" )( new List<object?> { 1.0, 2.0 }, true ) );
		var many = new List<object?>();
		for ( int i = 0; i < 12; i++ ) many.Add( (double)i );
		Assert.EndsWith( "10=9.000}", f.Index( "ARRAY" )( many, null ) );
	}

	[Fact]
	public void TableReadsTheTypeIdOutOfTheKey()
	{
		var f = Load();
		var t = new Dictionary<string, object?> { ["n1"] = 5.0, ["s2"] = "x", ["xv4k"] = new List<object?> { 1.0, 2.0, 3.0, 4.0 } };
		Assert.Equal( "{1=5.000, 2=\"x\", k=No Display for table}", f.Index( "TABLE" )( t, null ) );
	}

	[Fact]
	public void RegisterDebuggerFormatUppercasesTheName()
	{
		var f = Load();
		WireLib.registerDebuggerFormat( "vector2", ( v, _ ) => "v2" );
		Assert.Equal( "{1=v2}", f.Index( "ARRAY" )( new List<object?> { new List<object?> { 1.0, 2.0 } }, null ) );
	}
}

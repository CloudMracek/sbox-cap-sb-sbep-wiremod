using System.Collections.Generic;
using Wire.Gmod;
using Wire.Tests.Space;
using Xunit;

namespace Wire.Tests.Wiremod;

/// <summary>wire/tool_loader.lua: WireToolSetup open / close / SetupMax / SetupLinking and WireLib.SendMarks.</summary>
[Collection( "WireGlobals" )]
public class ToolLoaderTests
{
	[Fact]
	public void SetupOpensFillsAndClosesTheTool()
	{
		GmodWorld.For( Sp.W() ).Enter();
		WireToolSetup.setCategory( "Detection", "Other" );
		var t = WireToolSetup.open( "testtool", "Test Tool", "gmod_wire_testtool", null, "Test Tools" );
		Assert.Equal( "wire_testtool", t.Mode );
		Assert.Equal( "testtool", t.short_name );
		Assert.Equal( "Detection", t.Category );
		Assert.Equal( new List<string> { "Other" } /* the varargs only */, t.Wire_MultiCategories );
		WireToolSetup.SetupMax( 7 );
		Assert.Equal( "wire_testtools", t.MaxLimitName ); // "gmod_wire_testtool":sub(6).."s"
		WireToolSetup.SetupLinking( true, "prop" );
		Assert.Equal( true, t.SingleLink );
		WireToolSetup.close();
		Assert.Null( WireToolSetup.TOOL );
		Assert.Same( t, WireToolSetup.SWEP_Tool["wire_testtool"] );
	}

	[Fact]
	public void OpeningAgainClosesThePreviousTool()
	{
		GmodWorld.For( Sp.W() ).Enter();
		WireToolSetup.setCategory( "Detection" );
		var a = WireToolSetup.open( "ta", "A" );
		var b = WireToolSetup.open( "tb", "B" );
		Assert.Same( a, WireToolSetup.SWEP_Tool["wire_ta"] );
		Assert.Same( b, WireToolSetup.TOOL );
		Assert.Null( b.Wire_MultiCategories );
		WireToolSetup.close();
	}
}

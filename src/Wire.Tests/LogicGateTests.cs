using Wire.Gates;
using Xunit;

namespace Wire.Tests;

[Xunit.Collection( "GlobalLabelSetting" )]
public class LogicGateTests
{
	[Theory]
	[InlineData( "and", new double[] { 1, 1 }, 1 )]
	[InlineData( "and", new double[] { 1, 0 }, 0 )]
	[InlineData( "and", new double[] { 1, 1, -1 }, 0 )]
	[InlineData( "or", new double[] { 0, 0 }, 0 )]
	[InlineData( "or", new double[] { 0, 0.5 }, 1 )]
	[InlineData( "xor", new double[] { 1, 1, 1 }, 1 )]
	[InlineData( "xor", new double[] { 1, 1 }, 0 )]
	[InlineData( "nand", new double[] { 1, 1 }, 0 )]
	[InlineData( "nand", new double[] { 1, 0 }, 1 )]
	[InlineData( "nor", new double[] { 0, 0 }, 1 )]
	[InlineData( "xnor", new double[] { 1, 1 }, 1 )]
	[InlineData( "xnor", new double[] { 1, 0, 0 }, 0 )]
	public void TruthTable( string key, double[] ins, double expected )
	{
		var h = new GateHarness( key );
		var names = "ABCDEFGH";
		for ( int i = 0; i < ins.Length; i++ ) h.Set( names[i].ToString(), ins[i] );
		Assert.Equal( expected, h.N() );
	}

	[Fact]
	public void UnconnectedCompactInputsAreDropped()
	{
		// Only C connected and positive: compact list is {C, 0} -> "and" is 0, "or" is 1.
		var and = new GateHarness( "and" ).Set( "C", 1.0 );
		Assert.Equal( 0.0, and.N() );
		var or = new GateHarness( "or" ).Set( "C", 1.0 );
		Assert.Equal( 1.0, or.N() );
	}

	[Fact]
	public void NotGateAndLabelUsesSourceNames()
	{
		var h = new GateHarness( "not" ).Set( "A", 0.0 );
		Assert.Equal( 1.0, h.N() );
		Assert.Equal( "Not (Invert)\nnot Constant Value = 1", h.Gate.OverlayText );
		WireGate.LabelShowsInputNames = false;
		try
		{
			h.Set( "A", 3.0 );
			Assert.Equal( "Not (Invert)\nnot 3 = 0", h.Gate.OverlayText );
		}
		finally { WireGate.LabelShowsInputNames = true; }
	}

	[Fact]
	public void AndLabelTrimsLikeLua()
	{
		WireGate.LabelShowsInputNames = false;
		try
		{
			var h = new GateHarness( "and" ).Set( "A", 1.0 ).Set( "B", 2.0 );
			Assert.Equal( "And (All)\n1 and 2 = 1", h.Gate.OverlayText );
		}
		finally { WireGate.LabelShowsInputNames = true; }
	}

	[Fact]
	public void LogicCategory() => Assert.Equal( "Logic", GateActions.Get( "xor" )!.Group );
}

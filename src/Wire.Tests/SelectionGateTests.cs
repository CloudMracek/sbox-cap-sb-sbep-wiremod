using System.Collections.Generic;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class SelectionGateTests
{
	[Fact]
	public void MinMax()
	{
		Assert.Equal( -2.0, new GateHarness( "min" ).Set( "A", 3.0 ).Set( "C", -2.0 ).Set( "D", 5.0 ).N() );
		Assert.Equal( 5.0, new GateHarness( "max" ).Set( "A", 3.0 ).Set( "C", -2.0 ).Set( "D", 5.0 ).N() );
		// A lone input is padded with 0.
		Assert.Equal( 0.0, new GateHarness( "max" ).Set( "B", -4.0 ).N() );
		// LuaJIT folds with maxsd/minsd: a NaN accumulator yields the next argument, a NaN argument wins.
		Assert.Equal( 1.0, new GateHarness( "max" ).Set( "A", double.NaN ).Set( "B", 1.0 ).N() );
		Assert.True( double.IsNaN( new GateHarness( "min" ).Set( "A", 1.0 ).Set( "B", double.NaN ).N() ) );
		Assert.Equal( "min(1, 2) = 1", GateActions.Get( "min" )!.Label!( 1.0, new object[] { 1.0, 2.0 } ) );
	}

	[Theory]
	[InlineData( 0, 10, 5, 5 )]
	[InlineData( 10, 0, 15, 10 )]
	[InlineData( 10, 0, -1, 0 )]
	public void ValueRange( double min, double max, double value, double expected )
	{
		var h = new GateHarness( "minmax" ).Set( "Min", min ).Set( "Max", max ).Set( "Value", value );
		Assert.Equal( expected, h.N() );
	}

	[Fact]
	public void MinMaxLabelSwaps()
		=> Assert.Equal( "Min: 0  Max: 10  Value: 15 = 10", GateActions.Get( "minmax" )!.Label!( 10.0, new object[] { 10.0, 0.0, 15.0 } ) );

	[Theory]
	[InlineData( 1, 7 )]
	[InlineData( 0, 9 )]
	[InlineData( -1, 9 )]
	public void If( double a, double expected )
		=> Assert.Equal( expected, new GateHarness( "if" ).Set( "A", a ).Set( "B", 7.0 ).Set( "C", 9.0 ).N() );

	[Theory]
	[InlineData( 1, 10 )]
	[InlineData( 3.9, 30 )]
	[InlineData( 8, 80 )]
	[InlineData( 9, 0 )]
	[InlineData( 0.5, 0 )]
	public void Select( double choice, double expected )
	{
		var h = new GateHarness( "select" ).Set( "Choice", choice );
		var names = "ABCDEFGH";
		for ( int i = 0; i < 8; i++ ) h.Set( names[i].ToString(), (i + 1) * 10.0 );
		Assert.Equal( expected, h.N() );
	}

	[Fact]
	public void Router()
	{
		var h = new GateHarness( "router" ).Set( "Path", 3.7 ).Set( "Data", 42.0 );
		Assert.Equal( 42.0, h.N( "C" ) );
		Assert.Equal( 0.0, h.N( "A" ) );
		h.Set( "Path", 9.0 );
		Assert.Equal( 0.0, h.N( "C" ) );
		Assert.Equal( 0.0, h.N( "H" ) );
	}

	[Theory]
	[InlineData( 0, "1111110" )]
	[InlineData( 4, "0110011" )]
	[InlineData( 17.9, "1110000" )] // floor 17 -> 7
	[InlineData( -2.5, "1111001" )] // abs(floor(-2.5)) = 3
	[InlineData( 8, "1111111" )]
	public void SevenSegment( double a, string segs )
	{
		var h = new GateHarness( "7seg" ).Set( "A", a );
		var outs = "ABCDEFG";
		for ( int i = 0; i < 7; i++ ) Assert.Equal( segs[i] - '0', h.N( outs[i].ToString() ) );
		h.Set( "Clear", 1.0 );
		for ( int i = 0; i < 7; i++ ) Assert.Equal( 0.0, h.N( outs[i].ToString() ) );
	}

	[Fact]
	public void SevenSegmentNaNIsLuaError()
	{
		var h = new GateHarness( "7seg" );
		string? err = null;
		h.World.OnError = ( _, msg ) => err = msg;
		h.Set( "A", double.PositiveInfinity );
		Assert.Contains( "unpack", err );
	}

	[Fact]
	public void SevenSegmentLabel()
	{
		var outs = new Dictionary<string, object> { ["A"] = 0.0, ["B"] = 1.0, ["C"] = 1.0, ["D"] = 0.0, ["E"] = 0.0, ["F"] = 0.0, ["G"] = 0.0 };
		Assert.Equal( "7-Seg In:1 Out:0110000", GateActions.Get( "7seg" )!.Label!( outs, new object[] { 1.0, 0.0 } ) );
	}

	[Fact]
	public void TimeDecoder()
	{
		var h = new GateHarness( "timedec" ).Set( "Time", 3725.5 ).Set( "Date", 740000.0 );
		Assert.Equal( 1.0, h.N( "Hours" ) );
		Assert.Equal( 2.0, h.N( "Minutes" ) );
		Assert.Equal( 5.0, h.N( "Seconds" ) );
		Assert.Equal( 2021.0, h.N( "Year" ) ); // floor(740000 / 366)
		Assert.Equal( 314.0, h.N( "Day" ) ); // 740000 - 2021 * 366
		h.Set( "Time", -1.0 );
		Assert.Equal( -1.0, h.N( "Hours" ) );
		Assert.Equal( 59.0, h.N( "Minutes" ) ); // floored %
		Assert.Equal( 59.0, h.N( "Seconds" ) );
		Assert.Equal( "Selection", GateActions.Get( "timedec" )!.Group );
	}
}

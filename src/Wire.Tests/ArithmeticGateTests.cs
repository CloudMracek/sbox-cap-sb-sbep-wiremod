using System;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class ArithmeticGateTests
{
	static double Run( string key, params (string In, double V)[] ins )
	{
		var h = new GateHarness( key );
		foreach ( var (n, v) in ins ) h.Set( n, v );
		return h.N();
	}

	[Theory]
	[InlineData( "identity", 7, 7 )]
	[InlineData( "negate", 7, -7 )]
	[InlineData( "inverse", 4, 0.25 )]
	[InlineData( "inverse", 0.00001, 0 )]
	[InlineData( "inverse", -0.5, -2 )]
	[InlineData( "sqrt", -16, 4 )]
	[InlineData( "log", 1, 0 )]
	[InlineData( "log", 0, double.NegativeInfinity )]
	[InlineData( "log", -1, double.NaN )]
	[InlineData( "log10", 1000, 3 )]
	[InlineData( "abs", -3, 3 )]
	[InlineData( "sgn", -0.1, -1 )]
	[InlineData( "sgn", 0, 0 )]
	[InlineData( "sgn", 9, 1 )]
	[InlineData( "floor", -1.5, -2 )]
	[InlineData( "ceil", -1.5, -1 )]
	[InlineData( "exp", 0, 1 )]
	public void Unary( string key, double a, double expected ) => Assert.Equal( expected, Run( key, ("A", a) ) );

	[Theory]
	[InlineData( "-", 5, 7, -2 )]
	[InlineData( "/", 7, 2, 3.5 )]
	[InlineData( "/", 1, 0.00001, 0 )]
	[InlineData( "%", -7, 3, -1 )] // math.fmod truncates, unlike Lua's %
	[InlineData( "%", 7, -3, 1 )]
	[InlineData( "%", 7, 0, 0 )]
	[InlineData( "pow", 2, 10, 1024 )]
	[InlineData( "pow", -8, 1.0 / 3, double.NaN )]
	[InlineData( "and/add", 2, 3, 5 )]
	[InlineData( "and/add", 2, 0, 0 )]
	[InlineData( "and/add", -1, 5, 0 )]
	[InlineData( "round", 1.5, 0, 2 )]
	[InlineData( "round", -1.5, 0, -1 )]
	[InlineData( "round", -2.5, 0, -2 )]
	[InlineData( "round", 1.005, 2, 1 )] // 1.005 * 100 = 100.49999999999999
	[InlineData( "round", 2.345, 2, 2.35 )]
	[InlineData( "round", 1234, -2, 1200 )]
	[InlineData( "Percent", 25, 50, 50 )]
	[InlineData( "Percent", 25, 0.00001, 0 )]
	public void Binary( string key, double a, double b, double expected )
	{
		var (ia, ib) = key == "Percent" ? ("Value", "Max") : ("A", "B");
		Assert.Equal( expected, Run( key, (ia, a), (ib, b) ) );
	}

	[Theory]
	[InlineData( 5, 0, 3, 3 )]
	[InlineData( -5, 0, 3, 0 )]
	[InlineData( 5, 10, 3, 3 )] // min(max(5, 10), 3)
	[InlineData( double.NaN, 0, 3, 0 )] // LuaJIT math.max(nan, 0) is 0
	public void Clamp( double a, double min, double max, double expected )
		=> Assert.Equal( expected, Run( "clamp", ("A", a), ("Min", min), ("Max", max) ) );

	[Fact]
	public void AddMultiplyCompact()
	{
		Assert.Equal( 6.0, Run( "+", ("A", 1), ("C", 2), ("H", 3) ) );
		Assert.Equal( 24.0, Run( "*", ("A", 2), ("B", 3), ("E", 4) ) );
		// One connected input is padded with a zero.
		Assert.Equal( 0.0, Run( "*", ("A", 5) ) );
	}

	[Fact]
	public void PercentCompactsLoneMax()
	{
		// Only Max wired: it becomes Value and Max reads 0.
		Assert.Equal( 0.0, Run( "Percent", ("Max", 50) ) );
	}

	[Fact]
	public void Average()
	{
		Assert.Equal( 3.0, Run( "Average", ("A", 1), ("B", 2), ("D", 6) ) );
		Assert.Equal( 2.0, Run( "Average", ("A", 4) ) );
		var lbl = GateActions.Get( "Average" )!.Label!( 3.0, new object[] { 1.0, 2.0, 6.0 } );
		Assert.Equal( "(1 + 2 + 6) / 3 = 3", lbl );
	}

	[Fact]
	public void PiAndRand()
	{
		var pi = new GateHarness( "PI" );
		Assert.Equal( 3.141592653589793, pi.N() );
		Assert.Equal( "PI\nPI = 3.1415926535898", pi.Gate.OverlayText );

		var h = new GateHarness( "rand" ).Set( "A", 2.0 ).Set( "B", 4.0 );
		Assert.True( GateActions.Get( "rand" )!.Timed );
		for ( int i = 0; i < 20; i++ )
		{
			h.Tick( 2 );
			Assert.InRange( h.N(), 2.0, 4.0 );
		}
	}

	[Fact]
	public void IncrementCountsRisingEdges()
	{
		var h = new GateHarness( "increment" ).Set( "A", 5.0 ).Set( "Clk", 0.0 ).Set( "Reset", 0.0 );
		Assert.Equal( 0.0, h.N() ); // Memory nil
		h.Set( "Clk", 1.0 );
		Assert.Equal( 5.0, h.N() );
		h.Set( "A", 2.0 ); // no edge
		Assert.Equal( 5.0, h.N() );
		h.Set( "Clk", 0.0 ).Set( "Clk", 1.0 );
		Assert.Equal( 7.0, h.N() );
		h.Set( "Reset", 1.0 );
		Assert.Equal( 0.0, h.N() );
		h.Set( "Clk", 0.0 ).Set( "Clk", 1.0 );
		Assert.Equal( 2.0, h.N() ); // Reset only acts on its edge, so a held Reset doesn't block counting
	}

	[Fact]
	public void IncrementAfterResetAdds()
	{
		var h = new GateHarness( "increment" ).Set( "A", 3.0 ).Set( "Clk", 1.0 );
		Assert.Equal( 3.0, h.N() );
		h.Set( "Reset", 1.0 );
		Assert.Equal( 0.0, h.N() );
		h.Set( "Reset", 0.0 ).Set( "Clk", 0.0 ).Set( "Clk", 1.0 );
		Assert.Equal( 3.0, h.N() );
		Assert.Null( GateActions.Get( "increment" )!.Description ); // upstream typo "dsecription"
		Assert.Equal( "LastNum += 3 = 3", GateActions.Get( "increment" )!.Label!( 3.0, new object[] { 3.0, 1.0, 0.0 } ) );
	}

	[Fact]
	public void IncrementDecrementSharesPrevValue()
	{
		var h = new GateHarness( "increment/decrement" ).Set( "A", 2.0 ).Set( "Increment", 0.0 ).Set( "Decrement", 0.0 ).Set( "Reset", 0.0 );
		h.Set( "Increment", 1.0 );
		Assert.Equal( 2.0, h.N() );
		h.Set( "Increment", 0.0 ).Set( "Increment", 1.0 );
		Assert.Equal( 4.0, h.N() );
		// Increment still held: the shared PrevValue was flipped back by the decrement check, so it increments again.
		h.Set( "Decrement", 1.0 );
		Assert.Equal( 6.0, h.N() );
		h.Set( "Increment", 0.0 );
		Assert.Equal( 4.0, h.N() );
		// With only Decrement held, every recalculation decrements.
		h.Set( "A", 3.0 );
		Assert.Equal( 1.0, h.N() );
		h.Set( "Reset", 1.0 );
		Assert.Equal( 0.0, h.N() );
	}

	[Fact]
	public void DeltaGates()
	{
		var d = new GateHarness( "Delta" ).Set( "A", 3.0 );
		Assert.Equal( 3.0, d.N() );
		d.Set( "A", 5.0 );
		Assert.Equal( 2.0, d.N() );

		var r = new GateHarness( "Delta360" ).Set( "A", 350.0 );
		Assert.Equal( -10.0, r.N() );
		r.Set( "A", 10.0 );
		Assert.Equal( 20.0, r.N() );
		Assert.Equal( "Delta(10) ", GateActions.Get( "Delta360" )!.Label!( 20.0, new object[] { 10.0 } ) );
	}

	[Fact]
	public void Labels()
	{
		Assert.Equal( "1 + 2 + 3 = 6", GateActions.Get( "+" )!.Label!( 6.0, new object[] { 1.0, 2.0, 3.0 } ) );
		Assert.Equal( "2 * 3 = 6", GateActions.Get( "*" )!.Label!( 6.0, new object[] { 2.0, 3.0 } ) );
		Assert.Equal( "25 / 50 * 100 = 50%", GateActions.Get( "Percent" )!.Label!( 50.0, new object[] { 25.0, 50.0 } ) );
		Assert.Equal( "round(A,B) = 0.5", GateActions.Get( "round" )!.Label!( 0.5, new object[] { "A", "B" } ) );
		Assert.Equal( "Clamp(1,0,3) = 1", GateActions.Get( "clamp" )!.Label!( 1.0, new object[] { 1.0, 0.0, 3.0 } ) );
		Assert.Equal( "Arithmetic", GateActions.Get( "clamp" )!.Group );
		Assert.Equal( "Arithmetic", GateActions.Get( "increment" )!.Group );
	}
}

using System.Collections.Generic;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class MemoryGateTests
{
	static GateHarness Wired( string key, params string[] inputs )
	{
		var h = new GateHarness( key );
		foreach ( var i in inputs ) h.Set( i, 0.0 );
		return h;
	}

	static readonly string[] Ram = { "Clk", "AddrRead", "AddrWrite", "Data", "Reset" };

	[Fact]
	public void LatchOnRisingEdge()
	{
		var h = Wired( "latch", "Data", "Clk" ).Set( "Data", 5.0 );
		Assert.Equal( 0.0, h.N() );
		h.Set( "Clk", 1.0 );
		Assert.Equal( 5.0, h.N() );
		h.Set( "Data", 7.0 );
		Assert.Equal( 5.0, h.N() );
		h.Set( "Clk", 0.0 );
		Assert.Equal( 5.0, h.N() );
		h.Set( "Clk", 2.0 );
		Assert.Equal( 7.0, h.N() );
		Assert.Equal( "Latch Data:7  Clock:2 = 7", GateActions.Get( "latch" )!.Label!( 7.0, new object[] { 7.0, 2.0 } ) );
	}

	[Fact]
	public void DLatchFollowsWhileClocked()
	{
		var h = Wired( "dlatch", "Data", "Clk" ).Set( "Clk", 1.0 ).Set( "Data", 3.0 );
		Assert.Equal( 3.0, h.N() );
		h.Set( "Data", 4.0 );
		Assert.Equal( 4.0, h.N() );
		h.Set( "Clk", 0.0 ).Set( "Data", 9.0 );
		Assert.Equal( 4.0, h.N() );
	}

	[Theory]
	[InlineData( "srlatch", 1, 0, 1 )]
	[InlineData( "srlatch", 0, 1, 0 )]
	[InlineData( "srlatch", 1, 0.5, 1 )] // neither condition: holds the earlier 1
	[InlineData( "srlatch", 1, 1, 1 )]
	[InlineData( "rslatch", 1, 0.5, 1 )] // R < 1 still sets
	[InlineData( "rslatch", 1, 1, 0 )] // R wins
	[InlineData( "rslatch", 0, 0.5, 0 )]
	public void SetResetLatches( string key, double s, double r, double expected )
	{
		var h = Wired( key, "S", "R" ).Set( "S", 1.0 ).Set( "S", 0.0 ); // latch a 1 first
		Assert.Equal( 1.0, h.N() );
		h.Set( "S", s ).Set( "R", r );
		Assert.Equal( expected, h.N() );
	}

	[Fact]
	public void LatchLabels()
	{
		Assert.Equal( "S:1 R:0 == 1", GateActions.Get( "srlatch" )!.Label!( 1.0, new object[] { 1.0, 0.0 } ) );
		Assert.Equal( "S:S R:R == 0", GateActions.Get( "rslatch" )!.Label!( 0.0, new object[] { "S", "R" } ) );
		Assert.Equal( "D-Latch Data:1  Clock:0 = 2", GateActions.Get( "dlatch" )!.Label!( 2.0, new object[] { 1.0, 0.0 } ) );
	}

	[Fact]
	public void Toggle()
	{
		var h = Wired( "toggle", "Clk", "OnValue", "OffValue" ).Set( "OnValue", 10.0 ).Set( "OffValue", 20.0 );
		Assert.Equal( 20.0, h.N() );
		h.Set( "Clk", 1.0 );
		Assert.Equal( 10.0, h.N() );
		h.Set( "Clk", 0.0 );
		Assert.Equal( 10.0, h.N() );
		h.Set( "Clk", 1.0 );
		Assert.Equal( 20.0, h.N() );
		Assert.Equal( "Off:20  On:10  Clock:1 = 20", GateActions.Get( "toggle" )!.Label!( 20.0, new object[] { 1.0, 10.0, 20.0 } ) );
	}

	[Fact]
	public void ToggleWhile()
	{
		var h = Wired( "togglewhile", "Clk", "OnValue", "OffValue", "While" ).Set( "OnValue", 10.0 ).Set( "OffValue", 20.0 );
		h.Set( "While", 1.0 );
		Assert.Equal( 20.0, h.N() );
		h.Set( "Clk", 1.0 );
		Assert.Equal( 10.0, h.N() );
		h.Set( "While", 0.0 ); // forces off
		Assert.Equal( 20.0, h.N() );
		h.Set( "While", 1.0 ); // Clk still high: counts as a new edge
		Assert.Equal( 10.0, h.N() );
	}

	[Fact]
	public void ToggleWhileResetStoreIsTruthyZero()
	{
		var h = new GateHarness( "togglewhile" );
		var g = GateActions.Get( "togglewhile" )!;
		g.Reset!( h.Gate );
		Assert.Equal( 0.0, h.Gate["LatchStore"] );
		// While > 0 and no edge: LatchStore 0 is truthy, so OnValue.
		Assert.Equal( 10.0, g.Output!( h.Gate, new object[] { 0.0, 10.0, 20.0, 1.0 } ) );
	}

	[Fact]
	public void WriteOnlyMemory()
	{
		var h = Wired( "wom4", "Clk", "AddrWrite", "Data" ).Set( "AddrWrite", 2.7 ).Set( "Data", 9.0 );
		var store = (Dictionary<double, object>)h.Gate["LatchStore"]!;
		Assert.Equal( 0.0, store[2] );
		h.Set( "Clk", 1.0 );
		Assert.Equal( 9.0, store[2] );
		h.Set( "AddrWrite", 4.0 ).Set( "Data", 5.0 );
		Assert.Equal( 4, store.Count );
		Assert.Equal( 0.0, h.N() );
		Assert.Equal( "Write Only Memory - 4 store", GateActions.Get( "wom4" )!.Label!( 0.0, new object[] { 1.0, 2.0, 3.0 } ) );
	}

	[Fact]
	public void Ram8()
	{
		var h = Wired( "ram8", Ram ).Set( "AddrWrite", 3.0 ).Set( "Data", 42.0 ).Set( "Clk", 1.0 );
		h.Set( "AddrRead", 3.5 );
		Assert.Equal( 42.0, h.N() );
		h.Set( "AddrWrite", 8.0 ).Set( "Data", 1.0 );
		h.Set( "AddrRead", 8.0 );
		Assert.Equal( 0.0, h.N() );
		Assert.Equal( 42.0, h.Gate.ReadCell( 3 ) );
		Assert.Equal( 0.0, h.Gate.ReadCell( 3.5 ) ); // cells use the exact key
		Assert.Equal( 0.0, h.Gate.ReadCell( 8 ) );
		Assert.True( h.Gate.WriteCell( 7, 5 ) );
		Assert.False( h.Gate.WriteCell( -1, 5 ) );
		Assert.Equal( 5.0, h.Gate.ReadCell( 7 ) );
		h.Set( "Reset", 1.0 ).Set( "AddrRead", 3.0 );
		Assert.Equal( 0.0, h.N() );
		Assert.Throws<WireException>( () => h.Gate.WriteCell( double.NaN, 1 ) );
	}

	[Theory]
	[InlineData( "ram64", 64 )]
	[InlineData( "ram1k", 1024 )]
	[InlineData( "ram32k", 32768 )]
	[InlineData( "ram128k", 131072 )]
	public void LargeRams( string key, double size )
	{
		var h = Wired( key, Ram ).Set( "Data", 6.0 ).Set( "AddrWrite", size - 1 ).Set( "Clk", 1.0 );
		h.Set( "AddrRead", size - 1 );
		Assert.Equal( 6.0, h.N() );
		h.Set( "AddrWrite", size ).Set( "Data", 7.0 ).Set( "AddrRead", size );
		Assert.Equal( 0.0, h.N() );
		// No lower bound on the input side: negative addresses are stored and readable.
		h.Set( "AddrWrite", -5.0 ).Set( "AddrRead", -5.0 );
		Assert.Equal( 7.0, h.N() );
		Assert.Equal( 0.0, h.Gate.ReadCell( -5 ) );
		Assert.Equal( 6.0, h.Gate.ReadCell( size - 1 ) );
		Assert.False( h.Gate.WriteCell( size, 1 ) );
		Assert.True( h.Gate.WriteCell( 0, 1 ) );
		h.Set( "Reset", 1.0 );
		Assert.Equal( 0.0, h.Gate.ReadCell( size - 1 ) );
	}

	[Fact]
	public void RamLabels()
	{
		Assert.Equal( "WriteAddr:AddrWrite  Data:Data  Clock:Clk  Reset:Reset\nReadAddr:AddrRead = 0",
			GateActions.Get( "ram8" )!.Label!( 0.0, new object[] { "Clk", "AddrRead", "AddrWrite", "Data", "Reset" } ) );
		Assert.Equal( "WriteAddr:3  Data:4  Clock:1\nReadAddr:2 = 5",
			GateActions.Get( "ram128k" )!.Label!( 5.0, new object[] { 1.0, 2.0, 3.0, 4.0, 0.0 } ) );
		Assert.Equal( "WriteAddr:4, 5  Data:6  Clock:1  Reset:7\nReadAddr:2, 3 = 8",
			GateActions.Get( "ram64x64" )!.Label!( 8.0, new object[] { 1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0 } ) );
	}

	[Fact]
	public void Ram64x64()
	{
		var h = Wired( "ram64x64", "Clk", "AddrReadX", "AddrReadY", "AddrWriteX", "AddrWriteY", "Data", "Reset" );
		// X is out of range but Y is valid: upstream's "or" still writes, at 70 + 1 * 64 = 134.
		h.Set( "AddrWriteX", 70.0 ).Set( "AddrWriteY", 1.0 ).Set( "Data", 3.0 ).Set( "Clk", 1.0 );
		h.Set( "AddrReadX", 6.0 ).Set( "AddrReadY", 2.0 );
		Assert.Equal( 3.0, h.N() );
		Assert.Equal( 3.0, h.Gate.ReadCell( 134 ) );
		Assert.False( h.Gate.WriteCell( 4096, 1 ) );
		h.Set( "AddrReadX", 64.0 );
		Assert.Equal( 0.0, h.N() );

		string? err = null;
		h.World.OnError = ( _, m ) => err = m;
		h.Set( "AddrWriteX", double.NaN );
		Assert.Contains( "table index is NaN", err );
	}

	[Fact]
	public void UpDownCounter()
	{
		var h = Wired( "udcounter", "Increment", "Decrement", "Clk", "Reset" );
		Assert.Equal( 0.0, h.N() ); // countStore nil
		h.Set( "Increment", 1.0 );
		Assert.Equal( 0.0, h.N() );
		h.Set( "Clk", 1.0 );
		Assert.Equal( 1.0, h.N() );
		// PrevClk is only stored while Clk is high, so re-clocking with the same inputs does nothing.
		h.Set( "Clk", 0.0 ).Set( "Clk", 1.0 );
		Assert.Equal( 1.0, h.N() );
		h.Set( "Increment", 0.0 ).Set( "Increment", 1.0 );
		Assert.Equal( 2.0, h.N() );
		h.Set( "Decrement", 1.0 ); // both held: no count
		Assert.Equal( 2.0, h.N() );
		h.Set( "Increment", 0.0 );
		Assert.Equal( 1.0, h.N() );
		h.Set( "Reset", 1.0 );
		Assert.Equal( 0.0, h.N() );
		Assert.Equal( "Increment:1 Decrement:0 Clk:1 Reset:0 = 3",
			GateActions.Get( "udcounter" )!.Label!( 3.0, new object[] { 1.0, 0.0, 1.0, 0.0 } ) );
	}
}

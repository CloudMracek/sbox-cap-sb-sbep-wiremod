using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class HighspeedGateTests
{
	sealed class NilMemory : IWireMemory
	{
		public bool HasReadCell => true;
		public bool HasWriteCell => true;
		public double? ReadCell( double address ) => null;
		public bool WriteCell( double address, double value ) => false;
	}

	[Fact]
	public void WriteIntoRam()
	{
		var h = new GateHarness( "highspeed_write" ).Set( "Clk", 0.0 ).Set( "Address", 3.7 ).Set( "Data", 9.0 );
		var ram = new WireGate( h.World, "ram8" );
		h.Set( "Memory", ram );
		Assert.Equal( 0.0, h.N() ); // Clk low
		Assert.Equal( 0.0, ram.ReadCell( 3 ) );
		h.Set( "Clk", 1.0 );
		Assert.Equal( 1.0, h.N() );
		Assert.Equal( 9.0, ram.ReadCell( 3 ) ); // floored address
		h.Set( "Address", 8.0 );
		Assert.Equal( 0.0, h.N() ); // ram8 refuses
		h.Set( "Address", -0.5 );
		Assert.Equal( 0.0, h.N() ); // floor -> -1
		h.Set( "Address", 1.0 );
		Assert.Equal( 1.0, h.N() );
		ram.Remove();
		h.Set( "Data", 4.0 );
		Assert.Equal( 0.0, h.N() ); // NULL entity has no WriteCell
	}

	[Fact]
	public void WriteWithoutMemory()
	{
		var h = new GateHarness( "highspeed_write" ).Set( "Clk", 1.0 ).Set( "Address", 1.0 );
		Assert.Equal( 0.0, h.N() );
		h.Set( "Memory", new WireGate( h.World, "and" ) ); // no WriteCell
		Assert.Equal( 0.0, h.N() );
	}

	[Fact]
	public void ReadFromRam()
	{
		var h = new GateHarness( "highspeed_read" ).Set( "Clk", 0.0 ).Set( "Address", 2.9 );
		var ram = new WireGate( h.World, "ram8" );
		ram.WriteCell( 2, 5 );
		h.Set( "Memory", ram );
		Assert.Equal( 0.0, h.N() ); // Clk low, gate.Memory nil
		h.Set( "Clk", 1.0 );
		Assert.Equal( 5.0, h.N() );
		h.Set( "Clk", 0.0 );
		ram.WriteCell( 2, 6 );
		h.Set( "Address", 2.0 );
		Assert.Equal( 5.0, h.N() ); // holds the last read
		h.Set( "Clk", 2.0 );
		Assert.Equal( 6.0, h.N() );
		h.Set( "Address", -1.0 );
		Assert.Equal( 0.0, h.N() );
		h.Set( "Clk", 0.0 );
		Assert.Equal( 0.0, h.N() ); // the failed read stored 0
	}

	[Fact]
	public void ReadNilCell()
	{
		var h = new GateHarness( "highspeed_read" ).Set( "Clk", 1.0 ).Set( "Address", 0.0 );
		h.Set( "Memory", new NilMemory() );
		Assert.Equal( 0.0, h.N() );
		Assert.Null( h.Gate["Memory"] );
	}

	[Fact]
	public void Labels()
	{
		Assert.Equal( "Clock:Clk Memory:Memory Address:Address Data:Data = 1",
			GateActions.Get( "highspeed_write" )!.Label!( 1.0, new object[] { "Clk", "Memory", "Address", "Data" } ) );
		Assert.Equal( "Clock:1 Memory:nil Address:2 = 0",
			GateActions.Get( "highspeed_read" )!.Label!( 0.0, new object[] { 1.0, null!, 2.0 } ) );
		Assert.Equal( new[] { "NORMAL", "WIRELINK", "NORMAL" }, GateActions.Get( "highspeed_read" )!.InputTypes );
		Assert.Equal( "Highspeed", GateActions.Get( "highspeed_write" )!.Group );
	}
}

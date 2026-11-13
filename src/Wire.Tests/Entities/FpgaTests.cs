using System.Collections.Generic;
using Wire;
using Wire.Entities;
using Wire.Fpga;
using Xunit;

namespace Wire.Tests.Entities;

public class FpgaTests
{
	static WireWorld Mk() => new() { Game = new FakeWorld() };

	static FpgaNode N( string type, string gate, string? io = null, object? value = null )
		=> new() { Type = type, Gate = gate, IoName = io, Value = value };

	static void Link( FpgaData d, int to, int input, int from, int output = 1 )
		=> d.Nodes[to].Connections[input] = new FpgaConnection { FromNode = from, OutputNum = output };

	/// <summary>in A, in B -> (A + B) -> out Sum, plus constant 10 * sum -> out Big.</summary>
	static FpgaData AddGraph()
	{
		var d = new FpgaData { Name = "adder" };
		d.Nodes[1] = N( "fpga", "normal-input", "A" );
		d.Nodes[2] = N( "fpga", "normal-input", "B" );
		d.Nodes[3] = N( "wire", "+" );
		d.Nodes[4] = N( "fpga", "normal-output", "Sum" );
		d.Nodes[5] = N( "fpga", "normal-constant", value: 10.0 );
		d.Nodes[6] = N( "wire", "*" );
		d.Nodes[7] = N( "fpga", "normal-output", "Big" );
		Link( d, 3, 1, 1 ); Link( d, 3, 2, 2 );
		Link( d, 4, 1, 3 );
		Link( d, 6, 1, 3 ); Link( d, 6, 2, 5 );
		Link( d, 7, 1, 6 );
		return d;
	}

	[Fact]
	public void GraphComputesThroughWireGatesOnInputChange()
	{
		var w = Mk();
		var f = new WireFpga( w );
		Assert.Null( f.Upload( AddGraph() ) );
		Assert.Equal( "gmod_wire_fpga", f.ClassName );
		Assert.True( f.Inputs!.ContainsKey( "A" ) && f.Inputs.ContainsKey( "B" ) );
		Assert.True( f.Outputs!.ContainsKey( "Sum" ) && f.Outputs.ContainsKey( "Big" ) );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( f, s, "A", 3.0 );
		Dev.Set( f, s, "B", 4.0 );
		Assert.Equal( 7.0, Dev.N( f, "Sum" ) );
		Assert.Equal( 70.0, Dev.N( f, "Big" ) );
		Dev.Set( f, s, "A", 10.0 );
		Assert.Equal( 14.0, Dev.N( f, "Sum" ) );
		Assert.Equal( 140.0, Dev.N( f, "Big" ) );
	}

	[Theory]
	[InlineData( "logic-and", 1, 1, 1 )]
	[InlineData( "logic-and", 1, 0, 0 )]
	[InlineData( "logic-xor", 1, 0, 1 )]
	[InlineData( "logic-xor", 1, 1, 0 )]
	[InlineData( "logic-nor", 0, 0, 1 )]
	[InlineData( "bit-and", 12, 10, 8 )]
	[InlineData( "bit-or", 12, 10, 14 )]
	[InlineData( "bit-xor", 12, 10, 14 )] // the original returns bor
	public void CpuGatesCompute( string gate, double a, double b, double expect )
	{
		var w = Mk();
		var f = new WireFpga( w );
		var d = new FpgaData();
		d.Nodes[1] = N( "fpga", "normal-input", "A" );
		d.Nodes[2] = N( "fpga", "normal-input", "B" );
		d.Nodes[3] = N( "cpu", gate );
		d.Nodes[4] = N( "fpga", "normal-output", "R" );
		Link( d, 3, 1, 1 ); Link( d, 3, 2, 2 ); Link( d, 4, 1, 3 );
		Assert.Null( f.Upload( d ) );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( f, s, "A", a ); Dev.Set( f, s, "B", b );
		Assert.Equal( expect, Dev.N( f, "R" ) );
	}

	[Fact]
	public void EightBitAdderMultiOutputAndConversion()
	{
		var w = Mk();
		var f = new WireFpga( w );
		var d = new FpgaData();
		d.Nodes[1] = N( "fpga", "normal-input", "A" );
		d.Nodes[2] = N( "fpga", "normal-input", "B" );
		d.Nodes[3] = N( "cpu", "arithmetic-8-bit-adder" );
		d.Nodes[4] = N( "fpga", "normal-output", "Sum" );
		d.Nodes[5] = N( "fpga", "normal-output", "Carry" );
		d.Nodes[6] = N( "cpu", "normal-to-4bit" );
		d.Nodes[7] = N( "fpga", "normal-output", "Bit3" );
		Link( d, 3, 1, 1 ); Link( d, 3, 2, 2 );
		Link( d, 4, 1, 3, 1 ); Link( d, 5, 1, 3, 2 );
		Link( d, 6, 1, 3, 1 ); Link( d, 7, 1, 6, 2 ); // 4-bit outputs are Bit 4..Bit 1, output 2 is Bit 3
		Assert.Null( f.Upload( d ) );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( f, s, "A", 200.0 ); Dev.Set( f, s, "B", 100.0 );
		Assert.Equal( 44.0, Dev.N( f, "Sum" ) ); // 300 & 255
		Assert.Equal( 1.0, Dev.N( f, "Carry" ) );
		Assert.Equal( 1.0, Dev.N( f, "Bit3" ) ); // 44 = 0b101100, low nibble 1100 -> bit 3 set
	}

	[Fact]
	public void MuxDemuxAndStringConstantEscapes()
	{
		var w = Mk();
		var f = new WireFpga( w );
		var d = new FpgaData();
		d.Nodes[1] = N( "fpga", "normal-input", "Sel" );
		d.Nodes[2] = N( "fpga", "normal-constant", value: 5.0 );
		d.Nodes[3] = N( "fpga", "normal-constant", value: 9.0 );
		d.Nodes[4] = N( "cpu", "selection-2-mux" );
		d.Nodes[5] = N( "fpga", "normal-output", "Picked" );
		d.Nodes[6] = N( "fpga", "string-constant", value: "a\\tb" );
		d.Nodes[7] = N( "fpga", "string-output", "Str" );
		Link( d, 4, 1, 1 ); Link( d, 4, 2, 2 ); Link( d, 4, 3, 3 ); Link( d, 5, 1, 4 ); Link( d, 7, 1, 6 );
		Assert.Null( f.Upload( d ) );
		Assert.Equal( 5.0, Dev.N( f, "Picked" ) );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( f, s, "Sel", 1.0 );
		Assert.Equal( 9.0, Dev.N( f, "Picked" ) );
		Assert.Equal( "a\tb", (string)Dev.Out( f, "Str" ) );
	}

	[Fact]
	public void ExecutionLastDelaysByOneExecution()
	{
		var w = Mk();
		var f = new WireFpga( w );
		var d = new FpgaData();
		d.Nodes[1] = N( "fpga", "normal-input", "In" );
		d.Nodes[2] = N( "fpga", "execution-last-normal" );
		d.Nodes[3] = N( "fpga", "normal-output", "Last" );
		Link( d, 2, 1, 1 ); Link( d, 3, 1, 2 );
		Assert.Null( f.Upload( d ) );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( f, s, "In", 5.0 );
		Assert.Equal( 0.0, Dev.N( f, "Last" ) ); // still the value before this execution
		Dev.Set( f, s, "In", 8.0 );
		Assert.Equal( 5.0, Dev.N( f, "Last" ) );
		Dev.Set( f, s, "In", 8.0 );
		Dev.Set( f, s, "In", 1.0 );
		Assert.Equal( 8.0, Dev.N( f, "Last" ) );
	}

	[Fact]
	public void TimedExecutionCountsAndPreviousBreaksFeedbackLoop()
	{
		var w = Mk();
		var f = new WireFpga( w );
		var d = new FpgaData { ExecutionInterval = 0.05 };
		d.Nodes[1] = N( "fpga", "execution-count" );
		d.Nodes[2] = N( "fpga", "normal-output", "Runs" );
		d.Nodes[3] = N( "fpga", "normal-input", "X" );
		d.Nodes[4] = N( "wire", "+" );
		d.Nodes[5] = N( "fpga", "execution-previous-normal" );
		d.Nodes[6] = N( "fpga", "normal-output", "Acc" );
		d.Nodes[7] = N( "fpga", "execution-timed-last-normal" );
		Link( d, 2, 1, 1 );
		Link( d, 4, 1, 3 ); Link( d, 4, 2, 5 ); // acc = X + previous(acc)
		Link( d, 5, 1, 4 ); Link( d, 6, 1, 4 );
		Link( d, 7, 1, 3 );
		Assert.Null( f.Upload( d ) );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Tick( w, 200 );
		var runs = Dev.N( f, "Runs" );
		Assert.True( runs >= 20, "runs " + runs );
		Dev.Set( f, s, "X", 2.0 );
		Dev.Tick( w, 30 );
		Assert.False( f.HasError, f.ErrorMessage );
		Assert.True( Dev.N( f, "Acc" ) > 2.0, "acc " + Dev.N( f, "Acc" ) );
	}

	[Fact]
	public void ExecuteOnTriggerOnlyRunsOnTriggerInput()
	{
		var w = Mk();
		var f = new WireFpga( w );
		var d = new FpgaData { ExecuteOnTrigger = true, ExecuteOnInputs = false, ExecuteOnTimed = false };
		d.Nodes[1] = N( "fpga", "normal-input", "X" );
		d.Nodes[2] = N( "fpga", "normal-output", "Y" );
		Link( d, 2, 1, 1 );
		Assert.Null( f.Upload( d ) );
		Assert.True( f.Inputs!.ContainsKey( "Trigger" ) );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( f, s, "X", 42.0 );
		Dev.Tick( w, 200 );
		Assert.Equal( 0.0, Dev.N( f, "Y" ) ); // inputs do not execute the graph
		Dev.Set( f, s, "Trigger", 1.0 );
		Assert.Equal( 42.0, Dev.N( f, "Y" ) );
	}

	[Fact]
	public void ValidationReportsBrokenGraphs()
	{
		var w = Mk();
		Assert.Equal( "missing nodes", WireFpga.Validate( new FpgaData() ) );

		var d = new FpgaData(); d.Nodes[1] = N( "wire", "no-such-gate" );
		Assert.Equal( "invalid gate", WireFpga.Validate( d ) );

		d = new FpgaData(); d.Nodes[1] = N( "fpga", "normal-input" );
		Assert.Equal( "missing input name", WireFpga.Validate( d ) );

		d = new FpgaData(); d.Nodes[1] = N( "fpga", "normal-output" );
		Assert.Equal( "missing output name", WireFpga.Validate( d ) );

		d = new FpgaData(); d.Nodes[1] = N( "fpga", "normal-input", "X" ); d.Nodes[2] = N( "fpga", "string-input", "X" );
		Assert.Contains( "duplicate input name (X)", WireFpga.Validate( d ) );

		d = new FpgaData { ExecuteOnTrigger = true }; d.Nodes[1] = N( "fpga", "normal-input", "Trigger" );
		Assert.Contains( "reserved", WireFpga.Validate( d ) );

		d = new FpgaData(); d.Nodes[1] = N( "fpga", "normal-output", "Z" ); d.Nodes[2] = N( "fpga", "normal-output", "Z" );
		Assert.Contains( "duplicate output name (Z)", WireFpga.Validate( d ) );

		d = new FpgaData(); d.Nodes[1] = N( "fpga", "normal-output", "Z" ); Link( d, 1, 1, 99 );
		Assert.Equal( "connection exists to invalid node", WireFpga.Validate( d ) );

		d = new FpgaData(); d.Nodes[1] = N( "fpga", "normal-constant", value: 1.0 ); d.Nodes[2] = N( "fpga", "normal-output", "Z" );
		Link( d, 2, 5, 1 );
		Assert.Equal( "connection on nonexistant input", WireFpga.Validate( d ) );
		d.Nodes[2].Connections.Clear(); Link( d, 2, 1, 1, 3 );
		Assert.Equal( "connection on nonexistant output", WireFpga.Validate( d ) );

		d = new FpgaData(); d.Nodes[1] = N( "fpga", "string-constant", value: "x" ); d.Nodes[2] = N( "fpga", "normal-output", "Z" );
		Link( d, 2, 1, 1 );
		Assert.StartsWith( "type mismatch", WireFpga.Validate( d ) );

		var f = new WireFpga( w );
		Assert.Equal( "Compile error: invalid gate", f.Upload( new FpgaData { Nodes = { [1] = N( "wire", "nope" ) } } ) );
		Assert.True( f.HasError );
	}

	[Fact]
	public void CombinationalLoopIsReported()
	{
		var w = Mk();
		var f = new WireFpga( w );
		var d = new FpgaData();
		d.Nodes[1] = N( "fpga", "normal-constant", value: 1.0 );
		d.Nodes[2] = N( "wire", "+" );
		d.Nodes[3] = N( "wire", "+" );
		Link( d, 2, 1, 1 ); Link( d, 2, 2, 3 );
		Link( d, 3, 1, 2 ); Link( d, 3, 2, 1 );
		f.Upload( d );
		Assert.True( f.HasError );
		Assert.Contains( "infinite loop", f.ErrorMessage );
		Assert.Contains( "infinite loop", f.GetOverlayText() );
	}
}

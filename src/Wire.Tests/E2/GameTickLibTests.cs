using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>core/gametick.lua; expectations derived by hand. The chip is set up, then the world ticks the given number
/// of times; the expected value is the chip's "Out" (string).</summary>
public class GameTickLibTests
{
	public static readonly TheoryData<string, string, int, string> Cases = new()
	{
		{ "void runOnTick(activate)", "runOnTick(1) Out = Out + \"x\"", 3, "xxxx" },
		{ "void runOnTick(activate)", "runOnTick(0) Out = Out + \"x\"", 3, "x" },
		// stopping inside a tick run
		{ "void runOnTick(activate)", "runOnTick(Out:length() < 2) Out = Out + \"x\"", 5, "xxx" },
		{ "number tickClk()", "runOnTick(1) Out = Out + tickClk()", 2, "011" },
		{ "number tickClk()", "Out = Out + tickClk()", 2, "0" },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Ticks( string signature, string code, int ticks, string expected )
	{
		Assert.NotNull( signature );
		var world = new WireWorld();
		var chip = E2Harness.Ok( "@outputs Out:string\n" + code, world );
		for ( int i = 0; i < ticks; i++ ) world.Tick();
		Assert.False( chip.HasError, chip.LastError );
		Assert.Equal( expected, (string)chip.GetVar( "Out" )! );
	}

	[Fact]
	public void TheTickEventRunsEveryTickAfterTheTickRuns()
	{
		var world = new WireWorld();
		var chip = E2Harness.Ok( "@outputs Out:string\nevent tick() { Out = Out + \"e\" + tickClk() }\nrunOnTick(1) Out = Out + \"r\" + tickClk()", world );
		world.Tick();
		world.Tick();
		Assert.Equal( "r0r1e0r1e0", (string)chip.GetVar( "Out" )! );
	}

	[Fact]
	public void RemovedChipsStopTicking()
	{
		var world = new WireWorld();
		var a = E2Harness.Ok( "@outputs Out:string\nrunOnTick(1) Out = Out + \"x\"", world );
		var b = E2Harness.Ok( "@outputs Out:string\nevent tick() { Out = Out + \"e\" }", world );
		world.Tick();
		a.Remove();
		b.Remove();
		world.Tick();
		Assert.Equal( "xx", (string)a.GetVar( "Out" )! );
		Assert.Equal( "e", (string)b.GetVar( "Out" )! );
	}

	[Fact]
	public void OnlyTheChipsOfTheTickingWorldRun()
	{
		var w1 = new WireWorld();
		var w2 = new WireWorld();
		var a = E2Harness.Ok( "@outputs Out:string\nevent tick() { Out = Out + \"a\" }", w1 );
		var b = E2Harness.Ok( "@outputs Out:string\nevent tick() { Out = Out + \"b\" } runOnTick(1)", w2 );
		w1.Tick();
		Assert.Equal( "a", (string)a.GetVar( "Out" )! );
		Assert.Equal( "", (string)b.GetVar( "Out" )! );
	}
}

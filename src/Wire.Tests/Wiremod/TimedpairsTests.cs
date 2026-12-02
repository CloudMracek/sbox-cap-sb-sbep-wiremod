using System.Collections.Generic;
using Wire.Gmod;
using Wire.Tests.Space;
using Xunit;

namespace Wire.Tests.Wiremod;

/// <summary>wire/timedpairs.lua on the shim: the walk runs on hook "Think".</summary>
[Collection( "WireGlobals" )]
public class TimedpairsTests
{
	static GmodWorld G()
	{
		var g = GmodWorld.For( Sp.W() );
		g.Enter();
		return g;
	}

	[Fact]
	public void ItWalksStepPairsPerThinkThenCallsTheEndWithTheLastPairAndTheArgs()
	{
		var g = G();
		var seen = new List<string>();
		WireLib.Timedpairs( "t", new List<object?> { "a", "b", "c" }, 2,
			( k, v, a ) => { seen.Add( k + "=" + v + a[0] ); return null; },
			( k, v, a ) => { seen.Add( "end " + k + "=" + v + a[0] ); return null; }, "!" );
		g.Think();
		Assert.Equal( new[] { "1=a!", "2=b!" }, seen );
		g.Think();
		Assert.Equal( new[] { "1=a!", "2=b!", "3=c!", "end 3=c!" }, seen );
		Assert.False( WireLib.TimedpairsGetTable().ContainsKey( "t" ) );
	}

	[Fact]
	public void ReturningFalseOrAnErrorStopsTheWalkWithoutTheEnd()
	{
		var g = G();
		var seen = new List<object?>();
		WireLib.Timedpairs( "f", new List<object?> { 1.0, 2.0 }, 5, ( k, v, a ) => { seen.Add( v ); return false; }, ( k, v, a ) => { seen.Add( "end" ); return null; } );
		WireLib.Timedpairs( "e", new List<object?> { 1.0 }, 1, ( k, v, a ) => throw new System.Exception( "boom" ) );
		g.Think();
		g.Think();
		Assert.Equal( new object?[] { 1.0 }, seen );
		Assert.Empty( WireLib.TimedpairsGetTable() );
	}

	[Fact]
	public void TimedcallRunsOnceOnTheNextThink()
	{
		var g = G();
		var got = new List<object?>();
		WireLib.Timedcall( a => got.AddRange( a ), 7.0, "x" );
		Assert.Empty( got );
		g.Think();
		g.Think();
		Assert.Equal( new object?[] { 7.0, "x" }, got );
	}
}

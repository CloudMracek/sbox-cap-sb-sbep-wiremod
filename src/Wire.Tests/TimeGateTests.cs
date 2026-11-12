using System;
using System.Collections.Generic;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class TimeGateTests
{
	/// <summary>Moves the clock to t and runs the gate body once (what Think does).</summary>
	static double At( GateHarness h, double t, string output = "Out" )
	{
		h.World.SetTime( t );
		h.Gate.CalcOutput();
		return h.N( output );
	}

	[Fact]
	public void AllTimeGatesAreTimed()
	{
		foreach ( var key in new[] { "accumulator", "smoother", "timer", "ostime", "osdate", "pulser", "squarepulse", "sawpulse", "derive", "delay", "monostable", "servertime" } )
		{
			Assert.True( GateActions.Get( key )!.Timed, key );
			Assert.Equal( "Time", GateActions.Get( key )!.Group );
		}
	}

	[Fact]
	public void InputsWaitForThink()
	{
		var h = new GateHarness( "servertime" );
		h.World.SetTime( 2.0 );
		h.Set( "Clk", 1.0 );
		Assert.Equal( 0.0, h.N() ); // timed gates ignore input triggers
		h.Tick();
		Assert.Equal( h.World.CurTime, h.N() );
		var stored = h.N();
		h.Set( "Clk", 0.0 );
		h.Tick( 5 );
		Assert.Equal( stored, h.N() );
		Assert.Equal( "Clk:0 = 2", GateActions.Get( "servertime" )!.Label!( 2.0, new object[] { 0.0 } ) );
	}

	[Fact]
	public void Accumulator()
	{
		var h = new GateHarness( "accumulator" ).Set( "A", 2.0 ).Set( "Hold", 0.0 ).Set( "Reset", 0.0 );
		Assert.Equal( 1.0, At( h, 0.5 ) );
		h.Set( "Hold", 1.0 );
		Assert.Equal( 1.0, At( h, 1.0 ) );
		h.Set( "Hold", 0.0 );
		Assert.Equal( 2.0, At( h, 1.5 ) ); // only the time since the last step counts
		h.Set( "Reset", 1.0 );
		Assert.Equal( 0.0, At( h, 2.0 ) );
		Assert.Equal( "A:2 Hold:0 Reset:1 = 0", GateActions.Get( "accumulator" )!.Label!( 0.0, new object[] { 2.0, 0.0, 1.0 } ) );
	}

	[Fact]
	public void Smoother()
	{
		var h = new GateHarness( "smoother" ).Set( "A", 10.0 ).Set( "Rate", 2.0 );
		Assert.Equal( 2.0, At( h, 1.0 ) );
		Assert.Equal( 4.0, At( h, 2.0 ) );
		h.Set( "A", 3.0 );
		Assert.Equal( 3.0, At( h, 2.5 ) ); // max(-1, -1)
		Assert.Equal( 3.0, At( h, 3.0 ) );
	}

	[Fact]
	public void Timer()
	{
		var h = new GateHarness( "timer" ).Set( "Run", 1.0 ).Set( "Reset", 0.0 );
		Assert.Equal( 0.5, At( h, 0.5 ) );
		Assert.Equal( 1.25, At( h, 1.25 ) );
		h.Set( "Run", 0.0 );
		Assert.Equal( 1.25, At( h, 2.0 ) );
		h.Set( "Reset", 1.0 );
		Assert.Equal( 0.0, At( h, 2.5 ) );
		Assert.Equal( "Run:1 Reset:0 = 3", GateActions.Get( "timer" )!.Label!( 3.0, new object[] { 1.0, 0.0 } ) );
	}

	[Fact]
	public void OsTimeAndDate()
	{
		var t = new GateHarness( "ostime" );
		t.World.LocalTime = () => new DateTime( 2024, 3, 1, 13, 45, 30 );
		Assert.Equal( 49530.0, At( t, 0.1 ) ); // 13*3600 + 45*60 + 30

		var d = new GateHarness( "osdate" );
		d.World.LocalTime = () => new DateTime( 2024, 3, 1, 13, 45, 30 );
		Assert.Equal( 740845.0, At( d, 0.1 ) ); // 2024*366 + day 61

		Assert.Equal( "OS Time = 5", GateActions.Get( "ostime" )!.Label!( 5.0, Array.Empty<object>() ) );
		Assert.Equal( "OS Date = 5", GateActions.Get( "osdate" )!.Label!( 5.0, Array.Empty<object>() ) );
	}

	[Fact]
	public void Pulser()
	{
		var h = new GateHarness( "pulser" ).Set( "Run", 1.0 ).Set( "Reset", 0.0 ).Set( "TickTime", 1.0 );
		Assert.Equal( 0.0, At( h, 0.5 ) );
		Assert.Equal( 1.0, At( h, 1.0 ) );
		Assert.Equal( 0.0, At( h, 1.5 ) );
		Assert.Equal( 1.0, At( h, 2.25 ) ); // 0.5 + 0.75 = 1.25, carries 0.25
		Assert.Equal( 1.0, At( h, 3.0 ) ); // 0.25 + 0.75 = 1.0 >= 1
		Assert.Equal( 0.0, At( h, 3.5 ) );
		Assert.Equal( "Run:1 Reset:0TickTime:1 = 0", GateActions.Get( "pulser" )!.Label!( 0.0, new object[] { 1.0, 0.0, 1.0 } ) );
	}

	[Fact]
	public void SquarePulse()
	{
		var h = new GateHarness( "squarepulse" ).Set( "Run", 1.0 ).Set( "PulseTime", 1.0 ).Set( "GapTime", 0.5 ).Set( "Min", -1.0 ).Set( "Max", 5.0 );
		Assert.Equal( 5.0, At( h, 0.5 ) );
		Assert.Equal( 5.0, At( h, 1.0 ) );
		Assert.Equal( -1.0, At( h, 1.25 ) );
		Assert.Equal( -1.0, At( h, 1.5 ) ); // wraps to 0
		Assert.Equal( 5.0, At( h, 2.0 ) );
		Assert.Equal( "Run:1 Reset:0 PulseTime:1 GapTime:0.5 = 5",
			GateActions.Get( "squarepulse" )!.Label!( 5.0, new object[] { 1.0, 0.0, 1.0, 0.5, -1.0, 5.0 } ) );
	}

	[Fact]
	public void SawPulse()
	{
		var h = new GateHarness( "sawpulse" ).Set( "Run", 1.0 ).Set( "SlopeRaiseTime", 1.0 ).Set( "PulseTime", 1.0 )
			.Set( "SlopeDescendTime", 2.0 ).Set( "GapTime", 1.0 ).Set( "Min", 0.0 ).Set( "Max", 10.0 );
		Assert.Equal( 5.0, At( h, 0.5 ) );
		Assert.Equal( 10.0, At( h, 1.5 ) );
		Assert.Equal( 5.0, At( h, 3.0 ) ); // halfway down
		Assert.Equal( 0.0, At( h, 4.5 ) ); // gap
		Assert.Equal( 5.0, At( h, 5.5 ) ); // 5.5 % 5
		h.Set( "Min", 2.0 ).Set( "Run", 0.0 );
		Assert.Equal( 2.0, At( h, 6.0 ) );
		// Label parameters are shifted upstream: shows SlopeRaiseTime and PulseTime.
		Assert.Equal( "Run:1 Reset:0 PulseTime:7 GapTime:8 = 0",
			GateActions.Get( "sawpulse" )!.Label!( 0.0, new object[] { 1.0, 0.0, 7.0, 8.0, 9.0, 10.0, 0.0, 1.0 } ) );
	}

	[Fact]
	public void SawPulseZeroPeriodIsNaNAndOutputsMin()
	{
		var h = new GateHarness( "sawpulse" ).Set( "Run", 1.0 ).Set( "Min", 3.0 ).Set( "Max", 10.0 );
		Assert.Equal( 3.0, At( h, 0.5 ) );
		Assert.True( double.IsNaN( (double)h.Gate["Accum"]! ) );
	}

	[Fact]
	public void Derivative()
	{
		var h = new GateHarness( "derive" ).Set( "A", 4.0 );
		Assert.Equal( 8.0, At( h, 0.5 ) );
		Assert.Equal( 0.0, At( h, 0.5 ) ); // dT == 0
		h.Set( "A", 5.0 );
		Assert.Equal( 2.0, At( h, 1.0 ) );
		Assert.Equal( "d/dt[5] = 2", GateActions.Get( "derive" )!.Label!( 2.0, new object[] { 5.0 } ) );
	}

	[Fact]
	public void Delay()
	{
		var h = new GateHarness( "delay" ).Set( "Delay", 1.0 ).Set( "Hold", 0.5 ).Set( "Reset", 0.0 ).Set( "Clk", 1.0 );
		void Check( double t, double o, double te, double rem )
		{
			Assert.Equal( o, At( h, t ) );
			Assert.Equal( te, h.N( "TimeElapsed" ) );
			Assert.Equal( rem, h.N( "Remaining" ) );
		}
		Check( 0.25, 0, 0, 1 ); // armed
		h.Set( "Clk", 0.0 );
		Check( 0.75, 0, 0.5, 0.5 );
		Check( 1.25, 0, 1.0, 0 );
		Check( 1.5, 1, 0, 1 ); // fires, hold begins
		Check( 1.75, 1, 0.25, 0.75 );
		Check( 2.0, 1, 0.5, 0.5 );
		Check( 2.25, 0, 0, 1 );
		var outs = new Dictionary<string, object> { ["Out"] = 1.0, ["TimeElapsed"] = 0.25, ["Remaining"] = 0.75 };
		Assert.Equal( "Clk: 0 Delay: 1\nHold: 0.5 Reset: 0\nTime Elapsed: 0.25 = 1",
			GateActions.Get( "delay" )!.Label!( outs, new object[] { 0.0, 1.0, 0.5, 0.0 } ) );
	}

	[Fact]
	public void DelayReset()
	{
		var h = new GateHarness( "delay" ).Set( "Delay", 1.0 ).Set( "Clk", 1.0 );
		At( h, 0.25 );
		h.Set( "Reset", 1.0 ).Set( "Clk", 0.0 );
		Assert.Equal( 0.0, At( h, 2.0 ) );
		Assert.Equal( 0.0, At( h, 3.0 ) ); // stage 0, nothing armed
		Assert.Equal( 1.0, h.N( "Remaining" ) );
	}

	[Fact]
	public void Monostable()
	{
		var h = new GateHarness( "monostable" ).Set( "Time", 1.0 ).Set( "Run", 1.0 );
		Assert.Equal( 1.0, At( h, 0.5 ) );
		h.Set( "Run", 0.0 );
		Assert.Equal( 1.0, At( h, 1.0 ) ); // keeps running while Accum > 0
		Assert.Equal( 0.0, At( h, 1.5 ) ); // 1.5 > 1: drops for a step
		Assert.Equal( 0.0, At( h, 2.0 ) );
		Assert.Equal( "Run:0 Time:1 Reset:0 = 0", GateActions.Get( "monostable" )!.Label!( 0.0, new object[] { 0.0, 1.0, 0.0 } ) );
	}

	[Fact]
	public void ServerTime()
	{
		var h = new GateHarness( "servertime" );
		Assert.Equal( 0.0, At( h, 1.0 ) );
		h.Set( "Clk", -1.0 );
		Assert.Equal( 3.5, At( h, 3.5 ) );
		h.Set( "Clk", 0.0 );
		Assert.Equal( 3.5, At( h, 4.0 ) );
	}
}

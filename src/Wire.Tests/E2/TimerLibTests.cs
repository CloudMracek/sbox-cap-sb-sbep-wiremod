using System;
using System.Linq;
using Wire.E2;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/timer.lua; expectations derived by hand. Ticks are 0.125 s (exact in binary). The wall clock is
/// 2024-03-05 14:07:09.7 at UTC+2 (a Tuesday, day 65 of the year; Unix time 1709640429.7), RealTime() is 12.5 and
/// SysTime() 3.25. Each code runs once (a legacy timer runs it again) as "@outputs Out:string", then the world ticks.
/// </summary>
public class TimerLibTests
{
	const string F = "function() { Out = Out + \"f\" }";

	static (WireWorld World, E2Chip Chip) Start( string code, bool strict = false, double tick = 0.125 )
	{
		var world = new WireWorld
		{
			TickInterval = tick,
			Clock = () => new DateTimeOffset( 2024, 3, 5, 14, 7, 9, 700, TimeSpan.FromHours( 2 ) ),
			RealTime = () => 12.5,
			SysTime = () => 3.25,
		};
		var chip = new E2Chip( world );
		chip.Setup( (strict ? "@strict\n" : "") + "@outputs Out:string\n" + code );
		return (world, chip);
	}

	static string Run( string code, int ticks, bool strict = false, double tick = 0.125 )
	{
		var (world, chip) = Start( code, strict, tick );
		for ( int i = 0; i < ticks && !chip.HasError; i++ ) world.Tick();
		return chip.HasError ? "error: " + chip.LastError : (string)chip.GetVar( "Out" )!;
	}

	public static readonly TheoryData<string, string, int, string> Cases = new()
	{
		// due after 2 ticks; the run re-adds it (adjust + restart), so it runs every 2 ticks
		{ "void interval(rv1)", "Out = Out + clk() + \",\" interval(250)", 4, "0,1,1," },
		{ "void interval(rv1)", "Out = Out + clk() + \",\" interval(250)", 5, "0,1,1," },
		// not re-added: removed after its run
		{ "void timer(string rv1, rv2)", "Out = Out + clk(\"a\") + clkName() + \";\" if (first()) { timer(\"a\", 100) }", 4, "0;1a;" },
		{ "void stoptimer(string rv1)", "Out = Out + \"x\" if (first()) { timer(\"a\", 100) stoptimer(\"a\") }", 4, "x" },
		{ "void stoptimer(string rv1)", "timer(\"t\", 0.1, 0, " + F + ") stoptimer(\"t\")", 4, "" },
		{ "number clk()", "Out = Out + clk() if (first()) { timer(\"interval\", 100) }", 2, "01" },
		{ "number clk(string rv1)", "Out = Out + clk(\"a\") + clk(\"b\")", 0, "00" },
		{ "string clkName()", "Out = clkName() + \".\"", 0, "." },
		{ "array getTimers()", "timer(\"b\", 100) timer(\"a\", 100) timer(\"l\", 1, " + F + ") Out = getTimers():concat(\",\")", 0, "b,a,l" },
		{ "void stopAllTimers()", "timer(\"b\", 100) timer(\"l\", 1, " + F + ") stopAllTimers() Out = getTimers():count() + \"\"", 3, "0" },
		{ "void timer(string name, number delay, number repetitions, function callback)", "timer(\"t\", 0.25, 3, " + F + ")", 10, "fff" },
		{ "void timer(string name, number delay, number repetitions, function callback)", "timer(\"t\", 0.25, 3, " + F + ")", 5, "ff" },
		// 0 repetitions: forever
		{ "void timer(string name, number delay, number repetitions, function callback)", "timer(\"t\", 0.25, 0, " + F + ")", 10, "fffff" },
		{ "string timer(number delay, number repetitions, function callback)", "Out = timer(0.25, 2, " + F + ")", 4, "simpletimer_1ff" },
		{ "string timer(number delay, function callback)", "Out = timer(0.25, 2, function() {}) + timer(0.25, " + F + ")", 6, "simpletimer_1simpletimer_2f" },
		// still there while its last run runs
		{ "void timer(string name, number delay, function callback)", "timer(\"t\", 0.25, function() { Out = Out + timerExists(\"t\") }) Out = \"-\"", 4, "-1" },
		{ "void timerStop(string rv1) = e2function void stoptimer(string rv1)", "timer(\"t\", 0.25, " + F + ") timerStop(\"t\") Out = Out + timerExists(\"t\")", 4, "0" },
		{ "void timerRemove(string rv1) = e2function void stoptimer(string rv1)", "timer(\"t\", 0.25, " + F + ") timerRemove(\"t\") Out = Out + timerExists(\"t\")", 4, "0" },
		{ "void timerSetDelay(string name, number delay)", "timer(\"t\", 10, 1, " + F + ") timerSetDelay(\"t\", 0.25) Out = Out + timerGetDelay(\"t\")", 3, "0.25f" },
		{ "number timerSetReps(string name, number repetitions)", "timer(\"t\", 0.25, 1, " + F + ") timerSetReps(\"t\", 2) Out = Out + timerGetReps(\"t\")", 8, "2ff" },
		{ "void timerAdjust(string name, number delay, number repetitions)", "timer(\"t\", 10, 1, " + F + ") timerAdjust(\"t\", 0.25, 2) Out = Out + timerGetDelay(\"t\") + timerGetReps(\"t\")", 8, "0.252ff" },
		{ "number timerGetDelay(string name)", "timer(\"t\", 1.5, " + F + ") Out = timerGetDelay(\"t\") + \",\" + timerGetDelay(\"x\")", 0, "1.5,0" },
		// the stored repetitions are the given number, the timer itself counts whole ones
		{ "number timerGetReps(string name)", "timer(\"t\", 1.5, 2.5, " + F + ") Out = timerGetReps(\"t\") + \",\" + timerGetReps(\"x\")", 0, "2.5,0" },
		{ "function timerGetCallback(string name)", "@persist C:function\ntimer(\"t\", 1, " + F + ") C = timerGetCallback(\"t\") Out = \"ok\"", 0, "ok" },
		// "r" at 0.25 restarts "t" (0.5 s), so it runs at 0.75 instead of 0.5
		{ "void timerRestart(string name)", "timer(\"t\", 0.5, 1, function() { Out = Out + \"t\" }) timer(\"r\", 0.25, function() { timerRestart(\"t\") Out = Out + \"r\" })", 5, "r" },
		{ "void timerRestart(string name)", "timer(\"t\", 0.5, 1, function() { Out = Out + \"t\" }) timer(\"r\", 0.25, function() { timerRestart(\"t\") Out = Out + \"r\" })", 6, "rt" },
		{ "number timerExists(string name)", "timer(\"t\", 1, " + F + ") Out = timerExists(\"t\") + \",\" + timerExists(\"x\")", 0, "1,0" },
		{ "void timerPause(string name)", "timer(\"t\", 0.25, " + F + ") timerPause(\"t\")", 10, "" },
		{ "void timerResume(string name)", "timer(\"t\", 0.25, " + F + ") timerPause(\"t\") timerResume(\"t\")", 2, "f" },
		{ "number timerToggle(string name)", "timer(\"t\", 0.25, " + F + ") timerToggle(\"t\")", 10, "" },
		{ "number timerToggle(string name)", "timer(\"t\", 0.25, " + F + ") timerToggle(\"t\") timerToggle(\"t\")", 2, "f" },
		{ "number timerRepsLeft(string name)", "timer(\"t\", 0.25, 3, function() { Out = Out + timerRepsLeft(\"t\") }) Out = timerRepsLeft(\"t\") + \":\"", 8, "3:210" },
		{ "number timerTimeLeft(string name)", "timer(\"t\", 1, " + F + ") timer(0.25, function() { Out = Out + \",\" + timerTimeLeft(\"t\") }) Out = \"\" + timerTimeLeft(\"t\")", 2, "1,0.75" },
		// paused: negative
		{ "number timerTimeLeft(string name)", "timer(\"t\", 1, " + F + ") timerPause(\"t\") Out = \"\" + timerTimeLeft(\"t\")", 0, "-1" },
		{ "number curtime()", "timer(0.25, function() { Out = Out + curtime() }) Out = curtime() + \",\"", 2, "0,0.25" },
		{ "number realtime()", "Out = \"\" + realtime()", 0, "12.5" },
		{ "number systime()", "Out = \"\" + systime()", 0, "3.25" },
		{ "table date()", "T = date() foreach (K:string, V:number = T) { Out = Out + K + \"=\" + V + \" \" }",
			0, "sec=9 min=7 hour=14 day=5 month=3 year=2024 wday=3 yday=65 isdst=0 " },
		// the epoch is 02:00 on a Thursday here
		{ "table date( time )", "T = date(0) Out = T[\"hour\", number] + \",\" + T[\"wday\", number] + \",\" + T[\"yday\", number] + \",\" + T:count()", 0, "2,5,1,9" },
		{ "table date( time )", "Out = date(-1):count() + \"\"", 0, "0" },
		{ "table dateUTC()", "Out = dateUTC()[\"hour\", number] + \"\"", 0, "12" },
		{ "table dateUTC( time )", "T = dateUTC(31536000.9) Out = T[\"year\", number] + \",\" + T[\"hour\", number] + \",\" + T[\"sec\", number]", 0, "1971,0,0" },
		{ "number time(string component)", "Out = time(\"hour\") + \",\" + time(\"yday\") + \",\" + time(\"isdst\") + \",\" + time(\"bogus\")", 0, "12,65,0,0" },
		{ "number time()", "Out = \"\" + time()", 0, "1709640429" },
		{ "number time(table data)", "Out = \"\" + time(date())", 0, "1709640429" },
		// hour defaults to 12; out of range fields normalise (day 0 of March is 29 February)
		{ "number time(table data)", "Out = time(table(\"day\" = 1, \"month\" = 1, \"year\" = 1970)) + \",\" + time(table(\"day\" = 0, \"month\" = 3, \"year\" = 2024, \"wday\" = 7))", 0, "36000,1709200800" },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Runs( string signature, string code, int ticks, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Run( code, ticks ) );
	}

	public static readonly TheoryData<string, string, string> Errors = new()
	{
		{ "void timer(string name, number delay, number repetitions, function callback)", "timer(\"t\", 1, 1, " + F + ") timer(\"t\", 1, 1, " + F + ")", "Timer with name t already exists" },
		{ "void timer(string name, number delay, function callback)", "for (I = 1, 101) { timer(\"t\" + I, 1, " + F + ") }", "Timer limit reached (100)" },
		{ "string timer(number delay, function callback)", "timer(1, function(N:number) {})", "Incorrect function signature passed, expected () got (n)" },
		{ "void timerSetDelay(string name, number delay)", "timerSetDelay(\"x\", 1)", "Timer with name x does not exist" },
		{ "number timerSetReps(string name, number repetitions)", "timerSetReps(\"x\", 1)", "Timer with name x does not exist" },
		{ "void timerAdjust(string name, number delay, number repetitions)", "timerAdjust(\"x\", 1, 1)", "Timer with name x does not exist" },
		{ "number timerGetDelay(string name)", "timerGetDelay(\"x\")", "Timer with name x does not exist" },
		{ "number timerGetReps(string name)", "timerGetReps(\"x\")", "Timer with name x does not exist" },
		{ "function timerGetCallback(string name)", "timerGetCallback(\"x\")", "Timer with name x does not exist" },
		{ "void timerRestart(string name)", "timerRestart(\"x\")", "Timer with name x does not exist" },
		{ "void timerPause(string name)", "timerPause(\"x\")", "Timer with name x does not exist" },
		{ "void timerResume(string name)", "timerResume(\"x\")", "Timer with name x does not exist" },
		{ "number timerToggle(string name)", "timerToggle(\"x\")", "Timer with name x does not exist" },
		{ "number timerRepsLeft(string name)", "timerRepsLeft(\"x\")", "Timer with name x does not exist" },
		{ "number timerTimeLeft(string name)", "timerTimeLeft(\"x\")", "Timer with name x does not exist" },
		// os.time's argument error, with the caller's position
		{ "number time(table data)", "time(table(\"day\" = \"1\", \"month\" = 1, \"year\" = 1970))", "timer.lua:466: field 'day' missing in date table" },
		{ "number time(table data)", "time(table(\"day\" = 1, \"year\" = 1970))", "timer.lua:466: field 'month' missing in date table" },
	};

	[Theory]
	[MemberData( nameof( Errors ) )]
	public void StrictErrors( string signature, string code, string error )
	{
		Assert.NotNull( signature );
		Assert.Contains( error, Run( code, 0, strict: true ) );
	}

	[Fact]
	public void StoppingAMissingTimerIsNoErrorEvenWhenStrict()
	{
		Assert.Equal( "ok", Run( "stoptimer(\"x\") timerStop(\"x\") timerRemove(\"x\") Out = \"ok\"", 0, strict: true ) );
	}

	[Fact]
	public void LegacyDelaysAreAtLeast10Milliseconds()
	{
		// 1/128 s ticks: 10 ms is due on the second tick
		Assert.Equal( "0", Run( "Out = Out + clk(\"a\") if (first()) { timer(\"a\", 0) }", 1, tick: 1.0 / 128 ) );
		Assert.Equal( "01", Run( "Out = Out + clk(\"a\") if (first()) { timer(\"a\", 0) }", 2, tick: 1.0 / 128 ) );
	}

	[Fact]
	public void DestructRemovesTheChipsTimers()
	{
		var (world, chip) = Start( "timer(\"a\", 100) timer(\"t\", 1, 0, " + F + ")" );
		Assert.Equal( 2, Named( world ) );
		chip.Destruct();
		Assert.Equal( 0, Named( world ) );
	}

	[Fact]
	public void ATimerOfAChipWithAnErrorDoesNothing()
	{
		var (world, chip) = Start( "timer(\"t\", 0.25, 0, function() { Out = Out + \"f\" error(\"boom\") })" );
		world.Tick();
		world.Tick();
		Assert.True( chip.HasError );
		Assert.Contains( "boom", chip.LastError );
		// the error destructed the chip, removing the timer
		Assert.Equal( 0, Named( world ) );
	}

	[Fact]
	public void SimpleTimerKeysOutliveResets()
	{
		var (world, chip) = Start( "Out = timer(1, " + F + ")" );
		chip.Reset();
		for ( int i = 0; i < 3; i++ ) world.Tick();
		Assert.Equal( "simpletimer_2", (string)chip.GetVar( "Out" )! );
	}

	[Fact]
	public void TheLimitIsPerChip()
	{
		Assert.Equal( 100, TimerLib.TimersLimit );
		var world = new WireWorld();
		var a = new E2Chip( world );
		a.Setup( "for (I = 1, 100) { timer(\"t\" + I, 1, function() {}) }" );
		var b = new E2Chip( world );
		b.Setup( "@strict\ntimer(\"t1\", 1, function() {})" );
		Assert.False( a.HasError, a.LastError );
		Assert.False( b.HasError, b.LastError );
		Assert.Equal( 101, Named( world ) );
	}

	/// <summary>The named timers (other libraries' timer.Simple ones, e.g. datasignal's queue runs, are not counted).</summary>
	static int Named( WireWorld world ) => world.Timers.Names.Count( n => !n.StartsWith( '\0' ) );
}

using System;
using System.Collections.Generic;

namespace Wire.E2.Lib;

/// <summary>
/// core/timer.lua. GMod's timer library is <see cref="WireWorld.Timers"/> (run on the world's CurTime); the file-local
/// timerid counter, luaTimers and luaTimerIncrementalKeys are server-global, kept per world in
/// <see cref="WireWorld.Globals"/>. os.time / os.date use <see cref="WireWorld.Clock"/>, its UTC offset standing for
/// the server's time zone (no daylight saving).
/// </summary>
public static class TimerLib
{
	const string File = "entities/gmod_wire_expression2/core/timer.lua:";

	/// <summary>wire_expression2_timers_limit (default 100).</summary>
	public static int TimersLimit = 100;

	/// <summary>An ordered Lua table: pairs() runs in insertion order.</summary>
	sealed class Ordered<T>
	{
		public readonly Dictionary<string, T> Map = new();
		public readonly List<string> Keys = new();
		public void Set( string k, T v ) { if ( !Map.ContainsKey( k ) ) Keys.Add( k ); Map[k] = v; }
		public void Remove( string k ) { if ( Map.Remove( k ) ) Keys.Remove( k ); }
	}

	sealed class LuaTimer
	{
		public Func<object?[], object?> Callback = null!;
		public double Delay, Repetitions;
	}

	sealed class Store
	{
		public int TimerId;
		public readonly Dictionary<int, Ordered<LuaTimer>> LuaTimers = new();
		public readonly Dictionary<int, int> IncrementalKeys = new();
	}

	/// <summary>self.data.timer</summary>
	sealed class ChipData
	{
		public int TimerId;
		public readonly Ordered<bool> Timers = new();
		public string? Runner;
	}

	/// <summary>Contexts without a chip (E2Lib.compileScript, entity = the world) share this world.</summary>
	static readonly WireWorld FallbackWorld = new();

	static WireWorld World( E2Context s ) => s.Entity?.World ?? FallbackWorld;

	static Store StoreOf( E2Context s )
	{
		var w = World( s );
		if ( !w.Globals.TryGetValue( "timer", out var st ) ) w.Globals["timer"] = st = new Store();
		return (Store)st;
	}

	static ChipData Data( E2Context s ) => (ChipData)s.Data["timer"]!;
	static int EntIndex( E2Context s ) => s.Entity?.EntIndex ?? 0;
	static string S( object? v ) => (string)v!;
	static double N( object? v ) => (double)v!;

	// ---- legacy timers ----

	static string TimerName( E2Context s, string name ) => "e2_" + Data( s ).TimerId + "_" + name;

	static void Execute( E2Context s, string name )
	{
		var d = Data( s );
		d.Runner = name;
		d.Timers.Remove( name );
		s.Entity?.Execute();
		if ( !d.Timers.Map.ContainsKey( name ) ) World( s ).Timers.Remove( TimerName( s, name ) );
		d.Runner = null;
	}

	static void AddTimer( E2Context s, string name, double delay )
	{
		if ( delay < 10 ) delay = 10;
		var d = Data( s );
		var timers = World( s ).Timers;
		var timerName = TimerName( s, name );
		if ( d.Runner == name && timers.Exists( timerName ) )
		{
			timers.Adjust( timerName, delay / 1000, 2, () => Execute( s, name ) );
			timers.Start( timerName );
		}
		else if ( !d.Timers.Map.ContainsKey( name ) )
			timers.Create( timerName, delay / 1000, 2, () => Execute( s, name ) );
		d.Timers.Set( name, true );
	}

	static void RemoveTimer( E2Context s, string name )
	{
		var d = Data( s );
		if ( !d.Timers.Map.ContainsKey( name ) ) return;
		World( s ).Timers.Remove( TimerName( s, name ) );
		d.Timers.Remove( name );
	}

	// ---- lambda timers ----

	static int NextIncrementalKey( E2Context s )
	{
		var keys = StoreOf( s ).IncrementalKeys;
		int key = keys.GetValueOrDefault( EntIndex( s ) ) + 1;
		keys[EntIndex( s )] = key;
		return key;
	}

	static string InternalName( int entIndex, string name ) => entIndex + "_gmod_wire_expression2_luatimer_" + name;

	static bool Exists( E2Context s, string name ) =>
		StoreOf( s ).LuaTimers.TryGetValue( EntIndex( s ), out var tbl ) && tbl.Map.ContainsKey( name );

	static LuaTimer Get( E2Context s, string name ) => StoreOf( s ).LuaTimers[EntIndex( s )].Map[name];

	static object? Create( E2Context s, string name, double delay, double repetitions, E2Lambda callback )
	{
		var store = StoreOf( s );
		int entIndex = EntIndex( s );
		if ( !store.LuaTimers.TryGetValue( entIndex, out var tbl ) )
			store.LuaTimers[entIndex] = tbl = new Ordered<LuaTimer>();
		else if ( Exists( s, name ) )
			return s.Throw<object?>( "Timer with name " + name + " already exists", null );

		int timerLimit = TimersLimit;
		if ( tbl.Map.Count >= timerLimit )
			return s.Throw<object?>( "Timer limit reached (" + timerLimit + ")", null );

		var internalName = InternalName( entIndex, name );
		var fn = callback.Unwrap( "", s );
		var ent = s.Entity;
		tbl.Set( name, new LuaTimer { Callback = fn, Delay = delay, Repetitions = repetitions } );

		var timers = World( s ).Timers;
		timers.Create( internalName, delay, repetitions, () =>
		{
			// ent:Execute(callback); the callback gets the context as its (ignored) argument
			ent?.Execute( ctx => fn( new object?[] { ctx } ) );
			if ( timers.RepsLeft( internalName ) == 0 && store.LuaTimers.TryGetValue( entIndex, out var t ) ) t.Remove( name );
		} );
		return null;
	}

	static object? Remove( E2Context s, string name )
	{
		var store = StoreOf( s );
		int entIndex = EntIndex( s );
		if ( !store.LuaTimers.ContainsKey( entIndex ) )
		{
			store.LuaTimers[entIndex] = new Ordered<LuaTimer>();
			return s.Throw<object?>( "Timer with name " + name + " does not exist", null );
		}
		if ( !Exists( s, name ) ) return s.Throw<object?>( "Timer with name " + name + " does not exist", null );
		World( s ).Timers.Remove( InternalName( entIndex, name ) );
		store.LuaTimers[entIndex].Remove( name );
		return null;
	}

	static object? StopTimer( E2Context s, object?[] a )
	{
		RemoveTimer( s, S( a[0] ) );
		// pcall(luaTimerRemove, self, rv1)
		try { Remove( s, S( a[0] ) ); }
		catch ( E2RuntimeException ) { }
		return null;
	}

	static T NoTimer<T>( E2Context s, string name, T @default ) => s.Throw( "Timer with name " + name + " does not exist", @default );

	// ---- os.date / os.time ----

	/// <summary>(time_t)luaL_checknumber: truncation; NaN and out of range come out as INT64_MIN.</summary>
	static long TimeT( double d ) => double.IsNaN( d ) || d >= 9.2233720368547758e18 || d < -9.2233720368547758e18 ? long.MinValue : (long)d;

	/// <summary>os.date("*t" / "!*t", time): null where it gives nil (negative times, as on Windows servers).</summary>
	static DateTimeOffset? OsDate( WireWorld w, long? time, bool utc )
	{
		var clock = w.Clock();
		var offset = utc ? TimeSpan.Zero : clock.Offset;
		if ( time == null ) return clock.ToOffset( offset );
		if ( time < 0 || time > 253402300799 - (long)offset.TotalSeconds ) return null;
		return DateTimeOffset.FromUnixTimeSeconds( time.Value ).ToOffset( offset );
	}

	/// <summary>The fields of os.date's "*t" table, in the order LuaJIT's os_date sets them.</summary>
	static IEnumerable<(string Key, double Value)> Fields( DateTimeOffset t )
	{
		yield return ("sec", t.Second);
		yield return ("min", t.Minute);
		yield return ("hour", t.Hour);
		yield return ("day", t.Day);
		yield return ("month", t.Month);
		yield return ("year", t.Year);
		yield return ("wday", (int)t.DayOfWeek + 1);
		yield return ("yday", t.DayOfYear);
		// isdst = false (setboolfield); luaDateToE2Table turns it into 0
		yield return ("isdst", 0);
	}

	static E2Table LuaDateToE2Table( E2Context s, double? time, bool utc )
	{
		var ret = new E2Table();
		var t = OsDate( World( s ), time.HasValue ? TimeT( time.Value ) : null, utc );
		if ( t == null ) return ret;
		foreach ( var (k, v) in Fields( t.Value ) )
		{
			ret.S[k] = v;
			ret.STypes[k] = "n";
			ret.Size++;
		}
		return ret;
	}

	/// <summary>(int)lua_tointeger(n)</summary>
	static long Int( double d ) => (int)TimeT( d );

	static long DaysFromCivil( long y, long m, long d )
	{
		y -= m <= 2 ? 1 : 0;
		long era = (y >= 0 ? y : y - 399) / 400;
		long yoe = y - era * 400;
		long doy = (153 * (m + (m > 2 ? -3 : 9)) + 2) / 5 + d - 1;
		long doe = yoe * 365 + yoe / 4 - yoe / 100 + doy;
		return era * 146097 + doe - 719468;
	}

	static long FloorDiv( long a, long b ) => a / b - ((a % b != 0) && ((a < 0) != (b < 0)) ? 1 : 0);

	/// <summary>os.time(table): mktime in the server's zone, normalising out of range fields.</summary>
	static double OsTime( E2Context s, Dictionary<string, double> args )
	{
		long Field( string key, long d )
		{
			if ( args.TryGetValue( key, out var v ) ) return Int( v );
			if ( d < 0 ) throw new E2InternalException( File + "466: field '" + key + "' missing in date table" );
			return d;
		}
		long sec = Field( "sec", 0 ), min = Field( "min", 0 ), hour = Field( "hour", 12 );
		long day = Field( "day", -1 ), month = Field( "month", -1 ) - 1, year = Field( "year", -1 ) - 1900;
		long months = (year + 1900) * 12 + month;
		long y = FloorDiv( months, 12 ), m = months - y * 12 + 1;
		long days = DaysFromCivil( y, m, 1 ) + day - 1;
		return days * 86400 + hour * 3600 + min * 60 + sec - (long)World( s ).Clock().Offset.TotalSeconds;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterCallback( "construct", s =>
		{
			var store = StoreOf( s );
			s.Data["timer"] = new ChipData { TimerId = store.TimerId };
			store.TimerId++;
			return null;
		} );

		r.RegisterCallback( "destruct", s =>
		{
			var d = Data( s );
			foreach ( var name in d.Timers.Keys.ToArray() ) RemoveTimer( s, name );
			var store = StoreOf( s );
			int entIndex = EntIndex( s );
			if ( store.LuaTimers.TryGetValue( entIndex, out var tbl ) )
				foreach ( var k in tbl.Keys ) World( s ).Timers.Remove( InternalName( entIndex, k ) );
			store.LuaTimers.Remove( entIndex );
			return null;
		} );

		const string Legacy = "[deprecated = \"Use lambda timers instead\"]";
		const string LegacyClk = "[nodiscard, deprecated = \"Use lambda timers instead\"]";

		r.SetCost( 20 );
		r.Def( "void interval(rv1)", ( s, a, t ) => { AddTimer( s, "interval", N( a[0] ) ); return null; }, Legacy );
		r.Def( "void timer(string rv1, rv2)", ( s, a, t ) => { AddTimer( s, S( a[0] ), N( a[1] ) ); return null; }, Legacy );

		r.SetCost( 5 );
		r.Def( "void stoptimer(string rv1)", ( s, a, t ) => StopTimer( s, a ) );

		r.SetCost( 1 );
		r.Def( "number clk()", ( s, a, t ) => Data( s ).Runner == "interval" ? 1.0 : 0.0, LegacyClk );
		r.Def( "number clk(string rv1)", ( s, a, t ) => Data( s ).Runner == S( a[0] ) ? 1.0 : 0.0, LegacyClk );
		r.Def( "string clkName()", ( s, a, t ) => Data( s ).Runner ?? "", LegacyClk );

		r.Def( "array getTimers()", ( s, a, t ) =>
		{
			var ret = new List<object?>();
			ret.AddRange( Data( s ).Timers.Keys );
			if ( StoreOf( s ).LuaTimers.TryGetValue( EntIndex( s ), out var tbl ) ) ret.AddRange( tbl.Keys );
			s.Prf += ret.Count * 5;
			return ret;
		} );

		r.Def( "void stopAllTimers()", ( s, a, t ) =>
		{
			foreach ( var name in Data( s ).Timers.Keys.ToArray() )
			{
				s.Prf += 5;
				RemoveTimer( s, name );
			}
			if ( StoreOf( s ).LuaTimers.TryGetValue( EntIndex( s ), out var tbl ) )
				foreach ( var k in tbl.Keys.ToArray() )
				{
					s.Prf += 5;
					Remove( s, k );
				}
			return null;
		} );

		// ---- lambda timers ----

		r.SetCost( 10 );
		r.Def( "void timer(string name, number delay, number repetitions, function callback)", ( s, a, t ) =>
			Create( s, S( a[0] ), N( a[1] ), N( a[2] ), (E2Lambda)a[3]! ) );
		r.Def( "string timer(number delay, number repetitions, function callback)", ( s, a, t ) =>
		{
			var name = "simpletimer_" + NextIncrementalKey( s );
			Create( s, name, N( a[0] ), N( a[1] ), (E2Lambda)a[2]! );
			return name;
		} );
		r.Def( "string timer(number delay, function callback)", ( s, a, t ) =>
		{
			var name = "simpletimer_" + NextIncrementalKey( s );
			Create( s, name, N( a[0] ), 1, (E2Lambda)a[1]! );
			return name;
		} );
		r.Def( "void timer(string name, number delay, function callback)", ( s, a, t ) =>
			Create( s, S( a[0] ), N( a[1] ), 1, (E2Lambda)a[2]! ) );

		r.SetCost( 5 );
		r.Def( "void timerStop(string rv1) = e2function void stoptimer(string rv1)", ( s, a, t ) => StopTimer( s, a ) );
		r.Def( "void timerRemove(string rv1) = e2function void stoptimer(string rv1)", ( s, a, t ) => StopTimer( s, a ) );

		r.Def( "void timerSetDelay(string name, number delay)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			if ( !Exists( s, name ) ) return NoTimer<object?>( s, name, null );
			Get( s, name ).Delay = N( a[1] );
			World( s ).Timers.Adjust( InternalName( EntIndex( s ), name ), N( a[1] ) );
			return null;
		} );

		// returns nothing: nil
		r.Def( "number timerSetReps(string name, number repetitions)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			if ( !Exists( s, name ) ) return NoTimer<object?>( s, name, null );
			var lt = Get( s, name );
			lt.Repetitions = N( a[1] );
			World( s ).Timers.Adjust( InternalName( EntIndex( s ), name ), lt.Delay, lt.Repetitions );
			return null;
		} );

		r.Def( "void timerAdjust(string name, number delay, number repetitions)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			if ( !Exists( s, name ) ) return NoTimer<object?>( s, name, null );
			var lt = Get( s, name );
			lt.Delay = N( a[1] );
			lt.Repetitions = N( a[2] );
			World( s ).Timers.Adjust( InternalName( EntIndex( s ), name ), lt.Delay, lt.Repetitions );
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "number timerGetDelay(string name)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			return Exists( s, name ) ? Get( s, name ).Delay : NoTimer<object?>( s, name, 0.0 );
		}, "[nodiscard]" );
		r.Def( "number timerGetReps(string name)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			return Exists( s, name ) ? Get( s, name ).Repetitions : NoTimer<object?>( s, name, 0.0 );
		}, "[nodiscard]" );
		// the unwrapped Lua function, not a lambda; "" when there is no such timer
		r.Def( "function timerGetCallback(string name)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			return Exists( s, name ) ? Get( s, name ).Callback : NoTimer<object?>( s, name, "" );
		}, "[nodiscard]" );

		r.SetCost( 5 );
		r.Def( "void timerRestart(string name)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			if ( !Exists( s, name ) ) return NoTimer<object?>( s, name, null );
			var lt = Get( s, name );
			World( s ).Timers.Adjust( InternalName( EntIndex( s ), name ), lt.Delay, lt.Repetitions );
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "number timerExists(string name)", ( s, a, t ) => Exists( s, S( a[0] ) ) ? 1.0 : 0.0, "[nodiscard]" );
		r.Def( "void timerPause(string name)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			if ( !Exists( s, name ) ) return NoTimer<object?>( s, name, 0.0 );
			World( s ).Timers.Pause( InternalName( EntIndex( s ), name ) );
			return null;
		} );
		r.Def( "void timerResume(string name)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			if ( !Exists( s, name ) ) return NoTimer<object?>( s, name, 0.0 );
			World( s ).Timers.UnPause( InternalName( EntIndex( s ), name ) );
			return null;
		} );
		// returns nothing: nil
		r.Def( "number timerToggle(string name)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			if ( !Exists( s, name ) ) return NoTimer<object?>( s, name, 0.0 );
			World( s ).Timers.Toggle( InternalName( EntIndex( s ), name ) );
			return null;
		} );

		r.SetCost( 5 );
		r.Def( "number timerRepsLeft(string name)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			if ( !Exists( s, name ) ) return NoTimer<object?>( s, name, 0.0 );
			return World( s ).Timers.RepsLeft( InternalName( EntIndex( s ), name ) );
		}, "[nodiscard]" );
		r.Def( "number timerTimeLeft(string name)", ( s, a, t ) =>
		{
			var name = S( a[0] );
			if ( !Exists( s, name ) ) return NoTimer<object?>( s, name, 0.0 );
			return World( s ).Timers.TimeLeft( InternalName( EntIndex( s ), name ) );
		}, "[nodiscard]" );

		// ---- clocks ----

		r.SetCost( 1 );
		r.Def( "number curtime()", ( s, a, t ) => World( s ).CurTime, "[nodiscard]" );
		r.Def( "number realtime()", ( s, a, t ) => World( s ).RealTime(), "[nodiscard]" );
		r.Def( "number systime()", ( s, a, t ) => World( s ).SysTime(), "[nodiscard]" );

		r.SetCost( 10 );
		r.Def( "table date()", ( s, a, t ) => LuaDateToE2Table( s, null, false ) );
		r.Def( "table date( time )", ( s, a, t ) => LuaDateToE2Table( s, N( a[0] ), false ) );
		r.Def( "table dateUTC()", ( s, a, t ) => LuaDateToE2Table( s, null, true ) );
		r.Def( "table dateUTC( time )", ( s, a, t ) => LuaDateToE2Table( s, N( a[0] ), true ) );

		// tonumber(ret) or ret and 1 or 0: isdst (false) and unknown components are 0
		r.Def( "number time(string component)", ( s, a, t ) =>
		{
			var now = OsDate( World( s ), null, true )!.Value;
			foreach ( var (k, v) in Fields( now ) ) if ( k == S( a[0] ) ) return v;
			return 0.0;
		} );

		r.SetCost( 2 );
		r.Def( "number time()", ( s, a, t ) => (double)World( s ).Clock().ToUnixTimeSeconds(), "[nodiscard]" );

		r.Def( "number time(table data)", ( s, a, t ) =>
		{
			var data = (E2Table)a[0]!;
			var args = new Dictionary<string, double>();
			foreach ( var (k, v) in data.S )
			{
				if ( !data.STypes.TryGetValue( k, out var ty ) || ty != "n" || !ValidKeys.Contains( k ) ) continue;
				// args.isdst = (v == 1): a boolean, which os.time only reads as a dst hint
				if ( k == "isdst" ) continue;
				args[k] = (double)v;
			}
			return OsTime( s, args );
		}, "[nodiscard]" );
	}

	static readonly HashSet<string> ValidKeys = new() { "hour", "min", "day", "sec", "yday", "wday", "month", "year", "isdst" };
}

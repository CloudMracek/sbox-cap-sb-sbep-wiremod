using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/time.lua</summary>
static class TimeGates
{
	/// <summary>local DeltaTime = CurTime()-(gate.PrevTime or CurTime()); gate.PrevTime = (gate.PrevTime or CurTime())+DeltaTime</summary>
	static double Delta( WireGate gate )
	{
		double now = gate.World.CurTime;
		double prev = gate["PrevTime"] is double p ? p : now;
		double dt = now - prev;
		gate["PrevTime"] = prev + dt;
		return dt;
	}

	static double Accum( WireGate gate ) => N( gate["Accum"] );

	static void ResetAccum( WireGate gate )
	{
		gate["PrevTime"] = gate.World.CurTime;
		gate["Accum"] = 0.0;
	}

	public static void Register( GateGroup g )
	{
		g.Category( "Time" );

		g.Add( new GateAction
		{
			Key = "accumulator", Name = "Accumulator", Description = "Counts time while A is set and Hold is not set.",
			Inputs = new[] { "A", "Hold", "Reset" }, Timed = true,
			Output = ( gate, a ) =>
			{
				double dt = Delta( gate );
				if ( N( a[2] ) > 0 ) gate["Accum"] = 0.0;
				else if ( N( a[1] ) <= 0 ) gate["Accum"] = Accum( gate ) + N( a[0] ) * dt;
				return gate["Accum"] ?? 0.0;
			},
			Reset = ResetAccum,
			Label = ( o, a ) => "A:" + S( a[0] ) + " Hold:" + S( a[1] ) + " Reset:" + S( a[2] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "smoother", Name = "Smoother", Description = "Smooths the change in a number.",
			Inputs = new[] { "A", "Rate" }, Timed = true,
			Output = ( gate, a ) =>
			{
				double dt = Delta( gate );
				double rate = N( a[1] );
				double delta = N( a[0] ) - Accum( gate );
				if ( delta > 0 ) gate["Accum"] = Accum( gate ) + Lua.Min( delta, rate * dt );
				else if ( delta < 0 ) gate["Accum"] = Accum( gate ) + Lua.Max( delta, -rate * dt );
				return gate["Accum"] ?? 0.0;
			},
			Reset = ResetAccum,
			Label = ( o, a ) => "A:" + S( a[0] ) + " Rate:" + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "timer", Name = "Timer", Description = "Counts time upward while Run is set.",
			Inputs = new[] { "Run", "Reset" }, Timed = true,
			Output = ( gate, a ) =>
			{
				double dt = Delta( gate );
				if ( N( a[1] ) > 0 ) gate["Accum"] = 0.0;
				else if ( N( a[0] ) > 0 ) gate["Accum"] = Accum( gate ) + dt;
				return gate["Accum"] ?? 0.0;
			},
			Reset = ResetAccum,
			Label = ( o, a ) => "Run:" + S( a[0] ) + " Reset:" + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "ostime", Name = "OS Time", Description = "Outputs the time of day on the server in seconds.",
			Timed = true,
			Output = ( gate, a ) =>
			{
				var t = gate.World.LocalTime();
				return (double)(t.Hour * 3600 + t.Minute * 60 + t.Second);
			},
			Label = ( o, a ) => "OS Time = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "osdate", Name = "OS Date", Description = "Outputs the date on the server in days.",
			Timed = true,
			Output = ( gate, a ) =>
			{
				var t = gate.World.LocalTime();
				return (double)(t.Year * 366 + t.DayOfYear);
			},
			Label = ( o, a ) => "OS Date = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "pulser", Name = "Pulser", Description = "Activates for one tick every TickTime while Run is set.",
			Inputs = new[] { "Run", "Reset", "TickTime" }, Timed = true,
			Output = ( gate, a ) =>
			{
				double dt = Delta( gate );
				if ( N( a[1] ) > 0 ) gate["Accum"] = 0.0;
				else if ( N( a[0] ) > 0 )
				{
					gate["Accum"] = Accum( gate ) + dt;
					double tick = N( a[2] );
					if ( Accum( gate ) >= tick )
					{
						gate["Accum"] = Accum( gate ) - tick;
						return 1.0;
					}
				}
				return 0.0;
			},
			Reset = ResetAccum,
			Label = ( o, a ) => "Run:" + S( a[0] ) + " Reset:" + S( a[1] ) + "TickTime:" + S( a[2] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "squarepulse", Name = "Square Pulse", Description = "Outputs Max during the PulseTime, Min during the GapTime, while Run is set.",
			Inputs = new[] { "Run", "Reset", "PulseTime", "GapTime", "Min", "Max" }, Timed = true,
			Output = ( gate, a ) =>
			{
				double dt = Delta( gate );
				if ( N( a[1] ) > 0 ) gate["Accum"] = 0.0;
				else if ( N( a[0] ) > 0 )
				{
					gate["Accum"] = Accum( gate ) + dt;
					double pulse = N( a[2] );
					if ( Accum( gate ) <= pulse ) return a[5];
					if ( Accum( gate ) >= pulse + N( a[3] ) ) gate["Accum"] = 0.0;
				}
				return a[4];
			},
			Reset = ResetAccum,
			Label = ( o, a ) => "Run:" + S( a[0] ) + " Reset:" + S( a[1] ) + " PulseTime:" + S( a[2] ) + " GapTime:" + S( a[3] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "sawpulse", Name = "Saw Pulse", Description = "Outputs a value that linearly increases to Max and decreases to Min while Run is set.",
			Inputs = new[] { "Run", "Reset", "SlopeRaiseTime", "PulseTime", "SlopeDescendTime", "GapTime", "Min", "Max" }, Timed = true,
			Output = ( gate, a ) =>
			{
				double dt = Delta( gate );
				double min = N( a[6] ), max = N( a[7] );
				if ( N( a[1] ) > 0 )
				{
					gate["Accum"] = 0.0;
					return a[6];
				}
				if ( N( a[0] ) <= 0 ) return a[6];

				double raise = Lua.Max( N( a[2] ), 0 ), pulse = Lua.Max( N( a[3] ), 0 );
				double descend = Lua.Max( N( a[4] ), 0 ), gap = Lua.Max( N( a[5] ), 0 );

				double acc = Lua.Mod( Accum( gate ) + dt, raise + pulse + descend + gap );
				gate["Accum"] = acc;
				if ( acc < raise ) return min + (max - min) * acc / raise;
				if ( acc < raise + pulse ) return max;
				if ( acc < raise + pulse + descend ) return max + (min - max) * (acc - raise - pulse) / descend;
				return min;
			},
			Reset = ResetAccum,
			// Upstream's label parameters are (Out, Run, Reset, PulseTime, GapTime), so it shows
			// SlopeRaiseTime as "PulseTime" and PulseTime as "GapTime".
			Label = ( o, a ) => "Run:" + S( a[0] ) + " Reset:" + S( a[1] ) + " PulseTime:" + S( a[2] ) + " GapTime:" + S( a[3] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "derive", Name = "Derivative", Description = "Outputs the rate of change (derivative) of the number.",
			Inputs = new[] { "A" }, Timed = true,
			Output = ( gate, a ) =>
			{
				double t = gate.World.CurTime;
				double dT = t - N( gate["LastT"] );
				gate["LastT"] = t;
				double A = N( a[0] );
				double dA = A - N( gate["LastA"] );
				gate["LastA"] = A;
				return dT != 0 ? dA / dT : 0.0;
			},
			Reset = gate => { gate["LastT"] = gate.World.CurTime; gate["LastA"] = 0.0; },
			Label = ( o, a ) => "d/dt[" + S( a[0] ) + "] = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "delay", Name = "Delay", Description = "Holds an output of 1 for Hold seconds after Delay seconds on Clk.",
			Inputs = new[] { "Clk", "Delay", "Hold", "Reset" },
			Outputs = new[] { "Out", "TimeElapsed", "Remaining" },
			Timed = true,
			OutputMulti = ( gate, a ) =>
			{
				double dt = Delta( gate );
				double delay = N( a[1] ), hold = N( a[2] );
				double output = 0;

				if ( N( a[3] ) > 0 )
				{
					gate["Stage"] = 0.0;
					gate["Accum"] = 0.0;
				}

				if ( Eq( gate["Stage"], 1.0 ) )
				{
					if ( Accum( gate ) >= delay )
					{
						gate["Stage"] = 2.0;
						gate["Accum"] = 0.0;
						output = 1;
					}
					else gate["Accum"] = Accum( gate ) + dt;
				}
				else if ( Eq( gate["Stage"], 2.0 ) )
				{
					if ( Accum( gate ) >= hold )
					{
						gate["Stage"] = 0.0;
						gate["Accum"] = 0.0;
						output = 0;
					}
					else
					{
						output = 1;
						gate["Accum"] = Accum( gate ) + dt;
					}
				}
				else if ( N( a[0] ) > 0 )
				{
					gate["Stage"] = 1.0;
					gate["Accum"] = 0.0;
				}

				return new object?[] { output, gate["Accum"], delay - Accum( gate ) };
			},
			Reset = gate => { ResetAccum( gate ); gate["Stage"] = 0.0; },
			Label = ( o, a ) => "Clk: " + S( a[0] ) + " Delay: " + S( a[1] ) + "\nHold: " + S( a[2] ) + " Reset: " + S( a[3] )
				+ "\nTime Elapsed: " + S( O( o, "TimeElapsed" ) ) + " = " + S( O( o, "Out" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "monostable", Name = "Monostable Timer", Description = "Outputs 1 for Time duration and resets to 0 for a tick in between.",
			Inputs = new[] { "Run", "Time", "Reset" }, Timed = true,
			Output = ( gate, a ) =>
			{
				double dt = Delta( gate );
				if ( N( a[2] ) > 0 ) gate["Accum"] = 0.0;
				else if ( Accum( gate ) > 0 || N( a[0] ) > 0 )
				{
					gate["Accum"] = Accum( gate ) + dt;
					if ( Accum( gate ) > N( a[1] ) ) gate["Accum"] = 0.0;
				}
				return Accum( gate ) > 0 ? 1.0 : 0.0;
			},
			Reset = ResetAccum,
			Label = ( o, a ) => "Run:" + S( a[0] ) + " Time:" + S( a[1] ) + " Reset:" + S( a[2] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "servertime", Name = "Server time",
			Description = "Returns the uptime of the server in seconds when CLK is non-zero, otherwise it outputs the last saved value",
			Inputs = new[] { "Clk" }, Timed = true,
			Output = ( gate, a ) =>
			{
				if ( N( a[0] ) != 0 ) gate["Last"] = gate.World.CurTime;
				return gate["Last"] ?? 0.0;
			},
			Reset = gate => gate["Last"] = 0.0,
			Label = ( o, a ) => "Clk:" + S( a[0] ) + " = " + S( o ),
		} );

		g.Category();
	}
}

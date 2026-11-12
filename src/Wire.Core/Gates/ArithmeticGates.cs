using System;
using System.Linq;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/arithmetic.lua</summary>
static class ArithmeticGates
{
	static readonly string[] AtoH = { "A", "B", "C", "D", "E", "F", "G", "H" };

	static string Chain( object[] a, string op, int cut, object outv )
		=> Lua.Sub( string.Concat( a.Select( v => S( v ) + " " + op + " " ) ), 1, -cut ) + " = " + S( outv );

	public static void Register( GateGroup g )
	{
		g.Category( "Arithmetic" );

		// Upstream misspells the field ("dsecription"), so the gate has no description.
		g.Add( new GateAction
		{
			Key = "increment", Name = "Increment",
			Inputs = new[] { "A", "Clk", "Reset" },
			Output = ( gate, a ) =>
			{
				double A = N( a[0] );
				bool clk = N( a[1] ) > 0;
				bool reset = N( a[2] ) > 0;
				if ( !Eq( gate["PrevValue"], clk ) )
				{
					gate["PrevValue"] = clk;
					if ( clk )
					{
						if ( gate["Memory"] == null ) gate["Memory"] = A;
						else gate["Memory"] = N( gate["Memory"] ) + A;
					}
				}
				if ( !Eq( gate["PrevReset"], reset ) )
				{
					gate["PrevReset"] = reset;
					if ( reset ) gate["Memory"] = 0.0;
				}
				return gate["Memory"];
			},
			Label = ( o, a ) => "LastNum += " + S( a[0] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "identity", Name = "Identity (No change)",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => a[0],
			Label = ( o, a ) => S( a[0] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "negate", Name = "Negate",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => -N( a[0] ),
			Label = ( o, a ) => "-" + S( a[0] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "inverse", Name = "Inverse",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => Math.Abs( N( a[0] ) ) >= 0.0001 ? 1 / N( a[0] ) : 0.0,
			Label = ( o, a ) => "1/" + S( a[0] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "sqrt", Name = "Square Root",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => Math.Sqrt( Math.Abs( N( a[0] ) ) ),
			Label = ( o, a ) => "sqrt(" + S( a[0] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "log", Name = "Log",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => Math.Log( N( a[0] ) ),
			Label = ( o, a ) => "log(" + S( a[0] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "log10", Name = "Log 10",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => Math.Log10( N( a[0] ) ),
			Label = ( o, a ) => "log10(" + S( a[0] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "abs", Name = "Absolute",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => Math.Abs( N( a[0] ) ),
			Label = ( o, a ) => "abs(" + S( a[0] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "sgn", Name = "Sign (-1,0,1)",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => N( a[0] ) > 0 ? 1.0 : N( a[0] ) < 0 ? -1.0 : 0.0,
			Label = ( o, a ) => "sgn(" + S( a[0] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "floor", Name = "Floor (Round down)",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => Math.Floor( N( a[0] ) ),
			Label = ( o, a ) => "floor(" + S( a[0] ) + ") = " + S( o ),
		} );

		// B is a number, so `if B` is always taken.
		g.Add( new GateAction
		{
			Key = "round", Name = "Round",
			Inputs = new[] { "A", "B" },
			Output = ( gate, a ) => Round( N( a[0] ), Clamp( N( a[1] ), -50, 50 ) ),
			Label = ( o, a ) => "round(" + S( a[0] ) + "," + S( a[1] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "ceil", Name = "Ceiling (Round up)",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => Math.Ceiling( N( a[0] ) ),
			Label = ( o, a ) => "ceil(" + S( a[0] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "+", Name = "Add",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => { double r = 0; foreach ( var v in a ) r += N( v ); return r; },
			Label = ( o, a ) => Chain( a, "+", 4, o ),
		} );

		g.Add( new GateAction
		{
			Key = "-", Name = "Subtract",
			Inputs = new[] { "A", "B" },
			Output = ( gate, a ) => N( a[0] ) - N( a[1] ),
			Label = ( o, a ) => S( a[0] ) + " - " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "*", Name = "Multiply",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => { double r = 1; foreach ( var v in a ) r *= N( v ); return r; },
			Label = ( o, a ) => Chain( a, "*", 4, o ),
		} );

		g.Add( new GateAction
		{
			Key = "/", Name = "Divide",
			Inputs = new[] { "A", "B" },
			Output = ( gate, a ) => Math.Abs( N( a[1] ) ) < 0.0001 ? 0.0 : N( a[0] ) / N( a[1] ),
			Label = ( o, a ) => S( a[0] ) + " / " + S( a[1] ) + " = " + S( o ),
		} );

		// math.fmod is C fmod, which is C#'s % on doubles.
		g.Add( new GateAction
		{
			Key = "%", Name = "Modulo",
			Inputs = new[] { "A", "B" },
			Output = ( gate, a ) => N( a[1] ) == 0 ? 0.0 : N( a[0] ) % N( a[1] ),
			Label = ( o, a ) => S( a[0] ) + " % " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "rand", Name = "Random",
			Inputs = new[] { "A", "B" }, Timed = true,
			Output = ( gate, a ) => Rng.NextDouble() * (N( a[1] ) - N( a[0] )) + N( a[0] ),
			Label = ( o, a ) => "random(" + S( a[0] ) + " - " + S( a[1] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "PI", Name = "PI",
			Inputs = Array.Empty<string>(),
			Output = ( gate, a ) => Math.PI,
			Label = ( o, a ) => "PI = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "exp", Name = "Exp", Description = "Outputs e to the power of A.",
			Inputs = new[] { "A" },
			Output = ( gate, a ) => Math.Exp( N( a[0] ) ),
			Label = ( o, a ) => "exp(" + S( a[0] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "pow", Name = "Exponential Powers",
			Inputs = new[] { "A", "B" },
			Output = ( gate, a ) => Math.Pow( N( a[0] ), N( a[1] ) ),
			Label = ( o, a ) => "pow(" + S( a[0] ) + ", " + S( a[1] ) + ") = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "and/add", Name = "And/Add",
			Inputs = new[] { "A", "B" },
			Output = ( gate, a ) => N( a[0] ) <= 0 || N( a[1] ) <= 0 ? 0.0 : N( a[0] ) + N( a[1] ),
			Label = ( o, a ) => S( a[0] ) + " and/and " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "Percent", Name = "Percent",
			Inputs = new[] { "Value", "Max" }, CompactInputs = 2,
			Output = ( gate, a ) => Math.Abs( N( a[1] ) ) < 0.0001 ? 0.0 : N( a[0] ) / N( a[1] ) * 100,
			Label = ( o, a ) => S( a[0] ) + " / " + S( a[1] ) + " * 100 = " + S( o ) + "%",
		} );

		g.Add( new GateAction
		{
			Key = "Delta", Name = "Delta", Description = "Gets the rate of change of the number.",
			Inputs = new[] { "A" },
			Output = ( gate, a ) =>
			{
				gate["PrevValue"] ??= 0.0;
				double delta = N( a[0] ) - N( gate["PrevValue"] );
				gate["PrevValue"] = a[0];
				return delta;
			},
			Reset = gate => gate["PrevValue"] = 0.0,
			Label = ( o, a ) => "Delta(" + S( a[0] ) + ") ",
		} );

		g.Add( new GateAction
		{
			Key = "Delta360", Name = "Delta (Rectified)",
			Inputs = new[] { "A" },
			Output = ( gate, a ) =>
			{
				gate["PrevValue"] ??= 0.0;
				double delta = N( a[0] ) - N( gate["PrevValue"] );
				gate["PrevValue"] = a[0];
				return ((delta % 360 + 540) % 360) - 180;
			},
			Reset = gate => gate["PrevValue"] = 0.0,
			Label = ( o, a ) => "Delta(" + S( a[0] ) + ") ",
		} );

		g.Add( new GateAction
		{
			Key = "Average", Name = "Average",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) =>
			{
				double vals = 0, value = 0;
				foreach ( var v in a ) { vals++; value += N( v ); }
				return value / vals;
			},
			Label = ( o, a ) =>
			{
				var message = "(";
				foreach ( var v in a ) message = message + S( v ) + " + ";
				message = Lua.Sub( message, 1, -4 );
				return message + ") / " + S( (double)a.Length ) + " = " + S( o );
			},
		} );

		// Increment and Decrement share PrevValue, as upstream does.
		g.Add( new GateAction
		{
			Key = "increment/decrement", Name = "Increment/Decrement",
			Description = "Increases and decreases its value by a number.",
			Inputs = new[] { "A", "Increment", "Decrement", "Reset" },
			Output = ( gate, a ) =>
			{
				double A = N( a[0] );
				bool increment = N( a[1] ) > 0;
				bool decrement = N( a[2] ) > 0;
				bool reset = N( a[3] ) > 0;
				if ( !Eq( gate["PrevValue"], increment ) )
				{
					gate["PrevValue"] = increment;
					if ( increment ) gate["Memory"] = (gate["Memory"] is double m ? m : 0) + A;
				}
				if ( !Eq( gate["PrevValue"], decrement ) )
				{
					gate["PrevValue"] = decrement;
					if ( decrement ) gate["Memory"] = (gate["Memory"] is double m ? m : 0) - A;
				}
				if ( !Eq( gate["PrevReset"], reset ) )
				{
					gate["PrevReset"] = reset;
					if ( reset ) gate["Memory"] = 0.0;
				}
				return gate["Memory"];
			},
			Label = ( o, a ) => "(" + S( a[0] ) + " +/- LastNum) = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "clamp", Name = "Clamp", Group = "Arithmetic",
			Inputs = new[] { "A", "Min", "Max" },
			Output = ( gate, a ) => Clamp( N( a[0] ), N( a[1] ), N( a[2] ) ),
			Label = ( o, a ) => "Clamp(" + S( a[0] ) + "," + S( a[1] ) + "," + S( a[2] ) + ") = " + S( o ),
		} );

		g.Category();
	}
}

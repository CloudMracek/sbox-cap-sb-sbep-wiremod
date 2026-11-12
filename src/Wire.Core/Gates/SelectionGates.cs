using System;
using System.Linq;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/selection.lua</summary>
static class SelectionGates
{
	static readonly string[] AtoH = { "A", "B", "C", "D", "E", "F", "G", "H" };

	static readonly double[] SegmentNone = { 0, 0, 0, 0, 0, 0, 0 };
	static readonly double[][] SegmentInfo =
	{
		new double[] { 1, 1, 1, 1, 1, 1, 0 },
		new double[] { 0, 1, 1, 0, 0, 0, 0 },
		new double[] { 1, 1, 0, 1, 1, 0, 1 },
		new double[] { 1, 1, 1, 1, 0, 0, 1 },
		new double[] { 0, 1, 1, 0, 0, 1, 1 },
		new double[] { 1, 0, 1, 1, 0, 1, 1 },
		new double[] { 1, 0, 1, 1, 1, 1, 1 },
		new double[] { 1, 1, 1, 0, 0, 0, 0 },
		new double[] { 1, 1, 1, 1, 1, 1, 1 },
		new double[] { 1, 1, 1, 1, 0, 1, 1 },
	};

	static string MinMaxLabel( string fn, object o, object[] a )
		=> Lua.Sub( fn + "(" + string.Concat( a.Select( v => S( v ) + ", " ) ), 1, -3 ) + ") = " + S( o );

	public static void Register( GateGroup g )
	{
		g.Category( "Selection" );

		g.Add( new GateAction
		{
			Key = "min", Name = "Minimum (Smallest)", Description = "Outputs the least of 8 values.",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => Lua.Min( a.Select( N ).ToArray() ),
			Label = ( o, a ) => MinMaxLabel( "min", o, a ),
		} );

		g.Add( new GateAction
		{
			Key = "max", Name = "Maximum (Largest)", Description = "Outputs the greatest of 8 values.",
			Inputs = AtoH, CompactInputs = 2,
			Output = ( gate, a ) => Lua.Max( a.Select( N ).ToArray() ),
			Label = ( o, a ) => MinMaxLabel( "max", o, a ),
		} );

		g.Add( new GateAction
		{
			Key = "minmax", Name = "Value Range", Description = "Clamps the value to between Min and Max.",
			Inputs = new[] { "Min", "Max", "Value" },
			Output = ( gate, a ) =>
			{
				double min = N( a[0] ), max = N( a[1] ), value = N( a[2] );
				if ( min > max ) (min, max) = (max, min);
				if ( value < min ) return min;
				if ( value > max ) return max;
				return value;
			},
			// The label compares too, so it needs numbers (names make it fail like the Lua error).
			Label = ( o, a ) =>
			{
				object min = a[0], max = a[1];
				if ( N( min ) > N( max ) ) (min, max) = (max, min);
				return "Min: " + S( min ) + "  Max: " + S( max ) + "  Value: " + S( a[2] ) + " = " + S( o );
			},
		} );

		g.Add( new GateAction
		{
			Key = "if", Name = "If Then Else",
			Inputs = new[] { "A", "B", "C" },
			Output = ( gate, a ) => N( a[0] ) > 0 ? a[1] : a[2],
			Label = ( o, a ) => "if " + S( a[0] ) + " then " + S( a[1] ) + " else " + S( a[2] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "select", Name = "Select (Choice)",
			Inputs = new[] { "Choice", "A", "B", "C", "D", "E", "F", "G", "H" },
			Output = ( gate, a ) =>
			{
				double idx = Math.Floor( N( a[0] ) );
				if ( idx > 0 && idx <= 8 ) return a[(int)idx];
				return 0.0;
			},
			Label = ( o, a ) => "Select Choice:" + S( a[0] ) + " Out:" + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "router", Name = "Router", Description = "Outputs the Data to the desired index (Path).",
			Inputs = new[] { "Path", "Data" },
			Outputs = AtoH,
			OutputMulti = ( gate, a ) =>
			{
				var result = new object?[] { 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0 };
				double idx = Math.Floor( N( a[0] ) );
				if ( idx > 0 && idx <= 8 ) result[(int)idx - 1] = a[1];
				return result;
			},
			Label = ( o, a ) => "Router Path:" + S( a[0] ) + " Data:" + S( a[1] ),
		} );

		g.Add( new GateAction
		{
			Key = "7seg", Name = "7 Segment Decoder", Description = "Converts a number to a 7-segment representation.",
			Inputs = new[] { "A", "Clear" },
			Outputs = new[] { "A", "B", "C", "D", "E", "F", "G" },
			OutputMulti = ( gate, a ) =>
			{
				if ( N( a[1] ) > 0 ) return SegmentNone.Cast<object?>().ToArray();
				double idx = Math.Abs( Math.Floor( N( a[0] ) ) ) % 10;
				// #SegmentInfo is 9, which no idx exceeds. A non-finite A makes idx NaN: SegmentInfo[nan] is nil
				// and unpack(nil) is a Lua error.
				if ( double.IsNaN( idx ) ) throw new WireException( "bad argument #1 to 'unpack' (table expected, got nil)" );
				return SegmentInfo[(int)idx].Cast<object?>().ToArray();
			},
			Label = ( o, a ) => "7-Seg In:" + S( a[0] ) + " Out:" + S( O( o, "A" ) ) + S( O( o, "B" ) ) + S( O( o, "C" ) )
				+ S( O( o, "D" ) ) + S( O( o, "E" ) ) + S( O( o, "F" ) ) + S( O( o, "G" ) ),
		} );

		g.Add( new GateAction
		{
			Key = "timedec", Name = "Time/Date decoder", Description = "Converts a Time in seconds and a Date in years a human-readable format.",
			Inputs = new[] { "Time", "Date" },
			Outputs = new[] { "Hours", "Minutes", "Seconds", "Year", "Day" },
			OutputMulti = ( gate, a ) =>
			{
				double time = N( a[0] ), date = N( a[1] );
				return new object?[]
				{
					Math.Floor( time / 3600 ), Lua.Mod( Math.Floor( time / 60 ), 60 ), Lua.Mod( Math.Floor( time ), 60 ),
					Math.Floor( date / 366 ), Lua.Mod( Math.Floor( date ), 366 ),
				};
			},
			Label = ( o, a ) => "Date decoder",
		} );

		g.Category();
	}
}

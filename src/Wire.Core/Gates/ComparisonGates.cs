using System;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/comparison.lua</summary>
static class ComparisonGates
{
	static readonly string[] AB = { "A", "B" };

	public static void Register( GateGroup g )
	{
		g.Category( "Comparison" );

		g.Add( new GateAction
		{
			Key = "=", Name = "Equal",
			Inputs = AB,
			Output = ( gate, a ) => Math.Abs( N( a[0] ) - N( a[1] ) ) < 0.001 ? 1.0 : 0.0,
			Label = ( o, a ) => S( a[0] ) + " == " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "!=", Name = "Not Equal",
			Inputs = AB,
			Output = ( gate, a ) => Math.Abs( N( a[0] ) - N( a[1] ) ) < 0.001 ? 0.0 : 1.0,
			Label = ( o, a ) => S( a[0] ) + " ~= " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "<", Name = "Less Than",
			Inputs = AB,
			Output = ( gate, a ) => N( a[0] ) < N( a[1] ) ? 1.0 : 0.0,
			Label = ( o, a ) => S( a[0] ) + " < " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = ">", Name = "Greater Than",
			Inputs = AB,
			Output = ( gate, a ) => N( a[0] ) > N( a[1] ) ? 1.0 : 0.0,
			Label = ( o, a ) => S( a[0] ) + " > " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "<=", Name = "Less or Equal",
			Inputs = AB,
			Output = ( gate, a ) => N( a[0] ) <= N( a[1] ) ? 1.0 : 0.0,
			Label = ( o, a ) => S( a[0] ) + " <= " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = ">=", Name = "Greater or Equal",
			Inputs = AB,
			Output = ( gate, a ) => N( a[0] ) >= N( a[1] ) ? 1.0 : 0.0,
			Label = ( o, a ) => S( a[0] ) + " >= " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "inrangei", Name = "Is In Range (Inclusive)",
			Inputs = new[] { "Min", "Max", "Value" },
			Output = ( gate, a ) =>
			{
				double min = N( a[0] ), max = N( a[1] ), value = N( a[2] );
				if ( max < min ) (min, max) = (max, min);
				return value >= min && value <= max ? 1.0 : 0.0;
			},
			Label = ( o, a ) => S( a[0] ) + " <= " + S( a[2] ) + " <= " + S( a[1] ) + " = " + S( o ),
		} );

		g.Add( new GateAction
		{
			Key = "inrangee", Name = "Is In Range (Exclusive)",
			Inputs = new[] { "Min", "Max", "Value" },
			Output = ( gate, a ) =>
			{
				double min = N( a[0] ), max = N( a[1] ), value = N( a[2] );
				if ( max < min ) (min, max) = (max, min);
				return value > min && value < max ? 1.0 : 0.0;
			},
			Label = ( o, a ) => S( a[0] ) + " < " + S( a[2] ) + " < " + S( a[1] ) + " = " + S( o ),
		} );

		g.Category();
	}
}

using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/unitconv.lua</summary>
static class UnitConvGates
{
	public static void Register( GateGroup g )
	{
		g.Category( "Unit Conversion" );

		g.Add( new GateAction
		{
			Key = "unit_tounit", Name = "To Unit",
			Description = "Converts a value from Source units (inches) to the specified unit. Supports speed (m/s, km/h, mph...), length (m, cm, ft...) and weight (kg, lb, oz...).",
			Inputs = new[] { "Value", "Unit" },
			InputTypes = new[] { "NORMAL", "STRING" },
			OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => UnitConv.Factor( Str( a[1] ) ) is double f ? N( a[0] ) * f : 0.0,
			Label = ( o, a ) => Fmt( "toUnit(%s, %q) = %f", Tostr( a[0] ), Tostr( a[1] ), o ),
		} );

		g.Add( new GateAction
		{
			Key = "unit_fromunit", Name = "From Unit",
			Description = "Converts a value from the specified unit back to Source units (inches). Supports speed, length and weight.",
			Inputs = new[] { "Value", "Unit" },
			InputTypes = new[] { "NORMAL", "STRING" },
			OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => UnitConv.Factor( Str( a[1] ) ) is double f ? N( a[0] ) / f : 0.0,
			Label = ( o, a ) => Fmt( "fromUnit(%s, %q) = %f", Tostr( a[0] ), Tostr( a[1] ), o ),
		} );

		g.Add( new GateAction
		{
			Key = "unit_convertunit", Name = "Convert Unit",
			Description = "Returns the conversion factor between two units. Both units must be of the same type (speed, length or weight).",
			Inputs = new[] { "From", "To" },
			InputTypes = new[] { "STRING", "STRING" },
			OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => UnitConv.ConvertUnit( Str( a[0] ), Str( a[1] ) ) ?? 0.0,
			Label = ( o, a ) => Fmt( "convertUnit(%q → %q) = %f", Tostr( a[0] ), Tostr( a[1] ), o ),
		} );

		g.Category();
	}
}

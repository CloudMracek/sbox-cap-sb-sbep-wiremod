namespace Wire.E2.Lib;

/// <summary>core/unitconv.lua over WireLib.UnitConv / WireLib.ConvertUnit (<see cref="UnitConv"/>).</summary>
public static class UnitConvLib
{
	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;

	public static void Register( E2Registry r )
	{
		r.SetCost( 2 ); // approximated

		r.Def( "number toUnit(string rv1, rv2)", ( s, a, t ) => UnitConv.Factor( S( a[0] ) ) is double f ? N( a[1] ) * f : -1.0 );
		r.Def( "number fromUnit(string rv1, rv2)", ( s, a, t ) => UnitConv.Factor( S( a[0] ) ) is double f ? N( a[1] ) / f : -1.0 );
		r.Def( "number convertUnit(string rv1, string rv2, rv3)", ( s, a, t ) => UnitConv.ConvertUnit( S( a[0] ), S( a[1] ) ) is double f ? N( a[2] ) * f : -1.0 );
	}
}

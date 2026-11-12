using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class UnitConvGateTests
{
	[Theory]
	[InlineData( 100, "m", 2.54 )]
	[InlineData( 24, "ft", 2 )]
	[InlineData( 3, "u", 4 )] // 1 / 0.75 units per inch
	[InlineData( 63360, "mph", 3600 )]
	[InlineData( 2, "kg", 2 )]
	[InlineData( 2, "lb", 4.4092452436975 )] // 2 / 0.45359237
	[InlineData( 5, "parsec", 0 )]
	[InlineData( 5, "", 0 )]
	[InlineData( 5, "M", 0 )] // case-sensitive
	public void ToUnit( double value, string unit, double expected )
		=> Assert.Equal( expected, new GateHarness( "unit_tounit" ).Set( "Value", value ).Set( "Unit", unit ).N(), 12 );

	[Theory]
	[InlineData( 5000, "g", 5 )]
	[InlineData( 2.54, "cm/s", 1 )]
	[InlineData( 1, "km/h", 10.936132983377 )] // 1 / (3600 * 0.0000254)
	[InlineData( 7, "nope", 0 )]
	public void FromUnit( double value, string unit, double expected )
		=> Assert.Equal( expected, new GateHarness( "unit_fromunit" ).Set( "Value", value ).Set( "Unit", unit ).N(), 9 );

	[Theory]
	[InlineData( "kg", "g", 1000 )]
	[InlineData( "m", "cm", 100 )]
	[InlineData( "mph", "mi/h", 1 )]
	[InlineData( "in/s", "m/s", 0.0254 )]
	[InlineData( "m", "kg", 0 )] // different tables
	[InlineData( "m", "m/s", 0 )]
	[InlineData( "", "m", 0 )]
	public void ConvertUnit( string from, string to, double expected )
		=> Assert.Equal( expected, new GateHarness( "unit_convertunit" ).Set( "From", from ).Set( "To", to ).N(), 12 );

	[Fact]
	public void Labels()
	{
		Assert.Equal( "toUnit(100, \"m\") = 2.540000", GateActions.Get( "unit_tounit" )!.Label!( 2.54, new object[] { 100.0, "m" } ) );
		Assert.Equal( "toUnit(Value, \"Unit\") = 0.000000", GateActions.Get( "unit_tounit" )!.Label!( 0.0, new object[] { "Value", "Unit" } ) );
		Assert.Equal( "fromUnit(5000, \"g\") = 5.000000", GateActions.Get( "unit_fromunit" )!.Label!( 5.0, new object[] { 5000.0, "g" } ) );
		Assert.Equal( "convertUnit(\"kg\" → \"g\") = 1000.000000", GateActions.Get( "unit_convertunit" )!.Label!( 1000.0, new object[] { "kg", "g" } ) );
		Assert.Equal( "Unit Conversion", GateActions.Get( "unit_convertunit" )!.Group );
		Assert.Equal( new[] { "STRING", "STRING" }, GateActions.Get( "unit_convertunit" )!.InputTypes );
	}
}

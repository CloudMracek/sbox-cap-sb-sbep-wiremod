using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class ComparisonGateTests
{
	[Theory]
	[InlineData( "=", 1, 1.0009, 1 )]
	[InlineData( "=", 1, 1.001, 1 )] // 1.001 - 1 is just under 0.001
	[InlineData( "=", 1, 1.002, 0 )]
	[InlineData( "!=", 1, 1.0009, 0 )]
	[InlineData( "!=", 1, 2, 1 )]
	[InlineData( "<", 1, 2, 1 )]
	[InlineData( "<", 2, 2, 0 )]
	[InlineData( ">", 3, 2, 1 )]
	[InlineData( ">", 2, 2, 0 )]
	[InlineData( "<=", 2, 2, 1 )]
	[InlineData( "<=", 3, 2, 0 )]
	[InlineData( ">=", 2, 2, 1 )]
	[InlineData( ">=", 1, 2, 0 )]
	[InlineData( "=", double.NaN, double.NaN, 0 )]
	[InlineData( "!=", double.NaN, 0, 1 )]
	public void Compare( string key, double a, double b, double expected )
	{
		var h = new GateHarness( key ).Set( "A", a ).Set( "B", b );
		Assert.Equal( expected, h.N() );
	}

	[Theory]
	[InlineData( "inrangei", 0, 10, 10, 1 )]
	[InlineData( "inrangei", 10, 0, 0, 1 )] // Min/Max swapped
	[InlineData( "inrangei", 0, 10, 11, 0 )]
	[InlineData( "inrangee", 0, 10, 10, 0 )]
	[InlineData( "inrangee", 10, 0, 5, 1 )]
	[InlineData( "inrangee", 0, 10, 0, 0 )]
	public void InRange( string key, double min, double max, double value, double expected )
	{
		var h = new GateHarness( key ).Set( "Min", min ).Set( "Max", max ).Set( "Value", value );
		Assert.Equal( expected, h.N() );
	}

	[Fact]
	public void Labels()
	{
		Assert.Equal( "1 ~= 2 = 1", GateActions.Get( "!=" )!.Label!( 1.0, new object[] { 1.0, 2.0 } ) );
		Assert.Equal( "0 <= 5 <= 10 = 1", GateActions.Get( "inrangei" )!.Label!( 1.0, new object[] { 0.0, 10.0, 5.0 } ) );
		Assert.Equal( "Min < Value < Max = 0", GateActions.Get( "inrangee" )!.Label!( 0.0, new object[] { "Min", "Max", "Value" } ) );
		Assert.Equal( "Comparison", GateActions.Get( ">=" )!.Group );
	}
}

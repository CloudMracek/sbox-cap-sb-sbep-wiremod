using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class BitwiseGateTests
{
	[Theory]
	[InlineData( 0, -1 )]
	[InlineData( 5, -6 )]
	[InlineData( 4294967295, 0 )] // 0xffffffff wraps to -1
	[InlineData( 2.5, -3 )] // tobit rounds half to even: 2
	[InlineData( 3.5, -5 )] // 4
	[InlineData( -0.7, 0 )] // -1
	[InlineData( double.NaN, -1 )] // tobit(nan) = 0
	public void Not( double a, double expected ) => Assert.Equal( expected, new GateHarness( "bnot" ).Set( "A", a ).N() );

	[Theory]
	[InlineData( "bor", 5, 3, 7 )]
	[InlineData( "band", 6, 3, 2 )]
	[InlineData( "band", -1, 4294967295, -1 )]
	[InlineData( "bxor", 6, 3, 5 )]
	[InlineData( "bor", 2147483648, 0, -2147483648 )]
	[InlineData( "bshr", -1, 28, 15 )] // logical shift
	[InlineData( "bshr", 256, 36, 16 )] // count & 31 = 4
	[InlineData( "bshl", 1, 31, -2147483648 )]
	[InlineData( "bshl", 1, 32, 1 )]
	[InlineData( "bshl", 3, -1, -2147483648 )] // count -1 & 31 = 31
	public void Binary( string key, double a, double b, double expected )
		=> Assert.Equal( expected, new GateHarness( key ).Set( "A", a ).Set( "B", b ).N() );

	[Fact]
	public void Labels()
	{
		Assert.Equal( "1 << 4 = 16", GateActions.Get( "bshl" )!.Label!( 16.0, new object[] { 1.0, 4.0 } ) );
		Assert.Equal( "not A = -1", GateActions.Get( "bnot" )!.Label!( -1.0, new object[] { "A" } ) );
		Assert.Equal( "Bitwise", GateActions.Get( "bxor" )!.Group );
	}
}

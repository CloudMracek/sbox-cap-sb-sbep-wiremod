using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

public class EasingsLibTests
{
	static readonly string[] Names = { "OutElastic", "OutCirc", "InOutQuint", "InCubic", "InOutCubic", "InOutBounce", "InOutSine", "OutQuad", "InOutCirc", "InElastic", "OutBack", "InQuint", "InSine", "InBounce", "InQuart", "OutSine", "OutExpo", "InOutExpo", "InQuad", "InOutElastic", "InOutQuart", "InExpo", "OutCubic", "OutQuint", "OutBounce", "InCirc", "InBack", "InOutQuad", "OutQuart", "InOutBack" };

	[Fact]
	public void ThirtyFunctionsRegisteredInEasings()
	{
		var r = E2Registry.Standard;
		Assert.Equal( 30, Names.Length );
		foreach ( var n in Names )
		{
			var f = r.GetFunction( "ease" + n + "(n)" );
			Assert.NotNull( f );
			Assert.Equal( 12, f!.Cost ); // __e2setcost(2) + 10 for registerFunction without attributes (legacy)
			Assert.Equal( "n", f.Ret );
			Assert.Equal( "easings", f.Extension );
		}
	}

	[Fact]
	public void EndpointsAreZeroAndOne()
	{
		// the formulas are written from easings.net (math.ease is not in sources/), so only the endpoints are asserted
		var r = E2Registry.Standard;
		foreach ( var n in Names )
		{
			var f = r.GetFunction( "ease" + n + "(n)" )!;
			Assert.Equal( 0.0, Math.Round( (double)f.Op!( null!, new object?[] { 0.0 }, null! )!, 9 ) );
			Assert.Equal( 1.0, Math.Round( (double)f.Op!( null!, new object?[] { 1.0 }, null! )!, 9 ) );
		}
	}
}

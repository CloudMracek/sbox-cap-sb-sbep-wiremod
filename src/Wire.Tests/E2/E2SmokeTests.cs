using Wire.E2;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

public class E2SmokeTests
{
	[Fact]
	public void RegistryBuilds() => Assert.NotNull( E2Registry.CreateStandard() );

	[Fact]
	public void Arithmetic() => Assert.Equal( 7.0, Num( "1 + 2 * 3" ) );

	[Fact]
	public void StringConcat() => Assert.Equal( "ab1", Str( "\"a\" + \"b\" + 1" ) );
}

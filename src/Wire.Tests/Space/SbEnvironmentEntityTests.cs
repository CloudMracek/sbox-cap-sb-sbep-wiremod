using Wire.Gmod;
using Wire.Space;
using SB = Wire.Space.SB;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>lua/entities/base_sb_environment, base_sb_planet1/2, base_sb_star1/2, base_cube_environment.</summary>
public class SbEnvironmentEntityTests
{
	[Fact]
	public void TheEnvironmentClassesAreRegistered()
	{
		var w = Sp.W();
		SB.Of( w ); // the addon registers the entity folders
		Assert.IsType<BaseSbPlanet2>( GmodWorld.Current.Create( "base_sb_planet2" ) );
		Assert.IsType<BaseSbStar1>( GmodWorld.Current.Create( "base_sb_star1" ) );
		Assert.IsType<BaseCubeEnvironment>( GmodWorld.Current.Create( "base_cube_environment" ) );
	}

	[Fact]
	public void StarsAreStarsAndTheStarRemoveRaisesTheLuaError()
	{
		var w = Sp.W();
		SB.Of( w );
		var star = (BaseSbStar2)GmodWorld.Current.Create( "base_sb_star2" );
		Assert.True( star.IsStar() );
		Assert.Equal( 2.0, star.GetPriority() );
		Assert.Throws<System.InvalidOperationException>( () => star.Remove() );
	}
}

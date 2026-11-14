using System;
using Wire.Gmod;

namespace Wire.Space;

/// <summary>The scripted entity classes of the Spacebuild addon (lua/entities/*): the environments.</summary>
public static class SbEntities
{
	/// <summary>The entity folders of the addon, registered with the world (ents.Create(class)).</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "base_sb_environment", () => new BaseSbEnvironment() );
		w.Register( "base_sb_planet1", () => new BaseSbPlanet1() );
		w.Register( "base_sb_planet2", () => new BaseSbPlanet2() );
		w.Register( "base_sb_star1", () => new BaseSbStar1() );
		w.Register( "base_sb_star2", () => new BaseSbStar2() );
		w.Register( "base_cube_environment", () => new BaseCubeEnvironment() );
	}
}

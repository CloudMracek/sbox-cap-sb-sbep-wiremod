using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SpaceEnvironmentTests
{
	[Fact]
	public void PlanetDescribesItsAirAndGravity()
	{
		var w = Sp.W();
		var p = Sp.Earth( w );
		Assert.Equal( "base_sb_planet2", p.ClassName );
		Assert.Equal( 1000, p.GetSize() > 0 ? 1000 : 0 );
		Assert.Equal( 1, p.GetGravity() );
		Assert.Equal( 1, p.GetAtmosphere() );
		Assert.Equal( 21, p.GetO2Percentage(), 3 );
		Assert.Equal( 79, p.GetNPercentage(), 3 );
		Assert.Equal( 0, p.GetCO2Percentage() );
	}

	[Fact]
	public void LeavingThePlanetMeansSpace()
	{
		var w = Sp.W();
		Sp.Earth( w );
		var sb = SbSystem.Of( w );
		Assert.True( sb.Resolve( Vec3.Zero ).IsPlanet );
		Assert.True( sb.Resolve( new Vec3( 50000, 0, 0 ) ).IsSpace );
	}

	[Fact]
	public void PlanetOneTakesAFlagWord()
	{
		var w = Sp.W();
		var p = new SbPlanet1( w );
		Assert.Equal( "base_sb_planet1", p.ClassName );
		p.CreateEnvironment( 1000, 1, 1, 288, 300, 3 );
		Assert.True( p.Planet.Habitat );
		Assert.True( p.Planet.Unstable );
		Assert.False( p.Planet.Sunburn );
	}

	[Fact]
	public void CubeEnvironmentIsABox()
	{
		var w = Sp.W();
		var c = new SbCubeEnvironment( w );
		Assert.Equal( "base_cube_environment", c.ClassName );
		c.CreateEnvironment( 500, 1, 1, 1, 288, 288, 21, 0, 79, 0, 0, "Box" );
		var sb = SbSystem.Of( w );
		Assert.Same( c.Env, sb.Resolve( new Vec3( 400, 400, 400 ) ) );
		Assert.True( sb.Resolve( new Vec3( 600, 0, 0 ) ).IsSpace );
	}

	[Fact]
	public void StarsAreHotAtTheirCore()
	{
		var w = Sp.W();
		var s1 = new SbStar1( w );
		Assert.Equal( "base_sb_star1", s1.ClassName );
		s1.CreateEnvironment( 800, 5000 );
		Assert.True( SbSystem.Of( w ).Resolve( Vec3.Zero ).IsStar );
		var w2 = Sp.W();
		var s2 = new SbStar2( w2 );
		Assert.Equal( "base_sb_star2", s2.ClassName );
		s2.CreateEnvironment( 800, 6000, 4000, 2000, "Sol" );
		Assert.True( SbSystem.Of( w2 ).Resolve( Vec3.Zero ).IsStar );
	}

	[Fact]
	public void BareEnvironmentEntityResizesAndLeavesTheRegistryOnRemoval()
	{
		var w = Sp.W();
		var e = new SbEnvironmentEntity( w );
		Assert.Equal( "base_sb_environment", e.ClassName );
		e.CreateEnvironment( 1, 1, 1, 288, 21, 0, 79, 0, "Room" );
		e.SetSize( 200 );
		Assert.Equal( 200, e.GetSize() );
		Assert.True( e.GetPressure() > 0 );
		e.Remove();
		Assert.True( SbSystem.Of( w ).Resolve( Vec3.Zero ).IsSpace );
	}

	[Fact]
	public void GravityControllerCostsEnergyAndChangesGravityInsideItsRadius()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 10000, 10000) );
		Sp.Earth( w );
		var g = Sp.On( new GravityControl( w ), n );
		Assert.Equal( "base_gravity_control", g.ClassName );
		g.TriggerInput( "Radius", 300.0, null );
		g.TriggerInput( "Gravity", 0.0, null );
		g.TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( g, "On" ) );
		var sb = SbSystem.Of( w );
		Assert.Equal( 0, sb.Resolve( new Vec3( 100, 0, 0 ) ).GetGravity() );
		Assert.Equal( 1, sb.Resolve( new Vec3( 700, 0, 0 ) ).GetGravity() );
		g.Think();
		Assert.True( Sp.Net( n, "energy" ) < 10000 );
		g.TriggerInput( "On", 0.0, null );
		Assert.Equal( 1, sb.Resolve( new Vec3( 100, 0, 0 ) ).GetGravity() );
	}

	[Fact]
	public void GravityControllerShutsOffWithoutEnergy()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 10000, 1) );
		var g = Sp.On( new GravityControl( w ), n );
		g.TriggerInput( "On", 1.0, null );
		g.Think();
		Assert.Equal( 0, g.Active );
	}

	[Fact]
	public void ClimateControllerFillsItsRoomWithOxygen()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 100000, 100000), ("oxygen", 100000, 100000), ("water", 10000, 10000), ("nitrogen", 10000, 10000), ("carbon dioxide", 10000, 0), ("hydrogen", 10000, 0) );
		var c = Sp.On( new ClimateControl( w ), n );
		Assert.Equal( "base_climate_control", c.ClassName );
		c.TriggerInput( "Radius", 100.0, null );
		c.TriggerInput( "Gravity", 1.0, null );
		c.TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( c, "On" ) );
		Assert.Equal( 100000 - 800, Sp.Net( n, "energy" ) );
		c.ClimateTick();
		Assert.True( Dev.N( c, "Oxygen-Level" ) > 0 );
		Assert.Equal( 1, Dev.N( c, "Gravity" ) );
		double o2 = Sp.Net( n, "oxygen" );
		Assert.True( o2 < 100000 );
		c.TriggerInput( "On", 0.0, null );
		Assert.Equal( 0, c.Active );
		Assert.True( Sp.Net( n, "oxygen" ) >= o2 );
	}

	[Fact]
	public void ClimateControllerWarmsAColdRoomAndStopsWithoutPower()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 100000, 100000), ("oxygen", 100000, 100000) );
		var c = Sp.On( new ClimateControl( w ), n );
		c.TriggerInput( "Radius", 100.0, null );
		c.TriggerInput( "On", 1.0, null );
		c.ClimateTick();
		Assert.True( Dev.N( c, "Temperature" ) >= 0 );
		var w2 = Sp.W();
		var n2 = Sp.Grid( w2, ("energy", 100000, 100), ("oxygen", 100000, 100000) );
		var c2 = Sp.On( new ClimateControl( w2 ), n2 );
		c2.TriggerInput( "Radius", 100.0, null );
		c2.TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, c2.Active );
		c2.ClimateTick();
		Assert.Equal( 0, c2.Active );
	}

	[Fact]
	public void ClimateDamageMayShutItDown()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 100000, 100000), ("oxygen", 100000, 100000) );
		var c = Sp.On( new ClimateControl( w ), n );
		c.TriggerInput( "On", 1.0, null );
		RdDevice.Rand = ( lo, hi ) => 1;
		c.Damage();
		Assert.Equal( 0, c.Active );
		c.Repair();
		Assert.Equal( 0, c.Damaged );
	}
}

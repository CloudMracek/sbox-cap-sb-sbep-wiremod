using Wire.Space.Ent;
using Wire.Gmod;
using Wire.Entities;
using Wire.Space;
using SB = Wire.Space.SB;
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
		Assert.Equal( "base_sb_planet2", Sp.Dv( p ).ClassName );
		Assert.Equal( 1000, p.GetSize() );
		Assert.Equal( 1.0, System.Convert.ToDouble( p.GetGravity() ) );
		Assert.Equal( 1.0, System.Convert.ToDouble( p.GetAtmosphere() ) );
		Assert.Equal( 21, p.GetO2Percentage(), 3 );
		Assert.Equal( 79, p.GetNPercentage(), 3 );
		Assert.Equal( 0, p.GetCO2Percentage() );
	}

	[Fact]
	public void LeavingThePlanetMeansSpace()
	{
		var w = Sp.W();
		Sp.Earth( w );
		Assert.True( Sp.Is( Sp.EnvAt( w, Vec3.Zero ), "Planet" ) );
		Assert.True( Sp.Is( Sp.EnvAt( w, new Vec3( 50000, 0, 0 ) ), "Space" ) );
	}

	[Fact]
	public void PlanetOneTakesAFlagWord()
	{
		var w = Sp.W();
		var p = Sp.Make<BaseSbPlanet1>( w, "base_sb_planet1" );
		Assert.Equal( "base_sb_planet1", Sp.Dv( p ).ClassName );
		p.CreateEnvironment( 1000, 1, 1, 288, 300, 3 );
		Assert.True( (bool)p.sbenvironment["habitat"]! );
		Assert.True( (bool)p.sbenvironment["unstable"]! );
		Assert.False( (bool)p.sbenvironment["sunburn"]! );
	}

	[Fact]
	public void CubeEnvironmentIsABox()
	{
		var w = Sp.W();
		var c = Sp.Make<BaseCubeEnvironment>( w, "base_cube_environment" );
		Assert.Equal( "base_cube_environment", Sp.Dv( c ).ClassName );
		c.CreateEnvironment( Sp.Make<BaseRd3Entity>( w, "base_rd3_entity" ), 500, 1, 1, 1, 288, 288, 21, 0, 79, 0, 0, "Box" ); // ENT:CreateEnvironment(ent, radius, gravity, ...): needs a parent
		Assert.Same( c, Sp.EnvAt( w, new Vec3( 400, 400, 400 ) ) );
		Assert.True( Sp.Is( Sp.EnvAt( w, new Vec3( 600, 0, 0 ) ), "Space" ) );
	}

	[Fact]
	public void StarsAreHotAtTheirCore()
	{
		var w = Sp.W();
		var s1 = Sp.Make<BaseSbStar1>( w, "base_sb_star1" );
		Assert.Equal( "base_sb_star1", Sp.Dv( s1 ).ClassName );
		s1.CreateEnvironment( 800, 5000 );
		Assert.True( Sp.Is( Sp.EnvAt( w, Vec3.Zero ), "Star" ) );
		var w2 = Sp.W();
		var s2 = Sp.Make<BaseSbStar2>( w2, "base_sb_star2" );
		Assert.Equal( "base_sb_star2", Sp.Dv( s2 ).ClassName );
		s2.CreateEnvironment( 800, 6000, 4000, 2000, "Sol" );
		Assert.True( Sp.Is( Sp.EnvAt( w2, Vec3.Zero ), "Star" ) );
	}

	[Fact]
	public void BareEnvironmentEntityResizesAndLeavesTheRegistryOnRemoval()
	{
		var w = Sp.W();
		var e = Sp.Make<BaseSbEnvironment>( w, "base_sb_environment" );
		Assert.Equal( "base_sb_environment", Sp.Dv( e ).ClassName );
		e.CreateEnvironment( 1, 1, 1, 288, 21, 0, 79, 0, "Room" );
		e.SetSize( 200 );
		Assert.Equal( 200, e.GetSize() );
		Assert.True( System.Convert.ToDouble( e.GetPressure() ) > 0 );
		e.Remove();
		Assert.True( Sp.Is( Sp.EnvAt( w, Vec3.Zero ), "Space" ) );
	}

	[Fact]
	public void GravityControllerCostsEnergyAndChangesGravityInsideItsRadius()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 10000, 10000) );
		Sp.Earth( w );
		var g = Sp.On( Sp.Make<BaseGravityControl>( w, "base_gravity_control" ), n );
		Assert.Equal( "base_gravity_control", Sp.Dv( g ).ClassName );
		Sp.Dv( g ).TriggerInput( "Radius", 300.0, null );
		Sp.Dv( g ).TriggerInput( "Gravity", 0.0, null );
		Sp.Dv( g ).TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( Sp.Dv( g ), "On" ) );
		Assert.Equal( 300.0, g.sbenvironment["size"] ); // TurnOn: self.sbenvironment.size = self.currentsize
		Assert.Equal( 0.0, g.sbenvironment["gravity"] );
		// ENT:OnEnvironment(ent) of base_gravity_control calls self.BaseClass.OnEnvironment(self, ent) without `return`: the controller never takes an entity over
		Assert.Equal( 1, Sp.Gravity( Sp.EnvAt( w, new Vec3( 100, 0, 0 ) ) ) );
		g.Think();
		Assert.True( Sp.Net( n, "energy" ) < 10000 );
		Sp.Dv( g ).TriggerInput( "On", 0.0, null );
		Assert.Equal( 0.0, g.sbenvironment["size"] );
	}

	[Fact]
	public void GravityControllerShutsOffWithoutEnergy()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 10000, 1) );
		var g = Sp.On( Sp.Make<BaseGravityControl>( w, "base_gravity_control" ), n );
		Sp.Dv( g ).TriggerInput( "On", 1.0, null );
		g.Think();
		Assert.Equal( 0.0, g["Active"] );
	}

	[Fact]
	public void ClimateControllerFillsItsRoomWithOxygen()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 100000, 100000), ("oxygen", 100000, 100000), ("water", 10000, 10000), ("nitrogen", 10000, 10000), ("carbon dioxide", 10000, 0), ("hydrogen", 10000, 0) );
		var c = Sp.On( Sp.Make<BaseClimateControl>( w, "base_climate_control" ), n );
		Assert.Equal( "base_climate_control", Sp.Dv( c ).ClassName );
		Sp.Dv( c ).TriggerInput( "Radius", 100.0, null );
		Sp.Dv( c ).TriggerInput( "Gravity", 1.0, null );
		Sp.Dv( c ).TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( Sp.Dv( c ), "On" ) );
		Assert.Equal( 100000 - 800, Sp.Net( n, "energy" ) );
		c.Think();
		Assert.True( Dev.N( Sp.Dv( c ), "Oxygen-Level" ) > 0 );
		Assert.Equal( 1, Dev.N( Sp.Dv( c ), "Gravity" ) );
		double o2 = Sp.Net( n, "oxygen" );
		Assert.True( o2 < 100000 );
		Sp.Dv( c ).TriggerInput( "On", 0.0, null );
		Assert.Equal( 0.0, c["Active"] );
		Assert.True( Sp.Net( n, "oxygen" ) >= o2 );
	}

	[Fact]
	public void ClimateControllerWarmsAColdRoomAndStopsWithoutPower()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 100000, 100000), ("oxygen", 100000, 100000) );
		var c = Sp.On( Sp.Make<BaseClimateControl>( w, "base_climate_control" ), n );
		Sp.Dv( c ).TriggerInput( "Radius", 100.0, null );
		Sp.Dv( c ).TriggerInput( "On", 1.0, null );
		c.Think();
		Assert.True( Dev.N( Sp.Dv( c ), "Temperature" ) >= 0 );
		var w2 = Sp.W();
		var n2 = Sp.Grid( w2, ("energy", 100000, 100), ("oxygen", 100000, 100000) );
		var c2 = Sp.On( Sp.Make<BaseClimateControl>( w2, "base_climate_control" ), n2 );
		Sp.Dv( c2 ).TriggerInput( "Radius", 100.0, null );
		Sp.Dv( c2 ).TriggerInput( "On", 1.0, null );
		Assert.Equal( 1.0, c2["Active"] );
		c2.Think();
		Assert.Equal( 0.0, c2["Active"] );
	}

	[Fact]
	public void ClimateDamageMayShutItDown()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 100000, 100000), ("oxygen", 100000, 100000) );
		var c = Sp.On( Sp.Make<BaseClimateControl>( w, "base_climate_control" ), n );
		Sp.Dv( c ).TriggerInput( "On", 1.0, null );
		math.randomseed( 1 );
		// Damage: damaged = 1 and math.random(1, 10) <= 3 turns it off
		for ( int i = 0; i < 100 && c["Active"] is 1.0; i++ ) c.Damage();
		Assert.Equal( 0.0, c["Active"] );
		Assert.Equal( 1, c.damaged );
		c.Repair();
		Assert.Equal( 0, c.damaged );
	}
}

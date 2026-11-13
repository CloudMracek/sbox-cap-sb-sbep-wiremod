using Wire.Cap.Shield;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Cap;

public class ShieldSimTests
{
	static ShieldDevice Up( bool core = false )
	{
		var s = new ShieldDevice { IsCore = core, Pos = new Vec3( 0, 0, 0 ) };
		s.SetSize( 100 );
		Assert.True( s.Status( true ) );
		return s;
	}

	static ShieldBody Dart( double x, double vx = -400 ) => new( "dart", new Vec3( x, 0, 0 ) ) { Velocity = new Vec3( vx, 0, 0 ), Mass = 100 };

	[Fact]
	public void IncomingPropIsPushedOutwardAndCostsStrength()
	{
		var s = Up();
		var b = Dart( 98 );
		Assert.Null( s.Touch( Dart( 130 ) ) );
		var s2 = s;
		var r = s2.Touch( b );
		Assert.NotNull( r );
		Assert.Equal( 1000, r!.Value.Velocity.X, 3 );
		Assert.True( s2.Strength < 100 );
	}

	[Fact]
	public void BodiesInsideWhenItEngagesPassFreely()
	{
		var s = new ShieldDevice { Pos = Vec3.Zero }; s.SetSize( 100 );
		var b = Dart( 98 );
		s.Status( true, new object[] { b.Handle } );
		Assert.Null( s.Touch( b ) );
		Assert.Equal( 100, s.Strength );
	}

	[Fact]
	public void SpawnedDeepInsideIsLetThrough()
	{
		var s = Up();
		var b = Dart( 30 );
		Assert.Null( s.Touch( b ) );
		Assert.Null( s.Touch( Dart( 30 ) ) );
	}

	[Fact]
	public void ContainmentHoldsInBodiesThatTryToLeave()
	{
		var s = new ShieldDevice { Pos = Vec3.Zero, Containment = true }; s.SetSize( 100 );
		var b = new ShieldBody( "x", new Vec3( 10, 0, 0 ) ) { Velocity = new Vec3( 300, 0, 0 ) };
		s.Status( true, new object[] { "x" } );
		Assert.Null( s.Touch( b ) );
		b.Pos = new Vec3( 105, 0, 0 );
		var r = s.Touch( b );
		Assert.NotNull( r );
		Assert.True( r!.Value.Velocity.X < 0 );
	}

	[Fact]
	public void DepletesRegeneratesAndComesBack()
	{
		var s = Up();
		s.Strength = 0;
		Assert.Null( s.Touch( Dart( 98 ) ) );
		Assert.True( s.Depleted );
		for ( int i = 0; i < 40 && s.Depleted; i++ ) { s.Now += 0.5; s.Think(); }
		Assert.False( s.Depleted );
		Assert.True( s.Strength >= 3 );
	}

	[Fact]
	public void StationaryShieldIsTenTimesStrongerThanAMovingOne()
	{
		var a = Up(); var b = Up(); b.Velocity = new Vec3( 500, 0, 0 );
		a.Hit( 10 ); b.Hit( 10 );
		Assert.Equal( 100 - 2.0, a.Strength, 3 );
		Assert.Equal( 100 - 20.0, b.Strength, 3 );
	}

	[Fact]
	public void MultiplierScalesStrengthAndKeepsFairness()
	{
		var s = Up(); s.Strength = 50;
		s.SetMultiplier( 1 );   // n = 2
		Assert.Equal( 25, s.Strength, 3 );
		s.SetMultiplier( -1 );  // n = 0.5
		Assert.Equal( 25 * 2 / 0.5 > 100 ? 100 : 25 * 2 / 0.5, s.Strength, 3 );
	}

	[Fact]
	public void MatchingFireFrequencyDoesLessDamageThanMismatching()
	{
		var a = Up(); a.SetFireFrequency( 100 ); var b = Up(); b.SetFireFrequency( 100 );
		a.Hit( 10, 120 ); b.Hit( 10, 500 );
		Assert.True( a.Strength > b.Strength );
	}

	[Fact]
	public void CoreEngageHasASevenSecondLock()
	{
		var s = new ShieldDevice { IsCore = true }; s.SetSize( 50 );
		Assert.True( s.Status( true ) );
		s.Now = 3; Assert.False( s.Status( false ) ); Assert.True( s.Enabled );
		s.Now = 8; Assert.True( s.Status( false ) ); Assert.False( s.Enabled );
	}

	[Fact]
	public void BoxShapeUsesAxisExtents()
	{
		var s = new ShieldDevice { Shape = ShieldShape.Box, Extent = new Vec3( 100, 20, 20 ) };
		Assert.True( s.Inside( new Vec3( 90, 15, 0 ) ) );
		Assert.False( s.Inside( new Vec3( 90, 25, 0 ) ) );
	}
}

public class ShieldHostTests
{
	[Fact]
	public void GeneratorReflectsAFlyingPropAndShowsStrength()
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var g = (CapEntityDevice)EntityRegistry.Create( w, "shield_generator" )!;
		((FakeEntity)game.EntityOf( g )!).Pos = new Vec3( 0, 0, 0 );
		g.ApplySettings( new System.Collections.Generic.Dictionary<string, object> { ["size"] = 100.0 } );
		g.TriggerInput( "Activate", 1.0, null );
		Assert.Equal( 1.0, g.Outputs!["Active"].Value );
		var ph = new FakePhysics { Velocity = new Vec3( -400, 0, 0 ) };
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 98, 0, 0 ), Phys = ph };
		game.Entities[900] = prop; game.Found.Add( prop );
		w.Tick();
		Assert.Equal( 1000, ph.Velocity.X, 3 );
		Assert.Equal( 1, Wire.Cap.Shield.ShieldHost.For( w ).Hits );
		g.TriggerInput( "Activate", 0.0, null );
		Assert.Equal( 0.0, g.Outputs["Active"].Value );
	}

	[Fact]
	public void UseTogglesTheGenerator()
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var g = (CapEntityDevice)EntityRegistry.Create( w, "shield_generator" )!;
		g.Use( null, null );
		Assert.Equal( 1.0, g.Outputs!["Active"].Value );
		g.Use( null, null );
		Assert.Equal( 0.0, g.Outputs["Active"].Value );
	}

	[Fact]
	public void IdentifierFrequencyLetsMatchingShipsThrough()
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var g = (CapEntityDevice)EntityRegistry.Create( w, "shield_generator" )!;
		var id = (CapEntityDevice)EntityRegistry.Create( w, "shield_identifier" )!;
		g.ApplySettings( new System.Collections.Generic.Dictionary<string, object> { ["size"] = 100.0 } );
		g.TriggerInput( "Frequency", 300.0, null );
		id.TriggerInput( "Frequency", 300.0, null ); id.TriggerInput( "Activate", 1.0, null );
		g.TriggerInput( "Activate", 1.0, null );
		var ph = new FakePhysics { Velocity = new Vec3( -400, 0, 0 ) };
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 98, 0, 0 ), Phys = ph };
		var idEnt = (FakeEntity)game.EntityOf( id )!;
		game.Constraints.Add( new System.Collections.Generic.List<IGameEntity> { prop, idEnt } );
		game.Entities[900] = prop; game.Found.Add( prop );
		w.Tick();
		Assert.Equal( -400, ph.Velocity.X, 3 );
	}
}

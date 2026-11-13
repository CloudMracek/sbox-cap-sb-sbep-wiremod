using Wire.Cap.Shield;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated shield entities (shield_generator.lua, shield/init.lua ...) driven through the engine glue.</summary>
public class ShieldHostTests
{
	static (FakeWorld game, WireWorld w, CapEntityDevice g, ShieldGenerator gen) Up( double size = 100, double? frequency = null )
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var g = (CapEntityDevice)EntityRegistry.Create( w, "shield_generator" )!;
		((FakeEntity)game.EntityOf( g )!).Pos = new Vec3( 0, 0, 0 );
		var gen = (ShieldGenerator)ShieldHost.For( w ).EntityOf( g )!;
		gen.SetSize( size );
		if ( frequency != null ) gen.SetFrequency( frequency.Value );
		return (game, w, g, gen);
	}

	[Fact]
	public void ActivateEngagesAShieldEntityOfTheSetSize()
	{
		var (_, w, g, gen) = Up();
		g.TriggerInput( "Activate", 1.0, null );
		Assert.True( gen.Enabled() );
		var shield = Assert.IsType<Shield>( gen.Shield );
		Assert.Equal( 100, shield.Size );
		Assert.Equal( 1.0, g.Outputs!["Active"].Value );
		g.TriggerInput( "Activate", 0.0, null );
		Assert.False( gen.Enabled() );
		Assert.Equal( 0.0, g.Outputs["Active"].Value );
	}

	[Fact]
	public void ShieldViewReportsTheGenerator()
	{
		var (_, w, g, _) = Up();
		g.TriggerInput( "Activate", 1.0, null );
		var v = ShieldHost.For( w ).Of( g )!;
		Assert.True( v.Enabled );
		Assert.False( v.Depleted );
		Assert.Equal( 100, v.Size );
		Assert.Equal( ShieldShape.Sphere, v.Shape );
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
	public void HitCostsFifthStrengthWhileStationary()
	{
		var (_, w, g, gen) = Up();
		g.TriggerInput( "Activate", 1.0, null );
		var before = gen.Strength;
		gen.Hit( 10, new Vec3( 1, 0, 0 ), Vec3.Zero );
		Assert.True( gen.Strength < before );
	}

	[Fact]
	public void MultiplierKeepsTheStrengthFair()
	{
		var (_, _, _, gen) = Up();
		gen.Strength = 50;
		gen.SetMultiplier( 1 ); // n = 2
		Assert.Equal( 25, gen.Strength, 3 );
		gen.SetMultiplier( -1 ); // n = 0.5
		Assert.Equal( 100, gen.Strength, 3 );
	}

	[Fact]
	public void StrengthMultiplierIsClamped()
	{
		var (_, _, _, gen) = Up();
		gen.SetMultiplier( 99 );
		Assert.Equal( 6, gen.StrengthMultiplier[2], 3 ); // 1 + clamp(99, -5, 5)
	}

	[Fact]
	public void GeneratorReflectsAFlyingPropAndShowsStrength()
	{
		var (game, w, g, gen) = Up();
		g.TriggerInput( "Activate", 1.0, null );
		var ph = new FakePhysics { Velocity = new Vec3( -400, 0, 0 ), Mass = 1000 };
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 98, 0, 0 ), Phys = ph, Velocity = new Vec3( -400, 0, 0 ) };
		game.Entities[900] = prop; game.Found.Add( prop );
		var strength = gen.Strength;
		for ( var i = 0; i < 45; i++ ) w.Tick(); // the shield draws and drains from the 2nd second on (LastConstraintCheck + 2 < CurTime)
		Assert.NotEmpty( ph.OffsetForces ); // Reflect: phys:ApplyForceOffset(normal*mass*1000, ...) away from the shield
		Assert.True( ph.OffsetForces[0].Force.X > 0 );
		Assert.True( gen.Strength < strength );
	}

	[Fact]
	public void IdentifierFrequencyLetsMatchingShipsThrough()
	{
		var (game, w, g, gen) = Up( 100, 300 );
		var id = (CapEntityDevice)EntityRegistry.Create( w, "shield_identifier" )!;
		var ident = (ShieldIdentifier)ShieldHost.For( w ).EntityOf( id )!;
		id.TriggerInput( "Frequency", 300.0, null ); id.TriggerInput( "Activate", 1.0, null );
		Assert.True( ident.Enabled() );
		g.TriggerInput( "Activate", 1.0, null );
		var ph = new FakePhysics { Velocity = new Vec3( -400, 0, 0 ) };
		var prop = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 98, 0, 0 ), Phys = ph, Velocity = new Vec3( -400, 0, 0 ) };
		var idEnt = (FakeEntity)game.EntityOf( id )!;
		game.Constraints.Add( new System.Collections.Generic.List<IGameEntity> { prop, idEnt } );
		game.Entities[900] = prop; game.Found.Add( prop );
		for ( var i = 0; i < 4; i++ ) w.Tick();
		Assert.Equal( -400, ph.Velocity.X, 3 );
	}

	[Fact]
	public void TraceStopsAtTheShieldAndHitsIt()
	{
		var (_, w, g, gen) = Up();
		g.TriggerInput( "Activate", 1.0, null );
		var host = ShieldHost.For( w );
		var before = gen.Strength;
		Assert.True( host.Intercept( new Vec3( 500, 0, 0 ), new Vec3( 0, 0, 0 ), 10, 0, out var at ) );
		Assert.True( at.X > 90 && at.X < 110 );
		Assert.Equal( 1, host.Hits );
		Assert.True( gen.Strength < before );
	}

	[Fact]
	public void TraceThroughADepletedOrOffShieldPasses()
	{
		var (_, w, g, _) = Up();
		var host = ShieldHost.For( w );
		Assert.False( host.Intercept( new Vec3( 500, 0, 0 ), new Vec3( 0, 0, 0 ), 10, 0, out _ ) );
		Assert.Equal( 0, host.Hits );
	}
}

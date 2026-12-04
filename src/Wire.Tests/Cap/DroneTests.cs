using System.Linq;
using Wire.Cap.Weapons;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Cap;

public class RailgunHostTests
{
	[Fact]
	public void FiresBulletsDownTheBarrelAndCountsAmmo()
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var t = (CapEntityDevice)EntityRegistry.Create( w, "stationary_railgun" )!;
		((FakeEntity)game.EntityOf( t )!).Pos = Vec3.Zero;
		var victim = new FakeEntity( 900, "prop_physics" ) { Pos = new Vec3( 100, 0, 0 ) };
		game.Entities[900] = victim; game.Found.Add( victim );
		game.TraceFn = ( kind, d ) => new TraceResult { Hit = true, HitPos = d.EndPos, Entity = victim, HitNonWorld = true };
		t.TriggerInput( "Active", 1.0, null );
		t.TriggerInput( "Fire", 1.0, null );
		for ( var i = 0; i < 20; i++ ) w.Tick();
		var host = RailgunHost.For( w );
		Assert.True( host.Shots >= 3 );
		Assert.Equal( 1000 - host.Shots, host.Of( t )!.Bullets );
		Assert.Contains( victim.Log, l => l.StartsWith( "damage 10" ) );
	}

	[Fact]
	public void InactiveRailgunStaysQuiet()
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var t = (CapEntityDevice)EntityRegistry.Create( w, "stationary_railgun" )!;
		t.TriggerInput( "Fire", 1.0, null );
		for ( var i = 0; i < 10; i++ ) w.Tick();
		Assert.Equal( 0, RailgunHost.For( w ).Shots );
	}

	[Fact]
	public void UseEntersDriverModeAndTheJumpKeyFires()
	{
		var game = new FakeWorld(); var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var t = (CapEntityDevice)EntityRegistry.Create( w, "stationary_railgun" )!;
		((FakeEntity)game.EntityOf( t )!).Pos = Vec3.Zero;
		var pl = new FakePlayer( 1, "p" );
		game.Entities[1] = pl;
		t.Use( pl, null );
		var host = RailgunHost.For( w );
		var rg = host.Of( t )!;
		Assert.True( rg.Active );
		Assert.Same( pl, rg.Driver!.Backing );
		pl.Keys.Add( 2 ); // IN_JUMP
		for ( var i = 0; i < 20; i++ ) w.Tick();
		Assert.True( host.Shots >= 1 );
		Assert.Equal( 1000 - host.Shots, rg.Bullets );
	}
}

using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class LinkedTests
{
	static (WireWorld w, FakeWorld g) Mk() { var g = new FakeWorld(); return (new WireWorld { Game = g }, g); }
	static FakeEntity Prop( int i ) => new( i, "prop_physics" ) { Phys = new FakePhysics() };

	[Fact]
	public void ClutchRebuildsWithNewFriction()
	{
		var (w, g) = Mk();
		var c = new WireClutch( w );
		Assert.Equal( "gmod_wire_clutch", c.ClassName );
		Assert.Equal( "Friction: 0\nUnlinked", c.OverlayText );
		var a = Prop( 60 );
		var b = Prop( 61 );
		Assert.NotNull( c.AddClutch( a, b ) );
		Assert.Equal( "Friction: 0\nLinks: 1", c.OverlayText );
		c.TriggerInput( "Friction", 50.0, null );
		Assert.Equal( 2, g.Made.Count );
		Assert.Equal( 50, g.Made[1].ForceLimit );
		Assert.False( g.Made[0].IsValid );
		Assert.Equal( "Friction: 50\nLinks: 1", c.OverlayText );
		// An input during the delay is held back, then applied.
		c.TriggerInput( "Friction", 70.0, null );
		Assert.Equal( 2, g.Made.Count );
		Dev.Tick( w, 200 );
		Assert.Equal( 3, g.Made.Count );
		Assert.Equal( 70, g.Made[2].ForceLimit );
	}

	[Fact]
	public void ClutchRecreatesKilledSocket()
	{
		var (w, g) = Mk();
		var c = new WireClutch( w );
		c.AddClutch( Prop( 62 ), Prop( 63 ) );
		g.Made[0].Remove();
		Assert.Equal( "Friction: 0\nUnlinked", c.OverlayText );
		Dev.Tick( w, 5 );
		Assert.Equal( 2, g.Made.Count );
		Assert.Equal( "Friction: 0\nLinks: 1", c.OverlayText );
	}

	[Fact]
	public void BuoyancyLinksAndClamps()
	{
		var (w, g) = Mk();
		var bu = new WireBuoyancy( w );
		Assert.Equal( "gmod_wire_buoyancy", bu.ClassName );
		bu.Setup( 50 );
		Assert.Equal( 10, bu.Percent );
		var p = Prop( 64 );
		Assert.True( bu.LinkEnt( p ) );
		Assert.False( bu.LinkEnt( p ) );
		Assert.Equal( "Buoyancy ratio: 10.00\nNumber of entities linked: 1", bu.OverlayText );
		Assert.True( bu.UnlinkEnt( p ) );
		Assert.Equal( "Buoyancy ratio: 10.00\nNumber of entities linked: 0", bu.OverlayText );
	}

	[Fact]
	public void BalloonDeployerDeploysAndRetracts()
	{
		var (w, g) = Mk();
		var bd = new WireBalloonDeployer( w );
		Assert.Equal( "gmod_wire_balloondeployer", bd.ClassName );
		Assert.Equal( "Deployed = no", bd.OverlayText );
		bd.Setup( 100, 5000, false, true, null );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( bd, d, "BalloonType", 2.0 );
		Dev.Set( bd, d, "Deploy", 1.0 );
		Assert.Equal( "Deployed = yes", bd.OverlayText );
		Assert.NotNull( bd.Balloon );
		Assert.Equal( "models/balloons/balloon_dog.mdl", ((FakeEntity)bd.Balloon!).Model );
		Assert.Equal( "Rope", g.Made[0].Kind );
		Assert.Equal( 1024, g.Made[0].ForceLimit );
		Dev.Set( bd, d, "Deploy", 0.0 );
		Assert.Equal( "Deployed = no", bd.OverlayText );
		Assert.Contains( g.Effects, e => e.Name == "balloon_pop" );
	}
}

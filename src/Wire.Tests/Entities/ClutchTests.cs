using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class ClutchTests
{
	static (WireWorld W, FakeWorld F, WireEntDevice D, GmodWireClutch C) Mk()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_clutch", new Dictionary<string, object>() )!;
		GmodWorld.For( w ).Enter();
		return (w, f, d, Assert.IsType<GmodWireClutch>( d.Scripted ));
	}

	static FakeEntity Prop( int i ) => new( i, "prop_physics" ) { Phys = new FakePhysics() };

	[Fact]
	public void ClutchRebuildsWithNewFriction()
	{
		var (w, g, d, c) = Mk();
		var gw = GmodWorld.For( w );
		Assert.Equal( "gmod_wire_clutch", d.ClassName );
		Dev.Tick( w, 20 );
		Assert.Equal( "Friction: 0\nUnlinked", d.OverlayText );
		Assert.NotNull( c.AddClutch( gw.Wrap( Prop( 60 ) ), gw.Wrap( Prop( 61 ) ) ) );
		Dev.Tick( w, 20 );
		Assert.Equal( "Friction: 0\nLinks: 1", d.OverlayText );
		c.TriggerInput( "Friction", 50.0 );
		Assert.Equal( 2, g.Made.Count );
		Assert.Equal( 50, g.Made[1].ForceLimit );
		Assert.False( g.Made[0].IsValid );
		Dev.Tick( w, 20 );
		Assert.Equal( "Friction: 50\nLinks: 1", d.OverlayText );
		// An input during the delay is held back, then applied.
		c.TriggerInput( "Friction", 70.0 );
		Assert.Equal( 2, g.Made.Count );
		Dev.Tick( w, 200 );
		Assert.Equal( 3, g.Made.Count );
		Assert.Equal( 70, g.Made[2].ForceLimit );
	}

	[Fact]
	public void ClutchRecreatesKilledSocket()
	{
		var (w, g, d, c) = Mk();
		var gw = GmodWorld.For( w );
		c.AddClutch( gw.Wrap( Prop( 62 ) ), gw.Wrap( Prop( 63 ) ) );
		g.Made[0].Remove();
		Assert.Empty( c.clutch_ballsockets ); // forgotten at once, rebuilt a frame later
		Dev.Tick( w, 5 );
		Assert.Equal( 2, g.Made.Count );
		Dev.Tick( w, 20 );
		Assert.Equal( "Friction: 0\nLinks: 1", d.OverlayText );
	}

	[Fact]
	public void MassIsRestoredAfterFrictionUpdate()
	{
		var (w, g, d, c) = Mk();
		var gw = GmodWorld.For( w );
		var a = Prop( 64 );
		c.AddClutch( gw.Wrap( a ), gw.Wrap( Prop( 65 ) ) );
		c.TriggerInput( "Friction", 9.0 );
		Assert.Equal( 10, ((FakePhysics)a.Phys!).Mass );
	}
}

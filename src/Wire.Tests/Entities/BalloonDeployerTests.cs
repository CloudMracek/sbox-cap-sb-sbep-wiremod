using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class BalloonDeployerTests
{
	static (WireWorld W, FakeWorld F, WireEntDevice D, GmodWireBalloondeployer B) Mk( bool weld )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_balloondeployer", new Dictionary<string, object> { ["Force"] = 100.0, ["Length"] = 5000.0, ["Weld"] = weld, ["Popable"] = true } )!;
		GmodWorld.For( w ).Enter();
		return (w, f, d, Assert.IsType<GmodWireBalloondeployer>( d.Scripted ));
	}

	[Fact]
	public void DeploysOnARopeAndRetracts()
	{
		var (w, g, d, b) = Mk( false );
		Dev.Tick( w, 20 );
		Assert.Equal( "gmod_wire_balloondeployer", d.ClassName );
		Assert.Equal( "Deployed = no", d.OverlayText );
		var src = new Dictionary<string, Dev.Src>();
		Dev.Set( d, src, "BalloonType", 2.0 );
		Dev.Set( d, src, "Deploy", 1.0 );
		Dev.Tick( w, 20 );
		Assert.Equal( "Deployed = yes", d.OverlayText );
		Assert.NotNull( b.Balloon );
		Assert.Equal( "models/balloons/balloon_dog.mdl", ((FakeEntity)b.Balloon!.Backing!).Model );
		Assert.Equal( "Rope", g.Made[0].Kind );
		Assert.Equal( 1024, g.Made[0].ForceLimit ); // math.Clamp(Length, 0, 1024) as addlength
		Dev.Set( d, src, "Deploy", 0.0 );
		Dev.Tick( w, 20 );
		Assert.Equal( "Deployed = no", d.OverlayText );
		Assert.Contains( g.Effects, e => e.Name == "balloon_pop" );
		Assert.False( b.Balloon.IsValid() );
	}

	[Fact]
	public void WeldedBalloonUsesAWeld()
	{
		var (w, g, d, b) = Mk( true );
		Dev.Set( d, new Dictionary<string, Dev.Src>(), "Deploy", 1.0 );
		Assert.Equal( "Weld", g.Made[0].Kind );
	}

	[Fact]
	public void RemovingTheDeployerRemovesTheBalloon()
	{
		var (w, g, d, b) = Mk( false );
		Dev.Set( d, new Dictionary<string, Dev.Src>(), "Deploy", 1.0 );
		var balloon = b.Balloon!;
		b.Remove();
		Assert.False( balloon.IsValid() );
	}
}

using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class BuoyancyTests
{
	static (WireWorld W, FakeWorld F, WireEntDevice D, GmodWireBuoyancy B) Mk( double percent )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_buoyancy", new Dictionary<string, object> { ["Percent"] = percent } )!;
		return (w, f, d, Assert.IsType<GmodWireBuoyancy>( d.Scripted ));
	}

	static FakeEntity Prop( int i ) => new( i, "prop_physics" ) { Phys = new FakePhysics() };

	[Fact]
	public void SetupClampsAndLinkSetsRatio()
	{
		var (w, f, d, b) = Mk( 50 );
		GmodWorld.For( w ).Enter();
		Assert.Equal( "gmod_wire_buoyancy", d.ClassName );
		Assert.Equal( 10, b.Percent );
		var p = Prop( 64 );
		var e = GmodWorld.For( w ).Wrap( p );
		Assert.True( b.LinkEnt( e ) );
		Assert.False( b.LinkEnt( e ) );
		Assert.Equal( 10, ((FakePhysics)p.Phys!).Buoyancy );
		Assert.Same( b, e["WireBuoyancyController"] );
		Dev.Tick( w, 20 );
		Assert.Equal( "Buoyancy ratio: 10.00\nNumber of entities linked: 1", d.OverlayText );
		Assert.True( b.UnlinkEnt( e ) );
		Dev.Tick( w, 20 );
		Assert.Equal( "Buoyancy ratio: 10.00\nNumber of entities linked: 0", d.OverlayText );
	}

	[Fact]
	public void PercentInputReappliesToLinked()
	{
		var (w, f, d, b) = Mk( 1 );
		GmodWorld.For( w ).Enter();
		var p = Prop( 65 );
		b.LinkEnt( GmodWorld.For( w ).Wrap( p ) );
		Dev.Set( d, new Dictionary<string, Dev.Src>(), "Percent", -3.0 );
		Assert.Equal( -3, ((FakePhysics)p.Phys!).Buoyancy );
	}

	[Fact]
	public void RemovingLinkedEntityUnlinks()
	{
		var (w, f, d, b) = Mk( 1 );
		GmodWorld.For( w ).Enter();
		var e = GmodWorld.For( w ).Wrap( Prop( 66 ) );
		b.LinkEnt( e );
		e.Remove();
		Assert.Empty( b.Marks );
	}
}

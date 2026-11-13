using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class ToolTests
{
	static (WireWorld w, FakeWorld g) Mk() { var g = new FakeWorld(); return (new WireWorld { Game = g }, g); }
	static TraceResult Hit( IGameEntity e ) => new() { Entity = e, Hit = true, Fraction = 0.5 };
	static FakeEntity Prop( int i ) => new( i, "prop_physics" ) { Phys = new FakePhysics() };

	[Fact]
	public void ForcerPushesTarget()
	{
		var (w, g) = Mk();
		var f = new WireForcer( w ) { PlayerOverride = new FakePlayer( 1, "P" ) };
		Assert.Equal( "gmod_wire_forcer", f.ClassName );
		f.Setup( 2, 50, true, false );
		var target = Prop( 20 );
		g.NextTrace = Hit( target );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( f, d, "Force", 10.0 );
		Assert.Equal( "Center Force = 20\nOffset Force = 0\nVelocity = 0\nLength = 50", f.OverlayText );
		Dev.Tick( w, 20 );
		Assert.NotEmpty( target.Phys!.CenterForces );
		Assert.Equal( new Vec3( 0, 0, 20 ), target.Phys.CenterForces[0] );
	}

	[Fact]
	public void GrabberWeldsAndReleases()
	{
		var (w, g) = Mk();
		var gr = new WireGrabber( w ) { PlayerOverride = new FakePlayer( 1, "P" ) };
		Assert.Equal( "gmod_wire_grabber", gr.ClassName );
		var target = Prop( 21 );
		g.NextTrace = Hit( target );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( gr, d, "Grab", 1.0 );
		Assert.NotNull( gr.Weld );
		Assert.Equal( 1.0, Dev.Out( gr, "Holding" ) );
		Assert.False( target.Phys!.GravityEnabled );
		Dev.Set( gr, d, "Grab", 0.0 );
		Assert.Null( gr.Weld );
		Assert.False( target.Phys.GravityEnabled ); // upstream reads IsGravityEnabled after disabling it, so it is never restored
		Assert.Equal( 0.0, Dev.Out( gr, "Holding" ) );
	}

	[Fact]
	public void NailerMakesConstraints()
	{
		var (w, g) = Mk();
		var n = new WireNailer( w ) { PlayerOverride = new FakePlayer( 1, "P" ) };
		Assert.Equal( "gmod_wire_nailer", n.ClassName );
		n.Setup( 99999, 100, false );
		Assert.Equal( "Range: 100\nForce limit: 10000", n.OverlayText );
		g.NextTrace = Hit( Prop( 30 ) );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( n, d, "Weld", 1.0 );
		Dev.Set( n, d, "Ballsocket", 1.0 );
		Assert.Equal( new[] { "Weld", "Ballsocket" }, g.Made.ConvertAll( c => c.Kind ) );
	}

	[Fact]
	public void ColorerPaintsAndReads()
	{
		var (w, g) = Mk();
		var c = new WireColorer( w ) { PlayerOverride = new FakePlayer( 1, "P" ) };
		Assert.Equal( "gmod_wire_colorer", c.ClassName );
		var target = Prop( 40 );
		g.NextTrace = Hit( target );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( c, d, "R", 300.0 );
		Dev.Set( c, d, "G", 10.0 );
		Dev.Set( c, d, "Fire", 1.0 );
		Assert.Equal( 255, target.Color.R );
		Assert.Equal( 10, target.Color.G );
		c.Setup( true, null );
		target.Color = new WireColor( 1, 2, 3, 4 );
		Dev.Tick( w, 20 );
		Assert.Equal( 3.0, Dev.Out( c, "B" ) );
	}

	[Fact]
	public void PainterAndMaterializer()
	{
		var (w, g) = Mk();
		var p = new WirePainter( w );
		Assert.Equal( "gmod_wire_painter", p.ClassName );
		p.Setup( "Blood", 100 );
		Assert.Equal( "Decal: Blood", p.OverlayText );
		var d = new Dictionary<string, Dev.Src>();
		Dev.Set( p, d, "Paint", 1.0 );
		Assert.Equal( new[] { "Blood" }, g.Decals );

		var m = new WireMaterializer( w ) { PlayerOverride = new FakePlayer( 1, "P" ) };
		Assert.Equal( "gmod_wire_materializer", m.ClassName );
		m.Setup( "models/debug/debugwhite", 100 );
		Assert.Equal( "Material: models/debug/debugwhite", m.OverlayText );
		var target = Prop( 50 );
		g.NextTrace = Hit( target );
		var d2 = new Dictionary<string, Dev.Src>();
		Dev.Set( m, d2, "Paint", 1.0 );
		Assert.Equal( "models/debug/debugwhite", target.Material );
	}
}

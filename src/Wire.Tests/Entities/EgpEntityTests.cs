using System.Collections.Generic;
using Wire.Egp;
using Wire.Tests.E2;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class EgpEntityTests
{
	static (GameScene Sc, T Ent) Mk<T>( System.Func<WireWorld, T> make ) where T : WireDevice
	{
		var sc = new GameScene();
		return (sc, make( sc.Wire ));
	}

	[Fact]
	public void ScreenExposesItsWirelinkAndUser()
	{
		var (sc, s) = Mk( w => new WireEgp( w ) );
		Assert.Equal( "gmod_wire_egp", s.ClassName );
		Assert.Same( s, s.Outputs!["wirelink"].Value );
		s.Use( sc.Bob, null );
		Assert.NotEqual( WireEntityRef.Null, s.Outputs["User"].Value );
		s.Think();
		Assert.Equal( WireEntityRef.Null, s.Outputs["User"].Value );
	}

	[Fact]
	public void EmitterClampsScaleAndPosition()
	{
		var (_, e) = Mk( w => new WireEgpEmitter( w ) );
		Assert.Equal( "gmod_wire_egp_emitter", e.ClassName );
		Assert.True( e.IsEmitter );
		e.TriggerInput( "Scale", 100.0, null );
		Assert.Equal( 0.5, e.DrawScale );
		e.TriggerInput( "Scale", 0.0, null );
		Assert.Equal( 0.01, e.DrawScale );
		e.TriggerInput( "Position", new Vec3( 500, -500, 3 ), null );
		Assert.Equal( new Vec3( 150, -150, 3 ), e.DrawOffsetPos );
		Assert.Same( e, e.Outputs!["wirelink"].Value );
	}

	[Fact]
	public void HudTogglesTheUsersThatUsedIt()
	{
		var (sc, h) = Mk( w => new WireEgpHud( w ) );
		Assert.Equal( "gmod_wire_egp_hud", h.ClassName );
		Assert.True( h.IsHud );
		h.Use( sc.Bob, null );
		Assert.Contains( sc.Bob, h.Users );
		h.Use( sc.Bob, null );
		Assert.Empty( h.Users );
		h.TriggerInput( "0 to 512", 1.0, null );
		Assert.True( h.Resolution512 );
	}

	[Fact]
	public void TheRegistryBuildsAllThree()
	{
		var sc = new GameScene();
		foreach ( var n in new[] { "gmod_wire_egp", "gmod_wire_egp_emitter", "gmod_wire_egp_hud" } )
			Assert.NotNull( EntityRegistry.Create( sc.Wire, n ) );
	}
}

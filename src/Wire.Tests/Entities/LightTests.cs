using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class LightTests
{
	[Fact]
	public void LampInputsAndOverlay()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var l = new WireLamp( w );
		Assert.Equal( "gmod_wire_lamp", l.ClassName );
		l.Setup( 10, 20, 30, "", 90, 1024, 8, false );
		var d = new System.Collections.Generic.Dictionary<string, Dev.Src>();
		Dev.Set( l, d, "Red", 300.0 );
		Dev.Set( l, d, "On", 1.0 );
		Dev.Set( l, d, "FOV", 45.7 );
		Dev.Set( l, d, "Texture", "" );
		Assert.True( l.On );
		Assert.Equal( 45, l.FOV );
		Assert.Equal( "effects/flashlight001", l.Texture );
		Assert.Equal( "Red: 255 Green: 20 Blue: 30\nFOV: 45 Distance: 1024 Brightness: 8", l.OverlayText );
	}

	[Fact]
	public void LightSetupAdjustsInputsAndClamps()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var l = new WireLight( w );
		Assert.Equal( "gmod_wire_light", l.ClassName );
		l.ApplySettings( new System.Collections.Generic.Dictionary<string, object> { ["glow"] = true, ["radiant"] = true, ["directional"] = true, ["brightness"] = 50.0, ["R"] = 100.0, ["G"] = 0.0, ["B"] = 0.0 } );
		Assert.Equal( 10, l.Brightness );
		Assert.True( l.Inputs!.ContainsKey( "GlowSize" ) );
		Assert.True( l.DirectionalActive );
		Assert.Equal( "1000 0 0 255", l.DirectionalColor );
		var s = Dev.Drive( l, "On" );
		Dev.Set( s, 0.0 );
		Assert.False( l.DirectionalActive );
		Assert.False( l.RadiantOn );
		Assert.Equal( 100, l.NetR );
	}
}

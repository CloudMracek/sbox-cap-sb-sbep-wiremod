using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class LightTests
{
	static (WireEntDevice D, T E) Make<T>( WireWorld w, string cls, Dictionary<string, object> s )
	{
		var d = (WireEntDevice)EntityRegistry.Create( w, cls, s, null )!;
		return (d, Assert.IsType<T>( d.Scripted ));
	}

	static Dictionary<string, object> Lamp( bool on ) => new()
	{
		["r"] = 10.0, ["g"] = 20.0, ["b"] = 30.0, ["Texture"] = "effects/flashlight001", ["FOV"] = 90.0, ["Dist"] = 1024.0, ["Brightness"] = 8.0, ["on"] = on,
	};

	[Fact]
	public void LampInputsAndOverlay()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var (d, l) = Make<GmodWireLamp>( w, "gmod_wire_lamp", Lamp( false ) );
		Assert.Equal( "gmod_wire_lamp", d.ClassName );
		Assert.Equal( "Lamp", d.WireDebugName );
		Assert.Equal( new[] { "Red", "Green", "Blue", "RGB", "FOV", "Distance", "Brightness", "On", "Texture" }, d.Inputs!.Values.OrderBy( i => i.Num ).Select( i => i.Name ).ToArray() );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( d, s, "Red", 100.0 );
		Dev.Set( d, s, "On", 1.0 );
		Dev.Set( d, s, "FOV", 45.7 );
		Dev.Set( d, s, "Texture", "" );
		Assert.True( l.GetOn() );
		Assert.Equal( 45.0, l.GetFOV() ); // an Int network var keeps the integer part
		Assert.Equal( "effects/flashlight001", l.GetTexture() );
		Dev.Tick( w, 10 ); // PrepareOverlayData runs on the host's overlay tick
		Assert.Equal( "Red: 100 Green: 20 Blue: 30\nFOV: 45 Distance: 1024 Brightness: 8", d.OverlayText );
	}

	[Fact]
	public void LampSetupClampsTheColourAndDefaults()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var (_, l) = Make<GmodWireLamp>( w, "gmod_wire_lamp", new Dictionary<string, object> { ["r"] = 300.0, ["g"] = -5.0 } );
		var c = l.GetColor();
		Assert.Equal( (255.0, 0.0, 255.0), (c.R, c.G, c.B) ); // math.Clamp(r or 255, 0, 255)
		Assert.False( l.GetOn() );
		Assert.Equal( (90.0, 1024.0, 8.0), (l.GetFOV(), l.GetDistance(), l.GetBrightness()) );
		Assert.Equal( "effects/flashlight001", l.GetTexture() );
	}

	[Fact]
	public void LampRgbInputZeroesTheColour()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var (d, l) = Make<GmodWireLamp>( w, "gmod_wire_lamp", Lamp( true ) );
		Dev.Set( d, new Dictionary<string, Dev.Src>(), "RGB", new Vec3( 1, 2, 3 ) );
		var c = l.GetColor();
		Assert.Equal( (0.0, 0.0, 0.0), (c.R, c.G, c.B) ); // value.r of a Vector is nil
	}

	[Fact]
	public void LampFlashlightFollowsTheNetworkVars()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var (d, l) = Make<GmodWireLamp>( w, "gmod_wire_lamp", Lamp( true ) );
		Dev.Tick( w, 1 );
		var f = Assert.Single( l.World.ProjectedTextures );
		Assert.Same( f, l.Flashlight );
		Assert.Equal( (12.0, 1024.0, 90.0, 8.0, "effects/flashlight001"), (f.NearZ, f.FarZ, f.FOV, f.Brightness, f.Texture) );
		Assert.Equal( 1, f.Updates );
		Assert.Equal( (10.0, 20.0, 30.0), (f.Color.R, f.Color.G, f.Color.B) );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( d, s, "FOV", 500.0 ); // NetworkVarNotify: clamped to 170 outside single player
		Assert.Equal( 170.0, f.FOV );
		Dev.Set( d, s, "Distance", 10.0 );
		Assert.Equal( 64.0, f.FarZ );
		Dev.Set( d, s, "On", 0.0 );
		Dev.Tick( w, 10 );
		Assert.Empty( l.World.ProjectedTextures ); // Think calls OnRemove while the lamp is off
		Assert.True( f.Removed );
		Assert.Null( l.Flashlight );
	}

	[Fact]
	public void LampDrawsTheTwoSpritesTowardsTheEye()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var (_, l) = Make<GmodWireLamp>( w, "gmod_wire_lamp", Lamp( true ) );
		var gw = l.World;
		var eye = gw.Create( "info_target" );
		eye.SetPos( l.LocalToWorld( new Vec3( 105, 0, 0 ) ) ); // 100 in front of the light (vector_offset 5, 0, 0)
		gw.LocalPlayerProvider = () => eye;
		gw.RenderCalls.Clear();
		gw.Enter();
		l.Draw(); // Draw, then DrawTranslucent (WantsTranslucency)
		var sprites = gw.RenderCalls.Where( c => c.Name == "DrawSprite" ).ToList();
		Assert.Equal( 2, sprites.Count );
		Assert.Equal( "sprites/light_ignorez", sprites[0].Material!.Name );
		Assert.Equal( (200.0, 100.0, 10.0), (System.Math.Round( sprites[0].W, 6 ), System.Math.Round( sprites[0].Color.A, 6 ), sprites[0].Color.R) ); // distance * visdot * 2, alpha clamped to 100
		Assert.Equal( (80.0, 255.0), (System.Math.Round( sprites[1].W, 6 ), sprites[1].Color.R) );

		eye.SetPos( l.LocalToWorld( new Vec3( -100, 0, 0 ) ) ); // behind the lamp: viewdot < 0
		gw.RenderCalls.Clear();
		l.Draw();
		Assert.DoesNotContain( gw.RenderCalls, c => c.Name == "DrawSprite" );
	}

	static Dictionary<string, object> Light() => new()
	{
		["glow"] = true, ["radiant"] = true, ["directional"] = true, ["brightness"] = 50.0, ["R"] = 100.0, ["G"] = 0.0, ["B"] = 0.0,
	};

	[Fact]
	public void LightSetupAdjustsInputsAndClamps()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var (d, l) = Make<GmodWireLight>( w, "gmod_wire_light", Light() );
		Assert.Equal( "gmod_wire_light", d.ClassName );
		Assert.Equal( 10.0, l.brightness );
		Assert.Equal( 10.0, l.GetBrightness() );
		Assert.Equal( new[] { "On", "Red", "Green", "Blue", "GlowBrightness", "GlowSize", "RGB", "SpriteSize" }, d.Inputs!.Values.OrderBy( i => i.Num ).Select( i => i.Name ).ToArray() );
		Assert.True( l.GetOn() ); // startOn == nil
		Assert.Equal( "env_projectedtexture", l.DirectionalComponent!.GetClass() );
		Assert.Equal( "1000 0 0 255", l.DirectionalComponent.KeyValues["lightcolor"] );
		Assert.Equal( "100 0 0 255", l.RadiantComponent!.KeyValues["_light"] );
		Assert.Equal( 100.0, l.GetR() );
		var s = Dev.Drive( d, "On" );
		Dev.Set( s, 0.0 );
		Assert.Null( l.DirectionalComponent );
		Assert.NotNull( l.RadiantComponent ); // TurnOff, not removed
	}

	[Fact]
	public void LightRgbAndGlowDriveTheNetworkVarsAndTheDynamicLight()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var (d, l) = Make<GmodWireLight>( w, "gmod_wire_light", new Dictionary<string, object> { ["glow"] = true, ["size"] = 300.0 } );
		var s = new Dictionary<string, Dev.Src>();
		Dev.Set( d, s, "RGB", new Vec3( 300, 12.9, -1 ) );
		Assert.Equal( (255.0, 12.0, 0.0), (l.GetR(), l.GetG(), l.GetB()) );
		Dev.Set( d, s, "GlowSize", 2000.0 );
		Assert.Equal( 1024.0, l.GetSize() );
		l.World.DynamicLights.Clear();
		Dev.Tick( w, 10 );
		var dl = l.World.DynamicLights.Last();
		Assert.Equal( (255.0, 12.0, 0.0, 1024.0, 5120.0), (dl.R, dl.G, dl.B, dl.Size, dl.Decay) );
	}
	[Fact]
	public void LightDrawsItsSpriteInItsColour()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var (_, l) = Make<GmodWireLight>( w, "gmod_wire_light", new Dictionary<string, object> { ["R"] = 40.0, ["G"] = 50.0, ["B"] = 60.0, ["spritesize"] = 100.0 } );
		var gw = l.World;
		var eye = gw.Create( "info_target" );
		eye.SetPos( l.LocalToWorld( new Vec3( 200, 0, 0 ) ) );
		gw.LocalPlayerProvider = () => eye;
		gw.RenderCalls.Clear();
		gw.Enter();
		l.Draw();
		var sprite = Assert.Single( gw.RenderCalls, c => c.Name == "DrawSprite" );
		Assert.Equal( (100.0, 40.0, 50.0, 60.0), (sprite.W, sprite.Color.R, sprite.Color.G, sprite.Color.B) );
		Assert.Equal( l.LocalToWorld( l.OBBCenter() ), sprite.A );
	}
}

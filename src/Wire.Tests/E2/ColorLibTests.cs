using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/color.lua run as E2 code against fake entities; expectations derived by hand from the Lua
/// (WireLib.SetColor's clamping and render mode switch, E2Lib.isOwner, Source's HSVtoRGB / RGBtoHSV in floats).
/// The chip is owned by Bob (P) on a 24-player server: E is Bob's prop (colour 10,20,30,200, render mode
/// TRANSALPHA), O is Eve's prop, X is Eve, N is NULL.
/// </summary>
public class ColorLibTests
{
	sealed class Scene
	{
		public readonly FakeWorld World = new();
		public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" );
		public readonly FakeEntity Prop = new( 10, "prop_physics" ), Other = new( 11, "prop_physics" );
		public E2Chip Chip = null!;

		public Scene()
		{
			Prop.Owner = Bob;
			Prop.Color = new WireColor( 10, 20, 30, 200 );
			Prop.RenderMode = 4;
			Other.Owner = Eve;
			Bob.WeaponColor = new Vec3( 0.2, 1.8, 2.1 );
		}

		/// <summary>Runs the code once every input is set (on the trigger of Q), reading Out.</summary>
		public (string Out, string? Error) Run( string code, bool strict = false )
		{
			Chip = new E2Chip( new WireWorld { Game = World } ) { Owner = Bob };
			Chip.Setup( (strict ? "@strict\n" : "") + "@inputs E:entity P:entity O:entity X:entity N:entity Q\n@outputs Out:string\n"
				+ "if (inputClkName() == \"Q\") {\n" + code + "\n}" );
			Assert.False( Chip.HasError, Chip.LastError );
			WireLib.TriggerInput( Chip, "E", new WireEntityRef( Prop ) );
			WireLib.TriggerInput( Chip, "P", new WireEntityRef( Bob ) );
			WireLib.TriggerInput( Chip, "O", new WireEntityRef( Other ) );
			WireLib.TriggerInput( Chip, "X", new WireEntityRef( Eve ) );
			WireLib.TriggerInput( Chip, "Q", 1.0 );
			return ((string)Chip.GetVar( "Out" )!, Chip.HasError ? Chip.LastError : null);
		}
	}

	static string Out( string prelude, string expr )
	{
		var (o, err) = new Scene().Run( prelude + "\nOut = " + expr );
		Assert.Null( err );
		return o;
	}

	public static readonly TheoryData<string, string, string, string> Cases = new()
	{
		{ "vector entity:getColor()", "", "toString(E:getColor())", "vec(10,20,30)" },
		{ "vector entity:getColor()", "", "toString(N:getColor())", "vec(0,0,0)" },
		{ "vector4 entity:getColor4()", "", "toString(E:getColor4())", "[10,20,30,200]" },
		{ "vector4 entity:getColor4()", "", "toString(N:getColor4())", "[0,0,0,0]" },
		{ "number entity:getAlpha()", "", "toString(E:getAlpha())", "200" },
		{ "number entity:getAlpha()", "", "toString(N:getAlpha())", "0" },

		// alpha 200 keeps TRANSALPHA; RGBClamp then WireLib.SetColor's clamp
		{ "void entity:setColor(r,g,b)", "E:setColor(300, -5, 7.5)", "toString(E:getColor4()) + \" \" + E:getRenderMode()", "[255,0,7.5,200] 4" },
		{ "void entity:setColor(r,g,b)", "O:setColor(1, 2, 3)", "toString(O:getColor4())", "[255,255,255,255]" },
		{ "void entity:setColor(r,g,b)", "N:setColor(1, 2, 3)", "\"ok\"", "ok" },
		// alpha 255 switches TRANSALPHA back to NORMAL
		{ "void entity:setColor(r,g,b,a)", "E:setColor(1, 2, 3, 255)", "toString(E:getColor4()) + \" \" + E:getRenderMode()", "[1,2,3,255] 0" },
		// a player keeps its own alpha
		{ "void entity:setColor(r,g,b,a)", "P:setColor(1, 2, 3, 4)", "toString(P:getColor4()) + \" \" + P:getRenderMode()", "[1,2,3,255] 0" },
		{ "void entity:setColor(r,g,b,a)", "X:setColor(1, 2, 3, 4)", "toString(X:getColor4())", "[255,255,255,255]" },
		{ "void entity:setColor(vector c)", "E:setColor(vec(-1, 256, 9))", "toString(E:getColor4())", "[0,255,9,200]" },
		// Color() caps a at 255
		{ "void entity:setColor(vector c, a)", "E:setColor(vec(1, 2, 3), 500)", "toString(E:getColor4()) + \" \" + E:getRenderMode()", "[1,2,3,255] 0" },
		{ "void entity:setColor(vector4 c)", "E:setColor(vec4(1, 2, 3, 4))", "toString(E:getColor4()) + \" \" + E:getRenderMode()", "[1,2,3,4] 4" },
		{ "void entity:setAlpha(a)", "E:setAlpha(-3)", "toString(E:getColor4())", "[10,20,30,0]" },
		{ "void entity:setAlpha(a)", "P:setAlpha(5)", "toString(P:getColor4())", "[255,255,255,255]" },

		{ "void entity:setRenderMode(mode)", "E:setRenderMode(7.9)", "toString(E:getRenderMode())", "7" },
		{ "void entity:setRenderMode(mode)", "P:setRenderMode(3)", "toString(P:getRenderMode())", "0" },
		{ "void entity:setRenderMode(mode)", "O:setRenderMode(3)", "toString(O:getRenderMode())", "0" },
		// a mode outside NORMAL/TRANSALPHA is left alone by setColor
		{ "void entity:setRenderMode(mode)", "E:setRenderMode(_RENDERMODE_GLOW)\nE:setAlpha(255)", "toString(E:getRenderMode())", "3" },
		{ "number entity:getRenderMode()", "", "toString(E:getRenderMode())", "4" },
		{ "number entity:getRenderMode()", "", "toString(N:getRenderMode())", "-1" },

		{ "void entity:setRenderFX(number fx)", "E:setRenderFX(24.5)", "toString(E:getRenderFX())", "24" },
		{ "void entity:setRenderFX(number fx)", "E:setRenderFX(16)", "toString(E:getRenderFX())", "16" },
		{ "void entity:setRenderFX(number fx)", "E:setRenderFX(17)", "toString(E:getRenderFX())", "0" },
		{ "void entity:setRenderFX(number fx)", "E:setRenderFX(-0.5)", "toString(E:getRenderFX())", "0" },
		{ "void entity:setRenderFX(number fx)", "P:setRenderFX(1)", "toString(P:getRenderFX())", "0" },
		{ "number entity:getRenderFX()", "", "toString(N:getRenderFX())", "-1" },

		// Round(c * 255) then RGBClamp
		{ "vector entity:getPlayerColor()", "", "toString(P:getPlayerColor())", "vec(61,87,105)" },
		{ "vector entity:getPlayerColor()", "", "toString(E:getPlayerColor())", "vec(0,0,0)" },
		{ "vector entity:getWeaponColor()", "", "toString(P:getWeaponColor())", "vec(51,255,255)" },
		{ "vector entity:getWeaponColor()", "", "toString(N:getWeaponColor())", "vec(0,0,0)" },
		{ "void entity:setWeaponColor(vector c)", "P:setWeaponColor(vec(-5, 51, 300))", "toString(P:getWeaponColor())", "vec(0,51,255)" },
		{ "void entity:setWeaponColor(vector c)", "X:setWeaponColor(vec(0, 0, 0))", "toString(X:getWeaponColor())", "vec(77,255,255)" },
		{ "void entity:setPlayerColor(vector c)", "P:setPlayerColor(vec(255, 0, 127.5))", "toString(P:getPlayerColor())", "vec(255,0,128)" },
		{ "void entity:setPlayerColor(vector c)", "X:setPlayerColor(vec(0, 0, 0))", "toString(X:getPlayerColor())", "vec(61,87,105)" },

		{ "vector hsv2rgb(vector hsv)", "", "toString(hsv2rgb(vec(0, 1, 1)))", "vec(255,0,0)" },
		// i = 3, f = 0: (p, q, v) = (0.25, 0.5, 0.5), truncated into bytes
		{ "vector hsv2rgb(vector hsv)", "", "toString(hsv2rgb(vec(180, 0.5, 0.5)))", "vec(63,127,127)" },
		// -30 % 360 = 330: i = 5, f = 0.5: (v, p, q) = (1, 0, 0.5)
		{ "vector hsv2rgb(h, s, v)", "", "toString(hsv2rgb(-30, 1, 1))", "vec(255,0,127)" },
		{ "vector hsv2rgb(h, s, v)", "", "toString(hsv2rgb(720, 0, 0.5))", "vec(127,127,127)" },
		{ "vector rgb2hsv(vector rgb)", "", "toString(rgb2hsv(vec(300, 0, 0)))", "vec(0,1,1)" },
		// 60 * (4 + (0 - 128/255)) in floats
		{ "vector rgb2hsv(r, g, b)", "", "toString(rgb2hsv(0, 128, 255))", "vec(209.882,1,1)" },
		// greys have hue -1
		{ "vector rgb2hsv(r, g, b)", "", "toString(rgb2hsv(100, 100, 100))", "vec(-1,0,0.392157)" },

		{ "vector hsl2rgb(vector hsl)", "", "toString(hsl2rgb(vec(90, 1, 0.25)))", "vec(63,127,0)" },
		{ "vector hsl2rgb(h, s, l)", "", "toString(hsl2rgb(0, 0, 0.5))", "vec(127,127,127)" },
		{ "vector hsl2rgb(h, s, l)", "", "toString(hsl2rgb(0, 0, 2))", "vec(255,255,255)" },
		{ "vector rgb2hsl(vector rgb)", "", "toString(rgb2hsl(vec(255, 0, 0)))", "vec(0,1,0.5)" },
		{ "vector rgb2hsl(r, g, b)", "", "toString(rgb2hsl(300, 128, -5))", "vec(30,1,0.5)" },

		{ "number rgb2digi(vector rgb, mode)", "", "toString(rgb2digi(vec(255, 128, 0), 0))", "940000" },
		{ "number rgb2digi(vector rgb, mode)", "", "toString(rgb2digi(vec(255, 128, 0), 2))", "16744448" },
		{ "number rgb2digi(vector rgb, mode)", "", "toString(rgb2digi(vec(255, 128, 0), 3))", "255128000" },
		{ "number rgb2digi(vector rgb, mode)", "", "toString(rgb2digi(vec(255, 128, 0), 1))", "0" },
		{ "number rgb2digi(r, g, b, mode)", "", "toString(rgb2digi(10.7, 20.2, 30.9, 2))", "660510" },
		{ "number rgb2digi(r, g, b, mode)", "", "toString(rgb2digi(300, 0, 0, 0))", "900000" },
		{ "number rgb2digi(r, g, b, mode)", "", "toString(rgb2digi(1, 2, 3, -0))", "0" },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Functions( string signature, string prelude, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Out( prelude, expr ) );
	}

	[Theory]
	[InlineData( "N:getColor()", "Invalid entity!" )]
	[InlineData( "N:setColor(1, 2, 3)", "Invalid entity!" )]
	[InlineData( "O:setColor(1, 2, 3)", "You do not own this entity!" )]
	[InlineData( "O:setColor(vec4(1, 2, 3, 4))", "You do not own this entity!" )]
	[InlineData( "P:setAlpha(1)", "You cannot set the alpha of a player!" )]
	[InlineData( "P:setRenderMode(1)", "You cannot set the render mode of a player!" )]
	[InlineData( "P:setRenderFX(1)", "You cannot set the RenderFX of a player!" )]
	[InlineData( "E:setRenderFX(17)", "Cannot use that RenderFX!" )]
	[InlineData( "E:getPlayerColor()", "Expected player but got an entity" )]
	[InlineData( "E:getWeaponColor()", "Expected player but got an entity" )]
	[InlineData( "X:setWeaponColor(vec())", "You cannot set other player's weapon colors!" )]
	[InlineData( "E:setWeaponColor(vec())", "You cannot set the weapon color of non-players!" )]
	[InlineData( "X:setPlayerColor(vec())", "You cannot set other player's colors!" )]
	[InlineData( "E:setPlayerColor(vec())", "You cannot set the player color of non-players!" )]
	[InlineData( "rgb2digi(1, 2, 3, 1)", "Mode 1 does not exist!" )]
	[InlineData( "rgb2digi(vec(), 2.5)", "Mode 2.5 does not exist!" )]
	public void StrictErrors( string code, string message )
	{
		var (_, err) = new Scene().Run( code, strict: true );
		Assert.NotNull( err );
		Assert.Contains( message, err );
	}

	[Fact]
	public void SinglePlayerOwnsEverything()
	{
		// game.SinglePlayer(): isOwner is always true
		var (o, err) = new Scene().Run( "O:setColor(1, 2, 3)\nOut = toString(O:getColor())" );
		Assert.Null( err );
		Assert.Equal( "vec(255,255,255)", o );
		var chip = new E2Chip( new WireWorld() );
		var prop = new FakeEntity( 5, "prop_physics" ) { Owner = new FakePlayer( 2, "Eve" ) };
		chip.Setup( "@inputs E:entity\n@outputs Out:string\nif (inputClkName() == \"E\") { E:setColor(1, 2, 3)\nOut = toString(E:getColor()) }" );
		WireLib.TriggerInput( chip, "E", new WireEntityRef( prop ) );
		Assert.Equal( "vec(1,2,3)", chip.GetVar( "Out" ) );
	}

	[Fact]
	public void TheChipItselfIsOwned()
	{
		var w = new FakeWorld();
		var chip = new E2Chip( new WireWorld { Game = w } ) { Owner = new FakePlayer( 1, "Bob" ) };
		chip.Setup( "@inputs E:entity\n@outputs Out:string\nif (inputClkName() == \"E\") { E:setColor(1, 2, 3)\nOut = toString(E:getColor()) }" );
		WireLib.TriggerInput( chip, "E", new WireEntityRef( chip ) );
		Assert.Equal( "vec(1,2,3)", chip.GetVar( "Out" ) );
	}

	[Fact]
	public void Constants()
	{
		Assert.Equal( "10 24 16 8", Out( "", "_RENDERMODE_NONE + \" \" + _RENDERFX_PULSE_FAST_WIDER + \" \" + _RENDERFX_HOLOGRAM + \" \" + _RENDERMODE_TRANSALPHADD" ) );
	}
}

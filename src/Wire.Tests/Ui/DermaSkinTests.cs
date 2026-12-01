using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>derma/derma_gwen.lua and skins/default.lua: the GWEN pieces, the colours read from the skin texture and the Paint* state choice.</summary>
public class DermaSkinTests
{
	/// <summary>A 512x512 skin texture whose pixel (x, y) is (x / 2, y / 2, 7, 255): a colour says where it was read.</summary>
	static SkinDefault Skin()
	{
		MaterialRef.ImageProvider ??= name => name.ToLowerInvariant() == "gwenskin/gmoddefault.png"
			? (512, 512, ( x, y ) => new WireColor( x / 2, y / 2, 7, 255 ))
			: null;
		return new SkinDefault();
	}

	static List<RenderCall> Paint( System.Action draw )
	{
		var calls = new List<RenderCall>();
		var old = vgui.PaintCalls;
		vgui.PaintCalls = calls;
		try { draw(); } finally { vgui.PaintCalls = old; }
		return calls;
	}

	[Fact]
	public void ABorderTextureDrawsNineSlicesOfItsPieceOfTheSkin()
	{
		var skin = Skin();
		var calls = Paint( () => skin.tex.Button( 0, 0, 100, 22 ) ); // CreateTextureBorder( 480, 0, 31, 31, 8, 8, 8, 8 )
		Assert.Equal( 9, calls.Count );
		Assert.All( calls, c => Assert.Equal( "TexturedRectUV", c.Name ) );
		Assert.All( calls, c => Assert.Equal( "gwenskin/GModDefault.png", c.Material!.Name ) );
		// -- top left: 8x8 at 0,0, uv 480/512 0 .. 488/512 8/512
		var tl = calls[0];
		Assert.Equal( (0.0, 0.0, 8.0, 8.0), (tl.A.X, tl.A.Y, tl.W, tl.H) );
		Assert.Equal( (480 / 512.0, 0.0, 488 / 512.0, 8 / 512.0), (tl.B.X, tl.B.Y, tl.TexStart, tl.TexEnd) );
		// -- middle: the rest of the rect, uv inside the borders
		var mid = calls[4];
		Assert.Equal( (8.0, 8.0, 84.0, 6.0), (mid.A.X, mid.A.Y, mid.W, mid.H) );
		Assert.Equal( (488 / 512.0, 8 / 512.0, ( 480 + 31 - 8 ) / 512.0, ( 31 - 8 ) / 512.0), (mid.B.X, mid.B.Y, mid.TexStart, mid.TexEnd) );
		// -- bottom right
		var br = calls[8];
		Assert.Equal( (92.0, 14.0, 8.0, 8.0), (br.A.X, br.A.Y, br.W, br.H) );
		Assert.Equal( new WireColor( 255, 255, 255, 255 ), br.Color );
	}

	[Fact]
	public void TheBordersShrinkToHalfOfASmallRect()
	{
		var skin = Skin();
		var calls = Paint( () => skin.tex.Button( 0, 0, 9, 5 ) );
		// left = min(8, ceil(4.5)) = 5, right = min(8, floor(4.5)) = 4, top = 3, bottom = 2
		Assert.Equal( (5.0, 3.0), (calls[0].W, calls[0].H) );
		Assert.Equal( (4.0, 2.0), (calls[8].W, calls[8].H) );
		Assert.Equal( 0.0, calls[4].W );
	}

	[Fact]
	public void TheSkinColoursArePixelsOfTheTexture()
	{
		var skin = Skin();
		// Colours.Window.TitleActive = GWEN.TextureColor( 4 + 8 * 0, 508 ), Colours.Button.Normal = GWEN.TextureColor( 4 + 8 * 2, 508 )
		Assert.Equal( new WireColor( 2, 254, 7, 255 ), skin.Colours.Window.TitleActive );
		Assert.Equal( new WireColor( 10, 254, 7, 255 ), skin.Colours.Button.Normal );
		Assert.Equal( skin.listview_selected, skin.combobox_selected );
	}

	[Fact]
	public void PaintButtonPicksTheTextureOfTheButtonState()
	{
		var skin = Skin();
		var b = new Panel { Class = "DButton", W = 100, H = 22 };
		// tex.Button = 480,0 / Button_Hovered = 480,32 / Button_Dead = 480,64 / Button_Down = 480,96
		double V( Panel p ) => Paint( () => skin.PaintButton( p, p.W, p.H ) )[0].B.Y * 512;
		Assert.Equal( 0, V( b ) );
		b.Hovered = true;
		Assert.Equal( 32, V( b ) );
		b.SetEnabled( false );
		Assert.Equal( 64, V( b ) );
		b.Depressed = true; // Depressed comes before disabled in the Lua
		Assert.Equal( 96, V( b ) );
		b.SetPaintBackground( false );
		Assert.Empty( Paint( () => skin.PaintButton( b, b.W, b.H ) ) );
	}

	[Fact]
	public void SkinHookCallsThePaintFunctionOfThePanelsSkin()
	{
		Skin();
		var p = new Panel { Class = "DPanel", W = 50, H = 40 };
		var calls = Paint( () => derma.SkinHook( "Paint", "Panel", p, p.W, p.H ) );
		Assert.Equal( 9, calls.Count ); // tex.Panels.Normal
		Assert.Empty( Paint( () => derma.SkinHook( "Paint", "NoSuchControl", p, p.W, p.H ) ) );
	}
}

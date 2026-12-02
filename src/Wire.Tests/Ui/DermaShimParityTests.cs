using System.Collections.Generic;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>The engine side of GMod's vgui the shim stands in for: panel defaults, parenting, the realm globals, the fonts and the text metrics.</summary>
public class DermaShimParityTests
{
	static GmodWorld World( bool client )
	{
		var w = new GmodWorld( new WireWorld { Game = new FakeWorld() } ) { IsClient = client };
		w.Enter();
		vgui.Roots.Clear();
		return w;
	}

	[Fact]
	public void ANewPanelIs64By24AtTheOrigin()
	{
		World( true );
		var p = vgui.Create( "Panel" );
		Assert.Equal( (0.0, 0.0), p.GetPos() );
		Assert.Equal( 64, p.GetWide() );
		Assert.Equal( 24, p.GetTall() );
	}

	[Fact]
	public void TheRealmGlobalsFollowTheWorldTheCodeRunsIn()
	{
		World( false );
		Assert.True( Gmod.Gmod.SERVER );
		Assert.False( Gmod.Gmod.CLIENT );
		World( true );
		Assert.True( Gmod.Gmod.CLIENT );
		Assert.False( Gmod.Gmod.SERVER );
	}

	[Fact]
	public void AChildTakesTheInputStateOfItsParentUnlessItIsAPopup()
	{
		World( true );
		var parent = vgui.Create( "Panel" );
		parent.SetMouseInputEnabled( false );
		parent.SetKeyboardInputEnabled( true );
		var child = vgui.Create( "Panel", parent );
		Assert.False( child.MouseInput );
		Assert.True( child.KeyboardInput );

		var popup = vgui.Create( "Panel" );
		popup.MakePopup();
		popup.SetParent( parent );
		Assert.True( popup.MouseInput );
	}

	[Fact]
	public void GModsOwnFontsExistBeforeAnyAddonFont()
	{
		Assert.True( surface.Fonts.TryGetValue( "DermaDefault", out var f ) );
		Assert.Equal( "Tahoma", f!["font"] );
		Assert.Equal( 13, surface.FontNumber( f, "size" ) );
		Assert.Equal( 800, surface.FontNumber( surface.Fonts["DermaDefaultBold"], "weight" ) );
		Assert.Equal( "Roboto", surface.Fonts["DermaLarge"]["font"] );
	}

	[Fact]
	public void AFontSizeGivenAsAnIntegerIsRead()
	{
		var f = new Dictionary<string, object?> { ["size"] = 30, ["weight"] = 400.0, ["italic"] = true, ["font"] = "x" };
		Assert.Equal( 30, surface.FontNumber( f, "size" ) );
		Assert.Equal( 400, surface.FontNumber( f, "weight" ) );
		Assert.Null( surface.FontNumber( f, "font" ) );
		Assert.True( surface.FontFlag( f, "italic" ) );
		Assert.False( surface.FontFlag( f, "underline" ) );
	}

	[Fact]
	public void TheTextSizeIsMeasuredByTheEngineLayerInTheCurrentFont()
	{
		var old = surface.CurrentFont;
		try
		{
			(string, double, double, bool, string)? asked = null;
			surface.TextSizeProvider = ( fam, size, weight, italic, text ) => { asked = (fam, size, weight, italic, text); return (40.2, 99); };
			surface.SetFont( "DermaDefaultBold" );
			var (w, h) = surface.GetTextSize( "Dial\nDHD" );
			Assert.Equal( ("Tahoma", 13.0, 800.0, false, "Dial\nDHD"), asked );
			Assert.Equal( 41, w ); // whole pixels
			Assert.Equal( 26, h ); // the font's size per line
		}
		finally { surface.TextSizeProvider = null; surface.CurrentFont = old; }
	}
}

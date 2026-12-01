using System.Linq;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>vgui/dframe.lua, dbutton.lua, dlabel.lua, dimage.lua: the ported controls and what vgui.Create makes of their names.</summary>
public class DermaControlsTests
{
	static DFrame Frame( double w = 400, double h = 300 )
	{
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetSize( w, h );
		f.PerformLayout();
		return f;
	}

	[Fact]
	public void VguiCreateMakesThePortedControls()
	{
		Assert.IsType<DLabel>( vgui.Create( "DLabel" ) );
		Assert.IsType<DButton>( vgui.Create( "DButton" ) );
		Assert.IsType<DImage>( vgui.Create( "DImage" ) );
		Assert.IsType<DFrame>( vgui.Create( "DFrame" ) );
	}

	[Fact]
	public void AFrameHasItsTitleAndThreeButtonsWhereDframeLuaPutsThem()
	{
		var f = Frame();
		Assert.Equal( "Window", f.GetTitle() );
		// btnClose at w - 31 - 4, maxim and minim further left, all 31x24
		Assert.Equal( (400 - 35.0, 0.0, 31.0, 24.0), (f.btnClose.X, f.btnClose.Y, f.btnClose.W, f.btnClose.H) );
		Assert.Equal( 400 - 31 * 2 - 4.0, f.btnMaxim.X );
		Assert.Equal( 400 - 31 * 3 - 4.0, f.btnMinim.X );
		Assert.False( f.btnMaxim.IsEnabled() );
		Assert.False( f.btnMinim.IsEnabled() );
		Assert.True( f.btnClose.IsEnabled() );
		// lblTitle at 8, 2, w - 25 wide
		Assert.Equal( (8.0, 2.0, 375.0, 20.0), (f.lblTitle.X, f.lblTitle.Y, f.lblTitle.W, f.lblTitle.H) );
		f.SetTitle( "Gate" );
		Assert.Equal( "Gate", f.lblTitle.GetText() );
	}

	[Fact]
	public void ClickingTheCloseButtonClosesAndRemovesTheFrame()
	{
		var f = Frame();
		var b = f.btnClose;
		b.Hovered = true; // the cursor is on it (the engine layer sets Hovered)
		b.OnMousePressed( GmodConst.MOUSE_LEFT );
		Assert.True( b.IsDown() );
		Assert.Equal( b, vgui.MouseCapturePanel );
		b.OnMouseReleased( GmodConst.MOUSE_LEFT );
		Assert.Null( vgui.MouseCapturePanel );
		Assert.False( f.Visible );
		Assert.True( f.Removed ); // DeleteOnClose is true by default

		// released off the button: no click
		var g = Frame();
		g.btnClose.OnMousePressed( GmodConst.MOUSE_LEFT );
		g.btnClose.Hovered = false;
		g.btnClose.OnMouseReleased( GmodConst.MOUSE_LEFT );
		Assert.True( g.Visible );
	}

	[Fact]
	public void ADisabledButtonIgnoresTheClick()
	{
		var f = Frame();
		var b = f.btnMaxim;
		b.Hovered = true;
		b.OnMousePressed( GmodConst.MOUSE_LEFT );
		b.OnMouseReleased( GmodConst.MOUSE_LEFT );
		Assert.True( f.Visible );
		Assert.False( f.Removed );
	}

	[Fact]
	public void TheTitleBarDragsTheFrameAndTheCornerSizesIt()
	{
		var f = Frame();
		f.SetPos( 100, 100 );
		f.SetSizable( true );
		gui.Mouse = (150, 110); // in the 24 px title bar
		f.OnMousePressed( GmodConst.MOUSE_LEFT );
		gui.Mouse = (250, 160);
		f.OnThink();
		Assert.Equal( (200.0, 150.0), (f.X, f.Y) );
		f.OnMouseReleased( GmodConst.MOUSE_LEFT );

		gui.Mouse = (200 + 395, 150 + 295); // the bottom right 20 px
		f.OnMousePressed( GmodConst.MOUSE_LEFT );
		gui.Mouse = (200 + 495, 150 + 345);
		f.OnThink();
		Assert.Equal( (500.0, 350.0), (f.W, f.H) );
		gui.Mouse = (0, 0);
		f.OnMousePressed( GmodConst.MOUSE_LEFT );
		f.OnMouseReleased( GmodConst.MOUSE_LEFT );
		gui.Mouse = (200 + 495, 150 + 345);
		f.OnThink();
		Assert.Equal( (500.0, 350.0), (f.W, f.H) );
		gui.Mouse = (0, 0);
	}

	[Fact]
	public void TheTitleTakesTheActiveOrInactiveColourOfTheSkin()
	{
		var f = Frame();
		var skin = derma.GetDefaultSkin();
		f.lblTitle.CallUpdateColours( skin );
		Assert.Equal( skin.Colours.Window.TitleInactive, f.lblTitle.m_colTextStyle );
		f.MakePopup();
		f.lblTitle.CallUpdateColours( skin );
		Assert.Equal( skin.Colours.Window.TitleActive, f.lblTitle.m_colTextStyle );
		vgui.KeyboardFocus = null;
	}

	[Fact]
	public void ALabelDrawsItsTextAfterItsPaint()
	{
		var l = (DLabel)vgui.Create( "DLabel" );
		l.SetSize( 100, 20 );
		l.SetText( "Address" );
		l.ApplySchemeSettings();
		var (calls, _) = vgui.Paint( l );
		var text = Assert.Single( calls, c => c.Name == "LabelText" );
		Assert.Equal( "Address", text.Text );
	}
}

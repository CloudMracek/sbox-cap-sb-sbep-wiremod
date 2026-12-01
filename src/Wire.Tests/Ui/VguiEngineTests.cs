using System.Linq;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>The C++ vgui stand-in: hover, the click of a DButton through press and release, dragging a DFrame, docking, focus and typing.</summary>
public class VguiEngineTests
{
	static DFrame Frame()
	{
		new GmodWorld( new WireWorld { Game = new FakeWorld() } ).Enter(); // the client world of the machine (hook.Run of VGUIMousePressed)
		vgui.Roots.Clear();
		vgui.KeyboardFocus = null;
		vgui.MouseCapturePanel = null;
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 100, 100 );
		f.SetSize( 400, 300 );
		f.MakePopup();
		VguiEngine.Frame( 0, 0 );
		return f;
	}

	[Fact]
	public void TheCloseButtonIsHoveredAndClosesTheFrameOnRelease()
	{
		var f = Frame();
		// btnClose at w - 35 .. w - 4, 0 .. 24 of the frame
		VguiEngine.Frame( 100 + 380, 100 + 10 );
		Assert.Equal( f.btnClose, VguiEngine.Hovered );
		Assert.True( f.btnClose.Hovered );
		VguiEngine.MousePressed( GmodConst.MOUSE_LEFT );
		Assert.True( f.btnClose.IsDown() );
		VguiEngine.MouseReleased( GmodConst.MOUSE_LEFT );
		Assert.True( f.IsRemoved );
		Assert.Empty( vgui.LiveRoots() );
	}

	[Fact]
	public void PressingAButtonAndLeavingItBeforeTheReleaseDoesNotClick()
	{
		var f = Frame();
		VguiEngine.Frame( 100 + 380, 100 + 10 );
		VguiEngine.MousePressed( GmodConst.MOUSE_LEFT );
		VguiEngine.Frame( 100 + 200, 100 + 150 ); // captured: nothing else is hovered
		Assert.Null( VguiEngine.Hovered );
		Assert.False( f.btnClose.Hovered );
		VguiEngine.MouseReleased( GmodConst.MOUSE_LEFT );
		Assert.False( f.IsRemoved );
		Assert.Null( vgui.MouseCapturePanel );
	}

	[Fact]
	public void TheTitleLabelLetsThePressThroughSoTheFrameDrags()
	{
		var f = Frame();
		VguiEngine.Frame( 100 + 50, 100 + 10 ); // over lblTitle (no mouse input)
		Assert.Equal( f, VguiEngine.Hovered );
		VguiEngine.MousePressed( GmodConst.MOUSE_LEFT );
		VguiEngine.Frame( 100 + 150, 100 + 60 );
		Assert.Equal( (200.0, 150.0), (f.X, f.Y) );
		VguiEngine.MouseReleased( GmodConst.MOUSE_LEFT );
		VguiEngine.Frame( 100 + 250, 100 + 60 );
		Assert.Equal( (200.0, 150.0), (f.X, f.Y) );
	}

	[Fact]
	public void APressedPopupComesToTheFront()
	{
		var a = Frame();
		var b = (DFrame)vgui.Create( "DFrame" );
		b.SetPos( 300, 100 ); b.SetSize( 400, 300 ); b.MakePopup();
		VguiEngine.Frame( 350, 200 );
		Assert.Equal( b, VguiEngine.Hovered );
		Assert.True( b.IsActive() );
		Assert.False( a.IsActive() );
		VguiEngine.Frame( 150, 200 );
		VguiEngine.MousePressed( GmodConst.MOUSE_LEFT );
		VguiEngine.MouseReleased( GmodConst.MOUSE_LEFT );
		Assert.Equal( a, VguiEngine.DrawOrder().Last() );
		Assert.True( a.IsActive() );
		VguiEngine.Frame( 350, 200 ); // the overlap is a's now
		Assert.Equal( a, VguiEngine.Hovered );
	}

	[Fact]
	public void DockedChildrenTakeTheirSideInsideThePadding()
	{
		var f = Frame();
		var top = vgui.Create( "DPanel", f ); top.SetSize( 10, 30 ); top.Dock( GmodConst.TOP );
		var left = vgui.Create( "DPanel", f ); left.SetSize( 50, 10 ); left.Dock( GmodConst.LEFT ); left.DockMargin( 2, 2, 2, 2 );
		var fill = vgui.Create( "DPanel", f ); fill.Dock( GmodConst.FILL );
		f.InvalidateLayout();
		VguiEngine.Frame( 0, 0 );
		// DockPadding( 5, 29, 5, 5 ) of the frame
		Assert.Equal( (5.0, 29.0, 390.0, 30.0), (top.X, top.Y, top.W, top.H) );
		Assert.Equal( (7.0, 61.0, 50.0, 300 - 59 - 5 - 4.0), (left.X, left.Y, left.W, left.H) );
		Assert.Equal( (59.0, 59.0, 336.0, 236.0), (fill.X, fill.Y, fill.W, fill.H) );
	}

	[Fact]
	public void AClickedTextEntryTakesTheTyping()
	{
		var f = Frame();
		var te = vgui.Create( "DTextEntry", f );
		te.SetPos( 10, 40 ); te.SetSize( 100, 20 );
		var changed = 0;
		te.OnTextChanged = p => changed++;
		VguiEngine.Frame( 100 + 20, 100 + 50 );
		VguiEngine.MousePressed( GmodConst.MOUSE_LEFT );
		VguiEngine.MouseReleased( GmodConst.MOUSE_LEFT );
		Assert.Equal( te, vgui.KeyboardFocus );
		Assert.True( f.IsActive() ); // the focus is a child of the frame
		foreach ( var c in "abd" ) VguiEngine.KeyTyped( c );
		VguiEngine.KeyPressed( "left" );
		VguiEngine.KeyTyped( 'c' );
		VguiEngine.KeyPressed( "end" );
		VguiEngine.KeyPressed( "backspace" );
		Assert.Equal( "abc", te.Text );
		Assert.Equal( 5, changed );
	}
}

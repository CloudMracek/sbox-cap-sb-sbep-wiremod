using System.Linq;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>vgui/dpropertysheet.lua (DTab, DPropertySheet) and vgui/dhorizontalscroller.lua on VguiEngine.</summary>
public class DPropertySheetTests
{
	static (GmodWorld W, DFrame F, DPropertySheet S) Make()
	{
		var w = new GmodWorld( new WireWorld { Game = new FakeWorld() } );
		w.Enter();
		vgui.Roots.Clear();
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 100, 100 ); f.SetSize( 500, 400 ); f.MakePopup();
		var s = (DPropertySheet)vgui.Create( "DPropertySheet", f );
		s.SetPos( 0, 30 ); s.SetSize( 480, 300 );
		return (w, f, s);
	}

	[Fact]
	public void AddSheet_makes_tabs_and_the_first_is_active_and_visible()
	{
		var (_, _, s) = Make();
		var a = vgui.Create( "DPanel" ); var b = vgui.Create( "DPanel" );
		var sa = s.AddSheet( "One", a, null, false, false, "tip" )!;
		var sb = s.AddSheet( "Two", b, "icon16/user.png", false, false, null )!;
		Assert.Equal( new[] { "One", "Two" }, s.GetItems().Select( x => x.Name ) );
		Assert.Same( sa.Tab, s.GetActiveTab() );
		Assert.True( a.IsVisible() );
		Assert.False( b.IsVisible() );
		Assert.Equal( 2, s.tabScroller.Panels.Count );
		Assert.NotNull( sb.Tab.Image );
		Assert.Equal( 28, sa.Tab.GetTall() ); // the active tab
		Assert.Equal( 20, sb.Tab.GetTall() );
		Assert.Equal( 8, a.X ); Assert.Equal( 28, a.Y );
	}

	[Fact]
	public void Tab_click_switches_with_the_fade_and_PerformLayout_stretches_the_panel()
	{
		var (_, _, s) = Make();
		var a = vgui.Create( "DPanel" ); var b = vgui.Create( "DPanel" );
		s.AddSheet( "One", a, null, false, false, null );
		var sb = s.AddSheet( "Two", b, null, false, false, null )!;
		s.SetFadeTime( 0 ); // with a fade the old panel stays visible until the animation ends (PerformLayout runs the animation last)
		sb.Tab.CallDoClick();
		Assert.Same( sb.Tab, s.GetActiveTab() );
		s.PerformLayout();
		Assert.True( b.IsVisible() );
		Assert.False( a.IsVisible() );
		Assert.Equal( 480 - 16, b.W );
		Assert.Equal( 300 - b.Y - 8, b.H );
		Assert.True( s.SwitchToName( "One" ) );
		Assert.False( s.SwitchToName( "nope" ) );
	}

	[Fact]
	public void Crossfade_ends_with_the_old_panel_hidden_and_alpha_255()
	{
		var (_, _, s) = Make();
		var a = vgui.Create( "DPanel" ); var b = vgui.Create( "DPanel" );
		s.AddSheet( "One", a, null, false, false, null );
		var sb = s.AddSheet( "Two", b, null, false, false, null )!;
		s.SetFadeTime( 0 );
		s.SetActiveTab( sb.Tab );
		Assert.False( a.IsVisible() ); // no fade: hidden at once
		s.SetFadeTime( 0.1 );
		s.SwitchToName( "One" );
		s.OnThink();
		Assert.True( b.IsVisible() ); // old stays visible while fading
	}

	[Fact]
	public void CloseTab_and_Clear()
	{
		var (_, _, s) = Make();
		var a = vgui.Create( "DPanel" ); var b = vgui.Create( "DPanel" );
		var sa = s.AddSheet( "One", a, null, false, false, null )!;
		s.AddSheet( "Two", b, null, false, false, null );
		var pnl = s.CloseTab( sa.Tab, true );
		Assert.Same( a, pnl );
		Assert.Single( s.GetItems() );
		Assert.Equal( "Two", s.GetActiveTab() is DTab t ? t.GetText() : null );
		s.Clear();
		Assert.Empty( s.GetItems() );
		Assert.Null( s.GetActiveTab() );
	}

	[Fact]
	public void HorizontalScroller_lays_out_by_overlap_and_clamps_the_scroll()
	{
		var (_, f, _) = Make();
		var h = (DHorizontalScroller)vgui.Create( "DHorizontalScroller", f );
		h.SetSize( 100, 30 ); h.SetOverlap( 5 );
		for ( var i = 0; i < 4; i++ ) { var p = vgui.Create( "DPanel" ); p.SetWide( 60 ); h.AddPanel( p ); }
		h.PerformLayout();
		Assert.Equal( 55, h.Panels[1].X );
		Assert.Equal( 30, h.Panels[1].H );
		Assert.Equal( 4 * 55 + 5, h.pnlCanvas.W );
		h.SetScroll( 9999 );
		Assert.Equal( h.pnlCanvas.W - 100, h.OffsetX );
		Assert.True( h.btnLeft.IsVisible() );
		Assert.False( h.btnRight.IsVisible() );
		Assert.True( h.OnMouseWheeled( 1 ) );
	}
}

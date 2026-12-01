using System.Linq;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.GmodConst;

namespace Wire.Tests.Ui;

/// <summary>vgui/dmenu.lua, dmenuoption.lua, dmenuoptioncvar.lua and derma/derma_menus.lua on VguiEngine: layout, clicks, sub menus, checks, closing.</summary>
public class DMenuTests
{
	static GmodWorld Make()
	{
		var w = new GmodWorld( new WireWorld { Game = new FakeWorld() } );
		w.Enter();
		DTextEntry.Register();
		Gmod.Gmod.RegisterDermaMenus();
		Gmod.Gmod.CloseDermaMenus();
		vgui.Roots.Clear();
		vgui.MouseCapturePanel = null;
		vgui.KeyboardFocus = null;
		return w;
	}

	static void Click( double x, double y, int mcode = MOUSE_LEFT )
	{
		VguiEngine.Frame( x, y );
		VguiEngine.MousePressed( mcode );
		VguiEngine.MouseReleased( mcode );
	}

	static (double X, double Y) Centre( Panel p )
	{
		var (x, y) = p.LocalToScreen( 0, 0 );
		return (x + p.W / 2, y + p.H / 2);
	}

	[Fact]
	public void OpenLaysTheOptionsOutAndMakesAPopup()
	{
		Make();
		var m = Gmod.Gmod.DermaMenu();
		var a = m.AddOption( "One" );
		m.AddSpacer();
		var b = m.AddOption( "Two" );
		m.Open( 200, 150 );
		VguiEngine.Frame( 0, 0 ); // the options lay out again against the canvas, now as wide as the menu
		Assert.True( m.m_bIsMenuComponent );
		Assert.True( m.DrawOnTop );
		Assert.True( m.Popup );
		Assert.False( m.KeyboardInput ); // SetKeyboardInputEnabled( false ), the options too
		Assert.False( a.KeyboardInput );
		Assert.Equal( (200.0, 150.0), (m.X, m.Y) );
		Assert.Equal( 3, m.ChildCount() );
		Assert.Same( a, m.GetChild( 1 ) );
		Assert.Null( m.GetChild( 4 ) );
		Assert.Same( m, a.ParentMenu );
		Assert.Same( m.GetCanvas(), a.Parent );
		Assert.Equal( 100.0, m.W ); // the minimum width; the short labels are narrower
		Assert.Equal( (100.0, 22.0), (a.W, a.H) );
		Assert.Equal( (0.0, 23.0), (b.X, b.Y) ); // 22 + the 1 tall spacer
		Assert.Equal( 45.0, m.H );
		Assert.Equal( 4, a.ContentAlignment );
		Assert.Equal( 32.0, a.TextInsetX );
	}

	[Fact]
	public void OpenKeepsTheMenuOnTheScreen()
	{
		Make();
		var m = Gmod.Gmod.DermaMenu();
		m.AddOption( "One" );
		m.Open( Gmod.Gmod.ScrW() - 10, Gmod.Gmod.ScrH() - 5 );
		Assert.Equal( (Gmod.Gmod.ScrW() - 100, Gmod.Gmod.ScrH() - 22), (m.X, m.Y) ); // maunal: the screen edge minus the size
	}

	[Fact]
	public void ClickingAnOptionRunsItAndClosesTheMenus()
	{
		Make();
		var m = Gmod.Gmod.DermaMenu();
		Panel? clicked = null;
		string? selected = null;
		m.OptionSelectedFn = ( _, _, text ) => selected = text;
		var a = m.AddOption( "One", p => clicked = p );
		var closed = 0;
		hook.Add( "CloseDermaMenus", "t", _ => { closed++; return null; } );
		m.Open( 200, 150 );
		var (x, y) = Centre( a );
		Click( x, y );
		Assert.Same( a, clicked );
		Assert.Equal( "One", selected ); // DoClickInternal -> OptionSelectedInternal
		Assert.True( m.IsRemoved ); // CloseDermaMenus: SetDeleteSelf( true )
		Assert.Equal( 1, closed );
	}

	[Fact]
	public void AClickElsewhereClosesTheMenus()
	{
		Make();
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 0, 0 ); f.SetSize( 150, 150 );
		f.MakePopup();
		var m = Gmod.Gmod.DermaMenu();
		m.AddOption( "One" );
		m.Open( 200, 150 );
		Click( 50, 50 ); // DermaDetectMenuFocus: the frame is not a menu component
		Assert.True( m.IsRemoved );
	}

	[Fact]
	public void HoveringASubMenuOptionOpensItBesideTheMenu()
	{
		Make();
		var m = Gmod.Gmod.DermaMenu();
		var a = m.AddOption( "One" );
		var (sub, pnl) = m.AddSubMenu( "More" );
		var deep = sub.AddOption( "Deep" );
		Assert.False( sub.IsVisible() );
		Assert.Same( pnl, sub.Parent );
		Assert.NotNull( pnl.SubMenuArrow );
		m.Open( 200, 150 );
		VguiEngine.Frame( 0, 0 );
		var (x, y) = Centre( pnl );
		VguiEngine.Frame( x, y ); // OnCursorEntered -> ParentMenu:OpenSubMenu
		Assert.True( sub.IsVisible() );
		Assert.True( sub.Popup );
		Assert.Same( sub, m.GetOpenSubMenu() );
		var (sx, sy) = pnl.LocalToScreen( m.GetWide(), 0 );
		Assert.Equal( (sx - 3, sy), (sub.X, sub.Y) );
		Assert.Equal( (sub.X, sub.Y), sub.LocalToScreen( 0, 0 ) ); // a popup is placed on the screen, not under its option
		Assert.Contains( sub, VguiEngine.DrawOrder() );
		// the arrow sits at the right of the option
		Assert.Equal( (pnl.W - 15 - 4, 15.0), (pnl.SubMenuArrow!.X, pnl.SubMenuArrow.W) );

		// a click in the sub menu runs the option and closes both
		Panel? clicked = null;
		deep.DoClick = p => clicked = p;
		var (dx, dy) = Centre( deep );
		Click( dx, dy );
		Assert.Same( deep, clicked );
		Assert.True( m.IsRemoved );
		Assert.True( sub.IsRemoved );
	}

	[Fact]
	public void HoveringAnotherOptionClosesTheSubMenu()
	{
		Make();
		var m = Gmod.Gmod.DermaMenu();
		var a = m.AddOption( "One" );
		var (sub, pnl) = m.AddSubMenu( "More" );
		sub.AddOption( "Deep" );
		m.Open( 200, 150 );
		var (x, y) = Centre( pnl );
		VguiEngine.Frame( x, y );
		Assert.True( sub.IsVisible() );
		var (ax, ay) = Centre( a );
		VguiEngine.Frame( ax, ay );
		Assert.False( sub.IsVisible() ); // CloseSubMenu -> Hide
		Assert.Null( m.GetOpenSubMenu() );
		Assert.False( sub.IsRemoved );
	}

	[Fact]
	public void RadioOptionsKeepOneChecked()
	{
		Make();
		var m = Gmod.Gmod.DermaMenu();
		var a = m.AddOption( "A" ); a.SetIsCheckable( true ); a.SetRadio( true );
		var b = m.AddOption( "B" ); b.SetIsCheckable( true ); b.SetRadio( true );
		a.DoClickInternal();
		Assert.True( a.GetChecked() );
		b.DoClickInternal();
		Assert.False( a.GetChecked() );
		Assert.True( b.GetChecked() );
		b.DoClickInternal(); // a checked radio stays checked
		Assert.True( b.GetChecked() );
	}

	[Fact]
	public void ARightClickTogglesACheckableOptionWithoutClosing()
	{
		Make();
		var m = Gmod.Gmod.DermaMenu();
		var a = m.AddOption( "A" );
		a.SetIsCheckable( true );
		m.Open( 200, 150 );
		var (x, y) = Centre( a );
		Click( x, y, MOUSE_RIGHT );
		Assert.True( a.GetChecked() );
		Assert.False( m.IsRemoved ); // only a left release closes the menus
	}

	[Fact]
	public void ACVarOptionFollowsAndWritesTheConVar()
	{
		var w = Make();
		var m = Gmod.Gmod.DermaMenu();
		var c = m.AddCVar( "Noclip", "test_cvar", "1", "0" );
		w.ClientConVarDefaults["test_cvar"] = "1";
		c.RunThink();
		Assert.True( c.GetChecked() );
		c.DoClickInternal(); // ToggleCheck -> SetChecked( false ) -> OnChecked -> RunConsoleCommand
		Assert.Equal( "0", w.ClientConVarDefaults["test_cvar"] );
		w.ClientConVarDefaults["test_cvar"] = "1";
		c.RunThink(); // _NextThink: the 0.1 s for the cvar to update
		Assert.False( c.GetChecked() );
	}

	[Fact]
	public void TheAutocompleteMenuLeavesTheFocusInTheEntry()
	{
		Make();
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 100, 100 ); f.SetSize( 400, 300 );
		f.MakePopup();
		var te = (DTextEntry)vgui.Create( "DTextEntry", f );
		te.SetPos( 10, 40 ); te.SetWide( 100 );
		te.RequestFocus();
		var lost = 0;
		te.OnLoseFocusFn = _ => lost++;
		te.OpenAutoComplete( new() { "alpha", "beta" } );
		Assert.Same( te, vgui.KeyboardFocus );
		Assert.Equal( 0, lost );
		var m = te.Menu!;
		Assert.True( m.Popup );
		var (tx, ty) = te.LocalToScreen( 0, te.GetTall() );
		Assert.Equal( (tx, ty), (m.X, m.Y) );
		var (x, y) = Centre( m.GetChild( 2 )! );
		Click( x, y );
		Assert.Equal( "beta", te.GetText() );
		Assert.Same( te, vgui.KeyboardFocus );
		Assert.True( m.IsRemoved );
		vgui.KeyboardFocus = null;
	}
}

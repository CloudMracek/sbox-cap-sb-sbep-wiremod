using System.Linq;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.GmodConst;

namespace Wire.Tests.Ui;

/// <summary>vgui/dcombobox.lua on VguiEngine and the ported DMenu: choices, the sorted menu, choosing, the convar, removing.</summary>
public class DComboBoxTests
{
	static (GmodWorld W, DComboBox Cb) Make()
	{
		var w = new GmodWorld( new WireWorld { Game = new FakeWorld() } );
		w.Enter();
		DTextEntry.Register();
		Gmod.Gmod.RegisterDermaMenus();
		Gmod.Gmod.CloseDermaMenus();
		vgui.Roots.Clear();
		vgui.MouseCapturePanel = null;
		vgui.KeyboardFocus = null;
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 100, 100 ); f.SetSize( 400, 300 );
		f.MakePopup();
		var cb = (DComboBox)vgui.Create( "DComboBox", f );
		cb.SetPos( 10, 40 ); cb.SetWide( 150 );
		VguiEngine.Frame( 0, 0 );
		return (w, cb);
	}

	static void Click( double x, double y )
	{
		VguiEngine.Frame( x, y );
		VguiEngine.MousePressed( MOUSE_LEFT );
		VguiEngine.MouseReleased( MOUSE_LEFT );
	}

	static (double X, double Y) Centre( Panel p )
	{
		var (x, y) = p.LocalToScreen( 0, 0 );
		return (x + p.W / 2, y + p.H / 2);
	}

	[Fact]
	public void InitSetsTheDefaultsAndTheArrow()
	{
		var (_, cb) = Make();
		Assert.Equal( 22.0, cb.H );
		Assert.True( cb.GetSortItems() );
		Assert.True( cb.m_bIsMenuComponent );
		Assert.Equal( (8.0, 4), (cb.TextInsetX, cb.ContentAlignment) );
		Assert.Same( cb, cb.DropButton.ComboBox );
		Assert.False( cb.DropButton.MouseInput );
		Assert.Equal( (150.0 - 15 - 4, 3.5, 15.0), (cb.DropButton.X, cb.DropButton.Y, cb.DropButton.W) );
	}

	[Fact]
	public void AClickOpensTheSortedMenuUnderTheBoxAndAChoiceSelects()
	{
		var (_, cb) = Make();
		cb.AddChoice( "Zulu", "z" );
		cb.AddChoice( "Alpha", 2.0 );
		cb.AddSpacer(); // after the second choice
		cb.AddChoice( "Mike" );
		(int, string)? got = null;
		cb.OnSelect = ( _, i, v ) => got = (i, v);
		var (x, y) = Centre( cb );
		Click( x, y );
		Assert.True( cb.IsMenuOpen() );
		var m = cb.Menu!;
		Assert.Equal( cb.LocalToScreen( 0, cb.GetTall() ), (m.X, m.Y) );
		Assert.Equal( 150.0, m.GetMinimumWidth() );
		Assert.Equal( 4, m.ChildCount() ); // Alpha, the spacer after it, Mike, Zulu
		Assert.Equal( "Alpha", m.GetChild( 1 )!.GetText() );
		Assert.Equal( 1.0, m.GetChild( 2 )!.H );
		Assert.Equal( "Zulu", m.GetChild( 4 )!.GetText() );
		VguiEngine.Frame( 0, 0 );
		var (zx, zy) = Centre( m.GetChild( 4 )! );
		Click( zx, zy );
		Assert.Equal( (1, "Zulu"), got );
		Assert.Equal( "Zulu", cb.GetText() );
		Assert.Equal( 1, cb.GetSelectedID() );
		Assert.Equal( ("Zulu", (object?)"z"), cb.GetSelected() );
		Assert.False( cb.IsMenuOpen() );
	}

	[Fact]
	public void TheMenuSortsTheLabelsLowerCasedAsBytes()
	{
		var (_, cb) = Make();
		cb.AddChoice( "beta" );
		cb.AddChoice( "Charlie" );
		cb.AddChoice( "_x" );
		cb.AddChoice( "Alpha" );
		cb.OpenMenu();
		// SortedPairsByMemberValue compares label:lower(): "_" (0x5F) is before every lower case letter, but after "A" to "Z"
		Assert.Equal( new[] { "_x", "Alpha", "beta", "Charlie" }, new[] { 1, 2, 3, 4 }.Select( i => cb.Menu!.GetChild( i )!.GetText() ) );
	}

	[Fact]
	public void ASecondClickClosesTheOpenMenu()
	{
		var (_, cb) = Make();
		cb.AddChoice( "One" );
		cb.PanelDoClick();
		Assert.True( cb.IsMenuOpen() );
		var m = cb.Menu!;
		cb.PanelDoClick();
		Assert.False( cb.IsMenuOpen() );
		Assert.True( m.IsRemoved );
		Assert.Null( cb.Menu );
	}

	[Fact]
	public void NoChoicesNoMenu()
	{
		var (_, cb) = Make();
		cb.OpenMenu();
		Assert.Null( cb.Menu );
	}

	[Fact]
	public void TheConVarShowsTheTextOfItsData()
	{
		var (w, cb) = Make();
		cb.AddChoice( "Low", "1" );
		cb.AddChoice( "High", 2.0 );
		cb.SetConVar( "test_combo" );
		w.ClientConVarDefaults["test_combo"] = "1";
		cb.RunThink();
		Assert.Equal( "Low", cb.GetText() );
		w.ClientConVarDefaults["test_combo"] = "2"; // the string "2" matches the number 2 on the second try
		cb.RunThink();
		Assert.Equal( "High", cb.GetText() );
		w.ClientConVarDefaults["test_combo"] = "other"; // no data: the value itself
		cb.RunThink();
		Assert.Equal( "other", cb.GetText() );
	}

	[Fact]
	public void SelectOnAddChoosesAndRemoveChoiceShiftsTheRest()
	{
		var (_, cb) = Make();
		cb.AddChoice( "A", "a" );
		cb.AddChoice( "B", "b", true );
		cb.AddChoice( "C", "c" );
		Assert.Equal( "B", cb.GetText() );
		Assert.Equal( 2, cb.GetSelectedID() );
		Assert.Equal( ("A", (object?)"a"), cb.RemoveChoice( 1.0 ) );
		Assert.Equal( new[] { "B", "C" }, cb.Choices );
		Assert.Equal( "c", cb.GetOptionData( 2 ) );
		Assert.Equal( ((string?)null, (object?)null), cb.RemoveChoice( "1" ) ); // not a number
		cb.Clear();
		Assert.Empty( cb.Choices );
		Assert.Null( cb.GetSelectedID() );
		Assert.Equal( "", cb.GetText() );
	}

	[Fact]
	public void UnsortedKeepsTheOrderOfAdding()
	{
		var (_, cb) = Make();
		cb.SetSortItems( false );
		cb.AddChoice( "Zulu" );
		cb.AddChoice( "Alpha" );
		cb.OpenMenu();
		Assert.Equal( "Zulu", cb.Menu!.GetChild( 1 )!.GetText() );
		VguiEngine.Frame( 0, 0 );
		var (x, y) = Centre( cb.Menu.GetChild( 2 )! );
		Click( x, y );
		Assert.Equal( 2, cb.GetSelectedID() );
	}
}

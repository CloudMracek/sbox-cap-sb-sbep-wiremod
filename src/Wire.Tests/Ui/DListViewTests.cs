using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.GmodConst;

namespace Wire.Tests.Ui;

/// <summary>vgui/dlistview.lua, dlistview_line.lua and dlistview_column.lua on VguiEngine: columns, lines, selection, sorting, removing.</summary>
public class DListViewTests
{
	static (GmodWorld W, DListView L) Make()
	{
		var w = new GmodWorld( new WireWorld { Game = new FakeWorld() } );
		w.Enter();
		DTextEntry.Register();
		vgui.Roots.Clear();
		vgui.MouseCapturePanel = null;
		vgui.KeyboardFocus = null;
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 100, 100 ); f.SetSize( 400, 300 );
		f.MakePopup();
		var l = (DListView)vgui.Create( "DListView", f );
		l.SetPos( 10, 30 ); l.SetSize( 300, 200 );
		VguiEngine.Frame( 0, 0 );
		return (w, l);
	}

	static void Click( Panel p, int code = MOUSE_LEFT )
	{
		var (x, y) = p.LocalToScreen( 0, 0 );
		VguiEngine.Frame( x + p.W / 2, y + p.H / 2 );
		VguiEngine.MousePressed( code );
		VguiEngine.MouseReleased( code );
	}

	static string[] Order( DListView l, int col ) => l.Sorted.Select( s => Lua.ToStr( s.GetColumnText( col ) ) ).ToArray();

	[Fact]
	public void ColumnsShareTheCanvasAndLinesStackByTheDataHeight()
	{
		var (_, l) = Make();
		var c1 = l.AddColumn( "Name" );
		var c2 = l.AddColumn( "Value" );
		Assert.Equal( (1, 2), (c1.GetColumnID(), c2.GetColumnID()) );
		Assert.Equal( "Name", c1.Header.GetText() );
		var a = l.AddLine( "a", 1.0 );
		var b = l.AddLine( "b" );
		Assert.Equal( (1, 2), (a.GetID(), b.GetID()) );
		Assert.True( a.GetAltLine() ); // SortID 1 is odd
		VguiEngine.Frame( 0, 0 );
		Assert.Equal( (150.0, 150.0), (c1.W, c2.W) );
		Assert.Equal( (0.0, 150.0), (c1.X, c2.X) );
		Assert.Equal( 16.0, c1.H );
		Assert.Equal( (1.0, 0.0, 298.0, 17.0), (a.X, a.Y, a.W, a.H) );
		Assert.Equal( 17.0, b.Y );
		Assert.Equal( (false, true), (a.GetAltLine(), b.GetAltLine()) ); // DataLayout starts at false
		Assert.Equal( 34.0, l.GetCanvas().H );
		Assert.Equal( 16.0, l.GetCanvas().Y );
		Assert.Equal( (150.0, 150.0), (a.Columns[2].X, a.Columns[2].W) );
		Assert.Equal( "", b.GetColumnText( 2 ) ); // every column gets an entry
		Assert.Equal( 1.0, a.GetColumnText( 2 ) ); // the value, not its text
		Assert.Equal( "1", a.Columns[2].GetText() );
	}

	[Fact]
	public void FixedWidthColumnsKeepTheirWidthAndTheRestTakesTheSpace()
	{
		var (_, l) = Make();
		l.AddColumn( "Fixed" ).SetFixedWidth( 60 );
		var c2 = l.AddColumn( "Rest" );
		c2.SetWide( 64 );
		VguiEngine.Frame( 0, 0 );
		Assert.Equal( 60.0, l.Columns[0].W );
		// GMod's FixColumnsLayout drops a pixel each round it palms the remainder off (math.Approach( Remainder, 0, 1 )); the layouts that
		// follow win some back: 234, 238, then 239 for good, never 240 (the same numbers from a separate Python run of the Lua)
		Assert.Equal( 239.0, c2.W );
		Assert.Equal( 60.0, c2.X );
	}

	[Fact]
	public void AClickSelectsOneLineAndAQuickSecondClickIsADoubleClick()
	{
		var (_, l) = Make();
		l.AddColumn( "Name" );
		var a = l.AddLine( "a" );
		var b = l.AddLine( "b" );
		VguiEngine.Frame( 0, 0 );
		var rows = new List<int>();
		var doubles = new List<int>();
		l.OnRowSelected = ( _, id, _ ) => rows.Add( id );
		l.DoDoubleClick = ( _, id, _ ) => doubles.Add( id );
		Click( a );
		Assert.True( a.IsLineSelected() );
		Click( b );
		Assert.False( a.IsLineSelected() );
		Assert.True( b.IsSelected() );
		Assert.Equal( new[] { 1, 2 }, rows );
		Assert.Equal( (2, b), l.GetSelectedLine()!.Value );
		Click( b );
		Assert.Equal( new[] { 2 }, doubles );
		Assert.Equal( new[] { 1, 2 }, rows );
	}

	[Fact]
	public void ControlAddsToTheSelectionAndShiftSelectsTheBlock()
	{
		var (_, l) = Make();
		l.AddColumn( "Name" );
		var lines = Enumerable.Range( 0, 4 ).Select( i => l.AddLine( "x" + i ) ).ToArray();
		VguiEngine.Frame( 0, 0 );
		var held = 0;
		input.KeyDownProvider = k => k == held;
		try
		{
			Click( lines[0] );
			held = KEY_LCONTROL;
			Click( lines[2] );
			Assert.Equal( new[] { lines[0], lines[2] }, l.GetSelected() );
			held = KEY_LSHIFT;
			Click( lines[3] ); // from the first selected (sorted position 1) to 4, the old selection cleared
			Assert.Equal( lines, l.GetSelected() );
		}
		finally { input.KeyDownProvider = null; }
	}

	[Fact]
	public void SingleSelectIgnoresTheCursorDragAndARightClickSelectsFirst()
	{
		var (_, l) = Make();
		l.SetMultiSelect( false );
		l.AddColumn( "Name" );
		var a = l.AddLine( "a" );
		var b = l.AddLine( "b" );
		VguiEngine.Frame( 0, 0 );
		(int, DListView_Line)? right = null;
		l.OnRowRightClick = ( _, id, line ) => right = (id, line);
		Click( a );
		l.CallOnClickLine( b ); // OnCursorMoved with the button down: no bClear, single select does nothing
		Assert.True( a.IsLineSelected() );
		Click( b, MOUSE_RIGHT );
		Assert.Equal( (2, b), right );
		Assert.True( b.IsLineSelected() );
		Assert.False( a.IsLineSelected() );
	}

	[Fact]
	public void TheHeaderSortsUpThenDownAndNumbersSortAsNumbers()
	{
		var (_, l) = Make();
		var c = l.AddColumn( "N" );
		l.AddLine( 10.0 );
		l.AddLine( 9.0 );
		l.AddLine( 100.0 );
		l.AddLine( 2.0 );
		VguiEngine.Frame( 0, 0 );
		Click( c.Header );
		Assert.Equal( new[] { "2", "9", "10", "100" }, Order( l, 1 ) );
		Assert.True( c.GetDescending() );
		Click( c.Header ); // within 0.2 s: DLabel's double click, no DoClick
		Assert.Equal( new[] { "2", "9", "10", "100" }, Order( l, 1 ) );
		c.Header.LastClickTime = null; // a pause before the next click
		Click( c.Header );
		Assert.Equal( new[] { "100", "10", "9", "2" }, Order( l, 1 ) );
		Assert.False( c.GetDescending() );
		VguiEngine.Frame( 0, 0 );
		Assert.Equal( 0.0, l.Sorted[0].Y ); // laid out again in the sorted order
		Assert.Equal( 2.0, l.GetLine( 4 )!.GetColumnText( 1 ) ); // the IDs stay
		l.AddLine( "x" ); // a string against numbers: tostring, so the order function is inconsistent and auxsort's path decides
		l.SortByColumn( 1 );
		Assert.Equal( new[] { "2", "9", "10", "100", "x" }, Order( l, 1 ) ); // a separate Python run of lib_table.c gives the same
	}

	[Fact]
	public void TheSortValueWinsAndAPlainColumnDoesNotSort()
	{
		var (_, l) = Make();
		l.SetSortable( false );
		var c = Assert.IsType<DListView_ColumnPlain>( l.AddColumn( "Name" ) );
		l.AddLine( "b" ).SetSortValue( 1, 1.0 );
		l.AddLine( "a" ).SetSortValue( 1, 2.0 );
		c.CallDoClick();
		Assert.Equal( new[] { "b", "a" }, Order( l, 1 ) );
		Assert.False( c.GetDescending() );
		l.SortByColumn( 1, true );
		Assert.Equal( new[] { "a", "b" }, Order( l, 1 ) );
	}

	[Fact]
	public void AScriptsSortByColumnReplacesTheSorting()
	{
		var (_, l) = Make();
		var c = l.AddColumn( "About" );
		l.AddLine( "b" );
		l.AddLine( "a" );
		var calls = 0;
		l.SortByColumnFn = ( _, _, _ ) => calls++; // mylist.SortByColumn = function() end
		c.CallDoClick();
		Assert.Equal( 1, calls );
		Assert.Equal( new[] { "b", "a" }, Order( l, 1 ) );
	}

	[Fact]
	public void RemoveLineTakesItOutOfBothTablesAndClearEmptiesThem()
	{
		var (_, l) = Make();
		l.AddColumn( "Name" );
		var a = l.AddLine( "a" );
		l.AddLine( "b" );
		l.AddLine( "c" );
		l.RemoveLine( 2 );
		Assert.Equal( new[] { 1, 3 }, l.GetLines().Keys.OrderBy( k => k ) );
		Assert.Equal( new[] { "a", "c" }, Order( l, 1 ) );
		Assert.Equal( 4, l.AddLine( "d" ).GetID() );
		l.Clear();
		Assert.Empty( l.GetLines() );
		Assert.Empty( l.Sorted );
		Assert.True( a.IsRemoved );
	}

	[Fact]
	public void TableSortLeavesEqualKeysInLuaJitsOrder()
	{
		// LuaJIT's auxsort on keys 2 1 2 1 (traced by hand from lib_table.c): d b c a, where a stable sort gives b d a c
		var t = new List<(string N, int K)> { ("a", 2), ("b", 1), ("c", 2), ("d", 1) };
		table.sort( t, ( x, y ) => x.K < y.K );
		Assert.Equal( new[] { "d", "b", "c", "a" }, t.Select( v => v.N ) );
	}

	[Fact]
	public void AnOrderFunctionThatIsAlwaysTrueRaisesTheLuaError()
	{
		var t = new List<int> { 1, 2, 3, 4 };
		var e = Assert.Throws<LuaError>( () => table.sort( t, ( _, _ ) => true ) );
		Assert.Equal( "invalid order function for sorting", e.Message );
	}
}

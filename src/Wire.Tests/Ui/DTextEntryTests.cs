using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>vgui/dtextentry.lua on the C++ TextEntry stand-in of VguiEngine: Enter, history, numeric input, the convar, losing the focus.</summary>
public class DTextEntryTests
{
	static (GmodWorld World, DFrame Frame, DTextEntry Entry) Make()
	{
		var w = new GmodWorld( new WireWorld { Game = new FakeWorld() } );
		w.Enter();
		DTextEntry.Register();
		vgui.Roots.Clear();
		vgui.KeyboardFocus = null;
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 100, 100 );
		f.SetSize( 400, 300 );
		f.MakePopup();
		var te = (DTextEntry)vgui.Create( "DTextEntry", f );
		te.SetPos( 10, 40 ); te.SetWide( 100 );
		te.RequestFocus();
		return (w, f, te);
	}

	static void Type( string s ) { foreach ( var c in s ) VguiEngine.KeyTyped( c ); }

	[Fact]
	public void InitSetsTheDefaultsOfDtextentryLua()
	{
		var (_, _, te) = Make();
		Assert.Equal( 20.0, te.H );
		Assert.True( te.GetEnterAllowed() );
		Assert.False( te.GetNumeric() );
		Assert.False( te.GetHistoryEnabled() );
		Assert.True( te.LoseFocusOnClickAway );
		Assert.Equal( "beam", te.Cursor );
		Assert.Equal( "DermaDefault", te.Font );
		Assert.Equal( "TextEntry", te.GetClassName() );
		vgui.KeyboardFocus = null;
	}

	[Fact]
	public void EnterMovesTheFocusOnAndWritesTheConVar()
	{
		var (w, _, te) = Make();
		te.SetConVar( "test_entry" );
		string? value = null;
		te.OnValueChangeFn = ( _, v ) => value = v;
		Type( "42" );
		VguiEngine.KeyPressed( "enter" );
		Assert.Null( vgui.KeyboardFocus ); // self:FocusNext()
		Assert.Equal( "42", w.ClientConVarDefaults["test_entry"] ); // OnEnter -> UpdateConvarValue -> ConVarChanged
		Assert.Equal( "42", value );
	}

	[Fact]
	public void AScriptsOnEnterReplacesTheControlsOwn()
	{
		var (_, _, te) = Make();
		string? entered = null;
		te.OnEnterFn = p => entered = p.GetValue(); // entry.OnEnter = function( self ) ... end
		Type( "abc" );
		VguiEngine.KeyPressed( "enter" );
		Assert.Equal( "abc", entered );
	}

	[Fact]
	public void ANumericEntryRefusesOtherCharacters()
	{
		var (_, _, te) = Make();
		te.SetNumeric( true );
		Type( "1a-2.5x" );
		Assert.Equal( "1-2.5", te.GetText() );
		vgui.KeyboardFocus = null;
	}

	[Fact]
	public void UpAndDownWalkTheHistory()
	{
		var (_, _, te) = Make();
		te.SetHistoryEnabled( true );
		te.AddHistory( "one" );
		te.AddHistory( "two" );
		te.AddHistory( "one" ); // table.RemoveByValue, then to the end
		VguiEngine.KeyPressed( "up" ); // HistoryPos -1 -> #History
		Assert.Equal( "one", te.GetText() );
		Assert.Equal( 3, te.GetCaretPos() );
		VguiEngine.KeyPressed( "up" );
		Assert.Equal( "two", te.GetText() );
		VguiEngine.KeyPressed( "down" );
		VguiEngine.KeyPressed( "down" ); // past the end: 0, the empty line
		Assert.Equal( "", te.GetText() );
		vgui.KeyboardFocus = null;
	}

	[Fact]
	public void SetValueDoesNotTouchTheEntryBeingTypedIn()
	{
		var (_, _, te) = Make();
		Type( "ab" );
		te.SetValue( "zz" );
		Assert.Equal( "ab", te.GetText() );
		vgui.KeyboardFocus = null;
		te.SetValue( "zz" );
		Assert.Equal( "zz", te.GetText() );
	}

	[Fact]
	public void AClickAwayKillsTheFocusThroughTheEditablePanel()
	{
		var (_, f, te) = Make();
		var lost = 0;
		te.OnLoseFocusFn = _ => lost++;
		var label = vgui.Create( "DLabel", f );
		hook.Call( "VGUIMousePressed", label, GmodConst.MOUSE_LEFT ); // TextEntryLoseFocus: the frame is the LuaEditablePanel
		Assert.Null( vgui.KeyboardFocus );
		Assert.Equal( 1, lost );
	}

	[Fact]
	public void SetEditableFalseStopsTyping()
	{
		var (_, _, te) = Make();
		te.SetEditable( false );
		Type( "x" );
		Assert.Equal( "", te.GetText() );
		vgui.KeyboardFocus = null;
	}
}

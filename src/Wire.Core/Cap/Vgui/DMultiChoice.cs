using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Vgui;

// ======================================================================================================================================
// lua/vgui/dmultichoice.lua (CAP's copy of the GMod 10 control)
// ======================================================================================================================================

/*   _
    ( )
   _| |   __   _ __   ___ ___     _ _
 /'_` | /'__`\( '__)/' _ ` _ `\ /'_` )
( (_| |(  ___/| |   | ( ) ( ) |( (_| |
`\__,_)`\____)(_)   (_) (_) (_)`\__,_)

	DMultiChoice

*/

/// <summary>DMultiChoice: a DTextEntry with a drop button opening a DermaMenu of the choices.</summary>
public class DMultiChoice : Panel
{
	// PANEL = {}

	// -- workaround fix
	static object? TextEntryLoseFocus( Panel panel, int mcode )
	{
		var pnl = vgui.GetKeyboardFocus();
		if ( pnl == null ) return null;
		if ( pnl == panel ) return null;
		if ( !pnl.LoseFocusOnClickAway && ( panel["ignorefocus"] is true || panel.GetParent() is { } p1 && p1.IsValid() && p1.GetParent() is { } p2 && p2.IsValid() && p2["ignorefocus"] is true ) ) { pnl.KillFocus(); panel.RequestFocus(); return null; }

		pnl.FocusNext();
		return null;
	}

	/// <summary>The file level hook.Add("VGUIMousePressed", "DMultiChoice.TextEntryLoseFocus", TextEntryLoseFocus) and derma.DefineControl.</summary>
	public static void Register()
	{
		hook.Add( "VGUIMousePressed", "DMultiChoice.TextEntryLoseFocus", a => TextEntryLoseFocus( (Panel)a[0]!, a[1] is int m ? m : 0 ) );
		derma.DefineControl( "DMultiChoice", "", () => new DMultiChoice(), "Panel" );
	}

	public Panel DropButton = null!;
	public DTextEntry TextEntry = null!;
	public DMenu? Menu;
	/// <summary>self.Choices / self.Data (1 based in the Lua: index i is Choices[i - 1]).</summary>
	public new List<string> Choices = new();
	public Dictionary<int, string> Data = new();

	/*---------------------------------------------------------

	---------------------------------------------------------*/
	public override void Init()
	{
		DropButton = vgui.Create( "DButton", this );
		DropButton.SetText( "" );
		DropButton.SetImage( "icon16/bullet_arrow_down.png" );
		DropButton.OnMousePressedHook = ( button, mcode ) => OpenMenu( DropButton );
		DropButton["ignorefocus"] = true;

		// -- from gmod10
		// --self.DropButton = vgui.Create( "DSysButton", self )
		// --self.DropButton:SetType( "down" )
		// --self.DropButton.OnMousePressed = function( button, mcode ) self:OpenMenu( self.DropButton ) end

		TextEntry = (DTextEntry)vgui.Create( "DTextEntry", this );
		TextEntry.LoseFocusOnClickAway = false;
		TextEntry.OnMousePressedHook = ( button, mcode ) => { TextEntry.OnGetFocus(); if ( Menu != null ) { Menu.Remove(); Menu = null; } };

		// Nicer default height
		SetTall( 20 );

		Choices = new();
		Data = new();
	}

	// -- Added for new gmod
	public override bool PaintPanel( double w, double h )
	{
		var panel = this;
		TextEntry.SetSize( panel.GetWide(), panel.GetTall() );

		DropButton.SetSize( panel.GetTall(), panel.GetTall() );
		DropButton.SetPos( panel.GetWide() - panel.GetTall(), 0 );

		DropButton.SetZPos( 1 );
		DropButton.SetDrawBackground( false );
		DropButton.SetDrawBorder( false );

		DropButton.SetTextColor( new WireColor( 30, 100, 200, 255 ) );
		// --self.DropButton:SetTextColorHovered( Color( 50, 150, 255, 255 ) )
		return false;
	}

	public bool GetDisabled() => false;

	public override bool IsMenuOpen()
	{
		return Menu != null && Menu.IsValid() && Menu.IsVisible();
	}
	// --end

	/*---------------------------------------------------------
	   Name: Clear
	---------------------------------------------------------*/
	public new void Clear()
	{
		TextEntry.SetText( "" );
		Choices = new();
		Data = new();

		if ( Menu != null )
		{
			Menu.Remove();
			Menu = null;
		}
	}

	/*---------------------------------------------------------
	   Name: SetText
	---------------------------------------------------------*/
	public override void SetText( string text )
	{
		TextEntry.SetText( text );
	}

	/*---------------------------------------------------------
	   Name: GetOptionText
	---------------------------------------------------------*/
	public string? GetOptionText( int id )
	{
		return id >= 1 && id <= Choices.Count ? Choices[id - 1] : null;
	}

	/*---------------------------------------------------------
	   Name: PerformLayout
	---------------------------------------------------------*/
	public override void PerformLayout()
	{
		derma.SkinHook( "Layout", "MultiChoice", this, W, H );
	}

	/*---------------------------------------------------------
	   Name: ChooseOption
	---------------------------------------------------------*/
	public void ChooseOption( string value, int index )
	{
		if ( Menu != null )
		{
			Menu.Remove();
			Menu = null;
		}

		SetText( value );
		TextEntry.TextConVarChanged( value );

		OnSelect?.Invoke( this, index, value, Data.TryGetValue( index, out var d ) ? d : null );
	}

	/*---------------------------------------------------------
	   Name: ChooseOptionID
	---------------------------------------------------------*/
	public void ChooseOptionID( int index )
	{
		if ( Menu != null )
		{
			Menu.Remove();
			Menu = null;
		}

		var value = GetOptionText( index ) ?? "";
		SetText( value );
		TextEntry.TextConVarChanged( value );

		OnSelect?.Invoke( this, index, value, Data.TryGetValue( index, out var d ) ? d : null );
	}

	/*---------------------------------------------------------
	   Name: OnSelect
	---------------------------------------------------------*/
	/// <summary>PANEL:OnSelect(index, value, data): for override (nil until a script sets it).</summary>
	public new Action<DMultiChoice, int, string, string?>? OnSelect;

	/*---------------------------------------------------------
	   Name: AddChoice
	---------------------------------------------------------*/
	public int AddChoice( string value, string? data = null )
	{
		Choices.Add( value );
		var i = Choices.Count;

		if ( data != null )
		{
			Data[i] = data;
		}

		return i;
	}

	/*---------------------------------------------------------
	   Name: OpenMenu
	---------------------------------------------------------*/
	public void OpenMenu( Panel? pControlOpener = null )
	{
		if ( pControlOpener != null )
		{
			if ( pControlOpener == TextEntry )
			{
				return;
			}
		}

		// Don't do anything if there aren't any options..
		if ( Choices.Count == 0 ) return;

		// If the menu still exists and hasn't been deleted
		// then just close it and don't open a new one.
		if ( Menu != null )
		{
			Menu.Remove();
			Menu = null;
			return;
		}

		Menu = DermaMenu();

		for ( var n = 0; n < Choices.Count; n++ )
		{
			var k = n + 1; var v = Choices[n];
			Menu.AddOption( v, () => ChooseOption( v, k ) );
		}

		var (x, y) = LocalToScreen( 0, GetTall() );

		Menu.SetMinimumWidth( GetWide() );
		Menu.Open( x, y, false, this );
		Menu["ignorefocus"] = true;
	}

	/*---------------------------------------------------------
	   Name: SetConVar
	---------------------------------------------------------*/
	public new void SetConVar( string cvar )
	{
		TextEntry.SetConVar( cvar );
	}

	/*---------------------------------------------------------
	   Name: SetEditable
	---------------------------------------------------------*/
	public new void SetEditable( bool b )
	{
		TextEntry.SetEditable( b );
	}

	/*---------------------------------------------------------
	   Name: OnMousePressed
	---------------------------------------------------------*/
	public override void OnMousePressed( int mcode )
	{
		OpenMenu();
	}

	/*---------------------------------------------------------
	   Name: GenerateExample
	---------------------------------------------------------*/
	public static void GenerateExample( string ClassName, Panel PropertySheet, double Width, double Height )
	{
		var ctrl = (DMultiChoice)vgui.Create( ClassName );
		ctrl.AddChoice( "Some Choice", null );
		ctrl.AddChoice( "Another Choice", null );
		ctrl.SetWide( 150 );

		PropertySheet.AddSheet( ClassName, ctrl, null!, true, true );
	}
}

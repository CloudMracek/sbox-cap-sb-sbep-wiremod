using System;
using System.Collections.Generic;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dtextentry.lua (GMod)
// The C++ TextEntry under it (typing at the caret, the editing keys, AllowInput and OnTextChanged around a typed character, OnLoseFocus
// when the keyboard focus goes) is the engine part: VguiEngine.KeyTyped / KeyPressed and vgui.KeyboardFocus.
// ======================================================================================================================================

/// <summary>DTextEntry: derma.DefineControl("DTextEntry", "A simple TextEntry control", PANEL, "TextEntry").</summary>
public class DTextEntry : Panel
{
	// local PANEL = {}

	const string strAllowedNumericCharacters = "1234567890.-";

	// AccessorFunc( PANEL, "m_bAllowEnter", "EnterAllowed", FORCE_BOOL )
	public bool m_bAllowEnter;
	public void SetEnterAllowed( bool b ) => m_bAllowEnter = b;
	public bool GetEnterAllowed() => m_bAllowEnter;
	// AccessorFunc( PANEL, "m_bUpdateOnType", "UpdateOnType", FORCE_BOOL ) -- Update the convar as we type
	public bool m_bUpdateOnType;
	public void SetUpdateOnType( bool b ) => m_bUpdateOnType = b;
	public bool GetUpdateOnType() => m_bUpdateOnType;
	// AccessorFunc( PANEL, "m_bNumeric", "Numeric", FORCE_BOOL )
	public bool m_bNumeric;
	public void SetNumeric( bool b ) => m_bNumeric = b;
	public bool GetNumeric() => m_bNumeric;
	// AccessorFunc( PANEL, "m_bHistory", "HistoryEnabled", FORCE_BOOL )
	public bool m_bHistory;
	public void SetHistoryEnabled( bool b ) => m_bHistory = b;
	public bool GetHistoryEnabled() => m_bHistory;
	// AccessorFunc( PANEL, "m_bDisableTabbing", "TabbingDisabled", FORCE_BOOL )
	public bool m_bDisableTabbing;
	public void SetTabbingDisabled( bool b ) => m_bDisableTabbing = b;
	public bool GetTabbingDisabled() => m_bDisableTabbing;

	// AccessorFunc( PANEL, "m_FontName", "Font" ) -- Panel.Font (SetFont / GetFont)
	// AccessorFunc( PANEL, "m_bBorder", "DrawBorder" ) -- Panel.DrawBorder
	// AccessorFunc( PANEL, "m_bBackground", "PaintBackground" ) -- Panel.m_bBackground
	// AccessorFunc( PANEL, "m_bBackground", "DrawBackground" ) -- Deprecated

	// AccessorFunc( PANEL, "m_colText", "TextColor" ) -- Panel.TextColor
	// AccessorFunc( PANEL, "m_colHighlight", "HighlightColor" ) -- Panel.m_colHighlight
	// AccessorFunc( PANEL, "m_colCursor", "CursorColor" ) -- Panel.m_colCursor

	// AccessorFunc( PANEL, "m_colPlaceholder", "PlaceholderColor" ) -- Panel.m_colPlaceholder
	// AccessorFunc( PANEL, "m_txtPlaceholder", "PlaceholderText" ) -- Panel.m_txtPlaceholder

	// Derma_Install_Convar_Functions( PANEL ) -- DermaInit.cs

	/// <summary>self.History / self.HistoryPos.</summary>
	public List<string> History = new();
	public double HistoryPos;
	/// <summary>self.Menu: the autocomplete DermaMenu.</summary>
	public DMenu? Menu;

	// The functions a script puts on the instance (entry.OnEnter = function( self ) ... end); they win over the PANEL ones below.
	public Action<DTextEntry>? OnEnterFn, OnLoseFocusFn, OnChangeFn;
	public Action<DTextEntry, string>? OnValueChangeFn;
	public Func<DTextEntry, int, bool?>? OnKeyCodeTypedFn;

	/// <summary>TextEntry (C++): SetMultiline / IsMultiline.</summary>
	public bool m_bMultiline;
	public void SetMultiline( bool b ) => m_bMultiline = b;
	public bool IsMultiline() => m_bMultiline;

	/// <summary>The C++ TextEntry: a text entry takes keyboard and mouse input from its creation.</summary>
	public DTextEntry() { KeyboardInput = true; }

	public override string GetClassName() => "TextEntry";

	public override void Init()
	{
		SetHistoryEnabled( false );
		History = new();
		HistoryPos = 0;

		//
		// We're going to draw these ourselves in
		// the skin system - so disable them here.
		// This will leave it only drawing text.
		//
		SetPaintBorderEnabled( false );
		SetPaintBackgroundEnabled( false );

		//
		// These are Lua side commands
		// Defined above using AccessorFunc
		//
		SetDrawBorder( true );
		SetPaintBackground( true );
		SetEnterAllowed( true );
		SetUpdateOnType( false );
		SetNumeric( false );
		SetAllowNonAsciiCharacters( true );

		// Nicer default height
		SetTall( 20 );

		// Clear keyboard focus when we click away
		LoseFocusOnClickAway = true; // self.m_bLoseFocusOnClickAway

		// Beam Me Up Scotty
		SetCursor( "beam" );

		SetFont( "DermaDefault" );
	}

	public bool IsEditing()
	{
		return this == vgui.GetKeyboardFocus();
	}

	/// <summary>self:OnKeyCodeTyped(code), as the C++ TextEntry calls it: the instance's replacement when a script set one. True: the key is handled.</summary>
	public bool? CallOnKeyCodeTyped( int code ) => OnKeyCodeTypedFn != null ? OnKeyCodeTypedFn( this, code ) : OnKeyCodeTyped( code );

	public virtual bool? OnKeyCodeTyped( int code )
	{
		OnKeyCode( code );

		if ( code == KEY_ENTER && !IsMultiline() && GetEnterAllowed() )
		{
			if ( IsValid( Menu ) )
			{
				Menu!.Remove();
			}

			FocusNext();
			CallOnEnter( GetText() );
			HistoryPos = 0;
		}

		if ( m_bHistory || IsValid( Menu ) )
		{
			if ( code == KEY_UP )
			{
				HistoryPos = HistoryPos - 1;
				UpdateFromHistory();
			}

			if ( code == KEY_DOWN || code == KEY_TAB )
			{
				HistoryPos = HistoryPos + 1;
				UpdateFromHistory();
			}
		}

		return null;
	}

	public virtual void OnKeyCode( int code )
	{
	}

	public override void ApplySchemeSettings()
	{
		SetFontInternal( Font );

		derma.SkinHook( "Scheme", "TextEntry", this, 0, 0 );
	}

	// function PANEL:GetTextColor() return self.m_colText || self:GetSkin().colTextEntryText end -- Panel.GetTextColor (PanelState.cs)
	// function PANEL:GetPlaceholderColor() return self.m_colPlaceholder || self:GetSkin().colTextEntryTextPlaceholder end -- Panel.GetPlaceholderColor
	// function PANEL:GetHighlightColor() return self.m_colHighlight || self:GetSkin().colTextEntryTextHighlight end -- Panel.GetHighlightColor
	// function PANEL:GetCursorColor() return self.m_colCursor || self:GetSkin().colTextEntryTextCursor end -- Panel.GetCursorColor

	public void UpdateFromHistory()
	{
		if ( IsValid( Menu ) )
		{
			UpdateFromMenu();
			return;
		}

		var pos = HistoryPos;
		// -- Is the Pos within bounds?
		if ( pos < 0 ) pos = History.Count;
		if ( pos > History.Count ) pos = 0;

		var text = pos >= 1 && pos <= History.Count && pos == Math.Floor( pos ) ? History[(int)pos - 1] : null; // self.History[ pos ]
		if ( text == null ) text = "";

		SetText( text );
		SetCaretPos( text.Length ); // utf8.len( text )

		CallOnTextChanged();

		HistoryPos = pos;
	}

	public void UpdateFromMenu()
	{
		var pos = HistoryPos;
		var num = Menu!.ChildCount();

		Menu.ClearHighlights();

		if ( pos < 0 ) pos = num;
		if ( pos > num ) pos = 0;

		var item = Menu.GetChild( pos );
		if ( item == null )
		{
			SetText( "" );
			HistoryPos = pos;
			return;
		}

		Menu.HighlightItem( item );

		var txt = item.GetText();

		SetText( txt );
		SetCaretPos( txt.Length ); // utf8.len( txt )

		CallOnTextChanged( true );

		HistoryPos = pos;
	}

	/// <summary>self:OnTextChanged(noMenuRemoval), as the C++ TextEntry calls it after a change: the instance's replacement (<see cref="Panel.OnTextChanged"/>) when a script set one.</summary>
	public void CallOnTextChanged( bool noMenuRemoval = false )
	{
		if ( OnTextChanged != null ) { OnTextChanged( this ); return; }
		OnTextChangedEntry( noMenuRemoval );
	}

	/// <summary>PANEL:OnTextChanged( noMenuRemoval ).</summary>
	public virtual void OnTextChangedEntry( bool noMenuRemoval )
	{
		HistoryPos = 0;

		if ( GetUpdateOnType() )
		{
			UpdateConvarValue();
			CallOnValueChange( GetText() );
		}

		if ( IsValid( Menu ) && !noMenuRemoval )
		{
			Menu!.Remove();
		}

		var tab = GetAutoComplete( GetText() );
		if ( tab != null )
		{
			OpenAutoComplete( tab );
		}

		CallOnChange();
	}

	public void CallOnChange()
	{
		if ( OnChangeFn != null ) { OnChangeFn( this ); return; }
		OnChange();
	}

	public virtual void OnChange()
	{
	}

	public void OpenAutoComplete( List<string>? tab )
	{
		if ( tab == null ) return;
		if ( tab.Count == 0 ) return;

		// -- If we have a modal parent at some level, we gotta parent to
		// -- that or our menu items are not gonna be selectable
		Panel? parent = this;
		while ( IsValid( parent ) && !parent!.IsModal() )
		{
			parent = parent.GetParent();
		}
		if ( !IsValid( parent ) ) parent = this;

		Menu = Gmod.DermaMenu( false, parent );

		foreach ( var v in tab )
		{
			Menu.AddOption( v, () => { SetText( v ); SetCaretPos( v.Length ); RequestFocus(); } ); // utf8.len( v )
		}

		var (x, y) = LocalToScreen( 0, GetTall() );
		Menu.SetMinimumWidth( GetWide() );
		Menu.Open( x, y, true, this );
		Menu.SetPos( x, y );
		Menu.SetMaxHeight( ( Gmod.ScrH() - y ) - 10 );
	}

	public override void OnThink()
	{
		ConVarStringThink( v => SetValue( v ) );
	}

	public override void OnRemove()
	{
		if ( IsValid( Menu ) )
		{
			Menu!.Remove();
		}
	}

	public void CallOnEnter( string val )
	{
		if ( OnEnterFn != null ) { OnEnterFn( this ); return; }
		OnEnter( val );
	}

	public virtual void OnEnter( string val )
	{
		// -- For override
		UpdateConvarValue();
		CallOnValueChange( GetText() );
	}

	public void UpdateConvarValue()
	{
		// -- This only kicks into action if this variable has
		// -- a ConVar associated with it.
		CallConVarChanged( GetValue() );
	}

	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "TextEntry", this, w, h );
		return false;
	}

	public override void PerformLayout()
	{
		derma.SkinHook( "Layout", "TextEntry", this, 0, 0 );
	}

	public new void SetValue( string strValue )
	{
		// -- Don't update if we're typing into it!
		// -- I'm sure a lot of people will want to reverse this behaviour :(
		if ( vgui.GetKeyboardFocus() == this ) return;

		var CaretPos = GetCaretPos();

		SetText( strValue );
		CallOnValueChange( strValue );

		SetCaretPos( CaretPos );
	}

	public void CallOnValueChange( string strValue )
	{
		if ( OnValueChangeFn != null ) { OnValueChangeFn( this, strValue ); return; }
		OnValueChange( strValue );
	}

	public virtual void OnValueChange( string strValue )
	{
		// -- For Override
	}

	public bool CheckNumeric( string strValue )
	{
		// -- Not purely numeric, don't run the check
		if ( !GetNumeric() ) return false;

		// -- God I hope numbers look the same in every language
		if ( !strAllowedNumericCharacters.Contains( strValue, StringComparison.Ordinal ) ) // string.find( strAllowedNumericCharacters, strValue, 1, true )
		{
			// -- Noisy Error?
			return true;
		}

		return false;
	}

	// -- Backwards compatibility. Do not use.
	public override void SetDisabled( bool bDisabled )
	{
		Disabled = bDisabled; // self:SetEnabled( !bDisabled ) (the C++ Panel:SetEnabled)
	}

	public bool GetDisabled()
	{
		return !IsEnabled();
	}

	/// <summary>PANEL:AllowInput( strValue ): true blocks the typed character (the C++ TextEntry asks before inserting it).</summary>
	public virtual bool? AllowInput( string strValue )
	{
		// -- This is layed out like this so you can easily override and
		// -- either keep or remove this numeric check.
		if ( CheckNumeric( strValue ) ) return true;

		return null;
	}

	public void SetEditable( bool b )
	{
		SetKeyboardInputEnabled( b );
		SetMouseInputEnabled( b );
	}

	public void OnGetFocus()
	{
		//
		// These hooks are here for the sake of things like the spawn menu
		// which don't have key focus until you click on one of the text areas.
		//
		// If you make a control for the spawnmenu that requires keyboard input
		// You should have these 3 functions in your panel, so it can handle it.
		//

		hook.Run( "OnTextEntryGetFocus", this );
	}

	/// <summary>self:OnLoseFocus(), as the C++ TextEntry calls it when the keyboard focus goes: the instance's replacement when a script set one.</summary>
	public void CallOnLoseFocus()
	{
		if ( OnLoseFocusFn != null ) { OnLoseFocusFn( this ); return; }
		OnLoseFocus();
	}

	public virtual void OnLoseFocus()
	{
		UpdateConvarValue();

		hook.Call( "OnTextEntryLoseFocus", this ); // hook.Call( "OnTextEntryLoseFocus", nil, self )
	}

	public override void OnMousePressed( int mcode )
	{
		if ( mcode == MOUSE_LEFT )
		{
			OnGetFocus();
		}
	}

	public void AddHistory( string? txt )
	{
		if ( txt == null || txt == "" ) return;

		History.Remove( txt ); // table.RemoveByValue( self.History, txt )
		History.Add( txt );
	}

	public virtual List<string>? GetAutoComplete( string txt )
	{
		// -- for override. Return a table of strings.
		return null;
	}

	public double? GetInt()
	{
		var num = Gmod.tonumber( GetText() );
		if ( num == null ) return null;

		return math.Round( num.Value );
	}

	public double? GetFloat()
	{
		return Gmod.tonumber( GetText() );
	}

	/// <summary>TextEntry:GetValue() (C++): the text.</summary>
	public new string GetValue() => GetText();

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): GAP, the derma example browser (DPropertySheet) is not ported.

	/// <summary>The file level: derma.DefineControl( "DTextEntry", ... ) is vgui.Create's built-in class; the hook.Add below.</summary>
	public static void Register()
	{
		hook.Add( "VGUIMousePressed", "TextEntryLoseFocus", a => { TextEntryLoseFocus( (Panel)a[0]!, a[1] is int m ? m : 0 ); return null; } );
	}

	// --[[---------------------------------------------------------
	// 	Clear the focus when we click away from us..
	// -----------------------------------------------------------]]
	public static void TextEntryLoseFocus( Panel panel, int mcode )
	{
		var textArea = vgui.GetKeyboardFocus();
		if ( textArea == null ) return;
		if ( textArea == panel ) return;
		if ( textArea.IsOurChild( panel ) ) return; // -- Do not lose focus when clicking panels parented to the text entry (Autocomplete DMenu)
		if ( !textArea.LoseFocusOnClickAway ) return; // textArea.m_bLoseFocusOnClickAway

		// -- We gotta find the EdtiablePanel parent and call KillFocus on it
		// -- We do it from the panel clicked, not the KB focus, which is necessary for DTextEntry autocomplete to not break
		Panel? prnt = panel;
		while ( IsValid( prnt ) )
		{
			if ( prnt!.GetClassName() == "EditablePanel" || prnt.GetClassName() == "LuaEditablePanel" )
			{
				prnt.KillFocus();
				return;
			}
			prnt = prnt.GetParent();
		}
	}

	static bool IsValid( Panel? p ) => p != null && p.IsValid() && !p.IsRemoved;
}

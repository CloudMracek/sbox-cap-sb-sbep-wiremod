using System;
using System.Collections.Generic;
using System.Linq;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dcombobox.lua (GMod)
// ======================================================================================================================================

/// <summary>DComboBox: derma.DefineControl("DComboBox", "", PANEL, "DButton").</summary>
public class DComboBox : DButton
{
	// Derma_Hook( PANEL, "Paint", "Paint", "ComboBox" ) -- PaintPanel

	// Derma_Install_Convar_Functions( PANEL ) -- Panel.SetConVar / ConVarName (DermaInit.cs)

	// AccessorFunc( PANEL, "m_bDoSort", "SortItems", FORCE_BOOL )
	public bool m_bDoSort;
	public void SetSortItems( bool b ) => m_bDoSort = b;
	public bool GetSortItems() => m_bDoSort;

	/// <summary>self.DropButton / self.Menu / self.TextEntry (nil here; a control built on this one may set it).</summary>
	public Panel DropButton = null!;
	public DMenu? Menu;
	public Panel? TextEntry;
	/// <summary>self.Choices (1 based in the Lua: index i is Choices[i - 1]) / self.Data / self.ChoiceIcons / self.Spacers (keyed by the Lua index) / self.selected.</summary>
	public List<string> Choices = new();
	public Dictionary<int, object> Data = new();
	public Dictionary<int, string> ChoiceIcons = new();
	public Dictionary<int, bool> Spacers = new();
	public int? selected;

	public override void Init()
	{
		base.Init(); // the DButton base

		// -- Create button
		DropButton = vgui.Create( "DPanel", this );
		DropButton.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "ComboDownArrow", panel, w, h );
		DropButton.SetMouseInputEnabled( false );
		DropButton.ComboBox = this;

		// -- Setup internals
		SetTall( 22 );
		Clear();

		SetContentAlignment( 4 );
		SetTextInset( 8, 0 );
		SetIsMenu( true );
		SetSortItems( true );
	}

	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "ComboBox", this, w, h );
		return false;
	}

	public override void Clear()
	{
		SetText( "" );
		Choices = new();
		Data = new();
		ChoiceIcons = new();
		Spacers = new();
		selected = null;

		CloseMenu();
	}

	public string? GetOptionText( int index )
	{
		return index >= 1 && index <= Choices.Count ? Choices[index - 1] : null;
	}

	public object? GetOptionData( int index )
	{
		return Data.TryGetValue( index, out var d ) ? d : null;
	}

	public object? GetOptionTextByData( object? data )
	{
		foreach ( var (id, dat) in Data )
		{
			if ( LuaEquals( dat, data ) )
			{
				return GetOptionText( id );
			}
		}

		// -- Try interpreting it as a number
		var num = data switch { double d => d, int i => i, string s => tonumber( s ), _ => null };
		foreach ( var (id, dat) in Data )
		{
			if ( num != null && LuaEquals( dat, num.Value ) )
			{
				return GetOptionText( id );
			}
		}

		// -- In case we fail
		return data;
	}

	/// <summary>a == b in Lua: the same type and value (numbers compare as numbers).</summary>
	static bool LuaEquals( object? a, object? b )
	{
		if ( a is double or int or float && b is double or int or float ) return Convert.ToDouble( a ) == Convert.ToDouble( b );
		return Equals( a, b );
	}

	public override void PerformLayout()
	{
		DropButton.SetSize( 15, 15 );
		DropButton.AlignRight( 4 );
		DropButton.CenterVertical();

		// -- Make sure the text color is updated
		base.PerformLayout(); // DButton.PerformLayout( self, w, h )
	}

	public void ChooseOption( string value, int index )
	{
		CloseMenu();
		SetText( value );

		// -- This should really be the here, but it is too late now and convar
		// -- changes are handled differently by different child elements
		// -- self:ConVarChanged( self.Data[ index ] )

		selected = index;
		CallOnSelect( index, value, GetOptionData( index ) );
	}

	public void ChooseOptionID( int index )
	{
		var value = GetOptionText( index );
		ChooseOption( value!, index ); // SetText( nil ) for an index without a choice is a Lua error too
	}

	public int? GetSelectedID()
	{
		return selected;
	}

	public (string? Text, object? Data)? GetSelected()
	{
		if ( selected == null ) return null;

		return (GetOptionText( selected.Value ), GetOptionData( selected.Value ));
	}

	/// <summary>self.OnSelect = function(self, index, value, data): the replacement of a script that reads the data of the choice (<see cref="Panel.OnSelect"/> has no data).</summary>
	public Action<DComboBox, int, string, object?>? OnSelectData;

	/// <summary>self:OnSelect(index, value, data): the instance's replacement (<see cref="Panel.OnSelect"/>, which gets the panel, index and value) when a script set one.</summary>
	public void CallOnSelect( int index, string value, object? data )
	{
		if ( OnSelectData != null ) { OnSelectData( this, index, value, data ); return; }
		if ( OnSelect != null ) { OnSelect( this, index, value ); return; }
		PanelOnSelect( index, value, data );
	}

	public virtual void PanelOnSelect( int index, string value, object? data )
	{
		// -- For override
	}

	public virtual void OnMenuOpened( DMenu menu )
	{
		// -- For override
	}

	public void AddSpacer()
	{
		Spacers[Choices.Count] = true;
	}

	public int AddChoice( string value, object? data = null, bool select = false, string? icon = null )
	{
		Choices.Add( value ); // local index = table.insert( self.Choices, value )
		var index = Choices.Count;

		if ( data != null && data is not false )
		{
			Data[index] = data;
		}

		if ( icon != null )
		{
			ChoiceIcons[index] = icon;
		}

		if ( select )
		{
			ChooseOption( value, index );
		}

		return index;
	}

	/// <summary>
	/// PANEL:RemoveChoice(index): table.remove of Choices and Data (LuaJIT's: the entries after the index move down when #t >= index, nothing happens
	/// otherwise; #Data is its run of keys from 1). GAP: an index below 1 is ignored; LuaJIT would move the whole run down onto it.
	/// </summary>
	public (string? Text, object? Data) RemoveChoice( object? index )
	{
		if ( index is not ( double or int ) ) return (null, null);
		var pos = Convert.ToDouble( index );
		if ( pos < 1 || pos != Math.Floor( pos ) ) return (null, null);
		var i = (int)pos;

		string? text = null;
		if ( Choices.Count >= i ) { text = Choices[i - 1]; Choices.RemoveAt( i - 1 ); }

		object? data = null;
		var len = 0;
		while ( Data.ContainsKey( len + 1 ) ) len++;
		if ( len >= i )
		{
			data = Data[i];
			for ( var k = i + 1; k <= len; k++ ) Data[k - 1] = Data[k];
			Data.Remove( len );
		}
		return (text, data);
	}

	public override bool IsMenuOpen()
	{
		return IsValid( Menu ) && Menu!.IsVisible();
	}

	public void OpenMenu( Panel? pControlOpener = null )
	{
		if ( pControlOpener != null && pControlOpener == TextEntry )
		{
			return;
		}

		// -- Don't do anything if there aren't any options..
		if ( Choices.Count == 0 ) return;

		// -- If the menu still exists and hasn't been deleted
		// -- then just close it and don't open a new one.
		CloseMenu();

		// -- If we have a modal parent at some level, we gotta parent to
		// -- that or our menu items are not gonna be selectable
		Panel? parent = this;
		while ( IsValid( parent ) && !parent!.IsModal() )
		{
			parent = parent.GetParent();
		}
		if ( !IsValid( parent ) ) parent = this;

		Menu = DermaMenu( false, parent );

		if ( GetSortItems() )
		{
			var sorted = new List<(int id, string data, string label)>();
			for ( var k = 1; k <= Choices.Count; k++ )
			{
				var v = Choices[k - 1];
				var val = v; // tostring( v ) --tonumber( v ) || v -- This would make nicer number sorting, but SortedPairsByMemberValue doesn't seem to like number-string mixing
				if ( val.Length > 1 && tonumber( val ) == null && val.StartsWith( "#" ) ) val = language.GetPhrase( val );
				sorted.Add( (k, v, val) );
			}
			foreach ( var (_, v) in table.SortedPairsByMemberValue( sorted.Select( ( e, i ) => KeyValuePair.Create( i + 1, e ) ), e => e.label ) ) // SortedPairsByMemberValue( sorted, "label" )
			{
				var option = Menu.AddOption( v.data, _ => ChooseOption( v.data, v.id ) );
				if ( ChoiceIcons.TryGetValue( v.id, out var icon ) )
				{
					option.SetIcon( icon );
				}
				if ( Spacers.ContainsKey( v.id ) )
				{
					Menu.AddSpacer();
				}
			}
		}
		else
		{
			for ( var k = 1; k <= Choices.Count; k++ )
			{
				var v = Choices[k - 1]; var kk = k;
				var option = Menu.AddOption( v, _ => ChooseOption( v, kk ) );
				if ( ChoiceIcons.TryGetValue( k, out var icon ) )
				{
					option.SetIcon( icon );
				}
				if ( Spacers.ContainsKey( k ) )
				{
					Menu.AddSpacer();
				}
			}
		}

		var (x, y) = LocalToScreen( 0, GetTall() );

		Menu.SetMinimumWidth( GetWide() );
		Menu.Open( x, y, false, this );

		OnMenuOpened( Menu );
	}

	public void CloseMenu()
	{
		if ( IsValid( Menu ) )
		{
			Menu!.Remove();
		}

		Menu = null;
	}

	// -- This really should use a convar change hook
	public void CheckConVarChanges()
	{
		if ( ConVarName == null ) return;

		var strValue = GetConVarString( ConVarName );
		if ( m_strConVarValue == strValue ) return;

		m_strConVarValue = strValue;

		SetValue( Convert.ToString( GetOptionTextByData( m_strConVarValue ), System.Globalization.CultureInfo.InvariantCulture ) ?? "" );
	}

	public override void OnThink()
	{
		CheckConVarChanges();
	}

	public new void SetValue( string strValue )
	{
		SetText( strValue );
	}

	public override void PanelDoClick()
	{
		if ( IsMenuOpen() )
		{
			CloseMenu(); return;
		}

		OpenMenu();
	}

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): the Derma example browser, not ported.
}

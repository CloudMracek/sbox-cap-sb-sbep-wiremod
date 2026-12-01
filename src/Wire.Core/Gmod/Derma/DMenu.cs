using System;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dmenu.lua (GMod)
// ======================================================================================================================================

/// <summary>DMenu: derma.DefineControl("DMenu", "A Menu", PANEL, "DScrollPanel").</summary>
public class DMenu : DScrollPanel
{
	// AccessorFunc( PANEL, "m_bBorder",			"DrawBorder" ) -- Panel.DrawBorder
	// AccessorFunc( PANEL, "m_bDeleteSelf",		"DeleteSelf" )
	// AccessorFunc( PANEL, "m_iMinimumWidth",		"MinimumWidth" )
	// AccessorFunc( PANEL, "m_bDrawColumn",		"DrawColumn" ) -- Panel.m_bDrawColumn
	// AccessorFunc( PANEL, "m_iMaxHeight",		"MaxHeight" )
	public bool m_bDeleteSelf;
	public double m_iMinimumWidth, m_iMaxHeight;
	public void SetDeleteSelf( bool b ) => m_bDeleteSelf = b;
	public bool GetDeleteSelf() => m_bDeleteSelf;
	public void SetMinimumWidth( double w ) => m_iMinimumWidth = w;
	public double GetMinimumWidth() => m_iMinimumWidth;
	public void SetMaxHeight( double h ) => m_iMaxHeight = h;
	public double GetMaxHeight() => m_iMaxHeight;

	// AccessorFunc( PANEL, "m_pOpenSubMenu",		"OpenSubMenu" )
	public DMenu? m_pOpenSubMenu;
	public void SetOpenSubMenu( DMenu? m ) => m_pOpenSubMenu = m;
	public DMenu? GetOpenSubMenu() => m_pOpenSubMenu;

	public override void Init()
	{
		base.Init(); // the DScrollPanel base

		SetIsMenu( true );
		SetDrawBorder( true );
		SetPaintBackground( true );
		SetMinimumWidth( 100 );
		SetDrawOnTop( true );
		SetMaxHeight( ScrH() * 0.9 );
		SetDeleteSelf( true );

		SetPadding( 0 );

		// -- Automatically remove this panel when menus are to be closed
		RegisterDermaMenuForClose( this );
	}

	public void AddPanel( Panel pnl )
	{
		AddItem( pnl );
		pnl.ParentMenu = this;
	}

	public DMenuOption AddOption( string strText, Action<Panel>? funcFunction = null )
	{
		var pnl = (DMenuOption)vgui.Create( "DMenuOption", this );
		pnl.SetMenu( this );
		pnl.SetText( strText );
		if ( funcFunction != null ) pnl.DoClick = funcFunction;

		AddPanel( pnl );

		return pnl;
	}

	public DMenuOptionCVar AddCVar( string strText, string convar, string on, string off, Action<Panel>? funcFunction = null )
	{
		var pnl = (DMenuOptionCVar)vgui.Create( "DMenuOptionCVar", this );
		pnl.SetMenu( this );
		pnl.SetText( strText );
		if ( funcFunction != null ) pnl.DoClick = funcFunction;

		pnl.SetConVar( convar );
		pnl.SetValueOn( on );
		pnl.SetValueOff( off );

		AddPanel( pnl );

		return pnl;
	}

	public Panel AddSpacer()
	{
		var pnl = vgui.Create( "DPanel", this );
		pnl.PaintFunc = ( p, w, h ) =>
		{
			derma.SkinHook( "Paint", "MenuSpacer", p, w, h );
		};

		pnl.SetTall( 1 );
		AddPanel( pnl );

		return pnl;
	}

	public (DMenu SubMenu, DMenuOption pnl) AddSubMenu( string strText, Action<Panel>? funcFunction = null )
	{
		var pnl = (DMenuOption)vgui.Create( "DMenuOption", this );
		var SubMenu = pnl.AddSubMenu();

		pnl.SetText( strText );
		if ( funcFunction != null ) pnl.DoClick = funcFunction;

		AddPanel( pnl );

		return (SubMenu, pnl);
	}

	public void Hide()
	{
		var openmenu = GetOpenSubMenu();
		if ( openmenu != null )
		{
			openmenu.Hide();
		}

		SetVisible( false );
		SetOpenSubMenu( null );
	}

	public void OpenSubMenu( Panel item, DMenu? menu )
	{
		// -- Do we already have a menu open?
		var openmenu = GetOpenSubMenu();
		if ( IsValid( openmenu ) && openmenu!.IsVisible() )
		{
			// -- Don't open it again!
			if ( menu != null && openmenu == menu ) return;

			// -- Close it!
			CloseSubMenu( openmenu );
		}

		if ( !IsValid( menu ) ) return;

		var (x, y) = item.LocalToScreen( GetWide(), 0 );
		menu!.Open( x - 3, y, false, item );

		SetOpenSubMenu( menu );
	}

	public void CloseSubMenu( DMenu menu )
	{
		menu.Hide();
		SetOpenSubMenu( null );
	}

	public override bool PaintPanel( double w, double h )
	{
		if ( !GetPaintBackground() ) return false;

		derma.SkinHook( "Paint", "Menu", this, w, h );
		return true;
	}

	public int ChildCount()
	{
		return GetCanvas().GetChildren().Length;
	}

	/// <summary>DMenu:GetChild(num): GetChildren()[num], 1 based; nil for any other key.</summary>
	public Panel? GetChild( double num )
	{
		var children = GetCanvas().GetChildren();
		return num >= 1 && num <= children.Length && num == Math.Floor( num ) ? children[(int)num - 1] : null;
	}

	public override void PerformLayout()
	{
		var minW = GetMinimumWidth();

		// -- Find the widest one
		foreach ( var pnl in GetCanvas().GetChildren() )
		{
			pnl.InvalidateLayout( true );
			minW = Math.Max( minW, pnl.GetWide() );
		}

		SetWide( minW );

		double y = 0; // -- for padding

		foreach ( var pnl in GetCanvas().GetChildren() )
		{
			pnl.SetWide( minW );
			pnl.SetPos( 0, y );
			pnl.InvalidateLayout( true );

			y = y + pnl.GetTall();
		}

		y = Math.Min( y, GetMaxHeight() );

		SetTall( y );

		derma.SkinHook( "Layout", "Menu", this );

		base.PerformLayout(); // DScrollPanel.PerformLayout( self, minW, h )
	}

	// --[[---------------------------------------------------------
	// 	Open - Opens the menu.
	// 	x and y are optional, if they're not provided the menu
	// 		will appear at the cursor.
	// -----------------------------------------------------------]]
	public void Open( double? x = null, double? y = null, bool skipanimation = false, Panel? ownerpanel = null )
	{
		RegisterDermaMenuForClose( this );

		var maunal = x != null && y != null;

		var X = x ?? gui.MouseX();
		var Y = y ?? gui.MouseY();

		double OwnerHeight = 0;
		double OwnerWidth = 0;

		if ( ownerpanel != null )
		{
			(OwnerWidth, OwnerHeight) = ownerpanel.GetSize();
		}

		InvalidateLayout( true );

		var w = GetWide();
		var h = GetTall();

		SetSize( w, h );

		if ( Y + h > ScrH() ) Y = ( maunal ? ScrH() : ( Y + OwnerHeight ) ) - h;
		if ( X + w > ScrW() ) X = ( maunal ? ScrW() : X ) - w;
		if ( Y < 1 ) Y = 1;
		if ( X < 1 ) X = 1;

		var p = GetParent();
		if ( IsValid( p ) && p!.IsModal() )
		{
			// -- Can't popup while we are parented to a modal panel
			// -- We will end up behind the modal panel in that case

			(X, Y) = p.ScreenToLocal( X, Y );

			// -- We have to reclamp the values
			if ( Y + h > p.GetTall() ) Y = p.GetTall() - h;
			if ( X + w > p.GetWide() ) X = p.GetWide() - w;
			if ( Y < 1 ) Y = 1;
			if ( X < 1 ) X = 1;

			SetPos( X, Y );
		}
		else
		{
			SetPos( X, Y );

			// -- Popup!
			MakePopup();
		}

		// -- Make sure it's visible!
		SetVisible( true );

		// -- Keep the mouse active while the menu is visible.
		SetKeyboardInputEnabled( false );
	}

	// --
	// -- Called by DMenuOption
	// --
	public void OptionSelectedInternal( DMenuOption option )
	{
		CallOptionSelected( option, option.GetText() );
	}

	/// <summary>menu.OptionSelected = function( self, option, text ): the instance's replacement.</summary>
	public Action<DMenu, DMenuOption, string>? OptionSelectedFn;
	public void CallOptionSelected( DMenuOption option, string text )
	{
		if ( OptionSelectedFn != null ) { OptionSelectedFn( this, option, text ); return; }
		OptionSelected( option, text );
	}

	public virtual void OptionSelected( DMenuOption option, string text )
	{
		// -- For override
	}

	public void ClearHighlights()
	{
		foreach ( var pnl in GetCanvas().GetChildren() )
		{
			pnl.Highlight = false; // pnl.Highlight = nil
		}
	}

	public void HighlightItem( Panel item )
	{
		foreach ( var pnl in GetCanvas().GetChildren() )
		{
			if ( pnl == item )
			{
				pnl.Highlight = true;
			}
		}
	}

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): the Derma example browser, not ported.
}

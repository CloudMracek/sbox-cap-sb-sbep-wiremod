using System;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dmenuoption.lua (GMod)
// ======================================================================================================================================

/// <summary>DMenuOption: derma.DefineControl("DMenuOption", "Menu Option Line", PANEL, "DButton").</summary>
public class DMenuOption : DButton
{
	// AccessorFunc( PANEL, "m_pMenu", "Menu" )
	// AccessorFunc( PANEL, "m_bChecked", "Checked" ) -- Panel.Checked
	// AccessorFunc( PANEL, "m_bCheckable", "IsCheckable" )
	// AccessorFunc( PANEL, "m_bRadio", "Radio" ) -- Panel.m_bRadio
	public DMenu? m_pMenu;
	public void SetMenu( DMenu? m ) => m_pMenu = m;
	public DMenu? GetMenu() => m_pMenu;
	public bool m_bCheckable;
	public void SetIsCheckable( bool b ) => m_bCheckable = b;
	public bool GetIsCheckable() => m_bCheckable;

	/// <summary>self.SubMenu / self.SubMenuArrow / self.m_MenuClicking.</summary>
	public DMenu? SubMenu;
	public Panel? SubMenuArrow;
	public bool m_MenuClicking;

	public override void Init()
	{
		base.Init(); // the DButton base

		SetContentAlignment( 4 );
		SetTextInset( 32, 0 ); // -- Room for icon on left
		SetChecked( false );
	}

	public void SetSubMenu( DMenu menu )
	{
		SubMenu = menu;

		if ( !IsValid( SubMenuArrow ) )
		{
			SubMenuArrow = vgui.Create( "DPanel", this );
			SubMenuArrow.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "MenuRightArrow", panel, w, h );
		}
	}

	public DMenu AddSubMenu()
	{
		var SubMenu = DermaMenu( true, this );
		SubMenu.SetVisible( false );
		SubMenu.SetParent( this );

		SetSubMenu( SubMenu );

		return SubMenu;
	}

	public override void OnCursorEntered()
	{
		if ( IsValid( ParentMenu ) )
		{
			ParentMenu!.OpenSubMenu( this, SubMenu );
			return;
		}

		( (DMenu)GetParent()! ).OpenSubMenu( this, SubMenu ); // a Lua error (no OpenSubMenu) unless the parent is a DMenu
	}

	public override void OnCursorExited()
	{
	}

	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "MenuOption", this, w, h );

		// --
		// -- Draw the button text
		// --
		return false;
	}

	public override void OnMousePressed( int mousecode )
	{
		m_MenuClicking = true;

		base.OnMousePressed( mousecode ); // DButton.OnMousePressed( self, mousecode )
	}

	public override void OnMouseReleased( int mousecode )
	{
		base.OnMouseReleased( mousecode ); // DButton.OnMouseReleased( self, mousecode )

		if ( m_MenuClicking && mousecode == MOUSE_LEFT && IsEnabled() )
		{
			m_MenuClicking = false;
			CloseDermaMenus();
		}
	}

	public override void PanelDoRightClick()
	{
		if ( GetIsCheckable() )
		{
			ToggleCheck();
		}
	}

	public override void DoClickInternal()
	{
		if ( GetIsCheckable() )
		{
			ToggleCheck();
		}

		if ( m_pMenu != null )
		{
			m_pMenu.OptionSelectedInternal( this );
		}
	}

	public void ToggleCheck()
	{
		if ( GetRadio() )
		{
			if ( GetChecked() ) return;

			var menu = GetMenu()!.GetCanvas();

			foreach ( var pnl in menu.GetChildren() ) // pairs( menu:GetChildren() )
			{
				pnl.SetChecked( false );
			}
		}

		SetChecked( !GetChecked() );
	}

	public override void SetChecked( bool b )
	{
		if ( GetChecked() != b )
		{
			OnChecked( b );
		}

		Checked = b; // self.m_bChecked = b
	}

	public virtual void OnChecked( bool b )
	{
	}

	public override void PerformLayout()
	{
		var (contentW, contentH) = GetContentSize();
		var w = Math.Max( GetParent()!.GetWide(), contentW + 30 );

		SetSize( w, 22 );

		if ( IsValid( SubMenuArrow ) )
		{
			SubMenuArrow!.SetSize( 15, 15 );
			SubMenuArrow.CenterVertical();
			SubMenuArrow.AlignRight( 4 );
		}

		base.PerformLayout(); // DButton.PerformLayout( self, w, h )
	}

	public override void UpdateColours( SkinDefault skin )
	{
		// -- If not hovered, but pressed down, choose a different color from the background!
		if ( !Hovered && ( IsDown() || m_bSelected ) ) { SetTextStyleColor( skin.Colours.Button.Hover ); return; }

		// -- Call the default action
		base.UpdateColours( skin ); // DButton.UpdateColours( self, skin )
	}

	// function PANEL:GenerateExample(): -- Do nothing!
}

using System;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dframe.lua (GMod)
// ======================================================================================================================================

/// <summary>DFrame: derma.DefineControl("DFrame", "A simple window", PANEL, "EditablePanel").</summary>
public class DFrame : Panel
{
	/// <summary>A Lua table on EditablePanel.</summary>
	public override string GetClassName() => "LuaEditablePanel";

	// AccessorFunc( PANEL, "m_bIsMenuComponent", "IsMenu", FORCE_BOOL )
	// AccessorFunc( PANEL, "m_bDraggable", "Draggable", FORCE_BOOL ) -- Panel.Draggable
	// AccessorFunc( PANEL, "m_bSizable", "Sizable", FORCE_BOOL ) -- Panel.Sizable
	// AccessorFunc( PANEL, "m_bScreenLock", "ScreenLock", FORCE_BOOL )
	// AccessorFunc( PANEL, "m_bDeleteOnClose", "DeleteOnClose", FORCE_BOOL ) -- Panel.DeleteOnClose
	// AccessorFunc( PANEL, "m_bPaintShadow", "PaintShadow", FORCE_BOOL ) -- Panel.m_bPaintShadow
	public bool m_bScreenLock; // m_bIsMenuComponent: Panel.m_bIsMenuComponent
	public void SetIsMenu( bool b ) => m_bIsMenuComponent = b;
	public bool GetIsMenu() => m_bIsMenuComponent;
	public bool GetDraggable() => Draggable;
	public bool GetSizable() => Sizable;
	public void SetScreenLock( bool b ) => m_bScreenLock = b;
	public bool GetScreenLock() => m_bScreenLock;
	// SetDeleteOnClose: Panel.SetDeleteOnClose
	public bool GetDeleteOnClose() => DeleteOnClose;

	// AccessorFunc( PANEL, "m_iMinWidth", "MinWidth", FORCE_NUMBER )
	// AccessorFunc( PANEL, "m_iMinHeight", "MinHeight", FORCE_NUMBER )
	public double m_iMinWidth, m_iMinHeight;
	public void SetMinWidth( double v ) => m_iMinWidth = v;
	public double GetMinWidth() => m_iMinWidth;
	public void SetMinHeight( double v ) => m_iMinHeight = v;
	public double GetMinHeight() => m_iMinHeight;

	// AccessorFunc( PANEL, "m_bBackgroundBlur", "BackgroundBlur", FORCE_BOOL ) -- Panel.BackgroundBlur
	public bool GetBackgroundBlur() => BackgroundBlur;

	public DButton btnClose = null!, btnMaxim = null!, btnMinim = null!;
	public DLabel lblTitle = null!;
	public DImage? imgIcon;
	public double m_fCreateTime;
	/// <summary>self.Dragging / self.Sizing: { mouse - pos } while the frame is dragged / sized; nil otherwise.</summary>
	public (double, double)? Dragging, Sizing;

	public override void Init()
	{
		SetFocusTopLevel( true );

		// --self:SetCursor( "sizeall" )

		SetPaintShadow( true );

		btnClose = (DButton)vgui.Create( "DButton", this );
		btnClose.SetText( "" );
		btnClose.DoClick = button => Close();
		btnClose.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "WindowCloseButton", panel, w, h );

		btnMaxim = (DButton)vgui.Create( "DButton", this );
		btnMaxim.SetText( "" );
		btnMaxim.DoClick = button => Close();
		btnMaxim.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "WindowMaximizeButton", panel, w, h );
		btnMaxim.SetEnabled( false );

		btnMinim = (DButton)vgui.Create( "DButton", this );
		btnMinim.SetText( "" );
		btnMinim.DoClick = button => Close();
		btnMinim.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "WindowMinimizeButton", panel, w, h );
		btnMinim.SetEnabled( false );

		lblTitle = (DLabel)vgui.Create( "DLabel", this );
		lblTitle.UpdateColoursFn = ( label, skin ) =>
		{
			if ( IsActive() ) { label.SetTextStyleColor( skin.Colours.Window.TitleActive ); return; }

			label.SetTextStyleColor( skin.Colours.Window.TitleInactive );
		};

		SetDraggable( true );
		SetSizable( false );
		SetScreenLock( false );
		SetDeleteOnClose( true );
		SetTitle( "Window" );

		SetMinWidth( 50 );
		SetMinHeight( 50 );

		// -- This turns off the engine drawing
		SetPaintBackgroundEnabled( false );
		SetPaintBorderEnabled( false );

		m_fCreateTime = SysTime();

		DockPadding( 5, 24 + 5, 5, 5 );
	}

	public override void ShowCloseButton( bool bShow )
	{
		CloseButton = bShow;
		btnClose.SetVisible( bShow );
		btnMaxim.SetVisible( bShow );
		btnMinim.SetVisible( bShow );
	}

	public string GetTitle()
	{
		return lblTitle.GetText();
	}

	public override void SetTitle( string strTitle )
	{
		Title = strTitle;
		lblTitle.SetText( strTitle );
	}

	public override void Close()
	{
		SetVisible( false );

		if ( GetDeleteOnClose() )
		{
			Remove();
		}

		OnClose();
	}

	// function PANEL:OnClose() end -- Panel.OnClose

	public override void Center()
	{
		InvalidateLayout( true );
		CenterVertical();
		CenterHorizontal();
	}

	public override bool IsActive()
	{
		if ( HasFocus() ) return true;
		if ( vgui.FocusedHasParent( this ) ) return true;

		return false;
	}

	public void SetIcon( string? str )
	{
		if ( str == null && imgIcon != null && imgIcon.IsValid() )
		{
			imgIcon.Remove(); return; // -- We are instructed to get rid of the icon, do it and bail.
		}

		if ( imgIcon == null || !imgIcon.IsValid() )
		{
			imgIcon = (DImage)vgui.Create( "DImage", this );
		}

		if ( imgIcon != null && imgIcon.IsValid() )
		{
			imgIcon.SetMaterial( Material( str! ) );
		}
	}

	public override void OnThink()
	{
		var mousex = Math.Clamp( gui.MouseX(), 1, ScrW() - 1 );
		var mousey = Math.Clamp( gui.MouseY(), 1, ScrH() - 1 );

		if ( Dragging is { } dragging )
		{
			var x = mousex - dragging.Item1;
			var y = mousey - dragging.Item2;

			// -- Lock to screen bounds if screenlock is enabled
			if ( GetScreenLock() )
			{
				x = Math.Clamp( x, 0, ScrW() - GetWide() );
				y = Math.Clamp( y, 0, ScrH() - GetTall() );
			}

			SetPos( x, y );
		}

		if ( Sizing is { } sizing )
		{
			var x = mousex - sizing.Item1;
			var y = mousey - sizing.Item2;
			var (px, py) = GetPos();

			if ( x < m_iMinWidth ) x = m_iMinWidth; else if ( x > ScrW() - px && GetScreenLock() ) x = ScrW() - px;
			if ( y < m_iMinHeight ) y = m_iMinHeight; else if ( y > ScrH() - py && GetScreenLock() ) y = ScrH() - py;

			SetSize( x, y );
			SetCursor( "sizenwse" );
			return;
		}

		var (screenX, screenY) = LocalToScreen( 0, 0 );

		if ( Hovered && Sizable && mousex > ( screenX + GetWide() - 20 ) && mousey > ( screenY + GetTall() - 20 ) )
		{
			SetCursor( "sizenwse" );
			return;
		}

		if ( Hovered && GetDraggable() && mousey < ( screenY + 24 ) )
		{
			SetCursor( "sizeall" );
			return;
		}

		SetCursor( "arrow" );

		// -- Don't allow the frame to go higher than 0
		if ( Y < 0 )
		{
			SetPos( X, 0 );
		}
	}

	public override bool PaintPanel( double w, double h )
	{
		if ( BackgroundBlur )
		{
			Derma_DrawBackgroundBlur( this, m_fCreateTime );
		}

		derma.SkinHook( "Paint", "Frame", this, w, h );
		return true;
	}

	public override void OnMousePressed( int mcode )
	{
		var (screenX, screenY) = LocalToScreen( 0, 0 );

		if ( Sizable && gui.MouseX() > ( screenX + GetWide() - 20 ) && gui.MouseY() > ( screenY + GetTall() - 20 ) )
		{
			Sizing = (gui.MouseX() - GetWide(), gui.MouseY() - GetTall());
			MouseCapture( true );
			return;
		}

		if ( GetDraggable() && gui.MouseY() < ( screenY + 24 ) )
		{
			Dragging = (gui.MouseX() - X, gui.MouseY() - Y);
			MouseCapture( true );
			return;
		}
	}

	public override void OnMouseReleased( int mcode )
	{
		Dragging = null;
		Sizing = null;
		MouseCapture( false );
	}

	public override void PerformLayout()
	{
		// -- Addons make me sad
		var w = GetWide();

		double titlePush = 0;

		if ( imgIcon != null && imgIcon.IsValid() )
		{
			imgIcon.SetPos( 5, 5 );
			imgIcon.SetSize( 16, 16 );
			titlePush = 16;
		}

		btnClose.SetPos( w - 31 - 4, 0 );
		btnClose.SetSize( 31, 24 );

		btnMaxim.SetPos( w - 31 * 2 - 4, 0 );
		btnMaxim.SetSize( 31, 24 );

		btnMinim.SetPos( w - 31 * 3 - 4, 0 );
		btnMinim.SetSize( 31, 24 );

		lblTitle.SetPos( 8 + titlePush, 2 );
		lblTitle.SetSize( w - 25 - titlePush, 20 );
	}
}

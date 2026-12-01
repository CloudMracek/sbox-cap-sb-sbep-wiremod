using System;
using System.Linq;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dlabel.lua (GMod)
// ======================================================================================================================================

/// <summary>DLabel: derma.DefineControl("DLabel", "A Label", PANEL, "Label").</summary>
public class DLabel : Panel
{
	/// <summary>A Lua table on the C++ Label.</summary>
	public override string GetClassName() => "Label";

	// AccessorFunc( PANEL, "m_colText", "TextColor" ) -- TextColor (the default value is nil)
	// AccessorFunc( PANEL, "m_colTextStyle", "TextStyleColor" )
	public WireColor? m_colTextStyle;
	// AccessorFunc( PANEL, "m_FontName", "Font" ) -- Font

	// AccessorFunc( PANEL, "m_bDoubleClicking", "DoubleClickingEnabled", FORCE_BOOL )
	// AccessorFunc( PANEL, "m_bAutoStretchVertical", "AutoStretchVertical", FORCE_BOOL )
	// AccessorFunc( PANEL, "m_bIsMenuComponent", "IsMenu", FORCE_BOOL )
	public bool m_bDoubleClicking, m_bAutoStretchVertical; // m_bIsMenuComponent: Panel.m_bIsMenuComponent

	// AccessorFunc( PANEL, "m_bBackground", "PaintBackground", FORCE_BOOL ) -- Panel.m_bBackground
	// AccessorFunc( PANEL, "m_bBackground", "DrawBackground", FORCE_BOOL ) -- deprecated, see line above
	// AccessorFunc( PANEL, "m_bDisabled", "Disabled", FORCE_BOOL ) -- deprecated, use SetEnabled/IsEnabled isntead -- Panel.Disabled

	// AccessorFunc( PANEL, "m_bIsToggle", "IsToggle", FORCE_BOOL )
	// AccessorFunc( PANEL, "m_bToggle", "Toggle", FORCE_BOOL ) -- Panel.m_bToggle
	public bool m_bIsToggle;

	// AccessorFunc( PANEL, "m_bBright", "Bright", FORCE_BOOL )
	// AccessorFunc( PANEL, "m_bDark", "Dark", FORCE_BOOL )
	// AccessorFunc( PANEL, "m_bHighlight", "Highlight", FORCE_BOOL ) -- Panel.Highlight
	public bool m_bBright, m_bDark;

	public void SetTextStyleColor( WireColor c ) => m_colTextStyle = c;
	public WireColor? GetTextStyleColor() => m_colTextStyle;
	public string GetFont() => Font;
	public void SetDoubleClickingEnabled( bool b ) => m_bDoubleClicking = b;
	public bool GetDoubleClickingEnabled() => m_bDoubleClicking;
	public void SetAutoStretchVertical( bool b ) => m_bAutoStretchVertical = b;
	public bool GetAutoStretchVertical() => m_bAutoStretchVertical;
	public void SetIsMenu( bool b ) => m_bIsMenuComponent = b;
	public bool GetIsMenu() => m_bIsMenuComponent;
	public bool GetDisabled() => Disabled;
	public void SetIsToggle( bool b ) => m_bIsToggle = b;
	public bool GetIsToggle() => m_bIsToggle;
	public bool GetBright() => m_bBright;
	public bool GetDark() => m_bDark;
	public void SetHighlight( bool b ) => Highlight = b;
	public bool GetHighlight() => Highlight;
	/// <summary>m_colText: nil while TextColor holds its default value.</summary>
	public WireColor? GetTextColorField() => TextColor.Equals( default( WireColor ) ) ? null : TextColor;

	/// <summary>self.LastClickTime.</summary>
	public double? LastClickTime;
	/// <summary>self.UpdateColours = function(label, skin): the replacement a script (DFrame's lblTitle) puts on the instance.</summary>
	public Action<DLabel, SkinDefault>? UpdateColoursFn;
	/// <summary>self.DoMiddleClick / self.DoDoubleClick = function(self): the replacements a script puts on the instance.</summary>
	public Action<Panel>? DoMiddleClickFn, DoDoubleClickFn;
	/// <summary>self.OnToggled = function(self, bool).</summary>
	public Action<Panel, bool>? OnToggledFn;

	public override void Init()
	{
		SetIsToggle( false );
		SetToggle( false );
		SetEnabled( true );
		SetMouseInputEnabled( false );
		SetKeyboardInputEnabled( false );
		SetDoubleClickingEnabled( true );

		// -- Nicer default height
		SetTall( 20 );

		// -- This turns off the engine drawing
		SetPaintBackgroundEnabled( false );
		SetPaintBorderEnabled( false );

		SetFont( "DermaDefault" );
	}

	public override void SetFont( string strFont )
	{
		Font = strFont;
		SetFontInternal( Font );
		ApplySchemeSettings();
	}

	public override void SetTextColor( WireColor clr )
	{
		TextColor = clr;
		UpdateFGColor();
	}
	// PANEL.SetColor = PANEL.SetTextColor
	public override void SetColor( WireColor clr ) => SetTextColor( clr );

	/// <summary>DLabel:GetColor(): self.m_colText || self.m_colTextStyle.</summary>
	public new WireColor? GetColor() => GetTextColorField() ?? m_colTextStyle;

	public void UpdateFGColor()
	{
		var col = GetTextStyleColor();
		if ( GetTextColorField() != null ) col = GetTextColorField();

		if ( col is not { } c ) return;

		SetFGColor( c.R, c.G, c.B, c.A );
	}

	public new void Toggle()
	{
		if ( !GetIsToggle() ) return;

		SetToggle( !GetToggle() );
		OnToggled( GetToggle() );
	}

	public override void SetDisabled( bool bDisabled )
	{
		var changed = Disabled != bDisabled;
		Disabled = bDisabled;
		if ( changed )
		{
			InvalidateLayout();
		}
	}

	// function PANEL:SetEnabled( bEnabled ) self:SetDisabled( !bEnabled ) -- Panel.SetEnabled
	// function PANEL:IsEnabled() return !self:GetDisabled() -- Panel.IsEnabled

	public void SetDark( bool bDark )
	{
		m_bDark = bDark;
		if ( bDark ) m_bBright = false;
	}
	public void SetBright( bool bBright )
	{
		m_bBright = bBright;
		if ( bBright ) m_bDark = false;
	}

	/// <summary>Color:Lerp(target, frac) (color.lua): every channel, alpha too.</summary>
	protected static WireColor ColorLerp( WireColor from, WireColor target, double frac )
		=> new( Lerp( frac, from.R, target.R ), Lerp( frac, from.G, target.G ), Lerp( frac, from.B, target.B ), Lerp( frac, from.A, target.A ) );

	/// <summary>self:UpdateColours(skin): the instance replacement when a script set one.</summary>
	public void CallUpdateColours( SkinDefault skin )
	{
		if ( UpdateColoursFn != null ) UpdateColoursFn( this, skin );
		else UpdateColours( skin );
	}

	public virtual void UpdateColours( SkinDefault skin )
	{
		var gray = new WireColor( 128, 128, 128, 128 );
		double frac = 0;
		if ( !IsEnabled() ) frac = 0.75;

		if ( GetHighlight() ) { SetTextStyleColor( ColorLerp( skin.Colours.Label.Highlight, gray, frac ) ); return; }
		if ( GetBright() ) { SetTextStyleColor( ColorLerp( skin.Colours.Label.Bright, gray, frac ) ); return; }
		if ( GetDark() ) { SetTextStyleColor( ColorLerp( skin.Colours.Label.Dark, gray, frac ) ); return; }

		SetTextStyleColor( ColorLerp( skin.Colours.Label.Default, gray, frac ) );
	}

	public override void ApplySchemeSettings()
	{
		CallUpdateColours( GetSkin() );

		UpdateFGColor();
	}

	public override void OnThink()
	{
		if ( GetAutoStretchVertical() )
		{
			SizeToContentsY();
		}
	}

	public override void PerformLayout()
	{
		ApplySchemeSettings();
	}

	public override void OnCursorEntered()
	{
		InvalidateLayout( true );
	}

	public override void OnCursorExited()
	{
		InvalidateLayout( true );
	}

	public override void OnMousePressed( int mousecode )
	{
		if ( !IsEnabled() ) return;

		if ( mousecode == MOUSE_LEFT && !dragndrop.IsDragging() && m_bDoubleClicking )
		{
			if ( LastClickTime != null && SysTime() - LastClickTime < 0.2 )
			{
				DoDoubleClickInternal();
				CallDoDoubleClick();
				return;
			}

			LastClickTime = SysTime();
		}

		// -- Do not do selections if playing is spawning things while moving
		var isPlyMoving = IsPlyMoving();

		// -- If we're selectable and have shift held down then go up
		// -- the parent until we find a selection canvas and start box selection
		if ( IsSelectable() && mousecode == MOUSE_LEFT && ( input.IsShiftDown() || input.IsControlDown() ) && !isPlyMoving )
		{
			StartBoxSelection(); return;
		}

		MouseCapture( true );
		Depressed = true;
		OnDepressed();
		InvalidateLayout( true );

		// --
		// -- Tell DragNDrop that we're down, and might start getting dragged!
		// --
		DragMousePress( mousecode );
	}

	/// <summary>LocalPlayer && IsValid( LocalPlayer() ) && ( LocalPlayer():KeyDown( IN_FORWARD ) || ... IN_MOVERIGHT ).</summary>
	static bool IsPlyMoving()
	{
		var w = GmodWorld.CurrentOrNull;
		if ( w == null || ( w.LocalPlayerProvider == null && !w.Game.GetAllPlayers().Any() ) ) return false;
		var ply = LocalPlayer();
		return ply.IsValid() && ( ply.KeyDown( IN_FORWARD ) || ply.KeyDown( IN_BACK ) || ply.KeyDown( IN_MOVELEFT ) || ply.KeyDown( IN_MOVERIGHT ) );
	}

	public override void OnMouseReleased( int mousecode )
	{
		MouseCapture( false );

		if ( !IsEnabled() ) return;
		if ( !Depressed && dragndrop.m_DraggingMain != this ) return;

		if ( Depressed )
		{
			Depressed = false;
			OnReleased();
			InvalidateLayout( true );
		}

		// --
		// -- If we were being dragged then don't do the default behaviour!
		// --
		if ( DragMouseRelease( mousecode ) )
		{
			return;
		}

		if ( IsSelectable() && mousecode == MOUSE_LEFT )
		{
			var canvas = GetSelectionCanvas();
			if ( canvas != null )
			{
				canvas.UnselectAll();
			}
		}

		if ( !Hovered ) return;

		// --
		// -- For the purposes of these callbacks we want to
		// -- keep depressed true. This helps us out in controls
		// -- like the checkbox in the properties dialog. Because
		// -- the properties dialog will only manually change the value
		// -- if IsEditing() is true - and the only way to work out if
		// -- a label/button based control is editing is when it's depressed.
		// --
		Depressed = true;

		if ( mousecode == MOUSE_RIGHT )
		{
			CallDoRightClick();
		}

		if ( mousecode == MOUSE_LEFT )
		{
			DoClickInternal();
			CallDoClick();
		}

		if ( mousecode == MOUSE_MIDDLE )
		{
			CallDoMiddleClick();
		}

		Depressed = false;
	}

	public virtual void OnReleased() { }

	public virtual void OnDepressed() { }

	public virtual void OnToggled( bool b ) => OnToggledFn?.Invoke( this, b );

	/// <summary>self:DoClick(): the instance's DoClick when a script set one, PANEL:DoClick (self:Toggle()) otherwise.</summary>
	public void CallDoClick()
	{
		if ( DoClick != null ) DoClick( this );
		else PanelDoClick();
	}

	/// <summary>PANEL:DoClick() of the control: DLabel's toggles.</summary>
	public virtual void PanelDoClick()
	{
		Toggle();
	}

	/// <summary>self:DoRightClick(): the instance's DoRightClick when a script set one, PANEL:DoRightClick of the control otherwise (nil on DLabel).</summary>
	public void CallDoRightClick()
	{
		if ( DoRightClick != null ) DoRightClick( this );
		else PanelDoRightClick();
	}

	/// <summary>PANEL:DoRightClick() of the control: DLabel has none.</summary>
	public virtual void PanelDoRightClick() { }

	public void CallDoMiddleClick() => DoMiddleClickFn?.Invoke( this );

	public virtual void DoClickInternal() { }

	public void CallDoDoubleClick() => DoDoubleClickFn?.Invoke( this );

	public virtual void DoDoubleClickInternal() { }

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): the Derma example browser, not ported.
}

public static partial class Gmod
{
	/// <summary>Label(strText, parent): the convenience function of dlabel.lua.</summary>
	public static Panel Label( string strText, Panel? parent = null )
	{
		var lbl = vgui.Create( "DLabel", parent );
		lbl.SetText( strText );

		return lbl;
	}
}

using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dpanel.lua (GMod)
// ======================================================================================================================================

/// <summary>DPanel: derma.DefineControl("DPanel", "", PANEL, "Panel").</summary>
public class DPanel : Panel
{
	// AccessorFunc( PANEL, "m_bBackground",		"PaintBackground",	FORCE_BOOL ) -- Panel.m_bBackground
	// AccessorFunc( PANEL, "m_bBackground",		"DrawBackground",	FORCE_BOOL ) -- deprecated
	// AccessorFunc( PANEL, "m_bIsMenuComponent",	"IsMenu",			FORCE_BOOL )
	// AccessorFunc( PANEL, "m_bDisableTabbing",	"TabbingDisabled",	FORCE_BOOL )
	public bool m_bDisableTabbing; // m_bIsMenuComponent: Panel.m_bIsMenuComponent
	public void SetIsMenu( bool b ) => m_bIsMenuComponent = b;
	public bool GetIsMenu() => m_bIsMenuComponent;
	public void SetTabbingDisabled( bool b ) => m_bDisableTabbing = b;
	public bool GetTabbingDisabled() => m_bDisableTabbing;

	// AccessorFunc( PANEL, "m_bDisabled",	"Disabled" ) -- Panel.Disabled
	// AccessorFunc( PANEL, "m_bgColor",	"BackgroundColor" ) -- Panel.m_bgColor
	public bool GetDisabled() => Disabled;

	// Derma_Hook( PANEL, "Paint", "Paint", "Panel" )
	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "Panel", this, w, h );
		return false;
	}
	// Derma_Hook( PANEL, "ApplySchemeSettings", "Scheme", "Panel" )
	public override void ApplySchemeSettings() => derma.SkinHook( "Scheme", "Panel", this, 0, 0 );
	// Derma_Hook( PANEL, "PerformLayout", "Layout", "Panel" )
	public override void PerformLayout() => derma.SkinHook( "Layout", "Panel", this, W, H );

	public override void Init()
	{
		SetPaintBackground( true );

		// -- This turns off the engine drawing
		SetPaintBackgroundEnabled( false );
		SetPaintBorderEnabled( false );
	}

	public override void SetDisabled( bool bDisabled )
	{
		Disabled = bDisabled;

		if ( bDisabled )
		{
			SetAlpha( 75 );
			SetMouseInputEnabled( false );
		}
		else
		{
			SetAlpha( 255 );
			SetMouseInputEnabled( true );
		}
	}

	// function PANEL:SetEnabled( bEnabled ) self:SetDisabled( !bEnabled ) -- Panel.SetEnabled
	// function PANEL:IsEnabled() return !self:GetDisabled() -- Panel.IsEnabled

	public override void OnMousePressed( int mousecode )
	{
		if ( IsSelectionCanvas() && !dragndrop.IsDragging() )
		{
			StartBoxSelection();
			return;
		}

		if ( IsDraggable() )
		{
			MouseCapture( true );
			DragMousePress( mousecode );
		}
	}

	public override void OnMouseReleased( int mousecode )
	{
		if ( EndBoxSelection() ) return;

		MouseCapture( false );

		if ( DragMouseRelease( mousecode ) )
		{
			return;
		}
	}

	public virtual void UpdateColours()
	{
	}
}

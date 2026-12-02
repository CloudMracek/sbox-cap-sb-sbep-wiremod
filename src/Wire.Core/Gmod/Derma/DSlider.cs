using System;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dslider.lua (GMod)
// ======================================================================================================================================

/// <summary>DSlider: derma.DefineControl("DSlider", "", PANEL, "Panel").</summary>
public class DSlider : Panel
{
	// AccessorFunc( PANEL, "m_fSlideX", "SlideX" ) / "m_fSlideY", "SlideY" / "m_iLockX", "LockX" / "m_iLockY", "LockY" / "Dragging", "Dragging" / "m_bTrappedInside", "TrapInside"
	public double? m_fSlideX, m_fSlideY;
	public double? m_iLockX, m_iLockY;
	public bool Dragging;
	public bool m_bTrappedInside;
	public double? GetSlideX() => m_fSlideX;
	public double? GetSlideY() => m_fSlideY;
	public double? GetLockX() => m_iLockX;
	public double? GetLockY() => m_iLockY;
	public void SetLockX( double? v ) => m_iLockX = v;
	public void SetLockY( double? v ) => m_iLockY = v;
	public void SetDragging( bool b ) => Dragging = b;
	public bool GetTrapInside() => m_bTrappedInside;
	public void SetTrapInside( bool b ) => m_bTrappedInside = b;
	// AccessorFunc( PANEL, "NumSlider", "NumSlider" ) / AccessorFunc( PANEL, "m_iNotches", "Notches" ) -- deprecated
	public Panel? NumSlider;
	public Panel? GetNumSlider() => NumSlider;
	public void SetNumSlider( Panel? p ) => NumSlider = p;
	public void SetNotches( double? n ) => m_iNotches = n;

	public DButton Knob = null!;
	public DImage? BGImage;
	public string? m_strConVarX, m_strConVarY;
	public double? m_strConVarXValue, m_strConVarYValue;

	/// <summary>self.TranslateValues = function(slider, x, y): the replacement a script puts on the instance (DOldNumSlider).</summary>
	public Func<DSlider, double, double, (double X, double Y)>? TranslateValuesFn;

	// Derma_Hook( PANEL, "Paint", "Paint", "Slider" )
	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "Slider", this, w, h );
		return false;
	}
	// Derma_Hook( PANEL, "ApplySchemeSettings", "Scheme", "Slider" )
	public override void ApplySchemeSettings() => derma.SkinHook( "Scheme", "Slider", this, 0, 0 );
	// Derma_Hook( PANEL, "PerformLayout", "Layout", "Slider" ) is not in the file: the PerformLayout below replaces it.

	public override void Init()
	{
		SetMouseInputEnabled( true );

		SetSlideX( 0.5 );
		SetSlideY( 0.5 );

		Knob = (DButton)vgui.Create( "DButton", this );
		Knob.SetText( "" );
		Knob.SetSize( 15, 15 );
		Knob.NoClipping( true );
		Knob.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "SliderKnob", panel, w, h );
		Knob.OnCursorMovedHook = ( panel, x, y ) =>
		{
			(x, y) = panel.LocalToScreen( x, y );
			(x, y) = ScreenToLocal( x, y );
			OnCursorMoved( x, y );
		};

		Knob.OnMousePressedHook = ( panel, mcode ) =>
		{
			if ( mcode == MOUSE_MIDDLE )
			{
				ResetToDefaultValue();
				return;
			}

			( (DButton)panel ).OnMousePressed( mcode ); // DButton.OnMousePressed( panel, mcode )
		};

		// -- Why is this set by default?
		SetLockY( 0.5 );
	}

	//
	// We we currently editing?
	//
	public bool IsEditing()
	{
		return Dragging || Knob.Depressed;
	}

	public void ResetToDefaultValue()
	{
		// -- Override me
		var (x, y) = TranslateValues( 0.5, 0.5 );
		SetSlideX( x );
		SetSlideY( y );
	}

	public void SetBackground( string img )
	{
		if ( BGImage == null )
		{
			BGImage = (DImage)vgui.Create( "DImage", this );
		}

		BGImage.SetImage( img );
		InvalidateLayout();
	}

	public override void SetEnabled( bool b )
	{
		Knob.SetEnabled( b );
		base.SetEnabled( b ); // FindMetaTable( "Panel" ).SetEnabled( self, b ) -- There has to be a better way!
	}

	public override void OnCursorMoved( double x, double y )
	{
		if ( !Dragging && !Knob.Depressed ) return;

		var (w, h) = GetSize();
		var (iw, ih) = Knob.GetSize();

		if ( m_bTrappedInside )
		{
			w = w - iw;
			h = h - ih;

			x = x - iw * 0.5;
			y = y - ih * 0.5;
		}

		x = math.Clamp( x, 0, w ) / w;
		y = math.Clamp( y, 0, h ) / h;

		if ( m_iLockX != null ) x = m_iLockX.Value;
		if ( m_iLockY != null ) y = m_iLockY.Value;

		(x, y) = TranslateValues( x, y );

		SetSlideX( x );
		SetSlideY( y );

		InvalidateLayout();
	}

	public override void OnMousePressed( int mcode )
	{
		if ( !IsEnabled() ) return; // return true

		// -- When starting dragging with not pressing on the knob.
		Knob.Hovered = true;

		SetDragging( true );
		MouseCapture( true );

		var (x, y) = CursorPos();
		OnCursorMoved( x, y );
	}

	public override void OnMouseReleased( int mcode )
	{
		if ( !Dragging ) return;

		// -- This is a hack. Panel.Hovered is not updated when dragging a panel (Source's dragging, not Lua Drag'n'drop)
		Knob.Hovered = VguiEngine.Hovered == Knob;

		SetDragging( false );
		MouseCapture( false );
	}

	public override void PerformLayout()
	{
		var (w, h) = GetSize();
		var (iw, ih) = Knob.GetSize();

		if ( m_bTrappedInside )
		{
			w = w - iw;
			h = h - ih;
			Knob.SetPos( ( m_fSlideX ?? 0 ) * w, ( m_fSlideY ?? 0 ) * h );
		}
		else
		{
			Knob.SetPos( ( m_fSlideX ?? 0 ) * w - iw * 0.5, ( m_fSlideY ?? 0 ) * h - ih * 0.5 );
		}

		if ( BGImage != null )
		{
			BGImage.StretchToParent( 0, 0, 0, 0 );
			BGImage.SetZPos( -10 );
		}

		// -- In case m_fSlideX/m_fSlideY changed multiple times a frame, we do this here
		ConVarChanged( m_fSlideX, m_strConVarX );
		ConVarChanged( m_fSlideY, m_strConVarY );
	}

	public override void OnThink()
	{
		ConVarXNumberThink();
		ConVarYNumberThink();
	}

	public void SetSlideX( double? i )
	{
		m_fSlideX = i;
		OnValuesChangedInternal();
	}

	public void SetSlideY( double? i )
	{
		m_fSlideY = i;
		OnValuesChangedInternal();
	}

	public bool GetDragging()
	{
		return Dragging || Knob.Depressed;
	}

	/// <summary>PANEL:OnValueChanged(x, y): empty, for override. (Panel.OnValueChanged of the shim takes one number: the DSlider's two are the slide values.)</summary>
	public virtual void OnSliderValueChanged( double? x, double? y )
	{
		// -- For override
	}

	public void OnValuesChangedInternal()
	{
		OnSliderValueChanged( m_fSlideX, m_fSlideY );
		InvalidateLayout();
	}

	public virtual (double X, double Y) TranslateValues( double x, double y )
	{
		// -- Give children the chance to manipulate the values..
		return TranslateValuesFn != null ? TranslateValuesFn( this, x, y ) : (x, y);
	}

	// -- ConVars
	public void SetConVarX( string strConVar )
	{
		m_strConVarX = strConVar;
	}
	public void SetConVarY( string strConVar )
	{
		m_strConVarY = strConVar;
	}
	/// <summary>PANEL:ConVarChanged(newValue, cvar): hides the field Panel.ConVarChanged (the instance replacement of the other controls).</summary>
	public new void ConVarChanged( double? newValue, string? cvar )
	{
		if ( cvar == null || cvar.Length < 2 ) return;

		GetConVar( cvar ).SetFloat( newValue ?? 0 );

		// -- Prevent extra convar loops
		if ( cvar == m_strConVarX ) m_strConVarXValue = GetConVarNumber( m_strConVarX );
		if ( cvar == m_strConVarY ) m_strConVarYValue = GetConVarNumber( m_strConVarY );
	}
	public void ConVarXNumberThink()
	{
		if ( m_strConVarX == null || m_strConVarX.Length < 2 ) return;

		var numValue = GetConVarNumber( m_strConVarX );

		// -- In case the convar is a "nan"
		if ( numValue != numValue ) return;
		if ( m_strConVarXValue == numValue ) return;

		m_strConVarXValue = numValue;
		SetSlideX( m_strConVarXValue );
	}
	public void ConVarYNumberThink()
	{
		if ( m_strConVarY == null || m_strConVarY.Length < 2 ) return;

		var numValue = GetConVarNumber( m_strConVarY );

		// -- In case the convar is a "nan"
		if ( numValue != numValue ) return;
		if ( m_strConVarYValue == numValue ) return;

		m_strConVarYValue = numValue;
		SetSlideY( m_strConVarYValue );
	}

	public void SetImage( string strImage )
	{
		// -- RETIRED
	}

	public void SetImageColor( WireColor color )
	{
		// -- RETIRED
	}

	public void SetNotchColor( WireColor color )
	{
		m_cNotchColor = color;
	}
}

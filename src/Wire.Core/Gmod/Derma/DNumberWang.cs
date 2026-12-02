using System;
using System.Globalization;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dnumberwang.lua (GMod)
// ======================================================================================================================================

public partial class Panel
{
	/// <summary>panel.OnMouseReleased = function(panel, mcode): the replacement a script puts on the instance (see <see cref="OnMousePressedHook"/>).</summary>
	public Action<Panel, int>? OnMouseReleasedHook;
	/// <summary>panel.OnMouseWheeled = function(panel, delta): the replacement a script puts on the instance; its answer is the Lua return value (nil: false).</summary>
	public Func<Panel, double, bool>? OnMouseWheeledHook;
	/// <summary>panel.OnCursorMoved = function(panel, x, y): the replacement a script puts on the instance (DSlider's knob).</summary>
	public Action<Panel, double, double>? OnCursorMovedHook;
	/// <summary>Panel:AlignTop(offset): the panel's top edge offset from its parent's top.</summary>
	public void AlignTop( double m = 0 ) { if ( Parent != null ) Y = m; }
	/// <summary>Panel:AlignBottom(offset): the panel's bottom edge offset from its parent's bottom.</summary>
	public void AlignBottom( double m = 0 ) { if ( Parent != null ) Y = Parent.H - H - m; }
	/// <summary>Panel:NoClipping(b): GAP, the engine layer does not clip a panel's paint to its bounds (see derma.DisableClipping); the flag is kept.</summary>
	public bool NoClippingFlag;
	public void NoClipping( bool b ) => NoClippingFlag = b;
}

/// <summary>DNumberWang: derma.DefineControl("DNumberWang", "Menu Option Line", PANEL, "DTextEntry").</summary>
public class DNumberWang : DTextEntry
{
	// AccessorFunc( PANEL, "m_numMin", "Min" ) / "m_numMax", "Max" / "m_iDecimals", "Decimals" / "m_fFloatValue", "FloatValue" / "m_iInterval", "Interval"
	public double? m_numMin, m_numMax;
	public double? m_iDecimals;
	public double? m_fFloatValue;
	public double? m_iInterval;
	public double? GetMin() => m_numMin;
	public double? GetMax() => m_numMax;
	public double? GetDecimals() => m_iDecimals;
	public double? GetInterval() => m_iInterval;
	public void SetInterval( double v ) => m_iInterval = v;
	public void SetFloatValue( double v ) => m_fFloatValue = v;

	public DButton Up = null!, Down = null!;
	/// <summary>wang.mouseAnchor / wang.valAnchor: nil unless a button is held down.</summary>
	public double? mouseAnchor, valAnchor;

	// AnchorValue and UnAnchorValue functions are internally used for "drag-changing" the value
	void AnchorValue( DButton button, int mcode )
	{
		button.OnMousePressed( mcode ); // button:OldOnMousePressed( mcode )
		mouseAnchor = gui.MouseY();
		valAnchor = GetValue();
	}

	void UnAnchorValue( DButton button, int mcode )
	{
		button.OnMouseReleased( mcode ); // button:OldOnMouseReleased( mcode )
		mouseAnchor = null;
		valAnchor = null;
	}

	public override void Init()
	{
		base.Init(); // the DTextEntry base

		SetDecimals( 2 );
		SetTall( 20 );
		SetMinMax( 0, 100 );

		SetInterval( 1 );

		SetUpdateOnType( true );
		SetNumeric( true );

		OnChangeFn = _ => OnValueChanged( GetValue() );

		Up = (DButton)vgui.Create( "DButton", this );
		Up.SetText( "" );
		Up.DoClick = _ => SetValue( GetValue() + GetInterval()!.Value );
		Up.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "NumberUp", panel, w, h );

		Up.OnMousePressedHook = ( button, mcode ) => AnchorValue( (DButton)button, mcode );
		Up.OnMouseReleasedHook = ( button, mcode ) => UnAnchorValue( (DButton)button, mcode );
		Up.OnMouseWheeledHook = ( button, delta ) => { SetValue( GetValue() + delta ); return false; };

		Down = (DButton)vgui.Create( "DButton", this );
		Down.SetText( "" );
		Down.DoClick = _ => SetValue( GetValue() - GetInterval()!.Value );
		Down.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "NumberDown", panel, w, h );

		Down.OnMousePressedHook = ( button, mcode ) => AnchorValue( (DButton)button, mcode );
		Down.OnMouseReleasedHook = ( button, mcode ) => UnAnchorValue( (DButton)button, mcode );
		Down.OnMouseWheeledHook = ( button, delta ) => { SetValue( GetValue() + delta ); return false; };

		SetValue( 0 );
	}

	public void HideWang()
	{
		Up.SetVisible( false ); // self.Up:Hide()
		Down.SetVisible( false ); // self.Down:Hide()
	}

	public override void OnThink()
	{
		if ( mouseAnchor != null )
		{
			SetValue( valAnchor!.Value + mouseAnchor.Value - gui.MouseY() );
		}
	}

	public void SetDecimals( double num )
	{
		m_iDecimals = num;
		SetValue( GetValue() );
	}

	public void SetMinMax( double? min, double? max )
	{
		SetMin( min );
		SetMax( max );
	}

	public void SetMin( double? min ) => m_numMin = min; // tonumber( min )

	public void SetMax( double? max ) => m_numMax = max; // tonumber( max )

	public double GetFloatValue()
	{
		m_fFloatValue ??= 0;

		return m_fFloatValue.Value;
	}

	/// <summary>PANEL:SetValue(val): val is any Lua value; a nil does nothing, anything tonumber can not read is 0.</summary>
	public void SetValue( object? val )
	{
		if ( val == null ) return;

		var num = val switch { double d => d, int i => i, string s => tonumber( s ), bool => null, _ => null } ?? 0;

		if ( m_numMax != null )
		{
			num = Math.Min( m_numMax.Value, num );
		}

		if ( m_numMin != null )
		{
			num = Math.Max( m_numMin.Value, num );
		}

		string valText;
		if ( m_iDecimals == 0 )
		{
			valText = ( (long)num ).ToString( CultureInfo.InvariantCulture ); // Format( "%i", val )
		}
		else if ( num != 0 )
		{
			valText = num.ToString( "F" + (int)m_iDecimals!.Value, CultureInfo.InvariantCulture ); // Format( "%." .. self.m_iDecimals .. "f", val )

			// Trim trailing 0's and .'s 0 this gets rid of .00 etc
			valText = gmstring.TrimRight( valText, "0" );
			valText = gmstring.TrimRight( valText, "." );
		}
		else
		{
			valText = Wire.Gates.G.Tostr( num );
		}

		var hasChanged = num != GetValue();

		//
		// Don't change the value while we're typing into it!
		// It causes confusion!
		//
		if ( !HasFocus() )
		{
			SetText( valText );
			CallConVarChanged( valText ); // self:ConVarChanged( valText )
		}

		if ( hasChanged )
		{
			OnValueChanged( num );
		}
	}
	public void SetValue( double val ) => SetValue( (object)val );
	public new void SetValue( string val ) => SetValue( (object)val );

	/// <summary>local meta = FindMetaTable( "Panel" ); return tonumber( meta.GetValue( self ) ) or 0 : the text of the entry as a number.</summary>
	public new double GetValue() => tonumber( GetText() ) ?? 0;

	public override void PerformLayout()
	{
		var s = Math.Floor( GetTall() * 0.5 );

		Up.SetSize( s, s - 1 );
		Up.AlignRight( 3 );
		Up.AlignTop( 0 );

		Down.SetSize( s, s - 1 );
		Down.AlignRight( 3 );
		Down.AlignBottom( 2 );
	}

	public void SizeToContents()
	{
		// Size based on the max number and max amount of decimals

		double chars = 0;

		var min = math.Round( GetMin() ?? 0, GetDecimals() ?? 0 );
		var max = math.Round( GetMax() ?? 0, GetDecimals() ?? 0 );

		var minchars = Wire.Gates.G.Tostr( min ).Length; // string.len( "" .. min .. "" )
		var maxchars = Wire.Gates.G.Tostr( max ).Length;

		chars += Math.Max( minchars, maxchars );

		if ( GetDecimals() != null && GetDecimals() > 0 )
		{
			chars += 1;
			chars += GetDecimals()!.Value;
		}

		InvalidateLayout( true );
		SetWide( chars * 6 + 10 + 5 + 5 );
		InvalidateLayout();
	}

	public double GetFraction( double? val = null )
	{
		var Value = val ?? GetValue();

		var Fraction = ( Value - m_numMin!.Value ) / ( m_numMax!.Value - m_numMin.Value );
		return Fraction;
	}

	public new void SetFraction( double val )
	{
		var Fraction = m_numMin!.Value + ( ( m_numMax!.Value - m_numMin.Value ) * val );
		SetValue( Fraction );
	}

	/// <summary>PANEL:OnValueChanged(val): empty; the replacement a script put on the instance (Panel.OnValueChanged) runs.</summary>
	public new virtual void OnValueChanged( double val ) => base.OnValueChanged?.Invoke( this, val );

	public DNumberWang GetTextArea()
	{
		return this;
	}

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): GAP, the derma example browser (DPropertySheet:AddSheet of an example) is not shown here.
}

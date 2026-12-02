using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Vgui;

// ======================================================================================================================================
// lua/vgui/doldnumslider.lua
// ======================================================================================================================================

/*   _
    ( )
   _| |   __   _ __   ___ ___     _ _
 /'_` | /'__`\( '__)/' _ ` _ `\ /'_` )
( (_| |(  ___/| |   | ( ) ( ) |( (_| |
`\__,_)`\____)(_)   (_) (_) (_)`\__,_)

	DNumberWang

*/

/// <summary>DOldNumSlider: the number slider of GMod 10 (a DNumberWang, a DSlider and a DLabel), derma.DefineControl("DOldNumSlider", "Menu Option Line", table.Copy(PANEL), "Panel").</summary>
public class DOldNumSlider : Panel
{
	/// <summary>The file level: surface.CreateFont("OldDefaultSmall", font) and derma.DefineControl.</summary>
	public static void Register()
	{
		var font = new Dictionary<string, object?>
		{
			["font"] = "Default",
			["size"] = 13.0,
			["weight"] = 400.0,
			["antialias"] = true,
			["additive"] = false,
		};
		surface.CreateFont( "OldDefaultSmall", font );

		derma.DefineControl( "DOldNumSlider", "Menu Option Line", () => new DOldNumSlider(), "Panel" );
	}

	public DNumberWang Wang = null!;
	public DSlider Slider = null!;
	public DLabel Label = null!;

	/*---------------------------------------------------------

	---------------------------------------------------------*/
	public override void Init()
	{
		Wang = (DNumberWang)vgui.Create( "DNumberWang", this );
		( (Panel)Wang ).OnValueChanged = ( wang, val ) => ValueChanged( val ); // self.Wang.OnValueChanged = function( wang, val ) self:ValueChanged( val ) end

		Slider = (DSlider)vgui.Create( "DSlider", this );
		Slider.SetLockY( 0.5 );
		Slider.TranslateValuesFn = ( slider, x, y ) => TranslateSliderValues( x, y );
		Slider.SetTrapInside( true );
		Slider.SetImage( "vgui/slider" );
		Slider.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "NumSlider", panel, w, h ); // Derma_Hook( self.Slider, "Paint", "Paint", "NumSlider" )

		Label = (DLabel)vgui.Create( "DLabel", this );
		Label.SetFont( "OldDefaultSmall" );

		SetTall( 35 );
	}

	public void UpdateNotches()
	{
		var range = GetRange();
		Slider.SetNotches( null );

		if ( range < GetWide() / 4 )
		{
			Slider.SetNotches( range );
		}
		else
		{
			Slider.SetNotches( GetWide() / 4 );
		}
	}

	public double GetRange()
	{
		return GetMax() - GetMin();
	}

	public double GetMin()
	{
		return Wang.GetMin()!.Value;
	}

	public double GetMax()
	{
		return Wang.GetMax()!.Value;
	}

	/*---------------------------------------------------------
		SetMinMax
	---------------------------------------------------------*/
	public void SetMinMax( double min, double max )
	{
		Wang.SetMinMax( min, max );
		UpdateNotches();
	}

	/*---------------------------------------------------------
		SetMin
	---------------------------------------------------------*/
	public void SetMin( double min )
	{
		Wang.SetMin( min );
		UpdateNotches();
	}

	/*---------------------------------------------------------
		SetMax
	---------------------------------------------------------*/
	public void SetMax( double max )
	{
		Wang.SetMax( max );
		UpdateNotches();
	}

	/*---------------------------------------------------------
	   Name: SetConVar
	---------------------------------------------------------*/
	public void SetValue( object? val )
	{
		Wang.SetValue( val );
	}
	public void SetValue( double val ) => SetValue( (object)val );

	/*---------------------------------------------------------
	   Name: GetValue
	---------------------------------------------------------*/
	public new double GetValue()
	{
		return Wang.GetValue();
	}

	/*---------------------------------------------------------
	   Name: SetDecimals
	---------------------------------------------------------*/
	public void SetDecimals( double d )
	{
		Wang.SetDecimals( d );
	}

	/*---------------------------------------------------------
	   Name: GetDecimals
	---------------------------------------------------------*/
	public double? GetDecimals()
	{
		return Wang.GetDecimals();
	}


	/*---------------------------------------------------------
	   Name: SetConVar
	---------------------------------------------------------*/
	public new void SetConVar( string cvar )
	{
		Wang.SetConVar( cvar );
	}

	/*---------------------------------------------------------
	   Name: SetText
	---------------------------------------------------------*/
	public override void SetText( string text )
	{
		Label.SetText( text );
	}

	/*---------------------------------------------------------
	   Name:
	---------------------------------------------------------*/
	public override void PerformLayout()
	{
		Wang.SizeToContents();
		Wang.SetPos( GetWide() - Wang.GetWide(), 0 );
		Wang.SetTall( 20 );

		Label.SetPos( 0, 0 );
		Label.SetSize( GetWide(), 20 );

		Slider.SetPos( 0, 22 );
		Slider.SetSize( GetWide(), 13 );

		Slider.SetSlideX( Wang.GetFraction() );
	}

	/*---------------------------------------------------------
	   Name: ValueChanged
	---------------------------------------------------------*/
	public void ValueChanged( double val )
	{
		Slider.SetSlideX( Wang.GetFraction( val ) );
		OnValueChanged( val );
	}

	/*---------------------------------------------------------
	   Name: OnValueChanged
	---------------------------------------------------------*/
	/// <summary>PANEL:OnValueChanged(val): empty, for override; the replacement a script put on the instance (Panel.OnValueChanged) runs.</summary>
	public new virtual void OnValueChanged( double val )
	{
		base.OnValueChanged?.Invoke( this, val );
		// For override
	}

	/*---------------------------------------------------------

	---------------------------------------------------------*/
	public (double X, double Y) TranslateSliderValues( double x, double y )
	{
		Wang.SetFraction( x );

		return (Wang.GetFraction(), y);
	}

	/*---------------------------------------------------------
	   Name: GetTextArea
	---------------------------------------------------------*/
	public DNumberWang GetTextArea()
	{
		return Wang.GetTextArea();
	}

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): GAP, the derma example browser is not shown here.
}

using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>lua/vgui/dverticalscroller.lua: DVerticalScroller. Made to scroll the tabs on PropertySheet, but may have other uses.</summary>
public sealed class DVerticalScroller : Panel
{
	// AccessorFunc(PANEL, "m_iOverlap", "Overlap")
	double m_iOverlap;
	public double GetOverlap() => m_iOverlap;
	public void SetOverlap( double v ) => m_iOverlap = v;

	public List<Panel> Panels = new();
	public double OffsetX, FrameTime;
	public Panel pnlCanvas = null!, btnLeft = null!, btnRight = null!;

	public override void Init()
	{
		Panels = new();
		OffsetX = 0;
		FrameTime = 0;

		pnlCanvas = vgui.Create( "Panel", this );

		SetOverlap( 2 );

		btnLeft = vgui.Create( "DSysButton", this );
		btnLeft.SetType( "up" );

		btnRight = vgui.Create( "DSysButton", this );
		btnRight.SetType( "down" );
	}

	public void AddPanel( Panel pnl )
	{
		Panels.Add( pnl ); // table.insert(self.Panels, pnl)

		pnl.SetParent( pnlCanvas );
	}

	/*---------------------------------------------------------
	   Name: OnMouseWheeled
	---------------------------------------------------------*/
	public bool OnMouseWheeled( double dlta )
	{
		OffsetX = OffsetX + dlta * -30;
		InvalidateLayout( true );

		return true;
	}

	public override void OnThink()
	{
		// Hmm.. This needs to really just be done in one place
		// and made available to everyone.
		var FrameRate = VGUIFrameTime() - FrameTime;
		FrameTime = VGUIFrameTime();

		if ( btnRight.IsDown() )
		{
			OffsetX = OffsetX + (500 * FrameRate);
			InvalidateLayout( true );
		}

		if ( btnLeft.IsDown() )
		{
			OffsetX = OffsetX - (500 * FrameRate);
			InvalidateLayout( true );
		}
	}

	/*---------------------------------------------------------
		PerformLayout
	---------------------------------------------------------*/
	public override void PerformLayout()
	{
		var (w, h) = GetSize();

		pnlCanvas.SetTall( h );

		double x = 0;

		foreach ( var v in Panels )
		{
			v.SetPos( 0, x ); // x, 0
			v.SetTall( 20 );
			v.SetWide( 100 ); //SetTall(h)
			v.ApplySchemeSettings();

			x = x + 20 - m_iOverlap; //GetTall
		}

		pnlCanvas.SetTall( x + m_iOverlap ); //SetWide

		if ( w < pnlCanvas.GetWide() )
		{
			OffsetX = math.Clamp( OffsetX, 0, pnlCanvas.GetTall() - GetTall() ); //GetWide, GetWide
		}
		else
		{
			OffsetX = 0;
		}

		pnlCanvas.Y = OffsetX * -1; //x

		btnLeft.SetSize( 16, 16 );
		btnLeft.AlignLeft( 4 );
		btnLeft.CenterVertical();

		btnRight.SetSize( 16, 16 );
		btnRight.AlignRight( 4 );
		btnRight.CenterVertical();

		btnLeft.SetVisible( pnlCanvas.Y < 0 ); //x
		btnRight.SetVisible( pnlCanvas.Y + pnlCanvas.GetTall() > GetTall() ); //x, GetWide, GetWide
	}
}

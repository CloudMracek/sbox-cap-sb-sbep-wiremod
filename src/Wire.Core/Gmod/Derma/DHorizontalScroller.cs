using System.Collections.Generic;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dhorizontalscroller.lua (GMod)
// ======================================================================================================================================

/// <summary>DHorizontalScroller: derma.DefineControl("DHorizontalScroller", "", PANEL, "Panel").</summary>
public class DHorizontalScroller : Panel
{
	// AccessorFunc( PANEL, "m_iOverlap", "Overlap" )
	// AccessorFunc( PANEL, "m_bShowDropTargets", "ShowDropTargets", FORCE_BOOL )
	public double m_iOverlap;
	public bool m_bShowDropTargets;
	public double GetOverlap() => m_iOverlap;
	public void SetOverlap( double v ) => m_iOverlap = v;
	public bool GetShowDropTargets() => m_bShowDropTargets;
	public void SetShowDropTargets( bool v ) => m_bShowDropTargets = v;

	public List<Panel> Panels = new();
	public double OffsetX, FrameTime;
	public DDragBase pnlCanvas = null!;
	public DButton btnLeft = null!, btnRight = null!;

	public override void Init()
	{
		Panels = new();
		OffsetX = 0;
		FrameTime = 0;

		pnlCanvas = (DDragBase)vgui.Create( "DDragBase", this );
		pnlCanvas.SetDropPos( "6" );
		pnlCanvas.SetUseLiveDrag( false );
		pnlCanvas.OnModifiedFn = () => OnDragModified();

		pnlCanvas.UpdateDropTargetFn = ( Canvas, drop, pnl ) =>
		{
			if ( !GetShowDropTargets() ) return;
			Canvas.UpdateDropTargetBase( drop, pnl );
		};

		pnlCanvas.OnChildAddedFn = ( Canvas, child ) =>
		{
			var dn = Canvas.GetDnD();
			if ( dn != null )
			{
				child.Droppable( dn );
				child.OnDropFn = ( _, __ ) =>
				{
					var (x, y) = Canvas.LocalCursorPos();
					var closest = pnlCanvas.GetClosestChild( x, Canvas.GetTall() / 2 );
					var id = 0;

					for ( var k = 0; k < Panels.Count; k++ )
					{
						if ( Panels[k] == closest ) { id = k + 1; break; }
					}

					Panels.Remove( child );
					Panels.Insert( System.Math.Clamp( id - 1, 0, Panels.Count ), child ); // table.insert( self.Panels, id, child ): id 0 would be an error in Lua

					InvalidateLayout();

					return child;
				};
			}
		};

		SetOverlap( 0 );

		btnLeft = (DButton)vgui.Create( "DButton", this );
		btnLeft.SetText( "" );
		btnLeft.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "ButtonLeft", panel, w, h );

		btnRight = (DButton)vgui.Create( "DButton", this );
		btnRight.SetText( "" );
		btnRight.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "ButtonRight", panel, w, h );
	}

	public DDragBase GetCanvas()
	{
		return pnlCanvas;
	}

	public void ScrollToChild( Panel panel )
	{
		// -- make sure our size is all good
		InvalidateLayout( true );

		var (x, y) = pnlCanvas.GetChildPosition( panel );
		var (w, h) = panel.GetSize();

		x = x + w * 0.5;
		x = x - GetWide() * 0.5;

		SetScroll( x );
	}

	public void SetScroll( double x )
	{
		OffsetX = x;
		InvalidateLayout( true );
	}

	public void SetUseLiveDrag( bool b )
	{
		pnlCanvas.SetUseLiveDrag( b );
	}

	public void MakeDroppable( string name, bool allowCopy = false )
	{
		pnlCanvas.MakeDroppable( name, allowCopy );
	}

	public void AddPanel( Panel pnl )
	{
		Panels.Add( pnl );

		pnl.SetParent( pnlCanvas );
		InvalidateLayout( true );
	}

	public override void Clear()
	{
		pnlCanvas.Clear();
		Panels = new();
	}

	public override bool OnMouseWheeled( double dlta )
	{
		OffsetX = OffsetX + dlta * -30;
		InvalidateLayout( true );

		return true;
	}

	public override void OnThink()
	{
		// -- Hmm.. This needs to really just be done in one place
		// -- and made available to everyone.
		var FrameRate = SysTime() - FrameTime;
		FrameTime = SysTime();

		if ( btnRight.IsDown() )
		{
			OffsetX = OffsetX + ( 500 * FrameRate );
			InvalidateLayout( true );
		}

		if ( btnLeft.IsDown() )
		{
			OffsetX = OffsetX - ( 500 * FrameRate );
			InvalidateLayout( true );
		}

		if ( dragndrop.IsDragging() )
		{
			var (x, y) = LocalCursorPos();

			if ( x < 30 )
			{
				OffsetX = OffsetX - ( 350 * FrameRate );
			}
			else if ( x > GetWide() - 30 )
			{
				OffsetX = OffsetX + ( 350 * FrameRate );
			}

			InvalidateLayout( true );
		}
	}

	public override void PerformLayout()
	{
		var (w, h) = GetSize();

		pnlCanvas.SetTall( h );

		double x = 0;

		foreach ( var v in Panels )
		{
			if ( !IsValid( v ) ) continue;
			if ( !v.IsVisible() ) continue;

			v.SetPos( x, 0 );
			v.SetTall( h );
			v.ApplySchemeSettings(); // if ( v.ApplySchemeSettings ) then v:ApplySchemeSettings() end: every panel has one

			x = x + v.GetWide() - m_iOverlap;
		}

		pnlCanvas.SetWide( x + m_iOverlap );

		if ( w < pnlCanvas.GetWide() )
		{
			OffsetX = math.Clamp( OffsetX, 0, pnlCanvas.GetWide() - GetWide() );
		}
		else
		{
			OffsetX = 0;
		}

		pnlCanvas.X = OffsetX * -1;

		btnLeft.SetSize( 15, 15 );
		btnLeft.AlignLeft( 4 );
		btnLeft.AlignBottom( 5 );

		btnRight.SetSize( 15, 15 );
		btnRight.AlignRight( 4 );
		btnRight.AlignBottom( 5 );

		btnLeft.SetVisible( pnlCanvas.X < 0 );
		btnRight.SetVisible( pnlCanvas.X + pnlCanvas.GetWide() > GetWide() );
	}

	public virtual void OnDragModified()
	{
		// -- Override me
	}

	// function PANEL:GenerateExample( classname, sheet, w, h ): GAP, the derma example browser is not ported.
}

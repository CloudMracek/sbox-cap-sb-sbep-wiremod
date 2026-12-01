using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dscrollpanel.lua (GMod)
// ======================================================================================================================================

/// <summary>DScrollPanel: derma.DefineControl("DScrollPanel", "", PANEL, "DPanel").</summary>
public class DScrollPanel : DPanel
{
	// AccessorFunc( PANEL, "Padding", "Padding" ) -- Panel.Padding
	// AccessorFunc( PANEL, "pnlCanvas", "Canvas" )
	public Panel pnlCanvas = null!;
	public void SetCanvas( Panel p ) => pnlCanvas = p;
	public DVScrollBar VBar = null!;
	/// <summary>self.m_bNoSizing (nil unless a script sets it).</summary>
	public bool m_bNoSizing;

	public override void Init()
	{
		base.Init(); // the DPanel base

		pnlCanvas = vgui.Create( "Panel", this );
		pnlCanvas.OnMousePressedHook = ( slf, code ) => slf.GetParent()!.CallOnMousePressed( code );
		pnlCanvas.SetMouseInputEnabled( true );
		pnlCanvas.PerformLayoutFn = ( pnl, _, _ ) =>
		{
			PerformLayoutInternal();
			InvalidateParent();
		};

		// -- Create the scroll bar
		VBar = (DVScrollBar)vgui.Create( "DVScrollBar", this );
		VBar.Dock( RIGHT );

		SetPadding( 0 );
		SetMouseInputEnabled( true );

		// -- This turns off the engine drawing
		SetPaintBackgroundEnabled( false );
		SetPaintBorderEnabled( false );
		SetPaintBackground( false );
	}

	public override void AddItem( Panel pnl )
	{
		pnl.SetParent( GetCanvas() );
	}

	public override void OnChildAdded( Panel child )
	{
		AddItem( child );
	}

	public override void SizeToContents()
	{
		var (w, h) = pnlCanvas.GetSize();
		SetSize( w, h );
	}

	public DVScrollBar GetVBar()
	{
		return VBar;
	}

	public Panel GetCanvas()
	{
		return pnlCanvas;
	}

	public double InnerWidth()
	{
		return GetCanvas().GetWide();
	}

	public void Rebuild()
	{
		GetCanvas().SizeToChildren( false, true );

		// -- Although this behaviour isn't exactly implied, center vertically too
		if ( m_bNoSizing && GetCanvas().GetTall() < GetTall() )
		{
			GetCanvas().SetPos( 0, ( GetTall() - GetCanvas().GetTall() ) * 0.5 );
		}
	}

	public override bool OnMouseWheeled( double dlta )
	{
		return VBar.OnMouseWheeled( dlta );
	}

	public override bool HasOnVScroll => true;
	public override void OnVScroll( double iOffset )
	{
		pnlCanvas.SetPos( 0, iOffset );
	}

	public void ScrollToChild( Panel panel )
	{
		InvalidateLayout( true );

		var (x, y) = pnlCanvas.GetChildPosition( panel );
		var (w, h) = panel.GetSize();

		y = y + h * 0.5;
		y = y - GetTall() * 0.5;

		VBar.AnimateTo( y, 0.5, 0, 0.5 );
	}

	// -- Avoid an infinite loop
	public void PerformLayoutInternal()
	{
		var Tall = pnlCanvas.GetTall();
		var Wide = GetWide();
		double YPos = 0;

		Rebuild();

		VBar.SetUp( GetTall(), pnlCanvas.GetTall() );
		YPos = VBar.GetOffset();

		if ( VBar.Enabled == true ) Wide = Wide - VBar.GetWide();

		pnlCanvas.SetPos( 0, YPos );
		pnlCanvas.SetWide( Wide );

		Rebuild();

		if ( Tall != pnlCanvas.GetTall() )
		{
			VBar.SetScroll( VBar.GetScroll() ); // -- Make sure we are not too far down!
		}
	}

	public override void PerformLayout()
	{
		PerformLayoutInternal();
	}

	public override void Clear()
	{
		pnlCanvas.Clear();
	}
}

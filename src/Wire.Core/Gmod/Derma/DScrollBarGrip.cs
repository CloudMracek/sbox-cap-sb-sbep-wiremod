namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dscrollbargrip.lua (GMod)
// ======================================================================================================================================

/// <summary>DScrollBarGrip: derma.DefineControl("DScrollBarGrip", "A Scrollbar Grip", PANEL, "DPanel").</summary>
public class DScrollBarGrip : DPanel
{
	public override void Init()
	{
		base.Init(); // the DPanel base
	}

	public override void OnMousePressed( int mousecode )
	{
		((DVScrollBar)GetParent()!).Grip( 1 );
	}

	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "ScrollBarGrip", this, w, h );
		return true;
	}
}

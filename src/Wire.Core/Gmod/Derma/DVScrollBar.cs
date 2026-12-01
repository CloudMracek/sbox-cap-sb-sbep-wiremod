using System;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dvscrollbar.lua (GMod)
// ======================================================================================================================================

/*

	DVScrollBar

	Usage:

	Place this control in your panel. You will ideally have another panel or
		control which is bigger than the original panel. This is the Canvas.

	scrollbar:SetUp( _barsize_, _canvassize_ ) should be called whenever
		the size of your 'canvas' changes.

	scrollbar:GetOffset() can be called to get the offset of the canvas.
		You should call this in your PerformLayout function and set the Y
		pos of your canvas to this value.

	Example:

	function PANEL:PerformLayout()

		local Wide = self:GetWide()
		local YPos = 0

		-- Place the scrollbar
		self.VBar:SetPos( self:GetWide() - 16, 0 )
		self.VBar:SetSize( 16, self:GetTall() )

		-- Make sure the scrollbar knows how big our canvas is
		self.VBar:SetUp( self:GetTall(), self.pnlCanvas:GetTall() )

		-- Get data from the scrollbar
		YPos = self.VBar:GetOffset()

		-- If the scrollbar is enabled make the canvas thinner so it will fit in.
		if ( self.VBar.Enabled ) then Wide = Wide - 16 end

		-- Position the canvas according to the scrollbar's data
		self.pnlCanvas:SetPos( self.Padding, YPos + self.Padding )
		self.pnlCanvas:SetSize( Wide - self.Padding * 2, self.pnlCanvas:GetTall() )

	end

*/

/// <summary>DVScrollBar: derma.DefineControl("DVScrollBar", "A Scrollbar", PANEL, "Panel").</summary>
public class DVScrollBar : Panel
{
	// AccessorFunc( PANEL, "m_HideButtons", "HideButtons" )
	public bool m_HideButtons;
	public void SetHideButtons( bool b ) => m_HideButtons = b;
	public bool GetHideButtons() => m_HideButtons;

	public double Offset, Scroll, CanvasSize, BarSize;
	public DButton btnUp = null!, btnDown = null!;
	public DScrollBarGrip btnGrip = null!;
	/// <summary>self.Enabled / self.HasChanged / self.Dragging / self.DraggingCanvas / self.HoldPos: nil until set.</summary>
	public bool? Enabled;
	public bool HasChanged, Dragging;
	public Panel? DraggingCanvas;
	public double HoldPos;

	public override void Init()
	{
		Offset = 0;
		Scroll = 0;
		CanvasSize = 1;
		BarSize = 1;

		btnUp = (DButton)vgui.Create( "DButton", this );
		btnUp.SetText( "" );
		btnUp.DoClick = s => ((DVScrollBar)s.GetParent()!).AddScroll( -1 );
		btnUp.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "ButtonUp", panel, w, h );

		btnDown = (DButton)vgui.Create( "DButton", this );
		btnDown.SetText( "" );
		btnDown.DoClick = s => ((DVScrollBar)s.GetParent()!).AddScroll( 1 );
		btnDown.PaintFunc = ( panel, w, h ) => derma.SkinHook( "Paint", "ButtonDown", panel, w, h );

		btnGrip = (DScrollBarGrip)vgui.Create( "DScrollBarGrip", this );

		SetSize( 15, 15 );
		SetHideButtons( false );
	}

	public override void SetEnabled( bool b )
	{
		if ( !b )
		{
			Offset = 0;
			SetScroll( 0 );
			HasChanged = true;
		}

		SetMouseInputEnabled( b );
		SetVisible( b );

		// -- We're probably changing the width of something in our parent
		// -- by appearing or hiding, so tell them to re-do their layout.
		if ( Enabled != b )
		{
			GetParent()!.InvalidateLayout();

			// if ( self:GetParent().OnScrollbarAppear ) then
			GetParent()!.OnScrollbarAppear();
		}

		Enabled = b;
	}

	public double BarScale()
	{
		if ( BarSize == 0 ) return 1;

		return BarSize / ( CanvasSize + BarSize );
	}

	public void SetUp( double _barsize_, double _canvassize_ )
	{
		BarSize = _barsize_;
		CanvasSize = Math.Max( _canvassize_ - _barsize_, 1 );
		Scroll = math.Clamp( GetScroll(), 0, CanvasSize );

		SetEnabled( _canvassize_ > _barsize_ );

		InvalidateLayout();
	}

	public override bool OnMouseWheeled( double dlta )
	{
		if ( !IsVisible() ) return false;

		// -- We return true if the scrollbar changed.
		// -- If it didn't, we feed the mousehweeling to the parent panel

		return AddScroll( dlta * -2 );
	}

	public bool AddScroll( double dlta )
	{
		var OldScroll = GetScroll();

		dlta = dlta * 25;
		SetScroll( GetScroll() + dlta );

		return OldScroll != GetScroll();
	}

	public void SetScroll( double scrll )
	{
		if ( Enabled != true ) { Scroll = 0; return; }

		Scroll = math.Clamp( scrll, 0, CanvasSize );

		InvalidateLayout();

		// -- If our parent has a OnVScroll function use that, if
		// -- not then invalidate layout (which can be pretty slow)

		var parent = GetParent()!;
		if ( parent.HasOnVScroll )
		{
			parent.OnVScroll( GetOffset() );
		}
		else
		{
			parent.InvalidateLayout();
		}
	}

	public void AnimateTo( double scrll, double length, double? delay = null, double? ease = null )
	{
		var anim = NewAnimation( length, delay, ease );
		var StartPos = Scroll; // anim.StartPos
		var TargetPos = scrll; // anim.TargetPos
		anim.Think = ( anm, pnl, fraction ) =>
		{
			((DVScrollBar)pnl).SetScroll( Lerp( fraction, StartPos, TargetPos ) );
		};
	}

	public double GetScroll()
	{
		if ( Enabled != true ) Scroll = 0;
		return Scroll;
	}

	public double GetOffset()
	{
		if ( Enabled != true ) return 0;
		return Scroll * -1;
	}

	public override void OnThink()
	{
	}

	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "VScrollBar", this, w, h );
		return true;
	}

	public override void OnMousePressed( int mousecode )
	{
		var (x, y) = CursorPos();

		var PageSize = BarSize;

		if ( y > btnGrip.Y )
		{
			SetScroll( GetScroll() + PageSize );
		}
		else
		{
			SetScroll( GetScroll() - PageSize );
		}
	}

	public override void OnMouseReleased( int mousecode )
	{
		Dragging = false;
		DraggingCanvas = null;
		MouseCapture( false );

		btnGrip.Depressed = false;
	}

	public override void OnCursorMoved( double lx, double ly )
	{
		if ( Enabled != true ) return;
		if ( !Dragging ) return;

		var (x, y) = ScreenToLocal( 0, gui.MouseY() );

		// -- Uck.
		y = y - btnUp.GetTall();
		y = y - HoldPos;

		var BtnHeight = GetWide();
		if ( GetHideButtons() ) BtnHeight = 0;

		var TrackSize = GetTall() - BtnHeight * 2 - btnGrip.GetTall();

		y = y / TrackSize;

		SetScroll( y * CanvasSize );
	}

	public void Grip( double _ = 0 )
	{
		if ( Enabled != true ) return;
		if ( BarSize == 0 ) return;

		MouseCapture( true );
		Dragging = true;

		var (x, y) = btnGrip.ScreenToLocal( 0, gui.MouseY() );
		HoldPos = y;

		btnGrip.Depressed = true;
	}

	public override void PerformLayout()
	{
		var Wide = GetWide();
		var BtnHeight = Wide;
		if ( GetHideButtons() ) BtnHeight = 0;
		var Scroll = GetScroll() / CanvasSize;
		var BarSize = Math.Max( BarScale() * ( GetTall() - ( BtnHeight * 2 ) ), 10 );
		var Track = GetTall() - ( BtnHeight * 2 ) - BarSize;
		Track = Track + 1;

		Scroll = Scroll * Track;

		btnGrip.SetPos( 0, BtnHeight + Scroll );
		btnGrip.SetSize( Wide, BarSize );

		if ( BtnHeight > 0 )
		{
			btnUp.SetPos( 0, 0 );
			btnUp.SetSize( Wide, BtnHeight );

			btnDown.SetPos( 0, GetTall() - BtnHeight );
			btnDown.SetSize( Wide, BtnHeight );

			btnUp.SetVisible( true );
			btnDown.SetVisible( true );
		}
		else
		{
			btnUp.SetVisible( false );
			btnDown.SetVisible( false );
			btnDown.SetSize( Wide, BtnHeight );
			btnUp.SetSize( Wide, BtnHeight );
		}
	}
}

public partial class Panel
{
	/// <summary>PANEL:OnScrollbarAppear() of a scrollbar's parent (nil on the base Panel: the empty call is the same).</summary>
	public virtual void OnScrollbarAppear() { }
	/// <summary>self:GetParent().OnVScroll ~= nil: a control that defines PANEL:OnVScroll overrides this to true.</summary>
	public virtual bool HasOnVScroll => false;
	/// <summary>PANEL:OnVScroll(iOffset).</summary>
	public virtual void OnVScroll( double iOffset ) { }
}

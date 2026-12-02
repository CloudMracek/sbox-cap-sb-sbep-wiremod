using System.Collections.Generic;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>vgui/dscrollpanel.lua, dvscrollbar.lua, dscrollbargrip.lua and panel/animation.lua on VguiEngine: layout, the wheel, the grip, paging, animations.</summary>
public class DScrollPanelTests
{
	// a frame at 100,100; the scroll panel at 10,40 in it, 100 x 100; ten 30 tall items under it (300 tall canvas)
	static (DScrollPanel Sp, List<Panel> Items) Make()
	{
		var w = new GmodWorld( new WireWorld { Game = new FakeWorld() } );
		w.Enter();
		vgui.Roots.Clear();
		vgui.MouseCapturePanel = null;
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 100, 100 );
		f.SetSize( 400, 300 );
		f.MakePopup();
		var sp = (DScrollPanel)vgui.Create( "DScrollPanel", f );
		sp.SetPos( 10, 40 );
		sp.SetSize( 100, 100 );
		var items = new List<Panel>();
		for ( var i = 0; i < 10; i++ )
		{
			var it = vgui.Create( "DPanel", sp );
			it.SetPos( 0, i * 30 );
			it.SetSize( 50, 30 );
			items.Add( it );
		}
		VguiEngine.Frame( 0, 0 );
		VguiEngine.Frame( 0, 0 );
		return (sp, items);
	}

	[Fact]
	public void ItemsGoIntoTheCanvasAndTheBarAppears()
	{
		var (sp, items) = Make();
		Assert.All( items, it => Assert.Same( sp.GetCanvas(), it.Parent ) ); // OnChildAdded -> AddItem
		Assert.Equal( 2, sp.Children.Count ); // the canvas and the VBar only
		Assert.True( sp.VBar.Enabled );
		Assert.Equal( (85.0, 0.0, 15.0, 100.0), (sp.VBar.X, sp.VBar.Y, sp.VBar.W, sp.VBar.H) ); // Dock( RIGHT )
		Assert.Equal( (85.0, 300.0), (sp.pnlCanvas.W, sp.pnlCanvas.H) ); // SizeToChildren( false, true ), Wide - VBar:GetWide()
		Assert.Equal( 200.0, sp.VBar.CanvasSize );
		// grip: BarScale 100 / 300 of the 70 track (minus the two 15 buttons), below the up button
		Assert.Equal( 15.0, sp.VBar.btnGrip.Y );
		Assert.Equal( 70.0 / 3, sp.VBar.btnGrip.H, 6 );
	}

	[Fact]
	public void AShortCanvasHidesTheBar()
	{
		var (sp, items) = Make();
		foreach ( var it in items.GetRange( 3, 7 ) ) it.Remove();
		sp.InvalidateLayout( true );
		Assert.False( sp.VBar.Enabled );
		Assert.False( sp.VBar.Visible );
		Assert.Equal( 0.0, sp.VBar.GetOffset() );
		Assert.Equal( 100.0, sp.pnlCanvas.W );
	}

	[Fact]
	public void TheWheelOverAnItemScrollsFiftyAndStopsAtTheEnd()
	{
		var (sp, items) = Make();
		VguiEngine.Frame( 100 + 10 + 20, 100 + 40 + 20 ); // over item 1
		Assert.Same( items[0], VguiEngine.Hovered );
		VguiEngine.MouseWheeled( -1 ); // the item and the canvas pass it on, DScrollPanel:OnMouseWheeled -> VBar: AddScroll( 2 )
		Assert.Equal( 50.0, sp.VBar.GetScroll() );
		Assert.Equal( -50.0, sp.pnlCanvas.Y ); // OnVScroll
		for ( var i = 0; i < 5; i++ ) VguiEngine.MouseWheeled( -1 );
		Assert.Equal( 200.0, sp.VBar.GetScroll() ); // math.Clamp( scrll, 0, self.CanvasSize )
		VguiEngine.MouseWheeled( 1 );
		Assert.Equal( 150.0, sp.VBar.GetScroll() );
	}

	[Fact]
	public void DraggingTheGripScrollsByTheTrack()
	{
		var (sp, _) = Make();
		var bar = sp.VBar;
		// the bar is at 195,140 on the screen; the grip from 15 to 38.3
		VguiEngine.Frame( 200, 160 );
		Assert.Same( bar.btnGrip, VguiEngine.Hovered );
		VguiEngine.MousePressed( GmodConst.MOUSE_LEFT ); // DScrollBarGrip:OnMousePressed -> Grip
		Assert.True( bar.Dragging );
		Assert.True( bar.btnGrip.Depressed );
		Assert.Equal( 5.0, bar.HoldPos );
		VguiEngine.Frame( 200, 195 ); // OnCursorMoved of the capture: ( 55 - 15 - 5 ) / ( 100 - 30 - 23.3 ) of 200
		Assert.Equal( 0.75 * 200, bar.GetScroll(), 6 );
		VguiEngine.MouseReleased( GmodConst.MOUSE_LEFT ); // the capture gets the release
		Assert.False( bar.Dragging );
		Assert.False( bar.btnGrip.Depressed );
		Assert.Null( vgui.MouseCapturePanel );
	}

	[Fact]
	public void AClickOnTheTrackPagesByTheBarSizeAndTheButtonsByTwentyFive()
	{
		var (sp, _) = Make();
		var bar = sp.VBar;
		VguiEngine.Frame( 200, 140 + 70 ); // below the grip, above the down button
		Assert.Same( bar, VguiEngine.Hovered );
		VguiEngine.MousePressed( GmodConst.MOUSE_LEFT );
		Assert.Equal( 100.0, bar.GetScroll() ); // + PageSize
		bar.btnUp.CallDoClick();
		Assert.Equal( 75.0, bar.GetScroll() );
		bar.btnDown.CallDoClick();
		bar.btnDown.CallDoClick();
		Assert.Equal( 125.0, bar.GetScroll() );
	}

	[Fact]
	public void ScrollToChildAnimatesTheBarToCentreTheChild()
	{
		var (sp, items) = Make();
		sp.ScrollToChild( items[6] ); // ( 180 + 15 ) - 50
		var anim = Assert.Single( sp.VBar.m_AnimList! );
		anim.StartTime -= 1; anim.EndTime -= 1; // the half second has passed
		VguiEngine.Frame( 0, 0 );
		Assert.Equal( 145.0, sp.VBar.GetScroll() );
		Assert.Empty( sp.VBar.m_AnimList! );
	}

	[Fact]
	public void AnAnimationEasesInOutAndRunsItsOnEnd()
	{
		new GmodWorld( new WireWorld { Game = new FakeWorld(), SysTime = () => 1000 } ).Enter(); // SysTime stands still: the fraction is exactly the one asked for
		var p = vgui.Create( "Panel" );
		p.SetPos( 0, 0 );
		var ended = 0;
		p.MoveTo( 100, 0, 1, -0.5, null, ( _, _ ) => ended++ ); // half way
		p.AnimationThink!( p );
		Assert.InRange( p.X, 45, 55 ); // Fraction ^ ( 1 - ( Fraction - 0.5 ) ) at 0.5
		Assert.Equal( 0, ended );
		p.m_AnimList![0].StartTime -= 1; p.m_AnimList[0].EndTime -= 1;
		p.AnimationThink( p );
		Assert.Equal( 100.0, p.X );
		Assert.Equal( 1, ended );
		Assert.Empty( p.m_AnimList );
	}

	[Fact]
	public void SetTermRemovesThePanel()
	{
		vgui.Roots.Clear();
		var p = vgui.Create( "Panel" );
		p.SetTerm( -1 );
		VguiEngine.Frame( 0, 0 );
		Assert.True( p.IsRemoved );
	}

	[Fact]
	public void LerpClampsAsUtilLuaDoes()
	{
		Assert.Equal( 10.0, Gmod.Gmod.Lerp( 2, 0, 10 ) );
		Assert.Equal( 0.0, Gmod.Gmod.Lerp( -1, 0, 10 ) );
		Assert.Equal( 2.5, Gmod.Gmod.Lerp( 0.25, 0, 10 ) );
	}
}

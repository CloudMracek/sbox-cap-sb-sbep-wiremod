using Wire.Cap.Vgui;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Ui;

/// <summary>vgui/dnumberwang.lua, vgui/dslider.lua and CAP's vgui/doldnumslider.lua on VguiEngine.</summary>
public class DNumberWangSliderTests
{
	static (GmodWorld W, DFrame F) Make()
	{
		var w = new GmodWorld( new WireWorld { Game = new FakeWorld() } );
		w.Enter();
		DTextEntry.Register();
		DOldNumSlider.Register();
		vgui.Roots.Clear();
		vgui.KeyboardFocus = null;
		var f = (DFrame)vgui.Create( "DFrame" );
		f.SetPos( 100, 100 );
		f.SetSize( 400, 300 );
		f.MakePopup();
		return (w, f);
	}

	[Fact]
	public void Wang_clamps_formats_and_trims_zeros()
	{
		var (_, f) = Make();
		var wang = (DNumberWang)vgui.Create( "DNumberWang", f );
		Assert.Equal( 20.0, wang.H );
		Assert.Equal( "0", wang.GetText() );
		wang.SetValue( 3.5 );
		Assert.Equal( "3.5", wang.GetText() );
		wang.SetValue( 250 );
		Assert.Equal( "100", wang.GetText() ); // max 100, "100.00" trimmed
		wang.SetValue( -4 );
		Assert.Equal( "0", wang.GetText() ); // min 0
		wang.SetDecimals( 0 );
		wang.SetValue( "7.9" );
		Assert.Equal( "7", wang.GetText() ); // Format( "%i" )
		Assert.Equal( 7, wang.GetValue() );
	}

	[Fact]
	public void Wang_buttons_step_by_the_interval_and_report_changes()
	{
		var (_, f) = Make();
		var wang = (DNumberWang)vgui.Create( "DNumberWang", f );
		wang.SetPos( 10, 10 ); wang.SetWide( 100 );
		double last = -1;
		( (Panel)wang ).OnValueChanged = ( _, v ) => last = v;
		wang.SetInterval( 5 );
		wang.Up.DoClick!( wang.Up );
		Assert.Equal( 5, wang.GetValue() );
		wang.Down.DoClick!( wang.Down );
		wang.Down.DoClick!( wang.Down );
		Assert.Equal( 0, wang.GetValue() ); // clamped at the min
		wang.Up.DoClick!( wang.Up );
		Assert.Equal( 5, last );
		Assert.Equal( 0.5, wang.GetFraction() * 10, 6 );
		wang.SetFraction( 0.2 );
		Assert.Equal( 20, wang.GetValue() );
	}

	[Fact]
	public void Slider_drags_the_knob_and_translates_values()
	{
		var (_, f) = Make();
		var s = (DSlider)vgui.Create( "DSlider", f );
		s.SetPos( 10, 40 ); s.SetSize( 200, 15 );
		s.SetTrapInside( true );
		double seen = -1;
		s.TranslateValuesFn = ( _, x, y ) => { seen = x; return (x, y); };
		VguiEngine.Frame( 100 + 10 + 100, 100 + 40 + 7 );
		VguiEngine.MousePressed( GmodConst.MOUSE_LEFT );
		Assert.True( s.Dragging || s.Knob.Depressed );
		Assert.Equal( 0.5, s.GetSlideX()!.Value, 1 );
		VguiEngine.Frame( 100 + 10 + 192, 100 + 40 + 7 );
		Assert.Equal( 1.0, s.GetSlideX()!.Value, 2 );
		VguiEngine.MouseReleased( GmodConst.MOUSE_LEFT );
		Assert.False( s.Dragging );
		Assert.True( seen > 0.9 );
		Assert.Equal( 0.5, s.GetLockY() );
	}

	[Fact]
	public void OldNumSlider_wang_and_slider_follow_each_other()
	{
		var (_, f) = Make();
		var o = (DOldNumSlider)vgui.Create( "DOldNumSlider", f );
		o.SetWide( 200 );
		o.SetMinMax( 0, 10 );
		o.SetDecimals( 0 );
		double got = -1;
		( (Panel)o ).OnValueChanged = ( _, v ) => got = v;
		o.SetValue( 4 );
		o.PerformLayout();
		Assert.Equal( 4, o.GetValue() );
		Assert.Equal( 4, got );
		Assert.Equal( 0.4, o.Slider.GetSlideX()!.Value, 6 );
		Assert.Equal( 35, o.H );
		o.SetText( "Limit" );
		Assert.Equal( "Limit", o.Label.GetText() );
		var (x, y) = o.TranslateSliderValues( 0.9, 0.5 );
		Assert.Equal( 9, o.GetValue() );
		Assert.Equal( 0.9, x, 6 );
	}
}

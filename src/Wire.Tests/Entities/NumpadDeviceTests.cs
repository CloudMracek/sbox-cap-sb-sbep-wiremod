using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class WireInputKeyTests
{
	[Fact]
	public void MomentaryKeyHoldsValueWhileDown()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var i = Dev.Own( new WireInputKey( w ), p );
		Assert.Equal( "gmod_wire_input", i.ClassName );
		i.Setup( 3, false, 0, 9 );
		Assert.Equal( "(2)\n(0 - 9) = 0", i.OverlayText );
		w.Numpad.Press( p, 3 );
		Assert.Equal( 9.0, Dev.N( i ) );
		Assert.Equal( "(2)\n(0 - 9) = 9", i.OverlayText );
		w.Numpad.Release( p, 3 );
		Assert.Equal( 0.0, Dev.N( i ) );
		w.Numpad.Press( new FakePlayer( 8, "Other" ), 3 ); // other players' keys do nothing
		Assert.Equal( 0.0, Dev.N( i ) );
	}

	[Fact]
	public void ToggleFlipsOnEachPressAndIgnoresRelease()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var i = Dev.Own( new WireInputKey( w ), p );
		i.Setup( 1, true, 0, 2 );
		w.Numpad.Press( p, 1 ); w.Numpad.Release( p, 1 );
		Assert.Equal( 2.0, Dev.N( i ) );
		w.Numpad.Press( p, 1 );
		Assert.Equal( 0.0, Dev.N( i ) );
	}

	[Fact]
	public void ResetupReplacesTheKey()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var i = Dev.Own( new WireInputKey( w ), p );
		i.Setup( 1, false, 0, 1 );
		i.Setup( 2, false, 0, 1 );
		w.Numpad.Press( p, 1 );
		Assert.Equal( 0.0, Dev.N( i ) );
		w.Numpad.Press( p, 2 );
		Assert.Equal( 1.0, Dev.N( i ) );
	}
}

public class WireOutputKeyTests
{
	[Fact]
	public void PressesWhileInputPositive()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var o = Dev.Own( new WireOutputKey( w ), p );
		Assert.Equal( "gmod_wire_output", o.ClassName );
		o.Setup( 5 );
		Assert.Equal( "4", o.OverlayText );
		int downs = 0, ups = 0;
		w.Numpad.OnDown( p, 5, () => { downs++; return true; } );
		w.Numpad.OnUp( p, 5, () => { ups++; return true; } );
		var a = Dev.Drive( o, "A" );
		Dev.Set( a, 3.0 );
		Dev.Set( a, 4.0 ); // still on: no second press
		Assert.Equal( (1, 0), (downs, ups) );
		Dev.Set( a, 0.0 );
		Assert.Equal( (1, 1), (downs, ups) );
		Dev.Set( a, -1.0 );
		Assert.Equal( (1, 1), (downs, ups) );
	}
}

public class WireDualInputTests
{
	[Fact]
	public void TwoKeysSelectTwoValues()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var d = Dev.Own( new WireDualInput( w ), p );
		Assert.Equal( "gmod_wire_dual_input", d.ClassName );
		d.Setup( 1, 2, false, 0, 5, -5 );
		Assert.Equal( "(-5 - 0 - 5) = 0", d.OverlayText );
		w.Numpad.Press( p, 1 );
		Assert.Equal( 5.0, Dev.N( d ) );
		w.Numpad.Release( p, 1 );
		Assert.Equal( 0.0, Dev.N( d ) );
		w.Numpad.Press( p, 2 );
		Assert.Equal( -5.0, Dev.N( d ) );
		Assert.Equal( "(-5 - 0 - 5) = -5", d.OverlayText );
	}

	[Fact]
	public void ToggleOnlyFlipsWithTheSameKey()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var d = Dev.Own( new WireDualInput( w ), p );
		d.Setup( 1, 2, true, 0, 5, -5 );
		w.Numpad.Press( p, 1 );
		Assert.Equal( 5.0, Dev.N( d ) );
		w.Numpad.Press( p, 2 ); // other key: switches to its value instead of toggling
		Assert.Equal( -5.0, Dev.N( d ) );
		w.Numpad.Press( p, 2 ); // same key again: toggles off
		Assert.Equal( 0.0, Dev.N( d ) );
	}
}

public class WireAdvInputTests
{
	[Fact]
	public void RampsAtSpeedAndClamps()
	{
		var w = new WireWorld { TickInterval = 0.5 };
		var p = Dev.Player();
		var a = Dev.Own( new WireAdvInput( w ), p );
		Assert.Equal( "gmod_wire_adv_input", a.ClassName );
		a.Setup( 1, 2, false, 0, 10, 5, 2 );
		Assert.Equal( "(0 - 10) = 5", a.OverlayText );
		w.Numpad.Press( p, 1 );
		Dev.Tick( w ); // t=0.5, LastThink was 0: 5 + 2*0.5
		Assert.Equal( 6.0, Dev.N( a ) );
		Dev.Tick( w ); // t=1.0: next think was 0.52
		Assert.Equal( 7.0, Dev.N( a ) );
		Dev.Tick( w, 10 );
		Assert.Equal( 10.0, Dev.N( a ) );
		w.Numpad.Release( p, 1 );
		w.Numpad.Press( p, 2 );
		Dev.Tick( w );
		Assert.Equal( 9.0, Dev.N( a ) );
	}

	[Fact]
	public void ResetReturnsToStart()
	{
		var w = new WireWorld { TickInterval = 1 };
		var p = Dev.Player();
		var a = Dev.Own( new WireAdvInput( w ), p );
		a.Setup( 1, 2, false, 0, 10, 5, 1 );
		w.Numpad.Press( p, 1 );
		Dev.Tick( w ); // 5 + 1*1*1
		Assert.Equal( 6.0, Dev.N( a ) );
		Dev.Set( Dev.Drive( a, "Reset" ), 1.0 );
		Assert.Equal( 5.0, Dev.N( a ) );
	}
}

public class WireIndicatorTests
{
	[Fact]
	public void ColourInterpolatesBetweenAAndB()
	{
		var w = new WireWorld();
		var i = new WireIndicator( w );
		Assert.Equal( "gmod_wire_indicator", i.ClassName );
		i.Setup( 0, 255, 0, 0, 255, 10, 0, 255, 0, 255 );
		Assert.Equal( new WireColor( 255, 0, 0, 255 ), i.Color );
		var a = Dev.Drive( i, "A" );
		Dev.Set( a, 5.0 );
		Assert.Equal( new WireColor( 127.5, 127.5, 0, 255 ), i.Color );
		Dev.Set( a, 100.0 ); // factor clamps at 1
		Assert.Equal( new WireColor( 0, 255, 0, 255 ), i.Color );
		Dev.Set( a, -4.0 );
		Assert.Equal( new WireColor( 255, 0, 0, 255 ), i.Color );
	}

	[Fact]
	public void DegenerateRangeDoesNotThrow()
	{
		var w = new WireWorld();
		var i = new WireIndicator( w );
		i.Setup( 1, 0, 0, 0, 255, 1, 255, 255, 255, 255 );
		Dev.Set( Dev.Drive( i, "A" ), 1.0 ); // 0/0 -> NaN -> clamp -> 0
		Assert.Equal( new WireColor( 0, 0, 0, 255 ), i.Color );
	}
}

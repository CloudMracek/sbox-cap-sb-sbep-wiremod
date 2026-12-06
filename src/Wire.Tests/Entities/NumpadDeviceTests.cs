using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class NumpadTranslatedTests
{
	static (WireEntDevice D, T E) Mk<T>( WireWorld w, string cls, IGamePlayer p, Dictionary<string, object>? settings = null ) where T : BaseWireEntity
	{
		var d = (WireEntDevice)EntityRegistry.Create( w, cls, settings ?? new Dictionary<string, object>(), p )!;
		return (d, (T)d.Scripted!);
	}

	[Fact]
	public void InputMomentaryKeyHoldsValueWhileDown()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (i, e) = Mk<GmodWireInput>( w, "gmod_wire_input", p );
		Assert.Equal( "gmod_wire_input", i.ClassName );
		e.Call( "Setup", 3.0, false, 0.0, 9.0 );
		Dev.Tick( w );
		Assert.Equal( "(2)\n(0 - 9) = 0", i.OverlayText );
		w.Numpad.Press( p, 3 );
		Assert.Equal( 9.0, Dev.N( i ) );
		Dev.Tick( w );
		Assert.Equal( "(2)\n(0 - 9) = 9", i.OverlayText );
		w.Numpad.Release( p, 3 );
		Assert.Equal( 0.0, Dev.N( i ) );
		w.Numpad.Press( new FakePlayer( 8, "Other" ), 3 ); // other players' keys do nothing
		Assert.Equal( 0.0, Dev.N( i ) );
	}

	[Fact]
	public void InputToggleFlipsOnEachPressAndIgnoresRelease()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (i, e) = Mk<GmodWireInput>( w, "gmod_wire_input", p );
		e.Call( "Setup", 1.0, true, 0.0, 2.0 );
		w.Numpad.Press( p, 1 ); w.Numpad.Release( p, 1 );
		Assert.Equal( 2.0, Dev.N( i ) );
		w.Numpad.Press( p, 1 );
		Assert.Equal( 0.0, Dev.N( i ) );
	}

	[Fact]
	public void InputResetupReplacesTheKey()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (i, e) = Mk<GmodWireInput>( w, "gmod_wire_input", p );
		e.Call( "Setup", 1.0, false, 0.0, 1.0 );
		e.Call( "Setup", 2.0, false, 0.0, 1.0 );
		w.Numpad.Press( p, 1 );
		Assert.Equal( 0.0, Dev.N( i ) );
		w.Numpad.Press( p, 2 );
		Assert.Equal( 1.0, Dev.N( i ) );
	}

	[Fact]
	public void OutputPressesWhileInputPositive()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (o, e) = Mk<GmodWireOutput>( w, "gmod_wire_output", p );
		Assert.Equal( "gmod_wire_output", o.ClassName );
		e.Call( "Setup", 5.0 );
		Dev.Tick( w );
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

	[Fact]
	public void DualInputTwoKeysSelectTwoValues()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (d, e) = Mk<GmodWireDualInput>( w, "gmod_wire_dual_input", p );
		Assert.Equal( "gmod_wire_dual_input", d.ClassName );
		e.Call( "Setup", 1.0, 2.0, false, 0.0, 5.0, -5.0 );
		Dev.Tick( w );
		Assert.Equal( "(-5 - 0 - 5) = 0", d.OverlayText );
		w.Numpad.Press( p, 1 );
		Assert.Equal( 5.0, Dev.N( d ) );
		w.Numpad.Release( p, 1 );
		Assert.Equal( 0.0, Dev.N( d ) );
		w.Numpad.Press( p, 2 );
		Assert.Equal( -5.0, Dev.N( d ) );
		Dev.Tick( w );
		Assert.Equal( "(-5 - 0 - 5) = -5", d.OverlayText );
	}

	[Fact]
	public void DualInputToggleOnlyFlipsWithTheSameKey()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (d, e) = Mk<GmodWireDualInput>( w, "gmod_wire_dual_input", p );
		e.Call( "Setup", 1.0, 2.0, true, 0.0, 5.0, -5.0 );
		w.Numpad.Press( p, 1 );
		Assert.Equal( 5.0, Dev.N( d ) );
		w.Numpad.Press( p, 2 ); // other key: switches to its value instead of toggling
		Assert.Equal( -5.0, Dev.N( d ) );
		w.Numpad.Press( p, 2 ); // same key again: toggles off
		Assert.Equal( 0.0, Dev.N( d ) );
	}

	[Fact]
	public void AdvInputRampsAtSpeedAndClamps()
	{
		var w = new WireWorld { TickInterval = 0.5 };
		var p = Dev.Player();
		var (a, e) = Mk<GmodWireAdvInput>( w, "gmod_wire_adv_input", p );
		Assert.Equal( "gmod_wire_adv_input", a.ClassName );
		e.Call( "Setup", 1.0, 2.0, false, 0.0, 10.0, 5.0, 2.0 );
		Dev.Tick( w );
		Assert.Equal( "(0 - 10) = 5", a.OverlayText );
		w.Numpad.Press( p, 1 );
		var before = Dev.N( a );
		Dev.Tick( w, 4 );
		Assert.True( Dev.N( a ) > before );
		Dev.Tick( w, 20 );
		Assert.Equal( 10.0, Dev.N( a ) );
		w.Numpad.Release( p, 1 );
		w.Numpad.Press( p, 2 );
		Dev.Tick( w, 2 );
		Assert.True( Dev.N( a ) < 10.0 );
	}

	[Fact]
	public void AdvInputResetReturnsToStart()
	{
		var w = new WireWorld { TickInterval = 1 };
		var p = Dev.Player();
		var (a, e) = Mk<GmodWireAdvInput>( w, "gmod_wire_adv_input", p );
		e.Call( "Setup", 1.0, 2.0, false, 0.0, 10.0, 5.0, 1.0 );
		w.Numpad.Press( p, 1 );
		Dev.Tick( w, 2 );
		Assert.True( Dev.N( a ) > 5.0 );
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

using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class WireRelayTests
{
	static Dictionary<string, object> Settings( double?[] keys, double? off, bool toggle, double normclose, double poles, double throws, bool nokey )
	{
		var d = new Dictionary<string, object> { ["toggle"] = toggle, ["normclose"] = normclose, ["poles"] = poles, ["throws"] = throws, ["nokey"] = nokey };
		for ( int k = 0; k < 5; k++ ) if ( keys[k] is { } v ) d["keygroup" + (k + 1)] = v;
		if ( off is { } o ) d["keygroupoff"] = o;
		return d;
	}

	static (WireEntDevice D, GmodWireRelay E) Make( WireWorld w, double poles, double throws, bool toggle = false, bool nokey = true, double normclose = 0, double?[]? keys = null, double? off = null, IGamePlayer? p = null )
	{
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_relay", Settings( keys ?? new double?[5], off, toggle, normclose, poles, throws, nokey ), p )!;
		return (d, Assert.IsType<GmodWireRelay>( d.Scripted ));
	}

	[Fact]
	public void PortsAndOverlayFollowPolesAndThrows()
	{
		var w = new WireWorld();
		var (r, _) = Make( w, 2, 3 );
		Dev.Tick( w );
		Assert.Equal( "gmod_wire_relay", r.ClassName );
		Assert.Equal( new[] { "1A", "2A", "3A", "1B", "2B", "3B", "Switch" }, r.Inputs!.Values.OrderBy( i => i.Num ).Select( i => i.Name ).ToArray() );
		Assert.Equal( new[] { "A", "B" }, r.Outputs!.Values.OrderBy( o => o.Num ).Select( o => o.Name ).ToArray() );
		Assert.Equal( "2P3T Sel: off\nA: 0\nB: 0", r.OverlayText );
	}

	[Fact]
	public void PolesAndThrowsAreClamped()
	{
		var w = new WireWorld();
		var (r, _) = Make( w, 12, 99 );
		Dev.Tick( w );
		Assert.Equal( 8, r.Outputs!.Count );
		Assert.Equal( 81, r.Inputs!.Count );
		Assert.StartsWith( "8P10T Sel: off", r.OverlayText );
	}

	[Fact]
	public void SwitchSelectsThrow()
	{
		var w = new WireWorld();
		var (r, _) = Make( w, 2, 3 );
		var b2 = Dev.Drive( r, "2B" );
		var sw = Dev.Drive( r, "Switch" );
		Dev.Set( b2, 7.0 );
		Assert.Equal( 0.0, Dev.N( r, "B" ) ); // throw 0 (off) selected
		Dev.Set( sw, 2.0 );
		Assert.Equal( 7.0, Dev.N( r, "B" ) );
		Dev.Tick( w );
		Assert.Equal( "2P3T Sel: 2\nA: 0\nB: 7", r.OverlayText );
		Dev.Set( sw, 4.0 ); // above the throws: ignored
		Assert.Equal( 7.0, Dev.N( r, "B" ) );
		Dev.Set( sw, -1.0 ); // abs
		Assert.Equal( 0.0, Dev.N( r, "B" ) );
		Dev.Tick( w );
		Assert.StartsWith( "2P3T Sel: 1\n", r.OverlayText );
		Dev.Set( sw, 1.5 ); // no input called 1.5B
		Dev.Tick( w );
		Assert.StartsWith( "2P3T Sel: 1.5\n", r.OverlayText );
	}

	[Fact]
	public void ChangingTheSelectedInputUpdatesOutput()
	{
		var w = new WireWorld();
		var (r, _) = Make( w, 1, 2, normclose: 2 );
		Dev.Tick( w );
		Assert.StartsWith( "1P2T Sel: 2", r.OverlayText );
		Dev.Set( Dev.Drive( r, "2A" ), 9.0 );
		Assert.Equal( 9.0, Dev.N( r, "A" ) );
		Dev.Set( Dev.Drive( r, "1A" ), 4.0 );
		Assert.Equal( 9.0, Dev.N( r, "A" ) );
	}

	[Fact]
	public void NumpadKeysSelectWhileHeld()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (r, e) = Make( w, 1, 2, nokey: false, keys: new double?[] { 10, 11, null, null, null }, p: p );
		Dev.Set( Dev.Drive( r, "2A" ), 6.0 );
		w.Numpad.Press( p, 11 );
		Assert.Equal( 6.0, Dev.N( r, "A" ) );
		Assert.Equal( 2.0, e.selinput );
		w.Numpad.Release( p, 11 );
		Assert.Equal( 0.0, Dev.N( r, "A" ) );
		Assert.Equal( 0.0, e.selinput );
		w.Numpad.Press( new FakePlayer( 9, "Other" ), 11 );
		Assert.Equal( 0.0, e.selinput );
	}

	[Fact]
	public void ToggleOnlyTogglesTheSameKey()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (_, e) = Make( w, 1, 2, toggle: true, nokey: false, keys: new double?[] { 10, 11, null, null, null }, p: p );
		w.Numpad.Press( p, 10 ); w.Numpad.Release( p, 10 );
		Assert.Equal( 1.0, e.selinput );
		w.Numpad.Press( p, 11 ); w.Numpad.Release( p, 11 );
		Assert.Equal( 2.0, e.selinput );
		w.Numpad.Press( p, 11 );
		Assert.Equal( 0.0, e.selinput );
	}

	[Fact]
	public void KeygroupOffSelectsThrowZero()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (_, e) = Make( w, 1, 2, nokey: false, normclose: 1, off: 20, p: p );
		Assert.Equal( 1.0, e.selinput );
		w.Numpad.Press( p, 20 );
		Assert.Equal( 0.0, e.selinput );
		w.Numpad.Release( p, 20 ); // not toggle: back to normclose
		Assert.Equal( 1.0, e.selinput );
	}
}

/// <summary>lua/entities/gmod_wire_numpad.lua, through the engine path (registry device + translated entity).</summary>
public class WireNumpadTests
{
	static (WireEntDevice D, GmodWireNumpad E) Make( WireWorld w, IGamePlayer? p, bool toggle, double off, double on )
	{
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_numpad", new Dictionary<string, object> { ["toggle"] = toggle, ["value_off"] = off, ["value_on"] = on }, p )!;
		return (d, Assert.IsType<GmodWireNumpad>( d.Scripted ));
	}

	[Fact]
	public void PortsAreTheSixteenKeys()
	{
		var (d, _) = Make( new WireWorld(), Dev.Player(), false, 0, 1 );
		Assert.Equal( "gmod_wire_numpad", d.ClassName );
		Assert.Equal( "Numpad", d.WireDebugName );
		var names = d.Inputs!.Values.OrderBy( i => i.Num ).Select( i => i.Name ).ToArray();
		Assert.Equal( new[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", ".", "enter", "+", "-", "*", "/" }, names );
		Assert.Equal( names, d.Outputs!.Values.OrderBy( o => o.Num ).Select( o => o.Name ).ToArray() );
	}

	[Fact]
	public void KeysDriveOutputsAndOverlay()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (d, _) = Make( w, p, false, 2, 5 );
		Assert.Equal( "", d.OverlayText );
		w.Numpad.Press( p, 39 ); // "2"
		Assert.Equal( 5.0, Dev.N( d, "2" ) );
		Dev.Tick( w, 1 ); // the host mirrors the overlay text on its tick
		Assert.Equal( " 2", d.OverlayText ); // string.sub(txt, 2) keeps the space after the cut comma
		w.Numpad.Press( p, 46 ); // "9"
		Dev.Tick( w, 1 );
		Assert.Equal( " 2, 9", d.OverlayText );
		w.Numpad.Release( p, 39 );
		Assert.Equal( 2.0, Dev.N( d, "2" ) );
		Dev.Tick( w, 1 );
		Assert.Equal( " 9", d.OverlayText );
		w.Numpad.Press( p, 51 ); // enter
		Assert.Equal( 1.0, d.ReadCell( 11 ) );
		Dev.Tick( w, 1 );
		Assert.Equal( " 9, enter", d.OverlayText );
		// another player's keys are not the owner's
		w.Numpad.Press( Dev.Player(), 38 );
		Assert.Equal( 0.0, Dev.N( d, "1" ) );
	}

	[Fact]
	public void ToggleFlipsOnEachPress()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (d, _) = Make( w, p, true, 0, 1 );
		w.Numpad.Press( p, 38 ); w.Numpad.Release( p, 38 );
		Assert.Equal( 1.0, Dev.N( d, "1" ) );
		w.Numpad.Press( p, 38 );
		Assert.Equal( 0.0, Dev.N( d, "1" ) );
		Dev.Tick( w, 1 );
		Assert.Equal( "", d.OverlayText );
	}

	[Fact]
	public void InputsPressTheOwnersKeysOnce()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (d, _) = Make( w, p, false, 0, 1 );
		var seen = new List<int>();
		w.Numpad.OnDown( p, 52, () => { seen.Add( 52 ); return true; } ); // "."
		w.Numpad.OnUp( p, 52, () => { seen.Add( -52 ); return true; } );
		var src = Dev.Drive( d, "." );
		Dev.Set( src, 3.0 );
		Dev.Set( src, 4.0 ); // numpad.Activate: the key is down already (pl.keystate), no second press
		Dev.Set( src, 0.0 );
		Assert.Equal( new[] { -52, 52, -52 }, seen ); // linking drives the input once with 0
		Assert.Equal( 0.0, Dev.N( d, "." ) );
	}

	[Fact]
	public void Cells()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (d, _) = Make( w, p, false, 0, 1 );
		Assert.True( d.HasReadCell && d.HasWriteCell );
		Assert.True( d.WriteCell( 1.9, 1 ) ); // floor -> key "1"
		Assert.Equal( 1.0, d.ReadCell( 1 ) );
		Assert.Equal( 1.0, Dev.N( d, "1" ) );
		Assert.Equal( 1.0, d.ReadCell( 1.5 ) );
		Assert.True( d.WriteCell( 1, 0 ) );
		Assert.Equal( 0.0, d.ReadCell( 1 ) );
		Assert.False( d.WriteCell( 16, 1 ) );
		Assert.False( d.WriteCell( -1, 1 ) );
		Assert.Null( d.ReadCell( 16 ) );
		Assert.Null( d.ReadCell( -0.5 ) );
	}

	[Fact]
	public void RemovedDeviceStopsListening()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (d, e) = Make( w, p, false, 0, 1 );
		d.Remove();
		w.Numpad.Press( p, 38 );
		Assert.Equal( 0.0, e.Buffer[1] );
	}

	[Fact]
	public void DupeKeepsTheSetup()
	{
		var w = new WireWorld();
		var p = Dev.Player();
		var (d, _) = Make( w, p, true, 3, 7 );
		var s = d.Settings;
		Assert.Equal( true, s["toggle"] );
		Assert.Equal( 3.0, s["value_off"] );
		Assert.Equal( 7.0, s["value_on"] );
		var pasted = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_numpad", s, p )!;
		Assert.Equal( true, Assert.IsType<GmodWireNumpad>( pasted.Scripted ).toggle );
		w.Numpad.Press( p, 37 ); // "0"
		Assert.Equal( 7.0, Dev.N( pasted, "0" ) );
	}
}

public class WireLatchTests
{
	static (WireWorld W, FakeWorld F, WireLatch L, FakeEntity E1, FakeEntity E2) Make()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var e1 = new FakeEntity( 1, "prop_physics" ) { Phys = new FakePhysics() };
		var e2 = new FakeEntity( 2, "prop_physics" ) { Phys = new FakePhysics() };
		e1.PhysObjects.Add( e1.Phys ); e2.PhysObjects.Add( e2.Phys );
		var l = new WireLatch( w );
		l.SendVars( e1, e2, 0, 0, null );
		return (w, f, l, e1, e2);
	}

	[Fact]
	public void StartsDeactivated()
	{
		var (_, _, l, _, _) = Make();
		Assert.Equal( "gmod_wire_latch", l.ClassName );
		Assert.Equal( "Deactivated", l.OverlayText );
		Assert.Equal( new[] { "Activate", "NoCollide", "Strength" }, l.Inputs!.Values.OrderBy( i => i.Num ).Select( i => i.Name ).ToArray() );
	}

	[Fact]
	public void ActivateWeldsAndReleases()
	{
		var (_, f, l, _, _) = Make();
		var act = Dev.Drive( l, "Activate" );
		Dev.Set( act, 1.0 );
		Assert.Single( f.Made );
		Assert.Equal( "Weld", f.Made[0].Kind );
		Assert.Equal( 1.0, Dev.N( l, "Welded" ) );
		Assert.Equal( "Welded", l.OverlayText );
		Dev.Set( act, 0.0 );
		Assert.False( f.Made[0].IsValid );
		Assert.Equal( 0.0, Dev.N( l, "Welded" ) );
		Assert.Equal( "Deactivated", l.OverlayText );
	}

	[Fact]
	public void NoCollideModes()
	{
		var (_, f, l, e1, e2) = Make();
		var nc = Dev.Drive( l, "NoCollide" );
		Dev.Set( nc, 1.0 );
		Assert.Equal( "NoCollide", f.Made[0].Kind );
		Assert.True( e1.Phys!.Collisions );
		Assert.True( e2.Phys!.Collisions );
		Assert.Equal( "Not welded but NoCollided", l.OverlayText );
		Dev.Set( nc, 3.0 ); // Ent2 only
		Assert.False( f.Made[0].IsValid );
		Assert.True( e1.Phys.Collisions );
		Assert.False( e2.Phys.Collisions );
		Assert.Equal( "Not welded but Ent2 has collisions disabled", l.OverlayText );
		Dev.Set( nc, 4.0 );
		Assert.False( e1.Phys.Collisions );
		Assert.Equal( "Not welded but All collisions disabled", l.OverlayText );
		Dev.Set( nc, 2.0 );
		Assert.Equal( "Not welded but Ent1 has collisions disabled", l.OverlayText );
		Dev.Set( nc, 7.0 ); // unknown mode: no description, everything collides
		Assert.True( e1.Phys.Collisions );
		Assert.Equal( "Deactivated", l.OverlayText );
	}

	[Fact]
	public void WeldAndNoCollideOverlay()
	{
		var (_, _, l, _, _) = Make();
		Dev.Set( Dev.Drive( l, "Activate" ), 1.0 );
		Dev.Set( Dev.Drive( l, "NoCollide" ), 1.0 );
		Assert.Equal( "Welded and NoCollided", l.OverlayText );
	}

	[Fact]
	public void StrengthIsClampedAndUsedByTheWeld()
	{
		var (_, f, l, _, _) = Make();
		Dev.Set( Dev.Drive( l, "Strength" ), 4.0 );
		Dev.Set( Dev.Drive( l, "Activate" ), 1.0 );
		Assert.Equal( 4.0, f.Made[0].ForceLimit );
	}

	[Fact]
	public void ChangingStrengthWhileWeldedRemakesTheWeldAndLeavesWeldedAtZero()
	{
		// Weld_Removed of the old weld runs while the latch still points at it, so the output drops to 0.
		var (_, f, l, _, _) = Make();
		var str = Dev.Drive( l, "Strength" );
		Dev.Set( Dev.Drive( l, "Activate" ), 1.0 );
		Dev.Set( str, 9.0 );
		Assert.Equal( 2, f.Made.Count );
		Assert.False( f.Made[0].IsValid );
		Assert.True( f.Made[1].IsValid );
		Assert.Equal( 9.0, f.Made[1].ForceLimit );
		Assert.Equal( 0.0, Dev.N( l, "Welded" ) );
		Assert.Equal( "Welded", l.OverlayText );
	}

	[Fact]
	public void FailedWeldKeepsNoConstraint()
	{
		var (_, f, l, _, _) = Make();
		f.RefuseConstraints = true;
		Dev.Set( Dev.Drive( l, "Activate" ), 1.0 );
		Assert.Null( l.Constraint );
		Assert.Equal( 1.0, Dev.N( l, "Welded" ) );
		Assert.Equal( "Deactivated", l.OverlayText );
	}

	[Fact]
	public void SameBodyCannotBeWelded()
	{
		var (_, f, l, e1, _) = Make();
		l.SendVars( e1, e1, 0, 0, null );
		Dev.Set( Dev.Drive( l, "Activate" ), 1.0 );
		Assert.Empty( f.Made );
	}

	[Fact]
	public void RemovingTheLatchReleases()
	{
		var (_, f, l, _, _) = Make();
		Dev.Set( Dev.Drive( l, "Activate" ), 1.0 );
		Dev.Set( Dev.Drive( l, "NoCollide" ), 1.0 );
		l.Remove();
		Assert.All( f.Made, c => Assert.False( c.IsValid ) );
	}
}

public class WireLeverTests
{
	static (WireWorld W, WireLever L, FakePlayer P) Make()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var l = new WireLever( w );
		var p = Dev.Player();
		p.ShootPos = new Vec3( 0, 50, 0 );
		p.Keys.Add( 32 );
		return (w, l, p);
	}

	[Fact]
	public void Defaults()
	{
		var l = new WireLever( new WireWorld() );
		Assert.Equal( "gmod_wire_lever", l.ClassName );
		Assert.Equal( 0.0, l.Min );
		Assert.Equal( 1.0, l.Max );
		l.Setup( 5, 2 );
		Assert.Equal( 2.0, l.Min );
		Assert.Equal( 5.0, l.Max );
	}

	[Fact]
	public void SetValueMovesTheLever()
	{
		var (w, l, _) = Make();
		Dev.Set( Dev.Drive( l, "SetValue" ), 0.25 );
		Dev.Tick( w );
		Assert.Equal( 0.25, Dev.N( l, "Value" ), 9 );
		Assert.Equal( "(0.00 - 1.00) = 0.25", l.OverlayText );
		Dev.Set( Dev.Drive( l, "Max" ), 3.0 );
		Dev.Tick( w );
		Assert.Equal( 0.75, Dev.N( l, "Value" ), 9 );
		Assert.Equal( "(0.00 - 3.00) = 0.75", l.OverlayText );
		Dev.Set( Dev.Drive( l, "SetValue" ), 100.0 ); // clamped to Max
		Dev.Tick( w );
		Assert.Equal( 3.0, Dev.N( l, "Value" ) );
	}

	[Fact]
	public void UserDragsTheLever()
	{
		var (w, l, p) = Make();
		l.Use( p, p );
		Assert.Same( p, l.User );
		Assert.Equal( WireEntityRef.Of( p ), Dev.Out( l, "Entity" ) );

		p.Aim = new Vec3( 10, -50, 10 ); // hits the lever plane at 45 degrees
		Dev.Tick( w );
		Assert.Equal( 45.0, l.Ang, 9 );
		Assert.Equal( 1.0, Dev.N( l, "Value" ), 9 );

		p.Aim = new Vec3( 5, -50, 10 ); // atan2(5, 10)
		Dev.Tick( w );
		Assert.Equal( 0.7952, Dev.N( l, "Value" ), 3 );
		Assert.Equal( "(0.00 - 1.00) = 0.80", l.OverlayText );

		p.Aim = new Vec3( -10, -50, 10 ); // clamped at -45
		Dev.Tick( w );
		Assert.Equal( 0.0, Dev.N( l, "Value" ), 9 );
	}

	[Fact]
	public void SecondUserIsIgnoredWhileTheFirstHolds()
	{
		var (w, l, p) = Make();
		var q = Dev.Player( 8 );
		l.Use( p, p );
		l.Use( q, q );
		Assert.Same( p, l.User );
	}

	[Fact]
	public void ReleasingOrWalkingAwayDropsTheUser()
	{
		var (w, l, p) = Make();
		p.Aim = new Vec3( 0, -1, 0 );
		l.Use( p, p );
		p.Keys.Clear();
		Dev.Tick( w );
		Assert.Null( l.User );
		Assert.Equal( WireEntityRef.Null, Dev.Out( l, "Entity" ) );

		p.Keys.Add( 1 ); // IN_ATTACK also holds
		l.Use( p, p );
		Dev.Tick( w );
		Assert.Same( p, l.User );
		p.ShootPos = new Vec3( 0, 100, 0 ); // exactly 100 away is out of reach
		Dev.Tick( w );
		Assert.Null( l.User );
	}

	[Fact]
	public void NonPlayersCannotUse()
	{
		var (_, l, _) = Make();
		l.Use( null, null );
		Assert.Null( l.User );
	}
}

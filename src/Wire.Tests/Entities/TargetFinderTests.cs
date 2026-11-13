using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class TargetFinderTests
{
	static (WireWorld W, FakeWorld F, WireTargetFinder T, FakeEntity Me) Mk( params (string, object)[] kv )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var t = new WireTargetFinder( w );
		var s = kv.ToDictionary( k => k.Item1, k => k.Item2 );
		t.ApplySettings( s );
		var me = (FakeEntity)f.EntityOf( t )!;
		me.Pos = new Vec3( 0, 0, 0 );
		return (w, f, t, me);
	}

	static FakePlayer P( int i, string nick, double x ) => new( i, nick ) { Pos = new Vec3( x, 0, 0 ) };

	[Fact]
	public void PicksNearestPlayerAndOutputsIt()
	{
		var (w, f, t, _) = Mk( ("players", true), ("playername", ""), ("range", 1000.0) );
		Assert.Equal( "gmod_wire_target_finder", t.ClassName );
		var far = P( 20, "Far", 300 );
		var near = P( 21, "Near", 100 );
		f.Found.AddRange( new IGameEntity[] { far, near } );
		t.Think();
		Assert.Equal( 1.0, Dev.N( t, "1" ) );
		Assert.Same( near, ((WireEntityRef)Dev.Out( t, "1_Ent" )).Target );
		Assert.Equal( "Target Acquired", t.OverlayText );
	}

	[Fact]
	public void NoMatchGivesZeroAndNoTarget()
	{
		var (w, f, t, _) = Mk( ("players", true), ("playername", "") );
		f.Found.Add( P( 20, "A", 100 ) );
		t.Think();
		f.Found.Clear();
		t.Think();
		Assert.Equal( 0.0, Dev.N( t, "1" ) );
		Assert.Null( ((WireEntityRef)Dev.Out( t, "1_Ent" )).Target );
		Assert.Equal( "No Target", t.OverlayText );
	}

	[Fact]
	public void PlayerNameFilterIsCaseInsensitiveUnlessCaseSen()
	{
		var (w, f, t, _) = Mk( ("players", true), ("playername", "bob, alice") );
		f.Found.Add( P( 20, "ALICE", 100 ) );
		t.Think();
		Assert.Equal( 1.0, Dev.N( t, "1" ) );
		var (w2, f2, t2, _) = Mk( ("players", true), ("playername", "bob, alice"), ("casesen", true) );
		f2.Found.Add( P( 20, "ALICE", 100 ) );
		t2.Think();
		Assert.Equal( 0.0, Dev.N( t2, "1" ) );
	}

	[Fact]
	public void MinRangeExcludesCloseEntities()
	{
		var (w, f, t, _) = Mk( ("players", true), ("playername", ""), ("minrange", 150.0) );
		var close = P( 20, "Close", 100 );
		var far = P( 21, "Far", 200 );
		f.Found.AddRange( new IGameEntity[] { close, far } );
		t.Think();
		Assert.Same( far, ((WireEntityRef)Dev.Out( t, "1_Ent" )).Target );
	}

	[Fact]
	public void HoldFreezesScanning()
	{
		var (w, f, t, _) = Mk( ("players", true), ("playername", "") );
		var d = Dev.Drive( t, "Hold" );
		Dev.Set( d, 1.0 );
		f.Found.Add( P( 20, "A", 100 ) );
		t.Think();
		Assert.Equal( 0.0, Dev.N( t, "1" ) );
		Assert.Equal( "No Target - Locked", t.OverlayText );
		Dev.Set( d, 0.0 );
		t.Think();
		Assert.Equal( 1.0, Dev.N( t, "1" ) );
	}

	[Fact]
	public void NextTargetCyclesThroughBogeys()
	{
		var (w, f, t, _) = Mk( ("players", true), ("playername", ""), ("maxbogeys", 3.0) );
		var a = P( 20, "A", 100 );
		var b = P( 21, "B", 200 );
		f.Found.AddRange( new IGameEntity[] { a, b } );
		t.Think();
		Assert.Same( a, ((WireEntityRef)Dev.Out( t, "1_Ent" )).Target );
		var n = Dev.Drive( t, "1-NextTarget" );
		Dev.Set( n, 1.0 );
		Assert.Same( b, ((WireEntityRef)Dev.Out( t, "1_Ent" )).Target );
	}

	[Fact]
	public void MaxTargetsCreatesPerChannelPorts()
	{
		var (w, f, t, _) = Mk( ("maxtargets", 2.0) );
		Assert.Equal( new[] { "1", "1_Ent", "2", "2_Ent" }, t.Outputs!.Keys.ToArray() );
		Assert.Equal( new[] { "Hold", "Ignore", "1-NextTarget", "1-HoldTarget", "2-NextTarget", "2-HoldTarget" }, t.Inputs!.Keys.ToArray() );
	}

	[Fact]
	public void IgnoreListSkipsEntities()
	{
		var (w, f, t, _) = Mk( ("players", true), ("playername", "") );
		var a = P( 20, "A", 100 );
		f.Found.Add( a );
		var ig = Dev.Drive( t, "Ignore" );
		Dev.Set( ig, new List<object> { WireEntityRef.Of( a ) } );
		t.Think();
		Assert.Equal( 0.0, Dev.N( t, "1" ) );
	}

	[Fact]
	public void PaintTargetColoursRedAndRestores()
	{
		var (w, f, t, _) = Mk( ("players", true), ("playername", ""), ("painttarget", true) );
		Dev.Own( t, Dev.Player() );
		var a = P( 20, "A", 100 );
		a.Color = new WireColor( 10, 20, 30 );
		f.Found.Add( a );
		t.Think();
		Assert.Equal( new WireColor( 255, 0, 0 ), a.Color );
		f.Found.Clear();
		t.Think();
		Assert.Equal( new WireColor( 10, 20, 30 ), a.Color );
	}
}

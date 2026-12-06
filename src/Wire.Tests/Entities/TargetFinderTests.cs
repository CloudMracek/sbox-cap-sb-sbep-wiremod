using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class TargetFinderTests
{
	static (WireWorld W, FakeWorld F, WireEntDevice D, GmodWireTargetFinder T) Mk( params (string, object)[] kv )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		// the stool always passes steamname (WireLib.Trim(nil) is an error in the Lua)
		var s = kv.ToDictionary( k => k.Item1, k => k.Item2 );
		if ( !s.ContainsKey( "steamname" ) ) s["steamname"] = "";
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_target_finder", s )!;
		var t = Assert.IsType<GmodWireTargetFinder>( d.Scripted );
		((FakeEntity)f.EntityOf( d )!).Pos = new Vec3( 0, 0, 0 );
		return (w, f, d, t);
	}

	static FakePlayer P( int i, string nick, double x ) => new( i, nick ) { Pos = new Vec3( x, 0, 0 ) };

	static bool Think( WireWorld w, GmodWireTargetFinder t ) { GmodWorld.For( w ).Enter(); return t.Think(); }

	[Fact]
	public void PicksNearestPlayerAndOutputsIt()
	{
		var (w, f, d, t) = Mk( ("players", true), ("playername", ""), ("range", 1000.0) );
		Assert.Equal( "gmod_wire_target_finder", d.ClassName );
		var far = P( 20, "Far", 300 );
		var near = P( 21, "Near", 100 );
		f.Found.AddRange( new IGameEntity[] { far, near } );
		Think( w, t );
		Assert.Equal( 1.0, Dev.N( d, "1" ) );
		Assert.Same( near, ((WireEntityRef)Dev.Out( d, "1_Ent" )).Target );
		Dev.Tick( w, 20 );
		Assert.Equal( "Target Acquired", d.OverlayText );
	}

	[Fact]
	public void NoMatchGivesZeroAndNoTarget()
	{
		var (w, f, d, t) = Mk( ("players", true), ("playername", "") );
		f.Found.Add( P( 20, "A", 100 ) );
		Think( w, t );
		f.Found.Clear();
		Think( w, t );
		Assert.Equal( 0.0, Dev.N( d, "1" ) );
		Assert.Null( ((WireEntityRef)Dev.Out( d, "1_Ent" )).Target );
		Dev.Tick( w, 20 );
		Assert.Equal( "No Target", d.OverlayText );
	}

	[Fact]
	public void PlayerNameFilterIsCaseInsensitiveUnlessCaseSen()
	{
		var (w, f, d, t) = Mk( ("players", true), ("playername", "bob, alice") );
		f.Found.Add( P( 20, "ALICE", 100 ) );
		Think( w, t );
		Assert.Equal( 1.0, Dev.N( d, "1" ) );
		var (w2, f2, d2, t2) = Mk( ("players", true), ("playername", "bob, alice"), ("casesen", true) );
		f2.Found.Add( P( 20, "ALICE", 100 ) );
		Think( w2, t2 );
		Assert.Equal( 0.0, Dev.N( d2, "1" ) );
	}

	[Fact]
	public void MinRangeExcludesCloseEntities()
	{
		var (w, f, d, t) = Mk( ("players", true), ("playername", ""), ("minrange", 150.0) );
		var close = P( 20, "Close", 100 );
		var far = P( 21, "Far", 200 );
		f.Found.AddRange( new IGameEntity[] { close, far } );
		Think( w, t );
		Assert.Same( far, ((WireEntityRef)Dev.Out( d, "1_Ent" )).Target );
	}

	[Fact]
	public void HoldFreezesScanning()
	{
		var (w, f, d, t) = Mk( ("players", true), ("playername", "") );
		var h = Dev.Drive( d, "Hold" );
		Dev.Set( h, 1.0 );
		f.Found.Add( P( 20, "A", 100 ) );
		Think( w, t );
		Assert.Equal( 0.0, Dev.N( d, "1" ) );
		Dev.Tick( w, 20 );
		Assert.Equal( "No Target - Locked", d.OverlayText );
		Dev.Set( h, 0.0 );
		Think( w, t );
		Assert.Equal( 1.0, Dev.N( d, "1" ) );
	}

	[Fact]
	public void NextTargetCyclesThroughBogeys()
	{
		var (w, f, d, t) = Mk( ("players", true), ("playername", ""), ("maxbogeys", 3.0) );
		var a = P( 20, "A", 100 );
		var b = P( 21, "B", 200 );
		f.Found.AddRange( new IGameEntity[] { a, b } );
		Think( w, t );
		Assert.Same( a, ((WireEntityRef)Dev.Out( d, "1_Ent" )).Target );
		var n = Dev.Drive( d, "1-NextTarget" );
		Dev.Set( n, 1.0 );
		Assert.Same( b, ((WireEntityRef)Dev.Out( d, "1_Ent" )).Target );
	}

	[Fact]
	public void MaxTargetsCreatesPerChannelPorts()
	{
		var (w, f, d, t) = Mk( ("maxtargets", 2.0) );
		Assert.Equal( new[] { "1", "1_Ent", "2", "2_Ent" }, t.Outputs!.Keys.ToArray() );
		Assert.Equal( new[] { "Hold", "Ignore", "1-NextTarget", "1-HoldTarget", "2-NextTarget", "2-HoldTarget" }, t.Inputs!.Keys.ToArray() );
	}

	[Fact]
	public void IgnoreListSkipsEntities()
	{
		var (w, f, d, t) = Mk( ("players", true), ("playername", "") );
		var a = P( 20, "A", 100 );
		f.Found.Add( a );
		var ig = Dev.Drive( d, "Ignore" );
		Dev.Set( ig, new List<object> { WireEntityRef.Of( a ) } );
		Think( w, t );
		Assert.Equal( 0.0, Dev.N( d, "1" ) );
	}

	[Fact]
	public void PaintTargetColoursRedAndRestores()
	{
		var f = new FakeWorld { GateOwner = Dev.Player() };
		var w = new WireWorld { Game = f };
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_target_finder", new Dictionary<string, object> { ["players"] = true, ["playername"] = "", ["painttarget"] = true, ["steamname"] = "" } )!;
		var t = Assert.IsType<GmodWireTargetFinder>( d.Scripted );
		var a = P( 20, "A", 100 );
		a.Color = new WireColor( 10, 20, 30 );
		f.Found.Add( a );
		Think( w, t );
		Assert.Equal( new WireColor( 255, 0, 0 ), a.Color );
		f.Found.Clear();
		Think( w, t );
		Assert.Equal( new WireColor( 10, 20, 30 ), a.Color );
	}

	[Fact]
	public void SetupKeepsTheDuplicatorKeysAndClampsTheCounts()
	{
		var (w, f, d, t) = Mk( ("maxtargets", 50.0), ("maxbogeys", 5.0), ("range", 77.0), ("steamname", "STEAM_0:1:2345") );
		Assert.Equal( 10, t.MaxTargets ); // wire_target_finders_maxtargets
		Assert.Equal( 10, t.MaxBogeys ); // clamp(5, MaxTargets, 30)
		Assert.Equal( 77.0, t["range"] );
		Assert.Equal( "STEAM_0:1:2345", t["steamname"] );
		Assert.Equal( 77.0, t.MaxRange );
	}

	[Fact]
	public void SteamIdFilterMatchesSteamIdOrSteamId64()
	{
		var (w, f, d, t) = Mk( ("players", true), ("playername", ""), ("steamname", "STEAM_0:1:2345") );
		var a = P( 20, "A", 100 );
		f.Found.Add( a );
		Think( w, t );
		Assert.Equal( 1.0, Dev.N( d, "1" ) );
		var (w2, f2, d2, t2) = Mk( ("players", true), ("playername", ""), ("steamname", "STEAM_0:0:9999") );
		f2.Found.Add( P( 20, "A", 100 ) );
		Think( w2, t2 );
		Assert.Equal( 0.0, Dev.N( d2, "1" ) );
	}

	[Fact]
	public void SensorFollowsTheSelectedTargetOfItsChannel()
	{
		var (w, f, d, t) = Mk( ("players", true), ("playername", "") );
		var a = P( 20, "A", 100 );
		a.Velocity = new Vec3( 0, 5, 0 );
		f.Found.Add( a );
		Think( w, t );
		var sd = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_sensor", new Dictionary<string, object>() )!;
		var s = Assert.IsType<GmodWireSensor>( sd.Scripted );
		Assert.True( s.LinkEnt( t ).Item1 );
		Assert.Equal( new Vec3( 100, 0, 0 ), (Vec3)t.Call( "GetBeaconPos", s )! );
		Assert.Equal( new Vec3( 0, 5, 0 ), (Vec3)t.Call( "GetBeaconVelocity", s )! );
	}
}

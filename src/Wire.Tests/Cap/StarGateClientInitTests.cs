using System.Collections.Generic;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>lua/stargate/client/init.lua on the GMod shim (Gmod/StarGateClientCap.cs).</summary>
public class StarGateClientInitTests
{
	static GmodWorld World()
	{
		var w = new WireWorld();
		w.Game = new FakeWorld(); w.TickInterval = 0.05;
		var gw = GmodWorld.For( w );
		gw.Enter();
		var ply = new FakePlayer( 1, "ply" ) { Pos = new Vec3( 0, 0, 0 ), HealthValue = 100 };
		( (FakeWorld)w.Game ).Players.Add( ply ); ( (FakeWorld)w.Game ).All.Add( ply );
		return gw;
	}

	[Fact]
	public void CompareVersion_compares_major_then_minor()
	{
		Assert.True( StarGate.CompareVersion( "481.2", "481.1" ) );
		Assert.False( StarGate.CompareVersion( "481.1", "481.1" ) );
		Assert.True( StarGate.CompareVersion( "482.0", "481.9" ) );
		Assert.False( StarGate.CompareVersion( "480.9", "481.0" ) );
		Assert.True( StarGate.CompareVersion( "481", "480.5" ) );   // v1t[2]==nil: tonumber(v1t[1])>tonumber(verc)
		Assert.True( StarGate.CompareVersion( "481.5", "480" ) );   // v2t[2]==nil: tonumber(ver)>tonumber(v2t[1])
		Assert.False( StarGate.CompareVersion( 0.0, 0.0 ) );          // LATEST_VERSION / CURRENT_VERSION before the check
		Assert.True( StarGate.CompareVersion( "490.1", "481.1", -8 ) );  // add: v2t[1]-(-8) = 489 < 490
		Assert.False( StarGate.CompareVersion( "490.1", "481.1", -9 ) ); // 490 == 490 and 1 > 1 is false
	}

	[Fact]
	public void GetSYNC_fills_the_section_by_type_and_reload_clears_it()
	{
		var gw = World();
		StarGate.LoadClientInit();
		gw.ReceiveNetClient( "StarGate_CFG", "shield", 3,
			"apply_force", 0, true,
			"classnames", 1, "a,b",
			"max_size", 4, 2048 );
		Assert.Equal( true, gw.Cfg["shield.apply_force"] );
		Assert.Equal( "a,b", gw.Cfg["shield.classnames"] );
		Assert.Equal( 2048.0, gw.Cfg["shield.max_size"] );
		Assert.Equal( 2048.0, StarGateCfg.Get( "shield", "max_size", 1.0 ) );
		gw.ReceiveNetClient( "StarGate_CFG", "_CFG_RELOAD_" );
		Assert.Empty( gw.Cfg );
	}

	[Fact]
	public void Systemtype_message_sets_the_group_system()
	{
		var gw = World();
		StarGate.LoadClientInit();
		gw.ReceiveNetClient( "stargate_systemtype", false );
		Assert.Equal( 0, StarGate.GroupSystem );
		gw.ReceiveNetClient( "stargate_systemtype", true );
		Assert.Equal( 1, StarGate.GroupSystem );
	}

	[Fact]
	public void Gatespawner_message_opens_the_motd_frame()
	{
		var gw = World();
		StarGate.LoadClientInit();
		gw.ReceiveNetClient( "CAP_GATESPAWNER", "gm_flatgrass", "data/x.txt" );
		var frame = Assert.IsType<DFrame>( vgui.Roots[^1] );
		var html = Assert.Single( frame.Children, c => c.Html != "" );
		Assert.Contains( "</ul><hr>", html.Html );
		Assert.EndsWith( "</body></html>", html.Html );
		Assert.Equal( frame.GetWide() - 50, html.GetWide() );
	}

	[Fact]
	public void GetInternetStatus_runs_once_on_menu_and_takes_the_fetched_version()
	{
		var gw = World();
		StarGate.LoadClientInit();
		string? url = null; System.Action<string, int>? done = null;
		gw.HttpFetch = ( u, cb ) => { url = u; done = cb; };
		hook.Call( "PlayerBindPress", null, "+attack", true );
		Assert.Null( url );
		hook.Call( "PlayerBindPress", null, "+menu", true );
		Assert.Equal( StarGate.HTTP.VER, url );
		done!( "481\n5", 5 );
		Assert.Equal( "481.5", StarGate.LATEST_VERSION );
		Assert.True( StarGate.HasInternet );
		url = null;
		hook.Call( "PlayerBindPress", null, "+menu", true ); // the hook removed itself
		Assert.Null( url );
	}
}

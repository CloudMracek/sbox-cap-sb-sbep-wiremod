using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class ServerInfoGateTests
{
	static string Lbl( string key, object o, params object[] a ) => GateActions.Get( key )!.Label!( o, a );

	static object Run( string key, IGameWorld? game )
	{
		var h = new GateHarness( key, game );
		h.Gate.CalcOutput();
		return h.Out();
	}

	[Fact]
	public void Category() => Assert.Equal( "Server", GateActions.Get( "sv_hostname" )!.Group );

	[Fact]
	public void Strings()
	{
		var w = new FakeWorld();
		Assert.Equal( "Wire Test Server", Run( "sv_hostname", w ) );
		Assert.Equal( "10.0.0.5:27015", Run( "sv_hostip", w ) );
		Assert.Equal( "gm_construct", Run( "sv_map", w ) );
		Assert.Equal( "hostname = \"Wire Test Server\"", Lbl( "sv_hostname", "Wire Test Server" ) );
		Assert.Equal( "hostip = \"10.0.0.5:27015\"", Lbl( "sv_hostip", "10.0.0.5:27015" ) );
		Assert.Equal( "map = \"gm_construct\"", Lbl( "sv_map", "gm_construct" ) );
	}

	[Fact]
	public void Numbers()
	{
		var w = new FakeWorld();
		w.Players.Add( new FakePlayer( 1, "a" ) );
		w.Players.Add( new FakePlayer( 2, "b" ) );
		Assert.Equal( 24.0, Run( "sv_maxplayers", w ) );
		Assert.Equal( 2.0, Run( "sv_numplayers", w ) );
		Assert.Equal( 2.0, Run( "sv_airdensity", w ) );
		Assert.Equal( new Vec3( 0, 0, -600 ), Run( "sv_propgravity", w ) );
		Assert.Equal( "maxPlayers = 24", Lbl( "sv_maxplayers", 24.0 ) );
		Assert.Equal( "numPlayers = 2", Lbl( "sv_numplayers", 2.0 ) );
		Assert.Equal( "airDensity = 2.000000", Lbl( "sv_airdensity", 2.0 ) );
		Assert.Equal( "propGravity = (0,0,-600)", Lbl( "sv_propgravity", new Vec3( 0, 0, -600 ) ) );
	}

	[Fact]
	public void TickInterval()
	{
		var h = new GateHarness( "sv_tickinterval" );
		h.World.TickInterval = 0.015;
		h.Gate.CalcOutput();
		Assert.Equal( 0.015, h.Out() );
		Assert.Equal( "tickInterval = 0.015000", Lbl( "sv_tickinterval", 0.015 ) );
	}

	[Fact]
	public void NoEngine()
	{
		// Without a game world: no players, empty names, GMod's default physics environment.
		Assert.Equal( 0.0, Run( "sv_numplayers", null ) );
		Assert.Equal( "", Run( "sv_hostname", null ) );
		Assert.Equal( new Vec3( 0, 0, -600 ), Run( "sv_propgravity", null ) );
	}
}

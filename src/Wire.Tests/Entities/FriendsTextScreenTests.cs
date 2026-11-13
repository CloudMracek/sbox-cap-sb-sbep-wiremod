using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class WireFriendsListTests
{
	const string A = "STEAM_0:1:1", B = "STEAM_0:1:2", C = "STEAM_0:1:3", Absent = "STEAM_0:1:9";

	static (WireWorld W, FakeWorld F, WireFriendsList L, FakePlayer Pa, FakePlayer Pb, FakePlayer Pc) Make( bool steam = false, bool cppi = false )
	{
		var f = new FakeWorld();
		var a = new FakePlayer( 11, "Alice" ) { Steam = A };
		var b = new FakePlayer( 12, "Bob" ) { Steam = B };
		var c = new FakePlayer( 13, "Carl" ) { Steam = C };
		f.Players.AddRange( new[] { a, b, c } );
		foreach ( var p in new[] { a, b, c } ) f.Entities[p.EntIndex] = p;
		f.GateOwner = a;
		var w = new WireWorld { Game = f };
		var l = new WireFriendsList( w );
		l.Setup( false, new[] { A, Absent }, steam, cppi );
		return (w, f, l, a, b, c);
	}

	static List<object> Friends( WireNode d ) => (List<object>)Dev.Out( d, "Friends" );

	[Fact]
	public void ListsConnectedFriendsAndOverlay()
	{
		var (_, _, l, a, _, _) = Make();
		Assert.Equal( "gmod_wire_friendslist", l.ClassName );
		Assert.Equal( new object[] { WireEntityRef.Of( a ) }, Friends( l ).ToArray() );
		Assert.Equal( 1.0, Dev.N( l, "AmountConnected" ) );
		Assert.Equal( 2.0, Dev.N( l, "AmountTotal" ) );
		Assert.Equal( "Saved on entity: No\nSyncing with Steam Friends: No\nSyncing with CPPI: No\n\n1 connected friends\n2 total friends\n\nConnected:\nAlice (STEAM_0:1:1)\n\nNot connected:\nSTEAM_0:1:9", l.OverlayText );
	}

	[Fact]
	public void CheckEntityPulsesChecked()
	{
		var (w, _, l, a, b, _) = Make();
		var src = Dev.Drive( l, "CheckEntity" );
		Dev.Set( src, WireEntityRef.Of( a ) );
		Assert.Equal( 1.0, Dev.N( l, "Checked" ) );
		Dev.Tick( w, 10 );
		Assert.Equal( 0.0, Dev.N( l, "Checked" ) );
		Dev.Set( src, WireEntityRef.Of( b ) );
		Assert.Equal( -1.0, Dev.N( l, "Checked" ) );
		Dev.Tick( w, 10 );
		Assert.Equal( 0.0, Dev.N( l, "Checked" ) );
	}

	[Fact]
	public void CheckBySteamIdAndEntityId()
	{
		var (_, _, l, a, b, _) = Make();
		var id = Dev.Drive( l, "CheckSteamID" );
		Dev.Set( id, "steam_0:1:1" ); // upper-cased by player.GetBySteamID
		Assert.Equal( 1.0, Dev.N( l, "Checked" ) );
		Dev.Set( id, B );
		Assert.Equal( -1.0, Dev.N( l, "Checked" ) );
		Dev.Set( id, "STEAM_0:1:77" ); // nobody: no check, output unchanged
		Assert.Equal( -1.0, Dev.N( l, "Checked" ) );
		var eid = Dev.Drive( l, "CheckEntityID" );
		Dev.Set( eid, (double)a.EntIndex );
		Assert.Equal( 1.0, Dev.N( l, "Checked" ) );
	}

	[Fact]
	public void AnyAndAll()
	{
		var (_, _, l, a, b, c) = Make();
		var all = Dev.Drive( l, "All" );
		var any = Dev.Drive( l, "Any" );
		Dev.Set( all, new List<object> { WireEntityRef.Of( a ), WireEntityRef.Of( b ) } );
		Assert.Equal( -1.0, Dev.N( l, "Checked" ) );
		Dev.Set( all, new List<object> { WireEntityRef.Of( a ), "junk" } );
		Assert.Equal( 1.0, Dev.N( l, "Checked" ) );
		Dev.Set( all, new List<object>() ); // nothing to check: unchanged
		Assert.Equal( 1.0, Dev.N( l, "Checked" ) );
		Dev.Set( any, new List<object> { WireEntityRef.Of( b ), WireEntityRef.Of( c ) } );
		Assert.Equal( -1.0, Dev.N( l, "Checked" ) );
		Dev.Set( any, new List<object> { WireEntityRef.Of( b ), WireEntityRef.Of( a ) } );
		Assert.Equal( 1.0, Dev.N( l, "Checked" ) );
	}

	[Fact]
	public void SteamAndCppiFriendsOfTheOwner()
	{
		var (_, _, l, a, b, c) = Make( steam: true, cppi: true );
		a.SteamFriends = new List<IGameEntity> { c };
		a.CppiFriends = new List<IGameEntity> { b };
		var src = Dev.Drive( l, "CheckEntity" );
		Dev.Set( src, WireEntityRef.Of( c ) );
		Assert.Equal( 1.0, Dev.N( l, "Checked" ) );
		Dev.Set( src, WireEntityRef.Of( b ) );
		Assert.Equal( 1.0, Dev.N( l, "Checked" ) );
		Assert.Equal( 1.0, Dev.N( l, "AmountConnected" ) ); // sync only affects checks, not the connected list
		l.Setup( false, new[] { A }, false, false );
		Dev.Set( src, WireEntityRef.Of( c ) );
		Assert.Equal( -1.0, Dev.N( l, "Checked" ) );
	}

	[Fact]
	public void JoiningAndLeavingUpdateTheList()
	{
		var (w, f, l, _, _, _) = Make();
		var d = new FakePlayer( 14, "Dina" ) { Steam = Absent };
		f.Players.Add( d );
		w.Hooks.PlayerInitialSpawn( d );
		Assert.Equal( 2.0, Dev.N( l, "AmountConnected" ) );
		Assert.DoesNotContain( "Not connected", l.OverlayText );
		f.Players.Remove( d );
		w.Hooks.PlayerDisconnected( d );
		Assert.Equal( 1.0, Dev.N( l, "AmountConnected" ) );
		Assert.EndsWith( "Not connected:\nSTEAM_0:1:9", l.OverlayText );
	}

	[Fact]
	public void BotsAreNotListed()
	{
		var (_, f, l, _, _, _) = Make();
		var bot = new FakePlayer( 15, "Bot" ) { Steam = A, Bot = true };
		f.Players.Add( bot );
		l.Setup( false, new[] { A }, false, false );
		Assert.Equal( 1.0, Dev.N( l, "AmountConnected" ) );
	}
}

public class WireTextScreenTests
{
	static (WireWorld W, WireTextScreen S) Make()
	{
		var f = new FakeWorld { GateOwner = Dev.Player() };
		var w = new WireWorld { Game = f };
		return (w, new WireTextScreen( w ));
	}

	[Fact]
	public void SetupSendsConfigNowAndTextOnTheNextThink()
	{
		var (w, s) = Make();
		Assert.Equal( "gmod_wire_textscreen", s.ClassName );
		s.Setup( "hello<br>world", 10.2, 1, 0, "Courier", null, null );
		Assert.Equal( 11, s.CharsPerLine );
		var cfg = Assert.Single( s.Sent );
		Assert.True( cfg.IsConfig );
		Assert.Equal( (11, 1, 0, "Courier"), (cfg.CharsPerLine, cfg.TextJust, cfg.VAlign, cfg.Font) );
		Assert.Equal( new WireColor( 255, 255, 255 ), cfg.Fg );
		Assert.Equal( new WireColor( 0, 0, 0 ), cfg.Bg );
		Dev.Tick( w, 20 );
		Assert.Equal( 2, s.Sent.Count );
		Assert.False( s.Sent[1].IsConfig );
		Assert.Equal( "hello\nworld", s.Sent[1].Text );
		Dev.Tick( w, 40 );
		Assert.Equal( 2, s.Sent.Count ); // nothing new to send
	}

	[Fact]
	public void LineLengthIsClamped()
	{
		var (_, s) = Make();
		s.Setup( "", 99, 0, 0, "Arial", null, null );
		Assert.Equal( 15, s.CharsPerLine );
		s.Setup( "", 0, 0, 0, "Arial", null, null );
		Assert.Equal( 1, s.CharsPerLine );
	}

	[Fact]
	public void InputsChangeLookAndText()
	{
		var (w, s) = Make();
		s.Setup( "", 10, 1, 0, "Arial", null, null );
		Dev.Tick( w, 20 );
		s.Sent.Clear();
		Dev.Set( Dev.Drive( s, "Font" ), new string( 'x', 40 ) );
		Dev.Set( Dev.Drive( s, "FGColor" ), new Vec3( 300, -5, 127.9 ) );
		Dev.Set( Dev.Drive( s, "BGColor" ), new Vec3( 1, 2, 3 ) );
		Dev.Set( Dev.Drive( s, "String" ), new string( 'y', 2000 ) );
		Dev.Tick( w, 20 );
		Assert.Equal( 2, s.Sent.Count );
		Assert.True( s.Sent[0].IsConfig );
		Assert.Equal( new string( 'x', 32 ), s.Sent[0].Font );
		Assert.Equal( new WireColor( 255, 0, 127 ), s.Sent[0].Fg );
		Assert.Equal( new WireColor( 1, 2, 3 ), s.Sent[0].Bg );
		Assert.Equal( 1024, s.Sent[1].Text.Length );
	}

	[Fact]
	public void RetransmitSendsBoth()
	{
		var (_, s) = Make();
		s.Setup( "a", 10, 1, 0, "Arial", null, null );
		s.Sent.Clear();
		s.Retransmit();
		Assert.Equal( new[] { false, true }, s.Sent.Select( m => m.IsConfig ).ToArray() );
	}
}

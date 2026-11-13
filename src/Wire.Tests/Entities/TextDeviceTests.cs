using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class WireTextReceiverTests
{
	static IReadOnlyList<object?> L( WireNode d, string n ) => (IReadOnlyList<object?>)Dev.Out( d, n );

	[Fact]
	public void PlainMatchesAreCaseInsensitiveByDefault()
	{
		var w = new WireWorld();
		var r = new WireTextReceiver( w );
		Assert.Equal( "gmod_wire_textreceiver", r.ClassName );
		r.Setup( false, new[] { "hello", "a.b" }, true );
		Assert.Equal( "Matches:\nhello\na.b", r.OverlayText );
		var p = Dev.Player();
		w.Hooks.PlayerSay( p, "Oh HELLO there" );
		Assert.Equal( "Oh HELLO there", Dev.Out( r, "Message" ) );
		Assert.Equal( WireEntityRef.Of( p ), Dev.Out( r, "Player" ) );
		Assert.Equal( 1.0, Dev.N( r, "Clk" ) );
		Assert.Equal( 1.0, Dev.N( r, "Match 1" ) );
		Assert.Equal( 0.0, Dev.N( r, "Match 2" ) );
		Dev.Tick( w );
		Assert.Equal( 0.0, Dev.N( r, "Clk" ) );
		w.Hooks.PlayerSay( p, "axb" ); // "." is literal in plain mode
		Assert.Equal( 0.0, Dev.N( r, "Match 2" ) );
		w.Hooks.PlayerSay( p, "a.b" );
		Assert.Equal( 1.0, Dev.N( r, "Match 2" ) );
		Assert.Equal( 0.0, Dev.N( r, "Match 1" ) );
	}

	[Fact]
	public void CaseSensitiveMode()
	{
		var w = new WireWorld();
		var r = new WireTextReceiver( w );
		r.Setup( false, new[] { "HELLO" }, false );
		w.Hooks.PlayerSay( Dev.Player(), "hello" );
		Assert.Equal( 0.0, Dev.N( r, "Match 1" ) );
		w.Hooks.PlayerSay( Dev.Player(), "HELLO" );
		Assert.Equal( 1.0, Dev.N( r, "Match 1" ) );
	}

	[Fact]
	public void LuaPatternsGiveCaptureArrays()
	{
		var w = new WireWorld();
		var r = new WireTextReceiver( w );
		r.Setup( true, new[] { "^%d+$", "(%a+)@(%a+)" }, false );
		Assert.Equal( "", Dev.Out( r, "PatternError" ) );
		w.Hooks.PlayerSay( Dev.Player(), "123" );
		Assert.Equal( 1.0, Dev.N( r, "Match 1" ) );
		Assert.Equal( new object?[] { "123" }, L( r, "Matches 1" ).ToArray() );
		Assert.Equal( 0.0, Dev.N( r, "Match 2" ) );
		Assert.Empty( L( r, "Matches 2" ) );
		w.Hooks.PlayerSay( Dev.Player(), "me@home" );
		Assert.Equal( new object?[] { "me", "home" }, L( r, "Matches 2" ).ToArray() );
	}

	[Fact]
	public void MalformedPatternsAreReported()
	{
		var w = new WireWorld();
		var r = new WireTextReceiver( w );
		r.Setup( true, new[] { "ok", "%" }, false );
		w.Hooks.PlayerSay( Dev.Player(), "ok" );
		Assert.Equal( 1.0, Dev.N( r, "Match 1" ) );
		Assert.Equal( 0.0, Dev.N( r, "Match 2" ) );
		Assert.Equal( "malformed pattern (ends with '%') at match nr 2", Dev.Out( r, "PatternError" ) );
	}

	[Fact]
	public void SetupResetsOutputsAndRemovedReceiversStop()
	{
		var w = new WireWorld();
		var r = new WireTextReceiver( w );
		r.Setup( false, new[] { "x" }, true );
		w.Hooks.PlayerSay( Dev.Player(), "x" );
		r.Setup( false, new[] { "x" }, true );
		Assert.Equal( "", Dev.Out( r, "Message" ) );
		Assert.Equal( WireEntityRef.Null, Dev.Out( r, "Player" ) );
		r.Remove();
		var ex = Record.Exception( () => w.Hooks.PlayerSay( Dev.Player(), "x" ) ); // a removed receiver no longer listens
		Assert.Null( ex );
	}
}

public class WireTextEntryTests
{
	static (WireWorld W, FakeWorld F, WireTextEntry T, FakePlayer P) Make()
	{
		var f = new FakeWorld();
		var p = Dev.Player( 7 );
		f.GateOwner = p;
		var w = new WireWorld { Game = f };
		var t = new WireTextEntry( w );
		t.Setup( 1.5, null );
		return (w, f, t, p);
	}

	[Fact]
	public void OverlayAndDefaults()
	{
		var t = new WireTextEntry( new WireWorld() );
		Assert.Equal( "gmod_wire_textentry", t.ClassName );
		Assert.Equal( "Hold Length: Forever", t.OverlayText );
		t.Setup( 1.5, true );
		Assert.Equal( "Hold Length: 1.5\nUse disabled", t.OverlayText );
		t.Setup( -3, null );
		Assert.Equal( "Hold Length: Forever\nUse disabled", t.OverlayText );
	}

	[Fact]
	public void UseOpensPromptAndEnteredTextIsOutputThenCleared()
	{
		var (w, _, t, p) = Make();
		var shown = new List<IGamePlayer>();
		t.PromptShown += shown.Add;
		t.Use( p, p );
		Assert.Equal( new[] { (IGamePlayer)p }, shown );
		Assert.Equal( 1.0, Dev.N( t, "In Use" ) );
		Assert.Equal( WireEntityRef.Of( p ), Dev.Out( t, "User" ) );
		Assert.Equal( "Hold Length: 1.5\nIn use by: Bob", t.OverlayText );

		t.Action( Dev.Player( 9 ), true, "nope" ); // not the user
		Assert.Equal( "", Dev.Out( t, "Text" ) );

		t.Action( p, true, "hi" );
		Assert.Equal( "hi", Dev.Out( t, "Text" ) );
		Assert.Equal( 0.0, Dev.N( t, "In Use" ) );
		Assert.Equal( 0.0, Dev.N( t, "Entered" ) );
		Assert.Equal( "Hold Length: 1.5", t.OverlayText );
		Dev.Tick( w, 60 ); // 0.9 s
		Assert.Equal( "hi", Dev.Out( t, "Text" ) );
		Dev.Tick( w, 60 );
		Assert.Equal( "", Dev.Out( t, "Text" ) );
		Assert.Equal( WireEntityRef.Null, Dev.Out( t, "User" ) );
	}

	[Fact]
	public void CancelKeepsTheTextAndBusyPromptNotifies()
	{
		var (w, _, t, p) = Make();
		var q = Dev.Player( 9 );
		t.Use( p, p );
		t.Use( q, q ); // anti spam: the second prompt within 0.1 s is dropped silently
		Assert.Empty( q.Notifies );
		Dev.Tick( w, 10 );
		t.Use( q, q );
		Assert.Equal( "That text entry is not accepting input right now!", q.Notifies.Single().Text );
		Assert.Same( p, t.User );
		t.Action( p, false, "ignored" );
		Assert.Null( t.User );
		Assert.Equal( "", Dev.Out( t, "Text" ) );
	}

	[Fact]
	public void BlockInputKicksTheUser()
	{
		var (_, _, t, p) = Make();
		var kicked = new List<IGamePlayer>();
		t.PromptKicked += kicked.Add;
		t.Use( p, p );
		Dev.Set( Dev.Drive( t, "Block Input" ), 1.0 );
		Assert.Equal( new[] { (IGamePlayer)p }, kicked );
		Assert.Null( t.User );
		Assert.Equal( "Hold Length: 1.5\nBlocking Input", t.OverlayText );
	}

	[Fact]
	public void DisabledUseStillAllowsThePromptInput()
	{
		var (w, _, t, p) = Make();
		t.Setup( null, true );
		t.Use( p, p );
		Assert.Null( t.User );
		Dev.Set( Dev.Drive( t, "Prompt" ), 1.0 ); // prompts the owner
		Assert.Same( p, t.User );
	}

	[Fact]
	public void PromptGoesToTheLinkedVehiclesDriverAndLeavingKicks()
	{
		var (w, _, t, p) = Make();
		var q = Dev.Player( 9 );
		var veh = new FakeEntity( 60, "prop_vehicle_prisoner_pod" ) { Vehicle = true, Driver = q };
		Assert.Equal( (false, "Entity must be a vehicle"), t.LinkEnt( new FakeEntity( 61, "prop_physics" ) ) );
		Assert.Equal( (false, "Invalid entity specified"), t.LinkEnt( null ) );
		Assert.True( t.LinkEnt( veh ).Ok );
		t.Prompt();
		Assert.Same( q, t.User );
		w.Hooks.PlayerLeaveVehicle( p, veh ); // someone else leaving changes nothing
		Assert.Same( q, t.User );
		w.Hooks.PlayerLeaveVehicle( q, veh );
		Assert.Null( t.User );
		Assert.Equal( 0.0, Dev.N( t, "In Use" ) );
	}
}

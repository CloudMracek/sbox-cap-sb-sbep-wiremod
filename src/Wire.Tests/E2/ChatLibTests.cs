using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/chat.lua on the shared <see cref="GameScene"/>. Each case runs the code (Q) after the players have said, in
/// order, "hello" (Bob, at time 5, team chat) and "bye" (Eve, at time 7, public); the clock is set before each line.
/// A code part after "|||" holds chip declarations (events).
/// </summary>
public class ChatLibTests
{
	const string Dep = "";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "void runOnChat(activate)", "runOnChat(1) S = \"ok\"", "ok" },
		{ "number chatClk()", "S = \"\" + chatClk()", "0" },
		{ "number chatClk(entity ply)", "S = \"\" + chatClk(B) + chatClk(E)", "00" },
		{ "number chatClk(entity ply)", "!S = \"\" + chatClk(N)", "error: Invalid player!" },
		{ "void hideChat(hide)", "hideChat(1) S = \"ok\"", "ok" },
		{ "void modifyChat(string new)", "modifyChat(\"x\") S = \"ok\"", "ok" },
		{ "entity lastSpoke()", "S = toString(lastSpoke())", "Player [2][Eve]" },
		{ "string lastSaid()", "S = lastSaid()", "bye" },
		{ "number lastSaidWhen()", "S = \"\" + lastSaidWhen()", "7" },
		{ "number lastSaidTeam()", "S = \"\" + lastSaidTeam()", "0" },
		{ "string entity:lastSaid()", "S = B:lastSaid() + \"/\" + E:lastSaid()", "hello/bye" },
		{ "string entity:lastSaid()", "!S = P:lastSaid()", "error: Not a player" },
		{ "string entity:lastSaid()", "!S = N:lastSaid()", "error: Invalid entity!" },
		{ "number entity:lastSaidWhen()", "S = B:lastSaidWhen() + \"/\" + E:lastSaidWhen()", "5/7" },
		{ "number entity:lastSaidWhen()", "!S = \"\" + P:lastSaidWhen()", "error: Not a player" },
		{ "number entity:lastSaidTeam()", "S = B:lastSaidTeam() + \"/\" + E:lastSaidTeam()", "1/0" },
		{ "number entity:lastSaidTeam()", "!S = \"\" + N:lastSaidTeam()", "error: Invalid entity!" },
	};

	static string Go( GameScene sc, string code, System.Action? after = null )
	{
		sc.Wire.SetTime( 5 ); ChatLib.PlayerSay( sc.Wire, sc.Bob, "hello", true );
		sc.Wire.SetTime( 7 ); ChatLib.PlayerSay( sc.Wire, sc.Eve, "bye", false );
		return sc.Run( code, after );
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( new GameScene(), code ) );
	}

	[Fact]
	public void TheChatEventAndRunOnChatSeeTheMessage()
	{
		var sc = new GameScene();
		sc.Run( "runOnChat(1) S = \"\"|||"
			+ "event chat(Ply:entity, Msg:string, Team:number) { S = S + \"[\" + toString(Ply) + \":\" + Msg + \":\" + Team + \":\" + chatClk() + chatClk(Ply) + chatClk(Ply:owner()) + \"]\" }" );
		sc.Chip.GetVar( "S" );
		ChatLib.PlayerSay( sc.Wire, sc.Bob, "yo", true );
		Assert.Equal( "[Player [1][Bob]:yo:1:000]", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void OwnerChipCanHideAndRewrite()
	{
		var sc = new GameScene();
		sc.Run( "|||event chat(Ply:entity, Msg:string, Team:number) { if (Msg == \"hide\") { hideChat(1) } elseif (Msg == \"swap\") { modifyChat(\"swapped\") } }" );
		Assert.Equal( "", ChatLib.PlayerSay( sc.Wire, sc.Bob, "hide", false ) );
		Assert.Equal( "swapped", ChatLib.PlayerSay( sc.Wire, sc.Bob, "swap", false ) );
		Assert.Null( ChatLib.PlayerSay( sc.Wire, sc.Bob, "plain", false ) );
		// the chip is Bob's: Eve's messages cannot be touched
		Assert.Null( ChatLib.PlayerSay( sc.Wire, sc.Eve, "hide", false ) );
		Assert.Null( ChatLib.PlayerSay( sc.Wire, sc.Eve, "swap", false ) );
	}

	[Fact]
	public void RunOnChatExecutesTheChipWithChatClk()
	{
		var sc = new GameScene();
		sc.Run( "runOnChat(1)|||if (chatClk(B)) { S = \"bob:\" + lastSaid() } elseif (chatClk()) { S = \"other\" }" );
		ChatLib.PlayerSay( sc.Wire, sc.Bob, "ping", false );
		Assert.Equal( "bob:ping", (string)sc.Chip.GetVar( "S" )! );
		ChatLib.PlayerSay( sc.Wire, sc.Eve, "pong", false );
		Assert.Equal( "other", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void ForgetsWhatARemovedPlayerSaid()
	{
		var sc = new GameScene();
		ChatLib.PlayerSay( sc.Wire, sc.Bob, "hello", false );
		EntityLib.EntityRemoved( sc.Wire, sc.Bob );
		Assert.Equal( "[]", Go( sc, "S = \"[\" + B:lastSaid() + \"]\"" ).Replace( "hello", "" ) );
	}
}

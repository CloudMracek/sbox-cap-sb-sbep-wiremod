using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/remote.lua. Chip B (Eve's, entity index 100, made before the sender so it gets the first fake index) listens to
/// the "remote" event and writes what it got to S; the sender is the scene's chip (index 101), run by Bob.
/// </summary>
public class RemoteLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "void entity:sendRemoteEvent(table payload)", "local T = table() T[\"k\", string] = \"v\" entity(100):sendRemoteEvent(T) S = \"sent\"", "sent" },
		{ "void entity:sendRemoteEvent(table payload)", "!noentity():sendRemoteEvent(table())", "error: Invalid entity!" },
		{ "void entity:sendRemoteEvent(table payload)", "!P:sendRemoteEvent(table())", "error: Expected an E2 chip, got Entity" },
		{ "void broadcastRemoteEvent(table payload)", "local T = table() T[\"k\", string] = \"v\" broadcastRemoteEvent(T) S = \"sent\"", "sent" },
	};

	static (GameScene Sc, E2Chip B, string Result) Go( string code )
	{
		var sc = new GameScene();
		var b = new E2Chip( sc.Wire ) { Owner = sc.Eve };
		var ent = sc.World.EntityOf( b )!;
		sc.World.Entities[ent.EntIndex] = ent;
		b.Setup( "@outputs S:string\nevent remote(Sender:entity, Ply:entity, Payload:table) { S = S + Sender:id() + \",\" + Ply:id() + \",\" + Payload[\"k\", string] + \";\" }" );
		Assert.False( b.HasError, b.LastError );
		return (sc, b, sc.Run( code, null ));
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( code ).Result );
	}

	[Fact]
	public void SendRemoteEventRunsTheTargetsHandler()
	{
		var (sc, b, _) = Go( "local T = table() T[\"k\", string] = \"v\" entity(100):sendRemoteEvent(T) S = \"x\"" );
		Assert.Equal( "101,1,v;", (string)b.GetVar( "S" )! );
	}

	[Fact]
	public void BroadcastReachesOtherChipsButNotTheSender()
	{
		var (sc, b, _) = Go( "local T = table() T[\"k\", string] = \"w\" broadcastRemoteEvent(T) S = \"x\"" );
		Assert.Equal( "101,1,w;", (string)b.GetVar( "S" )! );
	}
}

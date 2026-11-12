using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/signal.lua; expectations derived by hand. Rcv is Bob's chip; Snd is Bob's or Eve's (owner column). Both
/// declare "@outputs Out:string"; Snd also "@inputs R:entity P:entity", which are set to Rcv and to the player of the
/// player column after setup (each runs Snd again). Signals are delivered by a 0.01 s timer, so two ticks deliver them.
/// </summary>
public class SignalLibTests
{
	sealed class Scene
	{
		public readonly FakeWorld Game = new();
		public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" ) { Steam = "STEAM_0:0:99" };
		public readonly WireWorld World;

		public Scene() => World = new WireWorld { Game = Game };

		public FakePlayer Player( string who ) => who == "eve" ? Eve : Bob;

		public E2Chip Chip( FakePlayer owner, string code )
		{
			var chip = new E2Chip( World ) { Owner = owner };
			chip.Setup( code );
			Assert.False( chip.HasError, chip.LastError );
			return chip;
		}

		public E2Chip Receiver( string code ) => Chip( Bob, "@outputs Out:string E:entity\n" + code );

		public E2Chip Sender( FakePlayer owner, string code, E2Chip? receiver = null, FakePlayer? player = null )
		{
			var chip = Chip( owner, "@inputs R:entity P:entity\n@outputs Out:string\n" + code );
			if ( receiver != null ) WireLib.TriggerInput( chip, "R", WireEntityRef.Of( receiver ) );
			if ( player != null ) WireLib.TriggerInput( chip, "P", WireEntityRef.Of( player ) );
			return chip;
		}

		public void Ticks( int n = 2 ) { for ( int i = 0; i < n; i++ ) World.Tick(); }
	}

	const string OnS1 = "if (first()) { runOnSignal(\"s\", 1, 1) } else { Out = Out + signalName() + signalGroup() + signalClk() }";

	/// <summary>signature, receiver code, sender owner, sender code, receiver's Out after two ticks.</summary>
	public static readonly TheoryData<string, string, string, string, string> Cases = new()
	{
		{ "void signalSend(string name, scope)", OnS1, "eve", "signalSend(\"s\", 1)", "sdefault1" },
		// a sender's repeated signal overwrites the queued one: one run
		{ "void signalSend(string name, scope)", OnS1, "bob", "signalSend(\"s\", 1) signalSend(\"s\", 1)", "sdefault1" },
		{ "void signalSend(string name, scope)", OnS1, "eve", "signalSend(\"t\", 1)", "" },
		// scope 0: the sender's own chips
		{ "void runOnSignal(string name, scope, activate)", "if (first()) { runOnSignal(\"s\", 0, 1) } else { Out = signalName() }", "eve", "signalSend(\"s\", 0)", "" },
		{ "void runOnSignal(string name, scope, activate)", "if (first()) { runOnSignal(\"s\", 0, 1) } else { Out = signalName() }", "bob", "signalSend(\"s\", 0)", "s" },
		// scope 2: everyone else's chips
		{ "void runOnSignal(string name, scope, activate)", "if (first()) { runOnSignal(\"s\", 2, 1) } else { Out = signalName() }", "bob", "signalSend(\"s\", 2)", "" },
		{ "void runOnSignal(string name, scope, activate)", "if (first()) { runOnSignal(\"s\", 2, 1) } else { Out = signalName() }", "eve", "signalSend(\"s\", 2)", "s" },
		// floor, then clamp to 0..2
		{ "void runOnSignal(string name, scope, activate)", "if (first()) { runOnSignal(\"s\", 1.7, 1) } else { Out = signalName() }", "eve", "signalSend(\"s\", 1)", "s" },
		{ "void runOnSignal(string name, scope, activate)", "if (first()) { runOnSignal(\"s\", 5, 1) } else { Out = signalName() }", "eve", "signalSend(\"s\", 2)", "s" },
		{ "void runOnSignal(string name, scope, activate)", "if (first()) { runOnSignal(\"s\", 1, 1) runOnSignal(\"s\", 1, 0) } else { Out = signalName() }", "eve", "signalSend(\"s\", 1)", "" },
		// sent scopes are not clamped
		{ "void runOnSignal(string name, scope, activate)", OnS1, "eve", "signalSend(\"s\", 1.5)", "" },
		{ "void signalSetGroup(string group)", "if (first()) { signalSetGroup(\"g\") runOnSignal(\"s\", 1, 1) } else { Out = signalGroup() }", "eve", "signalSetGroup(\"g\") signalSend(\"s\", 1)", "g" },
		{ "void signalSetGroup(string group)", "if (first()) { signalSetGroup(\"g\") runOnSignal(\"s\", 1, 1) } else { Out = signalGroup() }", "eve", "signalSend(\"s\", 1)", "" },
		{ "number signalClk()", "if (first()) { runOnSignal(\"s\", 1, 1) } Out = Out + signalClk()", "eve", "signalSend(\"s\", 1)", "01" },
		{ "number signalClk(string name)", "if (first()) { runOnSignal(\"s\", 1, 1) } else { Out = \"\" + signalClk(\"s\") + signalClk(\"x\") }", "eve", "signalSend(\"s\", 1)", "10" },
		// the scope is the sent one
		{ "number signalClk(string name, scope)", "if (first()) { runOnSignal(\"s\", 5, 1) } else { Out = \"\" + signalClk(\"s\", 5) + signalClk(\"s\", 2) }", "eve", "signalSend(\"s\", 2)", "01" },
		{ "number signalClk(string group, string name)", "if (first()) { runOnSignal(\"s\", 1, 1) } else { Out = \"\" + signalClk(\"default\", \"s\") + signalClk(\"g\", \"s\") }", "eve", "signalSend(\"s\", 1)", "10" },
		{ "number signalClk(string group, string name, scope)", "if (first()) { runOnSignal(\"s\", 1, 1) } else { Out = \"\" + signalClk(\"default\", \"s\", 1) + signalClk(\"default\", \"s\", 0) }", "eve", "signalSend(\"s\", 1)", "10" },
		{ "string signalName()", OnS1, "eve", "signalSend(\"s\", 1)", "sdefault1" },
		{ "string signalGroup()", OnS1, "eve", "signalSend(\"s\", 1)", "sdefault1" },
		{ "entity signalSender()", "if (first()) { runOnSignal(\"s\", 1, 1) } else { E = signalSender() Out = \"ok\" }", "eve", "signalSend(\"s\", 1)", "ok" },
		{ "number signalSenderId()", "if (first()) { runOnSignal(\"s\", 1, 1) } else { Out = \"\" + (signalSenderId() > 0) }", "eve", "signalSend(\"s\", 1)", "1" },
		// direct: the receiver must listen to scope 1
		{ "void signalSendDirect(string name, entity receiver)", OnS1, "eve", "signalSendDirect(\"s\", R)", "sdefault1" },
		{ "void signalSendDirect(string name, entity receiver)", "if (first()) { runOnSignal(\"s\", 0, 1) } else { Out = signalName() }", "bob", "signalSendDirect(\"s\", R)", "" },
		{ "void signalSendDirect(string name, entity receiver)", OnS1, "eve", "signalSendDirect(\"s\", P)", "" },
		// to the chips of the player P (Bob here)
		{ "void signalSendToPlayer(string name, entity player)", OnS1, "eve", "signalSendToPlayer(\"s\", P)", "sdefault1" },
		{ "void signalSendToPlayer(string name, entity player)", OnS1, "eve", "signalSendToPlayer(\"s\", R)", "" },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Signals( string signature, string receiverCode, string sender, string senderCode, string expected )
	{
		Assert.NotNull( signature );
		var scene = new Scene();
		var rcv = scene.Receiver( receiverCode );
		var snd = scene.Sender( scene.Player( sender ), senderCode, rcv, scene.Bob );
		scene.Ticks();
		Assert.False( rcv.HasError, rcv.LastError );
		Assert.False( snd.HasError, snd.LastError );
		Assert.Equal( expected, (string)rcv.GetVar( "Out" )! );
	}

	[Fact]
	public void SenderAndIdAreTheSendingChip()
	{
		var scene = new Scene();
		var rcv = scene.Receiver( "@persist I\nif (first()) { runOnSignal(\"s\", 1, 1) } else { E = signalSender() I = signalSenderId() }" );
		var snd = scene.Sender( scene.Eve, "signalSend(\"s\", 1)" );
		scene.Ticks();
		Assert.Same( snd, ((WireEntityRef)rcv.GetVar( "E" )!).Target );
		Assert.Equal( (double)snd.EntIndex, rcv.GetVar( "I" ) );
	}

	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "string signalGetGroup()", "Out = signalGetGroup()", "default" },
		{ "string signalGetGroup()", "signalSetGroup(\"x\") Out = signalGetGroup()", "x" },
		{ "string signalName()", "Out = signalName() + signalGroup() + signalClk() + signalClk(\"s\") + signalSenderId()", "000" },
		{ "void signalSetOnRemove(string name, scope)", "signalSetOnRemove(\"bye\", 1) Out = \"ok\"", "ok" },
		{ "void signalClearOnRemove()", "signalSetOnRemove(\"bye\", 1) signalClearOnRemove() Out = \"ok\"", "ok" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Strings( string signature, string code, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, (string)E2Harness.Ok( "@outputs Out:string\n" + code ).GetVar( "Out" )! );
	}

	[Fact]
	public void RemovedChipsSendTheirRemoveSignal()
	{
		var scene = new Scene();
		var rcv = scene.Receiver( "if (first()) { runOnSignal(\"bye\", 1, 1) } else { Out = Out + signalName() + signalSenderId() }" );
		var snd = scene.Sender( scene.Eve, "signalSetOnRemove(\"bye\", 1)" );
		int id = snd.EntIndex;
		snd.Remove();
		scene.Ticks();
		Assert.Equal( "bye" + id, (string)rcv.GetVar( "Out" )! );
	}

	[Fact]
	public void ClearedRemoveSignalsAreNotSent()
	{
		var scene = new Scene();
		var rcv = scene.Receiver( "if (first()) { runOnSignal(\"bye\", 1, 1) } else { Out = Out + signalName() }" );
		var snd = scene.Sender( scene.Eve, "signalSetOnRemove(\"bye\", 1) signalClearOnRemove()" );
		snd.Remove();
		scene.Ticks();
		Assert.Equal( "", (string)rcv.GetVar( "Out" )! );
	}

	[Fact]
	public void SignalsAreNotSentBackOrToRemovedChips()
	{
		var scene = new Scene();
		var self = scene.Receiver( "runOnSignal(\"s\", 1, 1) Out = Out + \"x\" signalSend(\"s\", 1)" );
		var gone = scene.Receiver( "runOnSignal(\"s\", 1, 1) Out = Out + \"y\"" );
		gone.Remove();
		scene.Ticks( 4 );
		Assert.Equal( "x", (string)self.GetVar( "Out" )! );
	}

	[Fact]
	public void SignalsCanBeAnsweredTheNextTick()
	{
		var scene = new Scene();
		var a = scene.Receiver( "if (first()) { runOnSignal(\"ping\", 1, 1) } elseif (signalClk(\"ping\")) { Out = Out + \"ping\" signalSend(\"pong\", 1) }" );
		var b = scene.Sender( scene.Eve, "if (first()) { runOnSignal(\"pong\", 1, 1) signalSend(\"ping\", 1) } elseif (signalClk(\"pong\")) { Out = \"pong\" }" );
		scene.Ticks( 1 );
		Assert.Equal( "ping", (string)a.GetVar( "Out" )! );
		Assert.Equal( "", (string)b.GetVar( "Out" )! );
		scene.Ticks( 1 );
		Assert.Equal( "pong", (string)b.GetVar( "Out" )! );
	}
}

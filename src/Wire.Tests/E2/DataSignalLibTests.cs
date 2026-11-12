using System.Collections.Generic;
using System.Linq;
using Wire.E2;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/datasignal.lua; expectations derived by hand. Rcv is Bob's chip; Snd is Bob's or Eve's (owner column) with
/// "@inputs R:entity", set to Rcv after setup (running Snd again). Both declare "@outputs Out:string"; the expected
/// value is "Rcv's Out|Snd's Out" after one tick (the queue is processed by a timer.Simple(0) after each run).
/// </summary>
public class DataSignalLibTests
{
	sealed class Scene
	{
		public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" ) { Steam = "STEAM_0:0:99" };
		public readonly WireWorld World = new() { Game = new FakeWorld() };

		public E2Chip Chip( FakePlayer owner, string code, E2Chip? receiver = null )
		{
			var chip = new E2Chip( World ) { Owner = owner };
			chip.Setup( "@inputs R:entity\n@outputs Out:string\n" + code );
			Assert.False( chip.HasError, chip.LastError );
			if ( receiver != null ) WireLib.TriggerInput( chip, "R", WireEntityRef.Of( receiver ) );
			return chip;
		}
	}

	const string Join = "if (first()) { dsJoinGroup(\"g\") } else { Out = dsClkName() + dsGetType() + dsGetGroup() + dsGetString() }";

	public static readonly TheoryData<string, string, string, string, string> Cases = new()
	{
		// default scope 0: own chips only
		{ "void dsJoinGroup( string groupname )", Join, "bob", "Out = \"\" + dsSend(\"x\", \"g\", \"hi\")", "xstringghi|1" },
		{ "void dsJoinGroup( string groupname )", Join, "eve", "Out = \"\" + dsSend(\"x\", \"g\", \"hi\")", "|0" },
		// no such group: sendSignalToGroup's 0 is truthy
		{ "void dsLeaveGroup( string groupname )", "if (first()) { dsJoinGroup(\"g\") dsLeaveGroup(\"g\") } else { Out = \"got\" }", "bob", "Out = \"\" + dsSend(\"x\", \"g\", \"hi\")", "|1" },
		{ "void dsClearGroups()", "if (first()) { dsJoinGroup(\"g\") dsJoinGroup(\"h\") dsClearGroups() } else { Out = \"got\" }", "bob", "Out = \"\" + dsSend(\"x\", \"g\", 1) + dsSend(\"x\", \"h\", 1)", "|11" },
		{ "void dsSetScope( number scope )", "if (first()) { dsJoinGroup(\"g\") dsSetScope(2) } else { Out = dsClkName() }", "eve", "Out = \"\" + dsSend(\"x\", \"g\", 2, 1)", "x|1" },
		// receiving from friends only: Eve is not Bob's friend
		{ "void dsSetScope( number scope )", "if (first()) { dsJoinGroup(\"g\") dsSetScope(1) } else { Out = dsClkName() }", "eve", "Out = \"\" + dsSend(\"x\", \"g\", 2, 1)", "|0" },
		{ "void dsSetScope( number scope )", "if (first()) { dsJoinGroup(\"g\") dsSetScope(1.9) } else { Out = dsClkName() }", "bob", "dsSetScope(1) Out = \"\" + dsSend(\"x\", \"g\", 1)", "x|1" },
		{ "number dsClk()", "if (first()) { dsJoinGroup(\"g\") } Out = Out + dsClk()", "bob", "dsSend(\"x\", \"g\", 1)", "011|" },
		{ "number dsClk( string name )", "if (first()) { dsJoinGroup(\"g\") } else { Out = \"\" + dsClk(\"x\") + dsClk(\"y\") }", "bob", "dsSend(\"x\", \"g\", 1)", "10|" },
		{ "string dsClkName()", Join, "bob", "dsSend(\"nm\", \"g\", \"s\")", "nmstringgs|" },
		{ "string dsGetType()", "if (first()) { dsJoinGroup(\"g\") } else { Out = dsGetType() + dsGetNumber() + dsGetString() }", "bob", "dsSend(\"x\", \"g\", 5)", "number5|" },
		{ "string dsGetType()", "if (first()) { dsJoinGroup(\"g\") } else { Out = dsGetType() + dsGetVector():x() }", "bob", "dsSend(\"x\", \"g\", vec(3, 2, 1))", "vector3|" },
		{ "string dsGetGroup()", "Out = dsGetGroup() + dsGetType() + dsClkName() + \".\"", "bob", "dsSendDirect(\"x\", R, 1)", "numberx.|" },
		// direct: from scope 2, and the group is ""
		{ "string dsGetGroup()", "dsSetScope(2) Out = dsGetGroup() + dsClkName() + dsGetNumber()", "eve", "Out = \"\" + dsSendDirect(\"d\", R, 7)", "d7|1" },
		{ "number dsGetScope()", "dsSetScope(-3) Out = \"\" + dsGetScope()", "bob", "dsSetScope(7) Out = \"\" + dsGetScope()", "0|2" },
		{ "entity dsGetSender()", "@persist E:entity\nif (first()) { dsJoinGroup(\"g\") } else { E = dsGetSender() Out = \"ok\" }", "bob", "dsSend(\"x\", \"g\", 1)", "ok|" },
		{ "array dsProbe( string groupname )", "dsJoinGroup(\"g\")", "bob", "Out = \"\" + dsProbe(\"g\"):count() + dsProbe(\"h\"):count()", "|10" },
		{ "array dsProbe( string groupname )", "dsJoinGroup(\"g\")", "eve", "Out = \"\" + dsProbe(\"g\"):count()", "|0" },
		{ "array dsProbe( string groupname, number scope )", "dsJoinGroup(\"g\") dsSetScope(2)", "eve", "Out = \"\" + dsProbe(\"g\", 2):count() + dsProbe(\"g\", 1):count() + dsProbe(\"g\", 9):count()", "|101" },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Signals( string signature, string receiverCode, string sender, string senderCode, string expected )
	{
		Assert.NotNull( signature );
		var scene = new Scene();
		var rcv = scene.Chip( scene.Bob, receiverCode );
		var snd = scene.Chip( sender == "eve" ? scene.Eve : scene.Bob, senderCode, rcv );
		scene.World.Tick();
		Assert.False( rcv.HasError, rcv.LastError );
		Assert.False( snd.HasError, snd.LastError );
		Assert.Equal( expected, (string)rcv.GetVar( "Out" )! + "|" + (string)snd.GetVar( "Out" )! );
	}

	public static readonly TheoryData<string, string, string> StrCases = new()
	{
		{ "array dsGetGroups()", "dsJoinGroup(\"a\") dsJoinGroup(\"b\") dsJoinGroup(\"a\") Out = dsGetGroups():concat(\",\")", "a,b" },
		{ "array dsGetGroups()", "dsJoinGroup(\"a\") dsJoinGroup(\"b\") dsLeaveGroup(\"a\") Out = dsGetGroups():concat(\",\")", "b" },
		// Lua returns "" from this number function without a signal
		{ "number dsGetHash()", "@persist H\nH = dsGetHash() Out = \"ok\"", "ok" },
		{ "number dsGetScope()", "Out = \"\" + dsGetScope()", "0" },
		{ "void dsSetScope( number scope )", "dsSetScope(1.9) Out = \"\" + dsGetScope()", "1" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Strings( string signature, string code, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, (string)E2Harness.Ok( "@outputs Out:string\n" + code ).GetVar( "Out" )! );
	}

	[Fact]
	public void SenderAndHashAreTheSendingChips()
	{
		var scene = new Scene();
		var rcv = scene.Chip( scene.Bob, "@persist E:entity H\nif (first()) { dsJoinGroup(\"g\") } else { E = dsGetSender() H = dsGetHash() }" );
		var snd = scene.Chip( scene.Bob, "dsSend(\"x\", \"g\", 1)" );
		scene.World.Tick();
		Assert.Same( snd, ((WireEntityRef)rcv.GetVar( "E" )!).Target );
		Assert.Equal( (double)Hashes.Crc32( snd.Buffer! ), rcv.GetVar( "H" ) );
	}

	[Fact]
	public void WithoutASignalTheSenderIsNil()
	{
		var chip = E2Harness.Ok( "@persist E:entity\nE = dsGetSender()" );
		Assert.Null( chip.GetVar( "E" ) );
		Assert.Equal( "", E2Harness.Ok( "@persist H\nH = dsGetHash()" ).GetVar( "H" ) );
	}

	[Fact]
	public void DirectSignalsMayGoToTheSender()
	{
		var scene = new Scene();
		var chip = scene.Chip( scene.Bob, "if (dsClk()) { Out = Out + dsClkName() } elseif (inputClkName() == \"R\") { dsSendDirect(\"me\", R, 1) }" );
		WireLib.TriggerInput( chip, "R", WireEntityRef.Of( chip ) );
		scene.World.Tick();
		Assert.Equal( "me", (string)chip.GetVar( "Out" )! );
	}

	[Fact]
	public void ArraysOfReceiversAndRemovedChips()
	{
		var scene = new Scene();
		var a = scene.Chip( scene.Bob, "Out = Out + dsClkName()" );
		var b = scene.Chip( scene.Bob, "Out = Out + dsClkName()" );
		var other = scene.Chip( scene.Eve, "Out = Out + dsClkName()" );
		var snd = scene.Chip( scene.Bob, "@inputs A:entity B:entity C:entity\nOut = \"\" + dsSendDirect(\"x\", array(A, B), 1) + dsSendDirect(\"y\", array(A, C), 1)" );
		WireLib.TriggerInput( snd, "A", WireEntityRef.Of( a ) );
		WireLib.TriggerInput( snd, "B", WireEntityRef.Of( b ) );
		WireLib.TriggerInput( snd, "C", WireEntityRef.Of( other ) );
		b.Remove();
		scene.World.Tick();
		Assert.Equal( "10", (string)snd.GetVar( "Out" )! );
		// queued three times for A (one per run with A set); B was removed before the queue ran
		Assert.Equal( "xyxyxy", (string)a.GetVar( "Out" )! );
		Assert.Equal( "", (string)other.GetVar( "Out" )! );
	}

	[Fact]
	public void NumbersInReceiverArraysAreALuaError()
	{
		var chip = E2Harness.Chip( "dsSendDirect(\"x\", array(1), 1)" );
		Assert.Contains( "datasignal.lua:53: attempt to index local 'toent' (a number value)", chip.LastError );
	}

	[Fact]
	public void EveryTypeButGtableHasItsFunctions()
	{
		var r = E2Registry.CreateStandard();
		foreach ( var type in r.Types.Where( t => t.Id != "xgt" ) )
		{
			Assert.NotNull( r.GetFunction( "dsSendDirect(se" + type.Id + ")" ) );
			Assert.NotNull( r.GetFunction( "dsSendDirect(sr" + type.Id + ")" ) );
			Assert.NotNull( r.GetFunction( "dsSend(ss" + type.Id + ")" ) );
			Assert.NotNull( r.GetFunction( "dsSend(ssn" + type.Id + ")" ) );
		}
		Assert.Null( r.GetFunction( "dsSend(ssxgt)" ) );
		Assert.NotNull( r.GetFunction( "dsGetNumber()" ) );
		Assert.NotNull( r.GetFunction( "dsGetString()" ) );
	}
}

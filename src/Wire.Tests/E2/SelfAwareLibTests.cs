using System.Collections.Generic;
using System.Linq;
using Wire.E2;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/selfaware.lua; expectations derived by hand. The chip belongs to Bob (multiplayer, so ownership counts).
/// Inputs: P, R, T are Bob's props (R has the PrintName "Thruster"), O is Eve's prop, B is Bob, N is NULL and
/// C is a peer E2 chip named "peer"; the chip's output S is wired to the peer's input In and the peer's output Out
/// to the chip's input Z. The chip, P and O are constrained together. The result is S, then " | " and the side
/// effects (removals one tick later, the chip's name / overlay / debug name when changed). A code starting with "!"
/// runs @strict (so throws are errors).
/// </summary>
public class SelfAwareLibTests
{
	sealed class Scene
	{
		public readonly FakeWorld World = new();
		public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" );
		public readonly FakeEntity Prop = new( 21, "prop_physics" ), Prop2 = new( 23, "gmod_wire_thruster" ), Prop3 = new( 24, "prop_physics" ),
			Other = new( 22, "prop_physics" );
		public readonly WireWorld Wire;
		public E2Chip Chip = null!, Peer;
		public FakeEntity ChipEnt = null!;

		public Scene()
		{
			Wire = new WireWorld { Game = World };
			World.GateOwner = Bob;
			Prop.Owner = Bob;
			Prop2.Owner = Bob;
			Prop2.PrintName = "Thruster";
			Prop3.Owner = Bob;
			Other.Owner = Eve;
			foreach ( var e in new FakeEntity[] { Bob, Eve, Prop, Prop2, Prop3, Other } ) World.Entities[e.EntIndex] = e;
			World.Players.AddRange( new[] { Bob, Eve } );
			Peer = new E2Chip( Wire ) { Owner = Bob };
			Peer.Setup( "@name peer\n@inputs In:string\n@outputs Out" );
		}

		public string Run( string code )
		{
			bool strict = code.StartsWith( "!" );
			if ( strict ) code = code.Substring( 1 );
			Chip = new E2Chip( Wire ) { Owner = Bob };
			Chip.Setup( (strict ? "@strict\n" : "")
				+ "@inputs P:entity R:entity T:entity O:entity B:entity N:entity C:entity Z Q\n@outputs S:string\n"
				+ "if (inputClkName() == \"Q\") {\n" + code + "\n}" );
			Assert.False( Chip.HasError, Chip.LastError );
			ChipEnt = (FakeEntity)World.EntityOf( Chip )!;
			World.Constraints.Add( new List<IGameEntity> { ChipEnt, Prop, Other } );
			Assert.Null( WireLib.Link( Peer, "In", Chip, "S" ) );
			Assert.Null( WireLib.Link( Chip, "Z", Peer, "Out" ) );
			foreach ( var (name, e) in new (string, object)[] { ("P", Prop), ("R", Prop2), ("T", Prop3), ("O", Other), ("B", Bob), ("C", Peer) } )
				WireLib.TriggerInput( Chip, name, e is WireNode n ? WireEntityRef.Of( n ) : new WireEntityRef( (IGameEntity)e ) );
			WireLib.TriggerInput( Chip, "Q", 1.0 );
			string result = Chip.HasError ? "error: " + Message( Chip.LastError! ) : (string)Chip.GetVar( "S" )!;
			Wire.Tick();
			var fx = Effects().ToList();
			return fx.Count == 0 ? result : result + " | " + string.Join( " ", fx );
		}

		/// <summary>The thrown message out of "Expression 2 (name): Runtime error 'msg' at line ..." (or Internal error).</summary>
		static string Message( string error )
		{
			var m = System.Text.RegularExpressions.Regex.Match( error, "(?:Runtime|Internal) error '(.*)'(?: at line -?\\d+, char -?\\d+)?$" );
			return m.Success ? m.Groups[1].Value : error;
		}

		IEnumerable<string> Effects()
		{
			if ( ChipEnt.Removed > 0 ) yield return "chip:removed";
			if ( !Chip.IsValid ) yield return "chip:gone";
			foreach ( var (n, e) in new (string, FakeEntity)[] { ("P", Prop), ("O", Other), ("B", Bob) } )
				if ( e.Removed > 0 ) yield return n + ":removed";
			if ( Chip.IsValid && !Chip.HasError && (Chip.Name != "generic" || Chip.OverlayText != "generic" || Chip.WireDebugName != "Expression 2") )
				yield return "chip:" + Chip.Name + "/" + Chip.OverlayText + "/" + Chip.WireDebugName;
			if ( Peer.Name != "peer" ) yield return "peer:" + Peer.Name + "/" + Peer.OverlayText + "/" + Peer.WireDebugName;
			foreach ( var (n, e) in new (string, FakeEntity)[] { ("P", Prop), ("R", Prop2), ("B", Bob) } )
				if ( e.GetNW2String( "WireName" ) is { } w ) yield return n + ":name(" + w + ")";
		}
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, new Scene().Run( code ) );
	}

	const string IntErr = "error: entities/gmod_wire_expression2/core/selfaware.lua:";
	static readonly string X200 = new( 'x', 200 ), X511 = new( 'x', 511 );

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "entity entity()", "S = (entity():isValid() ? \"v\" : \"\") + entity():getName() + (entity() == C ? \"=\" : \"!\")", "vgeneric!" },
		{ "entity owner()", "S = toString(owner()) + (owner() == B ? \"=\" : \"!\")", "Player [1][Bob]=" },
		// removed a tick later; the script runs on
		{ "void selfDestruct()", "selfDestruct() S = \"after\"", "after | chip:removed chip:gone" },
		// the chip and its owner's constrained props; Eve's prop stays
		{ "void selfDestructAll()", "selfDestructAll() S = \"after\"", "after | chip:removed chip:gone P:removed" },
		{ "array ioOutputEntities( string output )", "local A = ioOutputEntities(\"S\") S = A:count() + (A[1, entity] == C ? \"=\" : \"!\") + ioOutputEntities(\"Nope\"):count()", "1=0" },
		{ "entity ioInputEntity(string input)", "S = (ioInputEntity(\"Z\") == C ? \"=\" : \"!\") + toString(ioInputEntity(\"P\")) + toString(ioInputEntity(\"Nope\"))", "=(null)(null)" },

		{ "void setName( string name )", "setName(\"hi\") S = entity():getName()", "hi | chip:hi/hi/E2 - hi" },
		{ "void setName( string name )", "setName(\"\") S = entity():getName()", "generic" },
		{ "void setName( string name )", "!setName(\"a\") setName(\"b\")", "error: You are using setName too fast!" },
		{ "void setName( string name )", "!setName(\"" + X200 + "\") P:setName(\"" + X200 + "\") R:setName(\"" + X200 + "\")", "error: You are sending too much data with setName! | P:name(" + X200 + ")" },
		{ "void entity:setName( string name )", "P:setName(\"door\") C:setName(\"\") S = P:getName() + C:getName()", "doorgeneric | peer:generic/generic/Expression 2 P:name(door)" },
		{ "void entity:setName( string name )", "!setName(\"a\") P:setName(\"b\") R:setName(\"c\") C:setName(\"d\") B:setName(\"e\") T:setName(\"f\")", "error: You are calling setName too many times! | peer:d/d/E2 - d P:name(b) R:name(c) B:name(e)" },
		{ "void entity:setName( string name )", "!O:setName(\"x\")", "error: You do not own this entity!" },
		{ "void entity:setName( string name )", "!N:setName(\"x\")", "error: Invalid entity!" },
		{ "void entity:setName( string name )", "!P:setName(\"a\\\"b\")", "error: setName name contains illegal characters!" },
		{ "void setOverlayText(string text)", "setOverlayText(\"status\") S = entity():getName()", "status | chip:status/status/Expression 2" },
		{ "void setOverlayText(string text)", "setOverlayText(\"\") S = entity():getName()", "generic" },
		{ "string entity:getName()", "S = P:getName() + \"/\" + R:getName() + \"/\" + C:getName() + \"/\" + B:getName()", "/Thruster/peer/" },
		{ "string entity:getName()", "!S = N:getName()", "error: Invalid entity!" },
		{ "number canSetName()", "S = \"\" + canSetName() setName(\"a\") S = S + canSetName()", "10 | chip:a/a/E2 - a" },
		// a name set on another entity first: the nil `str` is reached
		{ "number canSetName()", "P:setName(\"a\") S = \"\" + canSetName()", IntErr + "189: attempt to get length of local 'str' (a nil value) | P:name(a)" },
		{ "number entity:canSetName()", "S = \"\" + P:canSetName() + O:canSetName() + N:canSetName() P:setName(\"a\") S = S + P:canSetName() + R:canSetName()", "10001 | P:name(a)" },
		{ "number canSetName(string name)", "S = \"\" + canSetName(\"x\")", "0" },
		{ "number entity:canSetName(string name)", "S = \"\" + P:canSetName(\"" + X511 + "\") setName(\"a\") S = S + P:canSetName(\"" + X511 + "\") + P:canSetName(\"abc\") + O:canSetName(\"abc\")", "1010 | chip:a/a/E2 - a" },
		{ "array getExtensions()", "S = getExtensions():concat(\",\")", "console,constraintcore,damage,datasignal,effects,file,find,gtable,holo,http,npc,propcore,ranger,remoteupload,serialization,sound,wiring" },
		{ "table getExtensionStatus()", "local T = getExtensionStatus() S = T[\"gtable\", number] + \"/\" + T[\"datasignal\", number] + \"/\" + T:count()", "1/1/17" },
		{ "number getExtensionStatus(string extension)", "S = \"\" + getExtensionStatus(\" GTable \") + getExtensionStatus(\"holo\")", "11" },

		// one state per call site
		{ "number changed(value)", "for (I = 1, 3) { S = S + changed(I > 1 ? 5 : 4) } S = S + changed(5)", "1101" },
		{ "number changed(value)", "for (I = 1, 3) { S = S + changed(I > 2 ? \"b\" : \"a\") + changed(I > 2 ? P : O) }", "110011" },
		{ "number changed(vector value)", "for (I = 1, 3) { S = S + changed(vec(I > 2 ? 1 : 0, 0, 0)) + changed(ang(I > 2 ? 1 : 0, 0, 0)) }", "110011" },
		{ "number changed(vector4 value)", "for (I = 1, 3) { S = S + changed(vec4(I > 2 ? 1 : 0, 0, 0, 0)) + changed(vec2(I > 1 ? 1 : 0, 0)) }", "110110" },

		{ "number hash()", "S = \"\" + (hash() == hash(\"x\") ? \"=\" : \"!\")", "!" },
		{ "number hashNoComments()", "# a comment\nS = \"\" + (hash() == hashNoComments() ? \"=\" : \"!\")", "!" },
		{ "number hash( string str )", "S = \"\" + hash(\"abc\") + \"/\" + hash(\"\")", "891568578/0" },
	};

	[Fact]
	public void HashesAreTheCrcOfTheCode()
	{
		var sc = new Scene();
		sc.Run( "S = hash() + \"/\" + hashNoComments() # note" );
		Assert.Equal( Hashes.Crc32( sc.Chip.Original! ) + "/" + Hashes.Crc32( sc.Chip.Buffer! ), sc.Chip.GetVar( "S" ) );
	}

	[Fact]
	public void CleanupTimerForgetsTheLimits()
	{
		var sc = new Scene();
		sc.Run( "setName(\"a\")" );
		var chip = sc.Chip;
		Assert.True( chip.Context!.Data.ContainsKey( "SetName" ) );
		for ( int i = 0; i < 70 && chip.Context.Data.ContainsKey( "SetName" ); i++ ) sc.Wire.Tick();
		Assert.False( chip.Context.Data.ContainsKey( "SetName" ) );
		// 1 - tick interval seconds: 66 ticks at 1/66.6666 s
		Assert.True( sc.Wire.CurTime >= 1 - sc.Wire.TickInterval );
	}

	[Fact]
	public void SetNameCostGrowsWithRepeatedUse()
	{
		// prf += (totalRuns - 1)^2 * totalChars: 1 * 2 after the first call, 0 after the second, 1 * 6 after the third
		var sc = new Scene();
		sc.Run( "local A = opcounter() setName(\"ab\") local B = opcounter() P:setName(\"cd\") local C = opcounter() R:setName(\"ef\") local D = opcounter() S = (B - A) + \"/\" + (C - B) + \"/\" + (D - C)" );
		var parts = ((string)sc.Chip.GetVar( "S" )!).Split( '/' ).Select( double.Parse ).ToArray();
		// the two entity:setName calls cost the same ops, apart from the setName penalty
		Assert.Equal( 6, parts[2] - parts[1] );
	}

	[Fact]
	public void IoSetOutputAndIoGetInput()
	{
		var sc = new Scene();
		Assert.Equal( "7/0/0/hi", sc.Run( "ioSetOutput(\"S\", \"hi\") ioSetOutput(\"S\", 5) ioSetOutput(\"Nope\", \"x\") local A = ioGetInputNumber(\"Z\") local E = ioGetInputEntity(\"P\") S = \"\" + 7 + \"/\" + A + \"/\" + ioGetInputString(\"Z\") + ioGetInputNumber(\"Nope\") + \"/\" + (E == P ? \"hi\" : \"no\")" ) );
		var r = E2Registry.Standard;
		Assert.Equal( 3, r.GetFunction( "ioSetOutput(sv)" )!.Cost );
		Assert.Equal( "xv2", r.GetFunction( "ioGetInputVector2(s)" )!.Ret );
		Assert.Null( r.GetFunction( "ioSetOutput(sxgt)" ) );
		Assert.Null( r.GetFunction( "ioGetInputGtable(s)" ) );
	}

	[Fact]
	public void IoSetOutputMarksTheOutputChanged()
	{
		var sc = new Scene();
		sc.Run( "ioSetOutput(\"S\", \"sent\")" );
		Assert.Equal( "sent", sc.Peer.GetVar( "In" ) );
	}

	[Fact]
	public void ChangedIsRegisteredForEveryType()
	{
		var r = E2Registry.Standard;
		foreach ( var id in new[] { "s", "e", "xwl", "b", "a", "xv2", "m", "xm2", "xm4", "c", "q", "xrd", "xef", "xdm", "xcd", "f", "xgt" } )
		{
			var f = r.GetFunction( "changed(" + id + ")" );
			Assert.NotNull( f );
			Assert.Equal( 5, f!.Cost );
			Assert.Equal( "n", f.Ret );
		}
		Assert.Null( r.GetFunction( "changed(r)" ) );
		Assert.Null( r.GetFunction( "changed(t)" ) );
		Assert.Equal( 5, r.GetFunction( "changed(n)" )!.Cost );
		// __e2setcost(nil) before it: the footer resolves a nil cost to the file's last __e2setcost (5, selfaware.lua:353), measured under LuaJIT (tools/e2diff)
		Assert.Equal( 5, r.GetFunction( "selfDestruct()" )!.Cost );
	}

	[Fact]
	public void ChangedComplexAndMatrixCompareElements()
	{
		var sc = new Scene();
		Assert.Equal( "1101", sc.Run( "for (I = 1, 2) { S = S + changed(comp(1, 2)) + changed(I > 1 ? matrix2(1, 2, 3, 5) : matrix2(1, 2, 3, 4)) }" ) );
	}

	[Fact]
	public void StringCallsKeepOneStatePerCallSite()
	{
		var sc = new Scene();
		Assert.Equal( "101", sc.Run( "for (I = 1, 3) { S = S + \"changed\"(I > 2 ? 2 : 1)[number] }" ) );
	}

	[Fact]
	public void ChiplessContextIsTheWorld()
	{
		static string? Run( string code )
		{
			var (ok, err, run) = E2Script.Compile( code );
			Assert.True( ok, err );
			return run!().Error;
		}
		Assert.Null( Run( "assert(!entity():isValid()) assert(entity():isWorld()) assert(owner() == entity()) assert(entity() != noentity())" ) );
		Assert.Null( Run( "selfDestruct()" ) );
		Assert.Contains( "selfaware.lua:32: bad argument #1 to 'pairs' (table expected, got no value)", Run( "selfDestructAll()" ) );
		Assert.Contains( "selfaware.lua:50: attempt to index field 'Outputs' (a nil value)", Run( "ioOutputEntities(\"A\")" ) );
		Assert.Contains( "selfaware.lua:61: attempt to index field 'Inputs' (a nil value)", Run( "ioInputEntity(\"A\")" ) );
		Assert.Contains( "selfaware.lua:83: attempt to index field 'Outputs' (a nil value)", Run( "ioSetOutput(\"A\", 1)" ) );
		Assert.Contains( "selfaware.lua:91: attempt to index field 'Inputs' (a nil value)", Run( "ioGetInputNumber(\"A\")" ) );
		Assert.Contains( "selfaware.lua:171: attempt to call method 'SetOverlayText' (a nil value)", Run( "setOverlayText(\"A\")" ) );
		Assert.Contains( "e2lib.lua:347: attempt to get length of local 'data' (a nil value)", Run( "hash()" ) );
		Assert.Null( Run( "setName(\"a\") assert(canSetName() == 0)" ) );
	}

	[Fact]
	public void Constants()
	{
		var r = E2Registry.Standard;
		Assert.Equal( -1.0, r.Constants["_WIREVERSION"].Value );
		Assert.Equal( "Unknown", r.Constants["_WIREVERSION_STR"].Value );
	}
}

using System.Collections.Generic;
using System.Linq;
using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/debug.lua; expectations derived by hand. The chip belongs to Bob; E is Bob's vehicle driven by Eve, P is a
/// prop, N is NULL. Everything sent to a player is rendered as "Nick:kind(...)", after "Out=".
/// </summary>
public class DebugLibTests
{
	sealed class Scene
	{
		public readonly FakeWorld World = new();
		public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" );
		public readonly FakeEntity Car = new( 20, "prop_vehicle_jeep" ), Prop = new( 21, "prop_physics" );
		public readonly WireWorld Wire;
		public E2Chip Chip = null!;

		public Scene()
		{
			Wire = new WireWorld { Game = World };
			Car.Vehicle = true;
			Car.Owner = Bob;
			Car.Driver = Eve;
			Prop.Owner = Bob;
			Bob.InfoNums["wire_expression2_clipboard_allow"] = 1;
		}

		public string Run( string code, bool strict = false )
		{
			Chip = new E2Chip( Wire ) { Owner = Bob };
			Chip.Setup( (strict ? "@strict\n" : "") + "@inputs E:entity P:entity N:entity Q\n@outputs Out\n"
				+ "if (inputClkName() == \"Q\") {\n" + code + "\n}" );
			Assert.False( Chip.HasError, Chip.LastError );
			WireLib.TriggerInput( Chip, "E", new WireEntityRef( Car ) );
			WireLib.TriggerInput( Chip, "P", new WireEntityRef( Prop ) );
			WireLib.TriggerInput( Chip, "Q", 1.0 );
			if ( Chip.HasError ) return "error: " + Chip.LastError;
			return string.Join( " ", new[] { "Out=" + Lua.Num( (double)Chip.GetVar( "Out" )! ) }.Concat( Render( Bob ) ).Concat( Render( Eve ) ) );
		}

		static string Part( object? p ) => p switch
		{
			null => "null",
			double d => Lua.Num( d ),
			string s => "\"" + s + "\"",
			WireColor c => $"c({Lua.Num( c.R )} {Lua.Num( c.G )} {Lua.Num( c.B )})",
			IGameEntity e => "e" + e.EntIndex,
			_ => "?",
		};

		static IEnumerable<string> Render( FakePlayer p )
		{
			var n = p.Nick() + ":";
			foreach ( var x in p.Prints ) yield return n + "print(" + x + ")";
			foreach ( var (t, x) in p.Messages ) yield return n + "msg" + t + "(" + x + ")";
			foreach ( var (x, t, d) in p.Notifies ) yield return n + "hint" + t + "(" + x + "," + Lua.Num( d ) + ")";
			foreach ( var x in p.Chat ) yield return n + "chat(" + x + ")";
			foreach ( var (a, c, parts) in p.ColorPrints )
				yield return n + "color" + (c ? "C" : "") + "(" + (a?.Nick() ?? "nil") + ";" + string.Join( ",", parts.Select( Part ) ) + ")";
			foreach ( var x in p.Clipboard ) yield return n + "clip(" + x + ")";
			foreach ( var (x, d, f) in p.Captions ) yield return n + "cap(" + x + "," + Lua.Num( d ) + "," + f + ")";
		}
	}

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number playerCanPrint()", "Out = playerCanPrint()", "Out=1" },
		// non-singleplayer: the owner's print_max_length defaults to 1000
		{ "void print(...args)", "print(\"a\", 1, vec(1, 2, 3))", "Out=0 Bob:print(a\t1\tvec(1,2,3))" },
		{ "void print(...args)", "print()", "Out=0" },
		// no toString(xgt): the type name
		{ "void print(...args)", "print(gTable(\"g\"))", "Out=0 Bob:print(GTABLE)" },
		{ "void print(...args)", "print(\"\")", "Out=0" },
		{ "number entity:printDriver(string text)", "Out = E:printDriver(\"yo\")", "Out=1 Eve:chat(yo)" },
		{ "number entity:printDriver(string text)", "Out = E:printDriver(\"a\\\"b\")", "Out=0" },
		{ "number entity:printDriver(string text)", "Out = N:printDriver(\"yo\") + P:printDriver(\"yo\")", "Out=0" },
		{ "void hint(string text, duration)", "hint(\"h\", 100) hint(\"i\", 0)", "Out=0 Bob:hint0(h,7) Bob:hint0(i,0.7)" },
		{ "number entity:hintDriver(string text, duration)", "Out = E:hintDriver(\"h\", 1)", "Out=1 Eve:hint0(h,1)" },
		{ "number entity:hintDriver(string text, duration)", "Out = P:hintDriver(\"h\", 1)", "Out=0" },
		{ "void print(print_type, string text)", "print(_HUD_PRINTCENTER, \"hi\") print(5, \"no\") print(_HUD_PRINTNOTIFY + 0.5, \"no\")", "Out=0 Bob:msg4(hi)" },
		{ "number entity:printDriver(print_type, string text)", "Out = E:printDriver(_HUD_PRINTTALK, \"x\")", "Out=1 Eve:msg3(x)" },
		{ "number entity:printDriver(print_type, string text)", "Out = E:printDriver(_HUD_PRINTCONSOLE, \"\\\"\")", "Out=0" },
		// PrintTable: sorted keys, "key\t=\tvalue" lines, and the empty line after the last "\n"
		{ "void printTable(array arr)", "printTable(array(1, \"a\", vec(1, 2, 3)))", "Out=0 Bob:chat(1\t=\t1) Bob:chat(2\t=\ta) Bob:chat(3\t=\t1.000000 2.000000 3.000000) Bob:chat()" },
		{ "void printTable(array arr)", "printTable(array())", "Out=0 Bob:chat()" },
		// vectors are colours (bytes), entities entities
		{ "void printColor(...args)", "printColor(vec(255, 0, 0), \"red \", 5, E, vec4(1, 2, 3, 4), vec(256, -1, 2.9))", "Out=0 Bob:color(Bob;c(255 0 0),\"red \",5,e20,c(1 2 3),c(0 255 2))" },
		// other types through their toString
		{ "void printColor(...args)", "printColor(ang(1, 2, 3))", "Out=0 Bob:color(Bob;\"ang(1,2,3)\")" },
		{ "void printColor(array arr)", "printColor(array(vec(0, 255, 0), \"g\", 2, N))", "Out=0 Bob:color(Bob;c(0 255 0),\"g\",2,null)" },
		// tables of up to 4 numbers are colours; angles go through tostring
		{ "void printColor(array arr)", "printColor(array(vec4(1, 2, 3, 4), ang(1, 2, 3)))", "Out=0 Bob:color(Bob;c(1 2 3),\"1.000 2.000 3.000\")" },
		{ "void printColorC(...args)", "printColorC(\"c\")", "Out=0 Bob:colorC(Bob;\"c\")" },
		{ "void printColorC(array arr)", "printColorC(array(\"c\"))", "Out=0 Bob:colorC(Bob;\"c\")" },
		{ "void entity:printColorDriver(...args)", "E:printColorDriver(\"d\", 1)", "Out=0 Eve:color(Bob;\"d\",1)" },
		{ "void entity:printColorDriver(...args)", "P:printColorDriver(\"d\", 1)", "Out=0" },
		{ "void entity:printColorDriver(array arr)", "E:printColorDriver(array(\"d\"))", "Out=0 Eve:color(Bob;\"d\")" },
		{ "void setClipboardText(string text)", "setClipboardText(\"copy\") setClipboardText(\"again\")", "Out=0 Bob:clip(copy)" },
		{ "void printCaption(string text, number duration, number fromPlayer)", "printCaption(\"cc\", 10, 0)", "Out=0 Bob:cap(cc,7,True)" },
		{ "void printCaption(string text, number duration)", "printCaption(\"cc\", 2) printCaption(\"no\", -1)", "Out=0 Bob:cap(cc,2,False)" },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Outputs( string signature, string code, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, new Scene().Run( code ) );
	}

	[Theory]
	[InlineData( "E:printDriver(9, \"x\")", "Invalid print type 9" )]
	[InlineData( "P:printDriver(\"x\")", "Expected Vehicle, got Entity" )]
	[InlineData( "N:hintDriver(\"x\", 1)", "Invalid entity!" )]
	[InlineData( "setClipboardText(\"a\") setClipboardText(\"b\")", "You must wait 1 second(s) before calling setClipboardText again." )]
	public void StrictErrors( string code, string error ) => Assert.Contains( error, new Scene().Run( code, strict: true ) );

	[Fact]
	public void ClipboardNeedsTheClientConvar()
	{
		var scene = new Scene();
		scene.Bob.InfoNums["wire_expression2_clipboard_allow"] = 0;
		Assert.Equal( "Out=0", scene.Run( "setClipboardText(\"a\")" ) );
		Assert.Contains( "\"wire_expression2_clipboard_allow\" to enable it", scene.Run( "setClipboardText(\"a\")", strict: true ) );
		scene.Bob.InfoNums["wire_expression2_clipboard_allow"] = 1;
		Assert.Contains( "exceeding string limit of 512 characters", scene.Run( "setClipboardText(\"a\":repeat(513))", strict: true ) );
	}

	[Fact]
	public void PrintsSpendChargesThatComeBackOverTime()
	{
		var scene = new Scene();
		Assert.Equal( "Out=0", scene.Run( "for (I = 1, 15) { print(I) } Out = playerCanPrint()" ).Split( ' ' )[0] );
		Assert.Equal( 15, scene.Bob.Prints.Count );
		scene.Run( "print(\"dropped\")" );
		Assert.Equal( 15, scene.Bob.Prints.Count );
		// 0.3 s per charge: 21 ticks of 1/66.6666 s is 0.315 s
		for ( int i = 0; i < 21; i++ ) scene.Wire.Tick();
		scene.Run( "print(\"one\") print(\"two\")" );
		Assert.Equal( "one", scene.Bob.Prints[^1] );
		Assert.Equal( 16, scene.Bob.Prints.Count );
	}

	[Fact]
	public void PrintLengthIsLimited()
	{
		var scene = new Scene();
		scene.Bob.InfoNums["wire_expression2_print_max_length"] = 10;
		// each argument gets max_len / nargs = 5 characters, then the line max_len
		scene.Run( "print(\"abcdefgh\", \"xy\")" );
		Assert.Equal( "abcde...\tx...", scene.Bob.Prints[0] );
		scene.Run( "print(\"abcdefghijklmnop\")" );
		Assert.Equal( "abcdefghij...", scene.Bob.Prints[1] );
		// printColor: max_len + a third = 13 bytes; a string is cut at what is left
		scene.Run( "printColor(1, \"abcdefghij\", 2)" );
		Assert.Equal( new object?[] { 1.0, "abcde" }, scene.Bob.ColorPrints[0].Parts );
	}

	[Fact]
	public void PrintColorOfShortNumberTablesIsALuaError()
	{
		var scene = new Scene();
		Assert.Contains( "debug.lua:368: bad argument #1 to 'WriteUInt' (number expected, got nil)", scene.Run( "printColor(array(vec2(1, 2)))" ) );
	}

	[Fact]
	public void WithoutAnOwnerNothingIsPrinted() => Assert.Null( E2Harness.Run( "print(\"x\") hint(\"x\", 1) printTable(array())" ) );
}

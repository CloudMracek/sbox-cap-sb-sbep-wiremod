using Wire.E2;
using Wire.E2.Lib;
using Xunit;
using static Wire.Tests.E2.E2Harness;

namespace Wire.Tests.E2;

/// <summary>
/// core/globalvars.lua; expectations derived by hand. Every Eval runs on a fresh <see cref="WireWorld"/>, so the
/// server-global gvars start empty; the cross-chip facts share one world.
/// </summary>
public class GlobalVarsLibTests
{
	const string G = "G = gTable(\"grp\")\n";

	public static readonly TheoryData<string, string, string, double> Cases = new()
	{
		{ "number operator_is(gtable this)", G, "G ? 1 : 2", 1 },
		{ "gtable gTable( string groupname )", G + "G[\"x\", number] = 5", "gTable(\"grp\")[\"x\", number]", 5 },
		{ "gtable gTable( string groupname )", G + "G[\"x\", number] = 5", "gTable(\"other\")[\"x\", number]", 0 },
		// shared == 0 is the owner's table, anything else the shared one
		{ "gtable gTable( string groupname, number shared )", G + "G[\"x\", number] = 5", "gTable(\"grp\", 0)[\"x\", number]", 5 },
		{ "gtable gTable( string groupname, number shared )", "H = gTable(\"grp\", 1) H[\"x\", number] = 7", "gTable(\"grp\", 0)[\"x\", number] + gTable(\"grp\", -2)[\"x\", number]", 7 },
		{ "gtable gTableSafe( number shared )", "H = gTableSafe(0) H[\"x\", number] = 3", "gTableSafe(0)[\"x\", number] * 10 + gTableSafe(1)[\"x\", number]", 30 },
		{ "gtable gTableSafe( number shared )", "H = gTableSafe(1) H[\"x\", number] = 3", "gTableSafe(1)[\"x\", number] * 10 + gTableSafe(0)[\"x\", number]", 30 },
		{ "void gRemoveAll()", G + "G[\"x\", number] = 1 B = gTable(\"b\") B[\"y\", string] = \"s\" H = gTable(\"grp\", 1) H[\"z\", number] = 1 gRemoveAll()",
			"G:count() + gTable(\"grp\"):count() + gTable(\"b\"):count() + gTable(\"grp\", 1):count() * 10", 10 },
		{ "void gtable:clear()", G + "G[\"x\", number] = 1 G[\"y\", string] = \"a\" G:clear()", "gTable(\"grp\"):count()", 0 },
		// numeric indexes are tostring'ed: 1 and "1" are the same key
		{ "number gtable:count()", G + "G[\"x\", number] = 1 G[\"x\", string] = \"a\" G[1, number] = 2 G[\"1\", number] = 3", "G:count()", 3 },
		{ "table gtable:toTable()", G + "G[\"x\", number] = 4 G[\"y\", vector2] = vec2(1, 2) G[\"z\", string] = \"s\"", "G:toTable():count()", 3 },
		{ "table gtable:toTable()", G + "G[\"y\", vector2] = vec2(1, 2)", "G:toTable()[\"y\", vector2]:y()", 2 },
		{ "table gtable:toTable()", G + "G[\"x\", number] = 4", "G:toTable()[\"x\", number]", 4 },
		{ "void gShare( number share )", "gShare(5)", "gGetShare()", 1 },
		{ "void gShare( number share )", "gShare(-1)", "gGetShare()", 0 },
		{ "void gShare( number share )", "gShare(0.5)", "gGetShare()", 0.5 },
		{ "number gGetShare()", "", "gGetShare()", 0 },
	};

	[Theory]
	[MemberData( nameof( Cases ) )]
	public void Numbers( string signature, string prelude, string expr, double expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Num( expr, prelude ) );
	}

	public static readonly TheoryData<string, string, string, string> StrCases = new()
	{
		{ "void gSetGroup( string groupname )", "gSetGroup(\"foo\")", "gGetGroup()", "foo" },
		{ "string gGetGroup()", "", "gGetGroup()", "default" },
		{ "void gResetGroup()", "gSetGroup(\"foo\") gResetGroup()", "gGetGroup()", "default" },
	};

	[Theory]
	[MemberData( nameof( StrCases ) )]
	public void Strings( string signature, string prelude, string expr, string expected )
	{
		Assert.NotNull( signature );
		Assert.Equal( expected, Str( expr, prelude ) );
	}

	/// <summary>The postinit functions (no e2function header).</summary>
	[Theory]
	// G[key, type]: missing keys give the type's default
	[InlineData( G + "G[\"v\", vector] = vec(1, 2, 3)", "G[\"v\", vector]:z() + G[\"w\", vector]:z()", 3 )]
	[InlineData( G + "G[2, string] = \"ab\"", "G[\"2\", string]:length()", 2 )]
	// remove<Type>(xgt:s): returns the value (or the default) and removes it
	[InlineData( G + "G[\"x\", number] = 5", "G:removeNumber(\"x\") * 10 + G:count()", 50 )]
	[InlineData( G + "G[\"x\", number] = 5", "G:removeString(\"x\"):length() * 10 + G:count()", 1 )]
	// gRemoveAll<Type>s(): by type prefix in every owner group; shared groups are untouched
	[InlineData( G + "G[\"x\", number] = 5 G[\"x\", string] = \"a\" B = gTable(\"b\") B[\"y\", number] = 1 H = gTable(\"grp\", 1) H[\"x\", number] = 1 gRemoveAllNumbers()",
		"G:count() * 100 + gTable(\"b\"):count() * 10 + gTable(\"grp\", 1):count()", 101 )]
	[InlineData( G + "G[\"x\", number] = 5 G[\"x\", string] = \"a\" B = gTable(\"b\") B[\"y\", number] = 1 gRemoveAllNumbers(\"grp\")",
		"G:count() * 10 + gTable(\"b\"):count()", 11 )]
	[InlineData( "gRemoveAllNumbers(\"none\")", "1", 1 )]
	// deprecated get/set/delete, keyed type id .. index in the current group
	[InlineData( "gSetNum(\"a\", 5)", "gGetNum(\"a\") + gTable(\"default\")[\"a\", number] * 10", 55 )]
	[InlineData( "gSetNum(1, 5)", "gGetNum(\"1\") + gGetNum(1) * 10", 55 )]
	[InlineData( "gSetGroup(\"g\") gShare(1) gSetNum(\"a\", 5)", "gTable(\"g\", 1)[\"a\", number] + gTable(\"g\")[\"a\", number] * 10", 5 )]
	[InlineData( "gSetNum(\"a\", 5)", "gDeleteNum(\"a\") * 10 + gGetNum(\"a\") + gDeleteNum(\"a\")", 50 )]
	[InlineData( "gSetNum(1, 5)", "gDeleteNum(1) * 10 + gGetNum(1)", 50 )]
	[InlineData( "gSetVec(\"v\", vec(1, 2, 3)) gSetAng(\"a\", ang(4, 5, 6))", "gGetVec(\"v\"):z() + gGetAng(\"a\"):roll() + gGetVec(\"w\"):x()", 9 )]
	[InlineData( "gSetStr(\"s\", \"abc\") gSetStr(2, \"de\")", "gGetStr(\"s\"):length() + gGetStr(2):length() * 10 + gDeleteStr(2):length() * 100 + gDeleteStr(\"s\"):length() * 1000", 3223 )]
	// gDeleteAll*(): shadowed `v`, strings survive `#v[1]` and nothing is removed
	[InlineData( "gSetStr(\"s\", \"abc\") gSetStr(\"t\", \"\") gDeleteAllStr() gDeleteAllNum()", "gTable(\"default\"):count()", 2 )]
	public void PostInitFunctions( string prelude, string expr, double expected ) => Assert.Equal( expected, Num( expr, prelude ) );

	[Theory]
	[InlineData( "gSetNum(\"a\", 1) gDeleteAllStr()", "globalvars.lua:396: attempt to index local 'v' (a number value)" )]
	[InlineData( "gSetVec(\"a\", vec()) gDeleteAllAng()", "globalvars.lua:396: attempt to get length of a number value" )]
	[InlineData( "gSetGroup(\"none\") gDeleteAllNum()", "globalvars.lua:394: bad argument #1 to 'pairs' (table expected, got nil)" )]
	public void DeleteAllIndexesTheStoredValue( string code, string error ) => Assert.Contains( error, Chip( code ).LastError );

	[Fact]
	public void IterationYieldsPrefixedKeys()
	{
		var code = "@persist S:string N\nG = gTable(\"grp\")\nG[\"a\", number] = 1\nG[\"b\", number] = 2\nforeach(K:string, V:number = G) { S += K N += V }";
		var chip = Ok( code );
		Assert.Equal( "nanb", chip.GetVar( "S" ) );
		Assert.Equal( 3.0, chip.GetVar( "N" ) );
	}

	[Fact]
	public void IterationStopsAtTheFirstKeyOfAnotherType()
	{
		var code = "@persist S:string\nG = gTable(\"grp\")\nG[\"a\", number] = 1\nG[\"b\", string] = \"x\"\nG[\"c\", number] = 2\nforeach(K:string, V:number = G) { S += K }";
		Assert.Equal( "na", Ok( code ).GetVar( "S" ) );
	}

	[Fact]
	public void TablesAreSharedBetweenChipsOfTheSameOwner()
	{
		var world = new WireWorld();
		var alice = new FakePlayer( 1, "alice" ) { Steam = "STEAM_0:0:1" };
		var bob = new FakePlayer( 2, "bob" ) { Steam = "STEAM_0:0:2" };
		E2Chip Make( FakePlayer? owner, string code )
		{
			var chip = new E2Chip( world ) { Owner = owner };
			chip.Setup( code );
			Assert.False( chip.HasError, chip.LastError );
			return chip;
		}
		Make( alice, "A = gTable(\"g\") A[\"x\", number] = 1 B = gTable(\"g\", 1) B[\"x\", number] = 2" );
		const string read = "@persist Own Shared\nOwn = gTable(\"g\")[\"x\", number] Shared = gTable(\"g\", 1)[\"x\", number]";
		var a2 = Make( alice, read );
		Assert.Equal( 1.0, a2.GetVar( "Own" ) );
		Assert.Equal( 2.0, a2.GetVar( "Shared" ) );
		var b = Make( bob, read );
		Assert.Equal( 0.0, b.GetVar( "Own" ) );
		Assert.Equal( 2.0, b.GetVar( "Shared" ) );
		var world2 = Make( null, read );
		Assert.Equal( 0.0, world2.GetVar( "Own" ) );

		// gTableSafe is keyed by the CRC of the code: same code, same table (shared across owners with shared != 0)
		const string safe = "@persist X\nX = gTableSafe(1)[\"n\", number]\nT = gTableSafe(1) T[\"n\", number] = X + 1";
		Make( alice, safe );
		Assert.Equal( 1.0, Make( bob, safe ).GetVar( "X" ) );
		Assert.Equal( 0.0, Make( bob, safe + " " ).GetVar( "X" ) );
	}

	[Fact]
	public void UidIsTheUniqueIdOfTheOwner()
	{
		var ctx = new E2Context( E2Registry.Standard ) { Player = new FakePlayer( 1, "p" ) { Steam = "STEAM_0:1:2345" } };
		Assert.Equal( Hashes.Crc( "gm_STEAM_0:1:2345_gm" ), GlobalVarsLib.Uid( ctx ) );
		Assert.Equal( "World", GlobalVarsLib.Uid( new E2Context( E2Registry.Standard ) ) );
	}

	[Fact]
	public void EmergencyRamClearDropsTheOwnersTable()
	{
		var world = new WireWorld();
		var chip = new E2Chip( world );
		chip.Setup( "@persist G:gtable\nif (first()) { G = gTable(\"g\") G[\"x\", number] = 1 } else { gTable(\"g\") }" );
		Assert.False( chip.HasError, chip.LastError );
		GlobalVarsLib.EmergencyRamClear( world );
		chip.Execute();
		Assert.Contains( "globalvars.lua:45: attempt to index field '?' (a nil value)", chip.LastError );
		// a chip constructed afterwards creates gvars[uid] again
		var fresh = new E2Chip( world );
		fresh.Setup( "@persist X\nX = gTable(\"g\")[\"x\", number] + 1" );
		Assert.Equal( 1.0, fresh.GetVar( "X" ) );
	}
}

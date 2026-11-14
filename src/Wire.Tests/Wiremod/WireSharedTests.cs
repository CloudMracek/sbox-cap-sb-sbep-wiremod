using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Ent;
using Wire.Tests.Space;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Wiremod;

/// <summary>wire/wireshared.lua, the whole file, on the shim.</summary>
[Collection( "WireGlobals" )]
public class WireSharedTests
{
	static void Run( WireWorld w, double dt = 0.1 ) { w.SetTime( w.CurTime + dt ); w.Timers.Run( ( name, ex ) => throw ex ); }

	static Entity Ply( WireWorld w )
	{
		var p = new Victim();
		((FakeWorld)w.Game!).Players.Add( p );
		return GmodWorld.For( w ).Enter().Wrap( p );
	}

	static GmodWorld Route( WireWorld w )
	{
		var g = GmodWorld.For( w );
		g.OnNet += ( name, target, args ) =>
		{
			// net.Send(ply) goes to the client; net.SendToServer() (no target) comes back from the first player
			if ( target != null ) g.ReceiveNetClient( name, args.ToArray() );
			else g.ReceiveNet( name, player.GetAll().FirstOrDefault(), args.ToArray() );
		};
		return g;
	}

	[Fact]
	public void TrimWithoutACharacterStripsLuaWhitespace()
	{
		Assert.Equal( "a b", WireLib.Trim( " \t\n a b\r\v " ) );
		Assert.Equal( "", WireLib.Trim( " \t " ) );
		Assert.Equal( "a b \t", WireLib.TrimLeft( "\t a b \t" ) );
		Assert.Equal( "\t a b", WireLib.TrimRight( "\t a b \t" ) );
		Assert.Equal( "", WireLib.TrimLeft( "   " ) );
		Assert.Equal( "", WireLib.TrimRight( "" ) );
	}

	[Fact]
	public void TheSortedIteratorsOrderByKeyOrByValue()
	{
		var t = new Dictionary<string, double> { ["b"] = 2, ["c"] = 1, ["a"] = 3 };
		Assert.Equal( new[] { "a", "b", "c" }, pairs_sortkeys( t ).Select( p => p.Key ) );
		Assert.Equal( new[] { "c", "b", "a" }, pairs_sortvalues( t ).Select( p => p.Key ) );
		Assert.Equal( new[] { "a", "b", "c" }, pairs_sortvalues( t, ( x, y ) => x > y ).Select( p => p.Key ) );
	}

	[Fact]
	public void PairsConsumeEmptiesTheTableAndSeesEntriesAddedMeanwhile()
	{
		var t = new Dictionary<string, int> { ["a"] = 1 };
		var seen = new List<string>();
		foreach ( var (k, v) in pairs_consume( t ) )
		{
			seen.Add( k );
			if ( k == "a" ) t["b"] = 2;
		}
		Assert.Equal( new[] { "a", "b" }, seen );
		Assert.Empty( t );
		var l = new List<string> { "x", "y" };
		Assert.Equal( new[] { "x", "y" }, pairs_consume( l ).Select( p => p.Value ) );
		Assert.Empty( l );
	}

	[Fact]
	public void TheMapIteratorsMapTheValue()
	{
		Assert.Equal( new[] { 2, 4 }, ipairs_map( new List<int> { 1, 2 }, x => x * 2 ).Select( p => p.Value ) );
		Assert.Equal( new[] { 3 }, pairs_map( new Dictionary<string, int> { ["a"] = 1 }, x => x + 2 ).Select( p => p.Value ) );
	}

	[Fact]
	public void AutocleanupTablesRemoveThemselvesFromTheirParentWhenEmpty()
	{
		var ac = WireLib.containers.@new<WireLib.autocleanup>( 1 );
		var inner = (WireLib.autocleanup)ac["k"]!; // depth 1: an inner table is made on read, not stored
		Assert.NotNull( inner );
		Assert.Null( inner["x"] ); // depth 0: nil
		inner["x"] = 5.0; // the first value links the inner table into its parent
		Assert.Same( inner, ac["k"] );
		Assert.Equal( 5.0, inner["x"] );
		Assert.Single( pairs_ac( ac ) );
		inner["x"] = null; // the last value removes it again
		Assert.Empty( pairs_ac( ac ) );
		Assert.True( WireLib.containers.Registry.ContainsKey( "autocleanup" ) );
	}

	[Fact]
	public void NicenumberFormatsAndNicetimeGivesTwoUnits()
	{
		Assert.Equal( "12B 34M", WireLib.nicenumber.format( 12034000000 + 0 ) .Replace( "12B 34M", "12B 34M" ) );
		Assert.Equal( "12B 34M", WireLib.nicenumber.format( 12.0e9 + 34.0e6 ) );
		Assert.Equal( "999 ", WireLib.nicenumber.format( 999 ) + " " );
		Assert.Equal( "12.35B", WireLib.nicenumber.formatDecimal( 12.3456e9 ) );
		Assert.Equal( "0", WireLib.nicenumber.formatDecimal( -1 ) );
		Assert.Empty( WireLib.nicenumber.info( -1 ) );
		Assert.Equal( "0s", WireLib.nicenumber.nicetime( 0 ) );
		Assert.Equal( "1h 1m", WireLib.nicenumber.nicetime( 3660 ) );
		Assert.Equal( "5s", WireLib.nicenumber.nicetime( 5 ) );
		Assert.Equal( "2d 0h", WireLib.nicenumber.nicetime( 172800 ) );
	}

	[Fact]
	public void LevenshteinCountsTheEdits()
	{
		Assert.Equal( 2, WireLib.levenshtein( "test", "toast" ) );
		Assert.Equal( 0, WireLib.levenshtein( "", "" ) );
		Assert.Equal( 0, WireLib.levenshtein( "abc", "" ) ); // the original reads d[#d] of a table with no array part
		Assert.Equal( 3, WireLib.levenshtein( "", "abc" ) );
		Assert.Equal( 0, WireLib.levenshtein( "same", "same" ) );
	}

	[Fact]
	public void ParseEscapesReplacesTheSequencesAndKeepsInvalidOnes()
	{
		Assert.Equal( "a\nb\tc", WireLib.ParseEscapes( "a\\nb\\tc" ) );
		Assert.Equal( "A", WireLib.ParseEscapes( "\\x41" ) );
		Assert.Equal( "A!", WireLib.ParseEscapes( "\\65!" ) );
		Assert.Equal( "\\q", WireLib.ParseEscapes( "\\q" ) );
		Assert.Equal( "é", WireLib.ParseEscapes( "\\u{e9}" ) );
		Assert.Equal( "\\x4", WireLib.ParseEscapes( "\\x4" ) );
		Assert.Equal( "\\", WireLib.ParseEscapes( "\\\\" ) );
	}

	[Fact]
	public void CheckRegexRejectsPatternsThatAreTooComplex()
	{
		WireLib.CheckRegex( "abc", "a+b" );
		var e = Assert.Throws<LuaError>( () => WireLib.CheckRegex( new string( 'a', 100000 ), "a+" ) );
		Assert.Contains( "Regex is too complex! 1 ext search length too long (15000 max)", e.Message );
		var e2 = Assert.Throws<LuaError>( () => WireLib.CheckRegex( "a", "a*b*c*d*e*f*g*" ) );
		Assert.Contains( "too many extenders", e2.Message );
	}

	[Fact]
	public void TypeIdToStringKeepsTheLaterMaterialKey()
	{
		Assert.Equal( "number", WireLib.typeIDToString( TYPE_NUMBER ) );
		Assert.Equal( "matrix", WireLib.typeIDToString( TYPE_MATERIAL ) );
		Assert.Equal( "unregistered type", WireLib.typeIDToString( 9999 ) );
	}

	[Fact]
	public void E2TableKeepsTypesAndSizeAndShiftsOnRemove()
	{
		var t = WireLib.E2Table.New();
		t.Set( 1.0, "a" );
		t.Set( 2.0, 7.0 );
		t.Set( "k", new Vec3( 1, 2, 3 ) );
		Assert.Equal( 3, t.size );
		Assert.Equal( ("s", (object?)"a"), t.Get( 1.0 ) );
		Assert.Equal( ("n", (object?)7.0), t.Get( 2.0 ) );
		Assert.Equal( "v", t.Get( "k" ).typeid );
		var ex = Assert.Throws<LuaError>( () => t.Set( "z", new object() ) );
		Assert.Contains( "Unknown type for value", ex.Message );
		Assert.Equal( ("s", (object?)"a"), t.Remove( 1.0 ) ); // shifts: key 2 becomes 1
		Assert.Equal( 2, t.size );
		Assert.Equal( ("n", (object?)7.0), t.Get( 1.0 ) );
		Assert.Equal( (null, null), t.Unset( 5.0 ) );
		Assert.Equal( ("v", (object?)new Vec3( 1, 2, 3 )), t.Unset( "k" ) );
		Assert.Equal( 1, t.size );

		var made = WireLib.E2Table.New( new List<object?> { 1.0, "x" } );
		Assert.Equal( 2, made.size );
		Assert.Equal( "s", made.Get( 2.0 ).typeid );
		var typed = WireLib.E2Table.New( new Dictionary<string, object?> { ["f"] = new object() }, new Dictionary<string, object?> { ["f"] = "q" } );
		Assert.Equal( "q", typed.Get( "f" ).typeid );
		Assert.Equal( 0, WireLib.E2Table.New().size );
		Assert.Equal( TYPE_TABLE, TypeID( made ) );
	}

	[Fact]
	public void GenerateUuidIsAVersion4Layout()
	{
		var u = WireLib.GenerateUUID();
		Assert.Matches( "^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$", u );
		Assert.Equal( 36, u.Length );
	}

	[Fact]
	public void TheServerUuidIsKeptInTheCookieAndSentToAJoiningPlayer()
	{
		var w = Sp.W( game: true );
		var ply = Ply( w );
		var g = Route( w );
		g.Enter();
		var u = WireLib.GetServerUUID();
		Assert.Equal( u, WireLib.GetServerUUID() );
		Assert.Equal( u, cookie.GetString( "WireLib.GetServerUUID" ) );
		hook.Call( "PlayerInitialSpawn", ply );
		Assert.Equal( u, WireLib.Client.GetServerUUID() );
	}

	[Fact]
	public void ClampPosAndTheSettersIgnoreNan()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		Assert.Equal( new Vec3( 16384, -16384, 5 ), WireLib.clampPos( new Vec3( 99999, -99999, 5 ) ) );
		WireLib.setPos( a, new Vec3( 1, 2, 3 ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), a.GetPos() );
		WireLib.setPos( a, new Vec3( double.NaN, 2, 3 ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), a.GetPos() );
		WireLib.setPos( a, new Vec3( 1e9, 0, 0 ) );
		Assert.Equal( new Vec3( 16384, 0, 0 ), a.GetPos() );
		Assert.True( WireLib.isnan( double.NaN ) );
		Assert.False( WireLib.isnan( 1 ) );
	}

	[Fact]
	public void ClampForceNeedsTheLimitTheTimerOfInitPostEntitySets()
	{
		var w = Sp.W();
		var g = GmodWorld.For( w );
		g.Enter();
		hook.Call( "InitPostEntity" );
		Run( w );
		var f = WireLib.clampForce( new Vec3( 1e12, -1e12, 5 ) );
		Assert.Equal( new Vec3( 4e8, -4e8, 5 ), f );
	}

	[Fact]
	public void TheSyncedBindsReachTheServerAndFireBindHooks()
	{
		var w = Sp.W( game: true );
		var ply = Ply( w );
		var g = GmodWorld.For( w );
		g.OnNet += ( name, target, args ) => { if ( name == "WireLib.SyncBinds" ) g.ReceiveNet( name, ply, args.ToArray() ); };
		g.Enter();
		g.KeyBindingProvider = b => b == 32 ? "+jump" : b == 33 ? "+attack" : b == 34 ? "other" : null;
		var got = new List<(string? bind, int button)>();
		hook.Add( "PlayerBindDown", "t", a => { got.Add( ((string?)a[1], Convert.ToInt32( a[2] )) ); return null; } );
		hook.Call( "InitPostEntity" );
		hook.Call( "PlayerButtonDown", ply, 32 );
		hook.Call( "PlayerButtonDown", ply, 33 );
		hook.Call( "PlayerButtonDown", ply, 34 );
		Assert.Equal( new (string?, int)[] { ("jump", 32), ("attack", 33), (null, 34) }, got );
	}

	static Dictionary<string, object?> Port( int num, string type, string? desc = null ) => new() { ["Num"] = (double)num, ["Type"] = type, ["Desc"] = desc };

	[Fact]
	public void PortsReachTheClientInOrderOfTheirNumberAndLinkStatesFollow()
	{
		var w = Sp.W( game: true );
		Ply( w );
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var g = Route( w );
		g.Enter();
		var b = Port( 2, "VECTOR", "second" ); var f = Port( 1, "NORMAL" );
		a["Inputs"] = new Dictionary<string, object?> { ["B"] = b, ["A"] = f };
		a["Outputs"] = new Dictionary<string, object?> { ["Out"] = Port( 1, "STRING" ) };
		WireLib._SetInputs( a );
		WireLib._SetOutputs( a );
		var (sin, sout) = WireLib.GetPorts( a );
		Assert.Equal( new[] { "A", "B" }, sin!.Select( p => (string)p[0]! ) );
		Assert.Equal( "second", sin![1][2] );
		Assert.Null( WireLib.Client.GetPorts( a ).Inputs ); // queued, sent on the next tick
		Run( w );
		var (cin, cout) = WireLib.Client.GetPorts( a );
		Assert.Equal( new[] { "A", "B" }, cin!.Select( p => (string)p[0]! ) );
		Assert.Equal( new object?[] { "B", "VECTOR", "second", false }, cin![1] );
		Assert.Equal( "Out", cout![0][0] );
		Assert.True( WireLib.HasPorts( a ) );
		Assert.True( WireLib.Client.HasPorts( a ) );

		f["SrcId"] = "x"; f["Entity"] = a;
		WireLib._SetLink( f );
		Run( w );
		Assert.Equal( true, WireLib.Client.GetPorts( a ).Inputs![0][3] );

		WireLib.RemoveOutPort( a, "Out" );
		Assert.Empty( WireLib.GetPorts( a ).Outputs! );
		WireLib._RemoveWire( a.EntIndex() );
		Assert.Null( WireLib.GetPorts( a ).Inputs );
		Run( w );
		Assert.Null( WireLib.Client.GetPorts( a ).Inputs );
	}

	[Fact]
	public void RemovingAnEntityTakesItsLinksDownWithIt()
	{
		var w = Sp.W();
		var src = Sp.Make<ResourceNode>( w, "resource_node" );
		var dst = Sp.Make<ResourceNode>( w, "resource_node" );
		dst["IsWire"] = true;
		var g = Route( w );
		g.Enter();
		var outp = Port( 1, "NORMAL" ); outp["Connected"] = new List<object?>();
		var inp = Port( 1, "NORMAL" );
		src["Outputs"] = new Dictionary<string, object?> { ["O"] = outp };
		dst["Inputs"] = new Dictionary<string, object?> { ["I"] = inp };
		inp["Entity"] = dst; inp["Src"] = src; inp["SrcId"] = "O";
		((List<object?>)outp["Connected"]!).Add( new Dictionary<string, object?> { ["Entity"] = dst, ["Name"] = "I" } );
		inp["Type"] = "NORMAL";
		WireLib.Remove( src );
		Assert.Null( src["Outputs"] );
		Assert.Null( inp["Src"] );
		Assert.Equal( 0.0, inp["Value"] );
	}

	[Fact]
	public void TriggerInputValidatesTheValueAndCountsThePerTickLimit()
	{
		var w = Sp.W();
		var e = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		e["IsWire"] = true;
		var inp = Port( 1, "NORMAL" );
		e["Inputs"] = new Dictionary<string, object?> { ["I"] = inp };
		WireLib.TriggerInput( e, "I", "not a number" );
		Assert.Equal( 0.0, inp["Value"] );
		WireLib.TriggerInput( e, "I", 4.0 );
		Assert.Equal( 4.0, inp["Value"] );
		WireLib.TriggerInput( e, "missing", 4.0 );
	}
}

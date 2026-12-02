using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Ent;
using Wire.Tests.Space;
using Xunit;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire.Tests.Wiremod;

/// <summary>wire/server/wirelib.lua on the shim, Lua-shaped port tables.</summary>
[Collection( "WireGlobals" )]
public class WireLibTests
{
	static Dictionary<string, object?> P( Entity e, string k, string n ) => (Dictionary<string, object?>)((Dictionary<string, object?>)e[k]!)[n]!;

	[Fact]
	public void ParsePortNameTakesTheDescriptionAndTheTypeFromTheName()
	{
		Assert.Equal( ("A", (string?)"the a", "VECTOR"), WireLib.ParsePortName( "A (the a) [VECTOR]", "NORMAL", null ) );
		Assert.Equal( ("A", (string?)"fb", "NORMAL"), WireLib.ParsePortName( "A", "NORMAL", "fb" ) );
		Assert.Equal( ("A", (string?)"x", "STRING"), WireLib.ParsePortName( "A (x) [STRING]", "NORMAL", null ) );
	}

	[Fact]
	public void AdjustSpecialInputsKeepsSurvivorsClearsTheRestAndRetypesWithALink()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		var ports = WireLib.AdjustSpecialInputs( a, new List<string> { "A", "B (b) [VECTOR]" } );
		Assert.Equal( new[] { "A", "B" }, ports.Keys );
		Assert.Equal( "b", P( a, "Inputs", "B" )["Desc"] );
		Assert.Equal( 2.0, P( a, "Inputs", "B" )["Num"] );
		Assert.True( WireLib.HasPorts( a ) );
		var again = WireLib.AdjustSpecialInputs( a, new List<string> { "B [STRING]", "C" } );
		Assert.Same( ports, again );
		Assert.Equal( new[] { "B", "C" }, again.Keys.OrderBy( k => k ) );
		Assert.Equal( "STRING", P( a, "Inputs", "B" )["Type"] );
		Assert.Equal( 1.0, P( a, "Inputs", "B" )["Num"] );
		Assert.Equal( "", P( a, "Inputs", "B" )["Value"] );
		Assert.False( again.ContainsKey( "A" ) );
		Assert.Null( P( a, "Inputs", "C" ).GetValueOrDefault( "Keep" ) );
	}

	[Fact]
	public void AdjustSpecialOutputsAddsTheEntityModOutputsAndDisconnectsRemovedOnes()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var b = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AdjustSpecialInputs( b, new List<string> { "I" } );
		var outs = WireLib.AdjustSpecialOutputs( a, new List<string> { "O", "P" } );
		var inp = P( b, "Inputs", "I" );
		inp["Src"] = a; inp["SrcId"] = "O";
		((List<object?>)P( a, "Outputs", "O" )["Connected"]!).Add( new Dictionary<string, object?> { ["Entity"] = b, ["Name"] = "I" } );
		a.EntityMods["CreateEntityOutput"] = true; a.EntityMods["CreateWirelinkOutput"] = true;
		var names = new List<string> { "P" };
		// WIRELINK is added to WireLib.DT by the wirelink entity file (not translated yet); the original would error on it too
		WireLib.DT["WIRELINK"] = new WireLib.DataType { Zero = () => null, Validator = v => true };
		try { WireLib.AdjustSpecialOutputs( a, names ); } finally { WireLib.DT.Remove( "WIRELINK" ); }
		Assert.Equal( new[] { "P", "entity", "wirelink" }, names );
		Assert.Equal( new[] { "P", "entity", "wirelink" }, outs.Keys.OrderBy( k => k == "P" ? 0 : k == "entity" ? 1 : 2 ) );
		Assert.Equal( "WIRELINK", P( a, "Outputs", "wirelink" )["Type"] );
		Assert.Null( inp["SrcId"] ); // O was removed: its links went
	}

	[Fact]
	public void RetypeInputsClearsTheLinkAndResetsTheValue()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AdjustSpecialInputs( a, new List<string> { "I" } );
		var inp = P( a, "Inputs", "I" );
		inp["Src"] = a; inp["SrcId"] = "O";
		a["Outputs"] = new Dictionary<string, object?> { ["O"] = new Dictionary<string, object?> { ["Type"] = "NORMAL", ["Connected"] = new List<object?>() } };
		WireLib.RetypeInputs( a, "I", "STRING", "d" );
		Assert.Equal( "STRING", inp["Type"] );
		Assert.Equal( "d", inp["Desc"] );
		Assert.Equal( "", inp["Value"] );
		Assert.Null( inp["SrcId"] );
	}

	[Fact]
	public void RestoredFillsInTheMissingPortFields()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var s = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AdjustSpecialInputs( a, new List<string> { "I" } );
		var inp = P( a, "Inputs", "I" );
		inp["Material"] = null; inp["Src"] = s; inp["Width"] = null;
		WireLib.Restored( a );
		Assert.Equal( "cable/blue_elec", inp["Material"] );
		Assert.Equal( 2.0, inp["Width"] );
		Assert.Equal( "I", inp["Name"] );
		Assert.Same( s, ((Dictionary<string, object?>)((List<object?>)inp["Path"]!)[0]!)["Entity"] );
	}

	static (Entity src, Entity dst) Pair( WireWorld w, string it = "NORMAL", string ot = "NORMAL" )
	{
		var src = Sp.Make<ResourceNode>( w, "resource_node" );
		var dst = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AdjustSpecialOutputs( src, new List<string> { "O [" + ot + "]" } );
		WireLib.AdjustSpecialInputs( dst, new List<string> { "I [" + it + "]" } );
		return (src, dst);
	}

	[Fact]
	public void ALinkIsMadeInStartAndEndAndCarriesTheValue()
	{
		var w = Sp.W();
		var (src, dst) = Pair( w );
		var seen = new List<object?>();
		dst["TriggerInput"] = (Func<object?, object?, object?>)( ( n, v ) => { seen.Add( v ); return null; } );
		dst["OnInputWireLink"] = (Func<object?, object?, object?, object?, object?, object?>)( ( iname, itype, oent, oname, otype ) => { seen.Add( "link:" + itype + ":" + oname + ":" + otype ); return null; } );
		P( src, "Outputs", "O" )["Value"] = 5.0;
		Assert.True( WireLib.Link_Start( "k", dst, new Vec3( 1, 2, 3 ), "I", "cable/rope", new WireColor( 1, 2, 3, 255 ), 9 ) );
		Assert.Equal( 5.0, P( dst, "Inputs", "I" )["Width"] ); // clamped
		WireLib.Link_Node( "k", src, new Vec3( 0, 0, 1 ) );
		WireLib.Link_End( "k", src, new Vec3( 0, 0, 2 ), "O" );
		var inp = P( dst, "Inputs", "I" );
		Assert.Same( src, inp["Src"] );
		Assert.Equal( "O", inp["SrcId"] );
		Assert.Equal( 2, ((List<object?>)inp["Path"]!).Count );
		Assert.Single( (List<object?>)P( src, "Outputs", "O" )["Connected"]! );
		Assert.Equal( 5.0, inp["Value"] );
		Assert.Contains( "link:NORMAL:O:NORMAL", seen.OfType<string>() );
		// a second link from another source takes the old one's Connected entry away
		var src2 = Sp.Make<ResourceNode>( w, "resource_node" );
		WireLib.AdjustSpecialOutputs( src2, new List<string> { "O" } );
		WireLib.Link_Start( "k", dst, new Vec3( 0, 0, 0 ), "I", "m", new WireColor( 1, 1, 1, 255 ), 1 );
		WireLib.Link_End( "k", src2, new Vec3( 0, 0, 0 ), "O" );
		Assert.Empty( (List<object?>)P( src, "Outputs", "O" )["Connected"]! );
		Assert.Same( src2, inp["Src"] );
	}

	[Fact]
	public void ATypeMismatchCancelsTheLinkAndIsNotifiedToThePlayer()
	{
		var w = Sp.W( game: true );
		var (src, dst) = Pair( w, "VECTOR", "STRING" );
		WireLib.DT.TryAdd( "VECTOR", new WireLib.DataType { Zero = () => new Vec3( 0, 0, 0 ), Validator = v => true } );
		WireLib.Link_Start( "k", dst, new Vec3( 0, 0, 0 ), "I", "m", new WireColor( 1, 1, 1, 255 ), 1 );
		WireLib.Link_End( "k", src, new Vec3( 0, 0, 0 ), "O" );
		Assert.Null( P( dst, "Inputs", "I" ).GetValueOrDefault( "Src" ) );
		Assert.False( WireLib.Link_Start( "z", src, new Vec3( 0, 0, 0 ), "nope", "m", new WireColor( 1, 1, 1, 255 ), 1 ) );
		WireLib.Link_Cancel( "never" ); // no such link: nothing
	}

	[Fact]
	public void WireAllLinksEveryInputThatHasAnOutputOfTheSameName()
	{
		var w = Sp.W( game: true );
		var ply = Ply( w );
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var b = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AdjustSpecialInputs( a, new List<string> { "X", "Y" } );
		WireLib.AdjustSpecialOutputs( b, new List<string> { "X" } );
		Assert.Null( WireLib.WireAll( ply, a, b, new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 0 ) ) );
		Assert.Same( b, P( a, "Inputs", "X" )["Src"] );
		Assert.Null( P( a, "Inputs", "Y" ).GetValueOrDefault( "Src" ) );
		Assert.Equal( "arrowire/arrowire2", P( a, "Inputs", "X" )["Material"] );
		Assert.False( WireLib.WireAll( ply, a, null!, new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 0 ) ) ?? true );
	}

	static Entity Ply( WireWorld w )
	{
		var p = new Victim();
		((FakeWorld)w.Game!).Players.Add( p );
		return GmodWorld.For( w ).Enter().Wrap( p );
	}

	[Fact]
	public void UniqueIdIsTheCrcOfTheSteamId()
	{
		var w = Sp.W( game: true );
		var ply = Ply( w );
		var id = ply.UniqueID();
		Assert.Equal( id, ply.UniqueID() );
		Assert.True( uint.TryParse( id, out _ ) );
	}

	[Fact]
	public void BuildAndApplyDupeInfoRoundtripALinkAndFollowTheAliases()
	{
		var w = Sp.W( game: true );
		var ply = Ply( w );
		var (src, dst) = Pair( w );
		hookLoad( w );
		WireLib.Link_Start( "k", dst, new Vec3( 1, 2, 3 ), "I", "cable/rope", new WireColor( 9, 8, 7, 255 ), 2 );
		WireLib.Link_Node( "k", dst, new Vec3( 4, 5, 6 ) );
		WireLib.Link_End( "k", src, new Vec3( 7, 8, 9 ), "O" );
		var info = WireLib.BuildDupeInfo( dst );
		var wire = (Dictionary<string, object?>)((Dictionary<string, object?>)info["Wires"]!)["I"]!;
		Assert.Equal( (double)src.EntIndex(), wire["Src"] );
		Assert.Equal( new Vec3( 7, 8, 9 ), wire["SrcPos"] );
		Assert.Single( (List<object?>)wire["Path"]! );
		Assert.Empty( WireLib.BuildDupeInfo( ply ) );

		// paste onto a fresh pair; the input was renamed, the old name is an alias
		var (src2, dst2) = Pair( w );
		WireLib.AdjustSpecialInputs( dst2, new List<string> { "J" } );
		WireLib.AddInputAlias( dst2, "I", "J" );
		wire["Src"] = (double)src2.EntIndex();
		((Dictionary<string, object?>)((List<object?>)wire["Path"]!)[0]!)["Entity"] = (double)dst2.EntIndex();
		var log = new List<string>(); w.Log = t => log.Add( t );
		WireLib.ApplyDupeInfo( ply, dst2, info, id => id is double d ? new[] { src, dst, src2, dst2 }.FirstOrDefault( e => e.EntIndex() == (int)d ) : null );
		Assert.Empty( log );
		Assert.Same( src2, P( dst2, "Inputs", "J" )["Src"] );
		Assert.Equal( 2, ((List<object?>)P( dst2, "Inputs", "J" )["Path"]!).Count );
	}

	static void hookLoad( WireWorld w ) { }

	[Fact]
	public void TheInputAliasOfAClassIsKeptInItsStoredTable()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AddOutputAlias( "resource_node", "old", "new" );
		Assert.Equal( "new", ((Dictionary<string, object?>)scripted_ents.GetStored( "resource_node" )!.t["OutputAliases"]!)["old"] );
		Assert.Throws<LuaError>( () => WireLib.AddInputAlias( 5, "a", "b" ) );
	}

	[Fact]
	public void CalcElasticConstsFromTheLighterMass()
	{
		var w = Sp.W();
		GmodWorld.For( w ).Enter();
		Assert.Equal( (100.0, 20.0), WireLib.CalcElasticConsts( 5, "x" ) );
		Assert.Equal( (100.0, 20.0), WireLib.CalcElasticConsts( GmodGlobals.Entity( 0 ), 7 ) );
	}

	[Fact]
	public void IsValidMaterialBlanksTheBlacklistedPathsHoweverTheyAreWritten()
	{
		Assert.Equal( "", WireLib.IsValidMaterial( "PP\\Copy.vmt" ) );
		Assert.Equal( "", WireLib.IsValidMaterial( "engine//./writez" ) );
		Assert.Equal( "cable/rope", WireLib.IsValidMaterial( "cable/rope" ) );
		Assert.Equal( 260, WireLib.IsValidMaterial( new string( 'a', 300 ) ).Length );
		Assert.Equal( "a/c", gmstring.GetNormalizedFilepath( "a/b/../c" ) );
		Assert.Equal( "x", gmstring.StripExtension( "x.vmt" ) );
		Assert.Equal( "x.y/z", gmstring.StripExtension( "x.y/z" ) );
	}

	[Fact]
	public void SetColorClampsAndPicksTheRenderMode()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		var c = new WireColor( 300, -5, 10, 100 );
		WireLib.SetColor( a, ref c );
		Assert.Equal( new WireColor( 255, 0, 10, 100 ), c );
		Assert.Equal( new WireColor( 255, 0, 10, 100 ), a.GetColor() );
		Assert.Equal( RENDERMODE_TRANSALPHA, a.GetRenderMode() );
		Assert.True( a.EntityMods.ContainsKey( "colour" ) );
		var d = new WireColor( 1, 2, 3, 255 );
		WireLib.SetColor( a, ref d );
		Assert.Equal( RENDERMODE_NORMAL, a.GetRenderMode() );
	}

	[Fact]
	public void SoundAndFontsAreLimitedPerPlayer()
	{
		var w = Sp.W( game: true );
		var ply = Ply( w );
		GmodWorld.For( w ).Enter();
		Assert.Equal( 255, WireLib.ClampSoundLevel( 0 ) );
		Assert.Equal( 100, WireLib.ClampSoundLevel( 100 ) );
		Assert.Equal( 255, WireLib.ClampSoundLevel( 999 ) );
		Assert.Equal( "a/b.wav", WireLib.SoundExists( "a\\b?.wav", ply ) );
		Assert.Equal( "b.wav", WireLib.SoundExists( "#<b.wav", ply ) is { } r && r == "#<b.wav" ? "b.wav" : null );
		Assert.Null( WireLib.SoundExists( "nothing.wav" ) ); // no player, no soundscript, no file
		CreateConVar( "wire_fonts_unique_max", "2", FCVAR_ARCHIVE );
		Assert.Equal( "f1", WireLib.CheckFont( "f1", ply ) );
		Assert.Equal( "f1", WireLib.CheckFont( "f1", ply ) );
		Assert.Equal( "f2", WireLib.CheckFont( "f2", ply ) );
		Assert.Null( WireLib.CheckFont( "f3", ply ) );
	}

	[Fact]
	public void TheVersionIsUnknownWithoutTheGitFolderAndTheConsoleCommandPrintsIt()
	{
		var w = Sp.W( game: true );
		var ply = Ply( w );
		var g = GmodWorld.For( w );
		g.Enter();
		Assert.Equal( (-1.0, "Unknown"), WireLib.GetVersion() );
		WireLib.LoadWirelib();
		var chat = new List<string>();
		g.OnUmsg += ( name, e, a ) => chat.Add( (string)a[0]! );
		g.ConCommands["wireversion"]( ply, "wireversion", Array.Empty<string>() );
		Assert.Equal( new[] { "Wiremod version: Unknown" }, chat );
	}

	[Fact]
	public void NotifyGroupSendsToTheMembersOfTheGroupOnly()
	{
		var w = Sp.W( game: true );
		var ply = Ply( w );
		var g = GmodWorld.For( w );
		var got = new List<(string, Entity?)>();
		g.OnNet += ( name, target, args ) => got.Add( (name, target) );
		g.Enter();
		g.UserGroupProvider = _ => "admin";
		WireLib.NotifyGroup( "admin", "hi", 1 );
		Assert.Contains( ("wirelib_net_message", (Entity?)ply), got );
		got.Clear();
		g.UserGroupProvider = _ => "user";
		WireLib.NotifyGroup( "admin", "hi", 1 );
		Assert.Empty( got );
	}
	[Fact]
	public void TheOutputIteratorRunsTheQueuedInputsBreadthFirst()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var b = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		WireLib.AdjustSpecialInputs( a, new List<string> { "A" } );
		WireLib.AdjustSpecialInputs( b, new List<string> { "B" } );
		var order = new List<string>();
		a["TriggerInput"] = (Func<object?, object?, object?, object?>)( ( n, v, it ) =>
		{
			order.Add( "a" + v );
			// a queued input of the next frame of the walk, not a nested call
			((WireLib.LuaOutputIterator)it!).Add( b, "B", 2.0 );
			order.Add( "a-done" );
			return null;
		} );
		b["TriggerInput"] = (Func<object?, object?, object?, object?>)( ( n, v, it ) => { order.Add( "b" + v ); return null; } );
		var iter = WireLib.CreateOutputIterator();
		iter.Add( a, "A", 1.0 );
		iter.Process();
		Assert.Equal( new[] { "a1", "a-done", "b2" }, order );
		Assert.Equal( 1, iter.first );
		Assert.Equal( 0, iter.last );
		Assert.Null( iter.Processing );
		Assert.Equal( 2.0, P( b, "Inputs", "B" )["Value"] );
	}

	[Fact]
	public void ThePermissionChecksAskTheHooksWithoutCppi()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		a.SetPos( new Vec3( 1, 2, 3 ) );
		Dictionary<string, object?>? trace = null;
		hook.Add( "CanTool", "t", args => { trace = (Dictionary<string, object?>)args[1]!; return (string)args[2]! == "no" ? false : null; } );
		Assert.True( WireLib.CanTool( null, a, "wire" ) );
		Assert.Same( a, trace!["Entity"] );
		Assert.Equal( new Vec3( 1, 2, 3 ), trace["HitPos"] );
		Assert.Equal( "**studio**", trace["HitTexture"] );
		Assert.False( WireLib.CanTool( null, a, "no" ) );
		hook.Add( "PhysgunPickup", "t", args => false );
		Assert.False( WireLib.CanPhysgun( null, a ) );
		Assert.True( WireLib.CanPickup( null, a ) );
		// CanDamage on an entity that is not a player is CanTool with the empty tool name
		hook.Add( "CanTool", "t", args => (string)args[2]! == "" ? false : null );
		Assert.False( WireLib.CanDamage( null, a ) );
		hook.Add( "CanProperty", "t", args => (string)args[1]! == "remover" ? false : null );
		Assert.False( WireLib.CanProperty( null, a, "remover" ) );
		Assert.True( WireLib.CanProperty( null, a, "skin" ) );
	}

	[Fact]
	public void CanModelNeedsAValidModelAndNumModelSkinsReadsTheModelInfo()
	{
		var w = Sp.W();
		var g = GmodWorld.For( w ).Enter();
		Assert.False( WireLib.CanModel( null, "" ) );
		g.IsValidModelEngine = m => m == "models/a.mdl";
		Assert.True( WireLib.CanModel( null, "models/a.mdl" ) );
		Assert.False( WireLib.CanModel( null, "models/b.mdl" ) );
		Assert.Null( WireLib.NumModelSkins( "models/a.mdl" ) );
		g.ModelSkinCountEngine = m => 3;
		Assert.Equal( 3, WireLib.NumModelSkins( "models/a.mdl" ) );
		g.NumModelSkins = m => 7;
		Assert.Equal( 7, WireLib.NumModelSkins( "models/a.mdl" ) );
	}

	[Fact]
	public void TheDuplicatorPatchRunsAdvDupeFinishPastingWithTheLocalPos()
	{
		var w = Sp.W();
		var g = GmodWorld.For( w ).Enter();
		g.DuplicatorPaste = ( ply, el, cl, rest ) => new object?[] { "ents", "cons" };
		g.WireLibPatchedDuplicator = false;
		WireLib.LoadWirelib();
		List<object?>? got = null;
		hook.Add( "AdvDupe_FinishPasting", "t", args => { got = (List<object?>)args[0]!; return null; } );
		duplicator.SetLocalPos( new Vec3( 4, 5, 6 ) );
		var r = duplicator.Paste( null, "el", "cl" );
		Assert.Equal( new object?[] { "ents", "cons" }, r );
		var data = (Dictionary<string, object?>)got![0]!;
		Assert.Equal( "ents", data["CreatedEntities"] );
		Assert.Equal( "el", data["EntityList"] );
		Assert.Equal( new Vec3( 4, 5, 6 ), data["HitPos"] );
	}
	[Fact]
	public void TriggerOutputSetsThePortAndMirrorsItToTheEngineOnlyWhenItChanges()
	{
		var w = Sp.W();
		var e = Sp.Make<ResourceNode>( w, "resource_node" );
		var g = GmodWorld.For( w );
		g.Enter();
		var ports = new List<bool>();
		var wires = new List<(string, object?)>();
		g.OnWirePorts += ( x, outputs, adjust ) => ports.Add( outputs );
		g.OnSetWire += ( x, n, v ) => wires.Add( (n, v) );
		WireLib.CreateSpecialOutputs( e, new List<string> { "O", "V" }, new List<string?> { null, "VECTOR" } );
		Assert.Equal( new[] { "O", "V [VECTOR]" }, e.WireOutputNames );
		Assert.Equal( new[] { true }, ports );
		WireLib.TriggerOutput( e, "O", 3.0 );
		WireLib.TriggerOutput( e, "O", 3.0 ); // same value: no trigger
		Assert.Equal( 3.0, P( e, "Outputs", "O" )["Value"] );
		Assert.Equal( new[] { ("O", (object?)3.0) }, wires );
	}

	[Fact]
	public void WireRdSetWireTurnsABoolIntoANumberAndGetWireReadsTheInputsUnlessOut()
	{
		var w = Sp.W();
		var e = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		e.CreateWireOutputs( "Out" );
		e.SetWire( "Out", true );
		Assert.Equal( 1.0, e.GetWire( "Out", null, true ) );
		Assert.Equal( 0.0, e.GetWire( "Out" ) ); // no input of that name: `return default or 0`
	}

	[Fact]
	public void ALuaMethodInTheTableGetsSelfBackWhicheverWayItIsCalled()
	{
		var w = Sp.W();
		var (src, dst) = Pair( w );
		var seen = new List<object?>();
		dst["TriggerInput"] = (Func<object?, string, object?, object?>)( ( self, n, v ) => { seen.Add( self ); seen.Add( n ); seen.Add( v ); return null; } );
		Assert.True( dst.Has( "TriggerInput" ) );
		WireLib.TriggerInput( dst, "I", 4.0 );
		dst.Call( "TriggerInput", dst, "I", 5.0 ); // CAF's setValue: self first
		Assert.Equal( new object?[] { dst, "I", 4.0, dst, "I", 5.0 }, seen );
		Assert.True( src.Has( "TriggerInput" ) ); // the class's ENT:TriggerInput, empty here
		WireLib.TriggerInput( src, "O", 1.0 ); // no input named O: returns before the call
	}
}

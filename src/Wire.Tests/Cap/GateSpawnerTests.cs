using System.Linq;
using Wire.Cap.Data;
using Wire.Cap.Stargate;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

/// <summary>lua/stargate/server/ini_parser.lua and spawner.lua, translated, on the GMod shim (FakeWorld's map is gm_construct).</summary>
public class GateSpawnerTests
{
	sealed class Rig
	{
		public WireWorld W = new();
		public FakeWorld Game = new();
		public GmodWorld G;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			GateHost.For( W );
			Wire.Cap.Rings.RingsHost.For( W );
			G = GmodWorld.For( W );
			G.Enter();
			GateSpawnerFiles.Load();
			GetConVar( "stargate_gatespawner_enabled" ).SetString( "1" );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); G.Enter(); }
	}

	static INIParser? Parse( string name, string text )
	{
		gmfile.AddGame( "lua/data/test_ini/" + name, text );
		return INIParser.@new( "lua/data/test_ini/" + name, false, true, false, true );
	}

	[Fact]
	public void TheParserReadsNodesBlocksAndStripsQuotesAndComments()
	{
		var p = Parse( "ok.ini", "﻿[a]\nx=\"1\" ; comment\ny = \"2\"\n[b]\nz=3\n[a]\nx=4\n" )!;
		Assert.Equal( 2, p["a"]!.Count );
		Assert.Equal( "1", p["a"]![0]["x"] );
		Assert.Equal( "\"2\"", p["a"]![0]["y"] ); // StripQuotes runs before Trim: " \"2\"" keeps its quotes
		Assert.Equal( "4", p["a"]![1]["x"] );
		Assert.Equal( "3", p["b"]![0]["z"] );
		Assert.Null( p["c"] );
	}

	[Fact]
	public void ASecondEqualsSignIsAParseErrorThatLeavesNoNodes()
	{
		var p = Parse( "twoeq.ini", "[a]\nx=1=2\n" )!;
		Assert.Empty( p.get() ); // table_count is still 3 after the merge
		Assert.Null( INIParser.@new( "lua/data/test_ini/missing.ini", false, true, false, true ) );
	}

	[Fact]
	public void TheShippedFilesAreTheSourceText()
	{
		GateSpawnerFiles.Load();
		var src = System.IO.File.ReadAllText( System.IO.Path.Combine( Root(), "sources/RafaelDeJongh_cap/lua/data/gatespawner_maps/gm_construct.lua" ) );
		Assert.Equal( src, gmfile.Read( "lua/data/gatespawner_maps/gm_construct.lua", "GAME" ) );
	}

	static string Root()
	{
		var d = new System.IO.DirectoryInfo( System.AppContext.BaseDirectory );
		while ( d != null && !System.IO.Directory.Exists( System.IO.Path.Combine( d.FullName, "sources" ) ) ) d = d.Parent;
		return d!.FullName;
	}

	[Fact]
	public void InitialSpawnPlacesTheGatesOfTheMapWithAddressNameAndAngles()
	{
		var r = new Rig();
		StarGate.GateSpawner.InitialSpawn();
		r.Run( 3 );
		var gates = ents.FindByClass( "stargate_*" ).OfType<StargateBase>().ToList();
		Assert.Equal( 3, gates.Count );
		var dark = gates.Single( g => g.GetGateAddress() == "DARKCH" );
		Assert.Equal( "stargate_sg1", dark.GetClass() );
		Assert.Equal( "Dark Chamber", dark.GetGateName() );
		Assert.False( dark.GetPrivate() );
		Assert.True( gates.Single( g => g.GetGateAddress() == "SKYCRA" ).GetPrivate() );
		Assert.Equal( 0.8, dark.GetAngles().Y, 3 );
		Assert.True( dark.GateSpawnerSpawned );
		Assert.Equal( 3.0, dark["GateSpawnerID"] ); // the ramp spawns first: i = 2, k + 1
		Assert.Equal( 3, ents.FindByClass( "dhd_*" ).Count( d => d.GateSpawnerSpawned ) );
		Assert.True( StarGate.GateSpawner.T.Spawned );
	}

	[Fact]
	public void TheEngineStandsADeviceOnEachSpawnedGateAndTheLuaEntityKeepsItsChildren()
	{
		var r = new Rig();
		var made = new System.Collections.Generic.List<Wire.Entities.CapEntityDevice>();
		r.W.SpawnDevice = ( cls, pos, ang ) =>
		{
			var d = (Wire.Entities.CapEntityDevice)Wire.Entities.EntityRegistry.Create( r.W, cls )!;
			var fe = (FakeEntity)r.Game.EntityOf( d )!;
			fe.Pos = pos; fe.Yaw = ang.Y; r.Game.All.Add( fe );
			made.Add( d );
			return d;
		};
		StarGate.GateSpawner.InitialSpawn();
		r.Run( 3 );
		var gates = ents.FindByClass( "stargate_*" ).OfType<StargateBase>().ToList();
		Assert.Equal( 3, gates.Count );
		Assert.All( gates, g => Assert.NotNull( g.Backing ) );
		Assert.Equal( 6, made.Count( m => m.ClassName.StartsWith( "stargate_" ) || m.ClassName.StartsWith( "dhd_" ) ) ); // three gates and three DHDs (the rings of the map get theirs from RingsHost)
		var dark = gates.Single( g => g.GetGateAddress() == "DARKCH" );
		var host = GateHost.For( r.W );
		Assert.Same( dark, host.EntityOf( host.OwnerOf( dark )! ) );
		Assert.Equal( "DARKCH", host.OwnerOf( dark )!.GateAddr ); // the device publishes what the Lua entity holds
		Assert.True( dark.Chevron.Skip( 1 ).Any( c => c != null ) ); // the chevrons the Lua made are still its children
	}

	[Fact]
	public void AutoRespawnBringsARemovedGateBack()
	{
		var r = new Rig();
		StarGate.GateSpawner.InitialSpawn();
		r.Run( 3 );
		var dark = ents.FindByClass( "stargate_sg1" ).OfType<StargateBase>().Single( g => g.GetGateAddress() == "DARKCH" );
		dark.Remove();
		StarGate.GateSpawner.AutoRespawn();
		r.Run( 1 );
		var again = ents.FindByClass( "stargate_sg1" ).OfType<StargateBase>().Single( g => g.GetGateAddress() == "DARKCH" );
		Assert.NotSame( dark, again );
		Assert.Equal( 3.0, again["GateSpawnerID"] ); // k2: the row of StarGate.GateSpawner.Ents
	}

	[Fact]
	public void CreateFileWritesTheGatesInTheSpawnerFormat()
	{
		var r = new Rig();
		GetConVar( "stargate_group_system" ).SetString( "0" ); // the galaxy system: gatespawner_maps, version 3
		StarGate.GateSpawner.InitialSpawn();
		r.Run( 3 );
		StarGate.GateSpawner.CreateFile( null );
		var f = gmfile.Read( "gm_construct.txt" )!;
		Assert.StartsWith( "[gatespawner]\nversion = 3\n\n\n[stargate]\nclassname=", f );
		Assert.Contains( "\naddress=DARKCH\nname=Dark Chamber\nprivate=false\ngalaxy=false\n", f );
		Assert.Contains( "[dhd]\nclassname=dhd_sg1\nposition=-5064.142600 -1302.962200 -158.768800\nangles=15.000 20.600 -0.000\ndestroyed=false\n", f );
		Assert.Contains( "[ring_base]\nclassname=ring_base_ancient\nposition=908.873000 -916.720000 -143.618300\nangles=0.001 94.437 -0.010\naddress=1\n", f );
	}

	[Fact]
	public void ClassPatternsFollowSourcesMatcher()
	{
		var r = new Rig();
		var a = ents.Create( "stargate_sg1" ); a.Spawn();
		var d = ents.Create( "dhd_sg1" ); d.Spawn();
		Assert.Contains( a, ents.FindByClass( "STARGATE_*" ) );
		Assert.DoesNotContain( d, ents.FindByClass( "stargate_*" ) );
		Assert.Contains( d, ents.FindByClass( "*_iris" ) ); // a leading "*" matches every class
	}

	[Fact]
	public void RenderFxIsStored()
	{
		var r = new Rig();
		var a = ents.Create( "stargate_sg1" );
		a.SetRenderFX( 16 );
		Assert.Equal( 16, a.GetRenderFX() );
	}
}

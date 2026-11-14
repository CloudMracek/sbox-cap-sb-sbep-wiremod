using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Ent;
using Wire.Tests.Space;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Wiremod;

[CollectionDefinition( "WireGlobals", DisableParallelization = true )]
public class WireGlobalsCollection { }

/// <summary>wire/wire_paths.lua, wire/wirenet.lua, wire/client/cl_wirelib.lua and the part of wire/wireshared.lua translated, on the shim.</summary>
[Collection( "WireGlobals" )]
public class WireLibCoreTests
{
	static void Run( WireWorld w, double dt = 0.1 ) { w.SetTime( w.CurTime + dt ); w.Timers.Run( ( name, ex ) => throw ex ); }

	/// <summary>The server sends to the client, the client's SendToServer goes to the server (what the engine layer does with the two directions).</summary>
	static (GmodWorld g, List<string> toServer) Wire( WireWorld w, Entity ply )
	{
		var g = GmodWorld.For( w );
		var toServer = new List<string>();
		g.OnNet += ( name, target, args ) =>
		{
			if ( name == "WireLib.Paths.RequestPaths" || name == "wirelib_net_message" && args.Count > 0 && args[0] is int i0 && fromClient ) { fromClient = false; g.ReceiveNet( name, ply, args.ToArray() ); toServer.Add( name ); }
			else g.ReceiveNetClient( name, args.ToArray() );
		};
		return (g, toServer);
	}
	[ThreadStatic] static bool fromClient;

	static Dictionary<string, object?> Input( Entity ent, string name, Entity node )
		=> new()
		{
			["Entity"] = ent, ["Name"] = name, ["Src"] = node, ["Width"] = 2.0, ["StartPos"] = new Vec3( 1, 2, 3 ),
			["Material"] = "cable/cable2", ["Color"] = new WireColor( 10, 20, 30, 255 ),
			["Path"] = new List<object?> { new Dictionary<string, object?> { ["Entity"] = node, ["Pos"] = new Vec3( 4, 5, 6 ) } },
		};

	[Fact]
	public void ThePathReachesTheClientOneEntryPerTick()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var b = Sp.Make<ResourceNode>( w, "resource_node" );
		var (g, _) = Wire( w, a );
		g.Enter();
		var input = Input( a, "In", b );
		WireLib.Paths.Add( input, a );
		Assert.True( timer.Exists( "WireLib.Paths.ProcessQueue" ) );
		Assert.Null( a["WirePaths"] );
		Run( w ); // ProcessQueue: one path per tick
		var paths = (Dictionary<string, object?>)a["WirePaths"]!;
		var path = (Dictionary<string, object?>)paths["In"]!;
		Assert.Equal( 2.0, path["Width"] );
		Assert.Equal( new Vec3( 1, 2, 3 ), path["StartPos"] );
		Assert.Equal( "cable/cable2", path["Material"] );
		Assert.Equal( new WireColor( 10, 20, 30, 255 ), path["Color"] );
		var nodes = (List<object?>)path["Path"]!;
		Assert.Single( nodes );
		Assert.Same( b, ((Dictionary<string, object?>)nodes[0]!)["Entity"] );
		Run( w ); // the queue is empty: the timer goes
		Assert.False( timer.Exists( "WireLib.Paths.ProcessQueue" ) );
	}

	[Fact]
	public void AWidthOfZeroRemovesThePathOnTheClient()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var b = Sp.Make<ResourceNode>( w, "resource_node" );
		var (g, _) = Wire( w, a );
		g.Enter();
		var input = Input( a, "In", b );
		WireLib.Paths.Add( input, a ); Run( w );
		Assert.Contains( "In", ((Dictionary<string, object?>)a["WirePaths"]!).Keys );
		input["Src"] = null; // the wire is gone
		WireLib.Paths.Add( input, a ); Run( w );
		Assert.DoesNotContain( "In", ((Dictionary<string, object?>)a["WirePaths"]!).Keys );
	}

	[Fact]
	public void WireRenderRequestsThePathsOnceThenDrawsTheBeam()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var b = Sp.Make<ResourceNode>( w, "resource_node" );
		var (g, toServer) = Wire( w, a );
		g.Enter();
		a["Inputs"] = new Dictionary<string, object?> { ["In"] = Input( a, "In", b ) };
		Assert.NotNull( Wire_Render );
		var before = g.RenderCalls.Count;
		fromClient = true;
		Wire_Render!( a ); // no WirePaths yet: RequestPaths goes to the server, nothing is drawn
		Assert.Contains( "WireLib.Paths.RequestPaths", toServer );
		Assert.Equal( before, g.RenderCalls.Count );
		Run( w ); // the server answers with the path
		Wire_Render( a );
		var calls = g.RenderCalls.Skip( before ).Select( c => c.Name ).ToList();
		Assert.Equal( new[] { "StartBeam", "AddBeam", "AddBeam", "AddBeam", "EndBeam" }, calls );
	}

	[Fact]
	public void TheDisableConvarMakesWireRenderDoNothing()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var g = GmodWorld.For( w );
		g.Enter();
		a["WirePaths"] = new Dictionary<string, object?>
		{
			["In"] = new Dictionary<string, object?>
			{
				["Width"] = 2.0, ["StartPos"] = Vec3.Zero, ["Material"] = "cable/cable2", ["Color"] = new WireColor( 1, 2, 3, 255 ),
				["Path"] = new List<object?> { new Dictionary<string, object?> { ["Entity"] = a, ["Pos"] = new Vec3( 1, 0, 0 ) } },
			}
		};
		var before = g.RenderCalls.Count;
		Wire_Render!( a );
		Assert.True( g.RenderCalls.Count > before );
		g.ConVars["cl_wire_disablewirerender"].SetString( "1" );
		before = g.RenderCalls.Count;
		Wire_Render( a );
		Assert.Equal( before, g.RenderCalls.Count );
		g.ConVars["cl_wire_disablewirerender"].SetString( "0" );
		Wire_Render( a );
		Assert.True( g.RenderCalls.Count > before );
	}

	[Fact]
	public void TheRenderBoundsGrowToTheNodesOfTheWires()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var b = Sp.Make<ResourceNode>( w, "resource_node" );
		var g = GmodWorld.For( w );
		g.Enter();
		a.SetPos( Vec3.Zero ); b.SetPos( new Vec3( 1000, 0, 0 ) );
		a["WirePaths"] = new Dictionary<string, object?>
		{
			["In"] = new Dictionary<string, object?> { ["Path"] = new List<object?> { new Dictionary<string, object?> { ["Entity"] = b, ["Pos"] = Vec3.Zero } } }
		};
		Wire_UpdateRenderBounds!( a );
		var (mins, maxs) = a.RenderBounds;
		Assert.True( maxs.X >= 1000 - 0.001 );
		Assert.Equal( a.OBBMins().X, mins.X );
	}

	[Fact]
	public void TheNodeCacheTransformsOnlyWhenTheEntityMoved()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).Enter();
		var n = 0;
		var c = WireLib.GetComputeIfEntityTransformDirty( e => ++n );
		a.SetPos( new Vec3( 1, 2, 3 ) );
		Assert.Equal( 1, c.Call( a ) );
		Assert.Equal( 1, c.Call( a ) );
		a.SetPos( new Vec3( 4, 2, 3 ) );
		Assert.Equal( 2, c.Call( a ) );
		c.Remove( a );
		Assert.Equal( 3, c.Call( a ) );
	}

	[Fact]
	public void PlayerTablesLoseThePlayerThatLeaves()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var g = GmodWorld.For( w );
		g.Enter();
		var tbl = WireLib.RegisterPlayerTable<Dictionary<Entity, int>>();
		tbl[a] = 5;
		hook.Call( "PlayerDisconnected", a );
		Assert.Empty( tbl );
	}

	[Fact]
	public void NotifyBuilderPutsTheTitleBeforeTheMessage()
	{
		Assert.Equal( new object[] { "" , new WireColor( 255, 255, 255, 255 ), "m" }, WireLib.NotifyBuilder( "m", 0 ) );
		var e = WireLib.NotifyBuilder( "boom", 3 );
		Assert.Equal( "[Wiremod ", e[1] );
		Assert.Equal( "ERROR", e[3] );
		Assert.Equal( new WireColor( 255, 32, 0, 255 ), e[^2] );
		Assert.Equal( "boom", e[^1] );
		Assert.Equal( new WireColor( 1, 2, 3, 255 ), WireLib.NotifyBuilder( "x", 1, new WireColor( 1, 2, 3, 255 ) )[^2] );
	}

	[Fact]
	public void NotifyChatPrintsInfoAndConsolePrintsErrors()
	{
		var w = Sp.W();
		var g = GmodWorld.For( w );
		g.Enter();
		w.SetTime( w.CurTime + 10 ); // notify_antispam starts at 0: the map has been running
		g.ColoredMessages.Clear();
		notification.Legacy.Clear();
		WireLib.ClientNotify!( null, "hello", null, null, null ); // severity 1: chat
		Assert.Equal( "hello", g.ColoredMessages.Last().Last() );
		WireLib.ClientNotify!( null, "bad", 3, null, null ); // severity 3: console and a notice
		Assert.Contains( notification.Legacy, n => n.Text == "Wiremod error! Check your console for details" );
	}

	[Fact]
	public void TheTrivialNetNamesReachTheClientAndMessagesGoBothWays()
	{
		var w = Sp.W();
		var a = Sp.Make<ResourceNode>( w, "resource_node" );
		var (g, toServer) = Wire( w, a );
		g.Enter();
		string? onServer = null, onClient = null;
		WireLib.NetClient.Trivial.Receive( "Hello", len => onClient = net.ReadString() );
		WireLib.Net.Trivial.Receive( "Hello", ( len, ply ) => onServer = net.ReadString() );
		Run( w ); // the flush timer sends the new name to the client
		Assert.Equal( 1, WireLib.NetClient.Receivers["hello"] );
		// server to client
		WireLib.Net.Trivial.Start( "hello" ); net.WriteString( "to client" ); net.Broadcast();
		Assert.Equal( "to client", onClient );
		// client to server
		WireLib.NetClient.Trivial.Start( "hello" ); net.WriteString( "to server" );
		fromClient = true; net.SendToServer();
		Assert.Equal( "to server", onServer );
	}

	[Fact]
	public void TheClientCannotSendAnUnregisteredName()
	{
		var w = Sp.W();
		GmodWorld.For( w ).Enter();
		Assert.Throws<LuaError>( () => WireLib.NetClient.Trivial.Start( "nope" ) );
	}
}

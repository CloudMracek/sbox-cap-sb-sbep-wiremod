using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Space;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>The Resource Distribution link stools (rd3_dev_link*, rd3_resdebug), startup_tool and grav_plate.</summary>
public class SpaceLinkToolTests
{
	static FakeToolEnv Mk( string name ) => new( ToolRegistry.Create( name )! );
	static readonly Vec3 Up = new( 0, 0, 1 );
	static int idx = 500;

	static FakeEntity Prop( FakeToolEnv env, WireDevice? dev, Vec3 pos )
	{
		var p = new FakePhysics();
		var e = new FakeEntity( idx++, dev?.ClassName ?? "prop_physics" ) { Phys = p, PhysObjects = new List<FakePhysics?> { p }, Pos = pos, Owner = env.Player };
		if ( dev != null ) env.Devices[e] = dev;
		return e;
	}

	static TraceResult Click( FakeEntity e ) => FakeToolEnv.Hit( e, e.Pos, Up );

	static (FakeEntity Ent, ResourceNode Node) Node( FakeToolEnv env, Vec3 pos, double range = 512 )
	{
		var n = new ResourceNode( env.World ) { Range = range };
		return (Prop( env, n, pos ), n);
	}

	static (FakeEntity Ent, Rd3Entity Dev) Dev( FakeToolEnv env, Vec3 pos )
	{
		var d = new Rd3Entity( env.World );
		d.AddResource( "energy", 100 );
		return (Prop( env, d, pos ), d);
	}

	[Fact]
	public void ToolNamesAreRegistered()
	{
		foreach ( var n in new[] { "rd3_dev_link", "rd3_dev_link2", "rd3_dev_link3", "rd3_dev_link_adv", "rd3_dev_link_valve", "rd3_dev_link_en_valve", "rd3_resdebug", "startup_tool", "grav_plate" } )
			Assert.NotNull( ToolRegistry.Create( n ) );
	}

	[Fact]
	public void LinkLinksADeviceToANodeInRange()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 100, 0, 0 ) );
		Assert.True( env.Tool.LeftClick( Click( de ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.LeftClick( Click( ne ) ) );
		Assert.Equal( n.NetId, d.Network );
		Assert.Equal( 0, env.Tool.Stage );
	}

	[Fact]
	public void LinkWorksWithTheNodeFirstToo()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 100, 0, 0 ) );
		env.Tool.LeftClick( Click( ne ) );
		env.Tool.LeftClick( Click( de ) );
		Assert.Equal( n.NetId, d.Network );
	}

	[Fact]
	public void LinkRefusesADeviceOutOfRange()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, _) = Node( env, new Vec3( 0, 0, 0 ), 128 );
		var (de, d) = Dev( env, new Vec3( 1000, 0, 0 ) );
		env.Tool.LeftClick( Click( de ) );
		Assert.False( env.Tool.LeftClick( Click( ne ) ) );
		Assert.Equal( 0, d.Network );
		Assert.Contains( "The Entity and the Node are too far apart!", env.Notes );
		Assert.Equal( 0, env.Tool.Stage );
	}

	[Fact]
	public void LinkJoinsTwoNodesWithinEitherRange()
	{
		var env = Mk( "rd3_dev_link" );
		var (a, na) = Node( env, new Vec3( 0, 0, 0 ), 128 );
		var (b, nb) = Node( env, new Vec3( 400, 0, 0 ), 512 );
		env.Tool.LeftClick( Click( a ) );
		Assert.True( env.Tool.LeftClick( Click( b ) ) );
		Assert.Contains( nb.NetId, RD.Of( env.World ).getConnectedNets( na.NetId ) );
	}

	[Fact]
	public void LinkRefusesTwoFarNodes()
	{
		var env = Mk( "rd3_dev_link" );
		var (a, _) = Node( env, new Vec3( 0, 0, 0 ), 128 );
		var (b, _) = Node( env, new Vec3( 5000, 0, 0 ), 128 );
		env.Tool.LeftClick( Click( a ) );
		Assert.False( env.Tool.LeftClick( Click( b ) ) );
		Assert.Contains( "These 2 Nodes are too far apart!", env.Notes );
	}

	[Fact]
	public void LinkAttachesAPumpToANode()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var pump = new RdPump( env.World );
		var pe = Prop( env, pump, new Vec3( 50, 0, 0 ) );
		env.Tool.LeftClick( Click( pe ) );
		env.Tool.LeftClick( Click( ne ) );
		Assert.Equal( n.NetId, pump.NetId );
		Assert.Same( n, pump.Node );
	}

	[Fact]
	public void LinkRejectsPlainProps()
	{
		var env = Mk( "rd3_dev_link" );
		var a = Prop( env, null, new Vec3( 0, 0, 0 ) );
		var b = Prop( env, null, new Vec3( 10, 0, 0 ) );
		env.Tool.LeftClick( Click( a ) );
		Assert.False( env.Tool.LeftClick( Click( b ) ) );
		Assert.Contains( "Invalid Combination!", env.Notes );
	}

	[Fact]
	public void LinkIgnoresPlayersAndChecksPhysics()
	{
		var env = Mk( "rd3_dev_link" );
		Assert.False( env.Tool.LeftClick( Click( env.Player ) ) );
		var noPhys = new FakeEntity( 900, "prop_physics" );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( noPhys, default, Up ) ) );
	}

	[Fact]
	public void LinkClickUnlinksTheFirstDeviceFromItsNetwork()
	{
		var env = Mk( "rd3_dev_link" );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		d.LinkTo( n.NetId );
		env.Tool.LeftClick( Click( de ) );
		Assert.Equal( 0, d.Network );
	}

	[Fact]
	public void RightClickUnlinksADeviceFromItsNode()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		d.LinkTo( n.NetId );
		env.Tool.RightClick( Click( de ) );
		Assert.True( env.Tool.RightClick( Click( ne ) ) );
		Assert.Equal( 0, d.Network );
	}

	[Fact]
	public void RightClickOnOtherNodeLeavesTheLinkAlone()
	{
		var env = Mk( "rd3_dev_link" );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (oe, _) = Node( env, new Vec3( 900, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		d.LinkTo( n.NetId );
		env.Tool.RightClick( Click( de ) );
		env.Tool.RightClick( Click( oe ) );
		Assert.Equal( n.NetId, d.Network );
		Assert.Contains( "Invalid Combination!", env.Notes );
	}

	[Fact]
	public void RightClickTwiceOnTheSameDeviceUnlinksItFromEverything()
	{
		var env = Mk( "rd3_dev_link" );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		d.LinkTo( n.NetId );
		env.Tool.RightClick( Click( de ) );
		env.Tool.RightClick( Click( de ) );
		Assert.Equal( 0, d.Network );
	}

	[Fact]
	public void RightClickOnTwoNodesUnlinksThem()
	{
		var env = Mk( "rd3_dev_link" );
		var (a, na) = Node( env, new Vec3( 0, 0, 0 ) );
		var (b, nb) = Node( env, new Vec3( 100, 0, 0 ) );
		var rd = RD.Of( env.World );
		rd.linkNodes( na.NetId, nb.NetId );
		env.Tool.RightClick( Click( a ) );
		env.Tool.RightClick( Click( b ) );
		Assert.DoesNotContain( nb.NetId, rd.getConnectedNets( na.NetId ).Where( x => x != na.NetId ) );
	}

	[Fact]
	public void RightClickOnANodeTwiceDropsAllItsConnections()
	{
		var env = Mk( "rd3_dev_link" );
		var (a, na) = Node( env, new Vec3( 0, 0, 0 ) );
		var (_, nb) = Node( env, new Vec3( 100, 0, 0 ) );
		var rd = RD.Of( env.World );
		rd.linkNodes( na.NetId, nb.NetId );
		env.Tool.RightClick( Click( a ) );
		env.Tool.RightClick( Click( a ) );
		Assert.Empty( rd.GetNetTable( na.NetId ).cons );
	}

	[Fact]
	public void RightClickDisconnectsAPumpFromItsNode()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var pump = new RdPump( env.World ) { Node = n };
		pump.SetNetwork( n.NetId );
		var pe = Prop( env, pump, new Vec3( 10, 0, 0 ) );
		env.Tool.RightClick( Click( pe ) );
		env.Tool.RightClick( Click( ne ) );
		Assert.Null( pump.Node );
		Assert.Equal( 0, pump.NetId );
	}

	[Fact]
	public void RightClickUnlinksNodeValveAndEntityValve()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var nv = new RdNodeValve( env.World );
		nv.SetNode1( n );
		var ve = Prop( env, nv, new Vec3( 10, 0, 0 ) );
		env.Tool.RightClick( Click( ve ) );
		env.Tool.RightClick( Click( ne ) );
		Assert.Null( nv.Node1 );

		var (oe, _) = Node( env, new Vec3( 500, 0, 0 ) );
		env.Tool.RightClick( Click( ve ) );
		env.Tool.RightClick( Click( oe ) );
		Assert.Contains( "This Resource Node Valve and Resource Node weren't connected!", env.Notes );

		var ev = new RdEntValve( env.World );
		ev.SetNode( n );
		var ee = Prop( env, ev, new Vec3( 20, 0, 0 ) );
		env.Tool.RightClick( Click( ee ) );
		env.Tool.RightClick( Click( oe ) );
		Assert.Contains( "This Entity Valve and Resource Node weren't connected!", env.Notes );
		env.Tool.RightClick( Click( ee ) );
		env.Tool.RightClick( Click( ne ) );
		Assert.Null( ev.Node );
	}

	[Fact]
	public void RightClickUnlinksAnEntityValveFromItsEntity()
	{
		var env = Mk( "rd3_dev_link" );
		var (de, d) = Dev( env, new Vec3( 0, 0, 0 ) );
		var ev = new RdEntValve( env.World );
		ev.SetRDEntity( d );
		var ee = Prop( env, ev, new Vec3( 10, 0, 0 ) );
		var (oe, _) = Dev( env, new Vec3( 99, 0, 0 ) );
		env.Tool.RightClick( Click( ee ) );
		env.Tool.RightClick( Click( oe ) );
		Assert.Contains( "This Entity Valve and Entity weren't connected!", env.Notes );
		env.Tool.RightClick( Click( ee ) );
		env.Tool.RightClick( Click( de ) );
		Assert.Null( ev.Ent );
	}

	[Fact]
	public void ReloadUnlinksEverything()
	{
		var env = Mk( "rd3_dev_link" );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		d.LinkTo( n.NetId );
		Assert.True( env.Tool.Reload( Click( de ) ) );
		Assert.Equal( 0, d.Network );

		var (ne, na) = Node( env, new Vec3( 0, 0, 0 ) );
		var (_, nb) = Node( env, new Vec3( 50, 0, 0 ) );
		RD.Of( env.World ).linkNodes( na.NetId, nb.NetId );
		env.Tool.Reload( Click( ne ) );
		Assert.Empty( RD.Of( env.World ).GetNetTable( na.NetId ).cons );

		var nv = new RdNodeValve( env.World );
		nv.SetNode1( n ); nv.SetNode2( nb );
		env.Tool.Reload( Click( Prop( env, nv, default ) ) );
		Assert.Null( nv.Node1 );
		Assert.Null( nv.Node2 );
		Assert.False( env.Tool.Reload( Click( env.Player ) ) );
	}

	[Fact]
	public void AdvRightClickAddsWaypointsAndLinksTheEnds()
	{
		var env = Mk( "rd3_dev_link_adv" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 100, 0, 0 ) );
		var way = Prop( env, null, new Vec3( 50, 0, 0 ) );
		env.Tool.LeftClick( Click( de ) );
		Assert.True( env.Tool.RightClick( Click( way ) ) );
		Assert.Equal( 2, ((RdLinkTool)env.Tool).NumObjects );
		Assert.True( env.Tool.LeftClick( Click( ne ) ) );
		Assert.Equal( n.NetId, d.Network );
		Assert.Equal( 0, ((RdLinkTool)env.Tool).NumObjects );
	}

	[Fact]
	public void AdvRightClickRefusesWorldAndPlayers()
	{
		var env = Mk( "rd3_dev_link_adv" );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( new FakeEntity( 0, "worldspawn" ) { World = true }, default, Up ) ) );
		Assert.False( env.Tool.RightClick( Click( env.Player ) ) );
	}

	[Fact]
	public void AdvFailsLikeLinkWhenOutOfRange()
	{
		var env = Mk( "rd3_dev_link_adv" );
		var (ne, _) = Node( env, new Vec3( 0, 0, 0 ), 100 );
		var (de, d) = Dev( env, new Vec3( 900, 0, 0 ) );
		env.Tool.LeftClick( Click( de ) );
		Assert.False( env.Tool.LeftClick( Click( ne ) ) );
		Assert.Equal( 0, d.Network );
	}

	[Fact]
	public void ValveToolLinksNodeOneWithLeftAndNodeTwoWithRight()
	{
		var env = Mk( "rd3_dev_link_valve" );
		var (n1e, n1) = Node( env, new Vec3( 0, 0, 0 ) );
		var (n2e, n2) = Node( env, new Vec3( 300, 0, 0 ) );
		var valve = new RdNodeValve( env.World );
		var ve = Prop( env, valve, new Vec3( 100, 0, 0 ) );
		env.Tool.LeftClick( Click( n1e ) );
		Assert.True( env.Tool.LeftClick( Click( ve ) ) );
		Assert.Same( n1, valve.Node1 );
		env.Tool.RightClick( Click( ve ) );
		Assert.True( env.Tool.RightClick( Click( n2e ) ) );
		Assert.Same( n2, valve.Node2 );
	}

	[Fact]
	public void ValveToolNotesWhenTooFarAndRejectsOtherCombinations()
	{
		var env = Mk( "rd3_dev_link_valve" );
		var (ne, _) = Node( env, new Vec3( 0, 0, 0 ), 100 );
		var valve = new RdNodeValve( env.World );
		var ve = Prop( env, valve, new Vec3( 900, 0, 0 ) );
		env.Tool.LeftClick( Click( ve ) );
		env.Tool.LeftClick( Click( ne ) );
		Assert.Null( valve.Node1 );
		Assert.Contains( "The Resource Node and Valve are too far apart!", env.Notes );

		var (de, _) = Dev( env, new Vec3( 0, 0, 0 ) );
		env.Tool.LeftClick( Click( de ) );
		Assert.False( env.Tool.LeftClick( Click( ne ) ) );
		Assert.Contains( "Invalid Combination!", env.Notes );

		var ev = Prop( env, new RdEntValve( env.World ), new Vec3( 5, 0, 0 ) );
		env.Tool.LeftClick( Click( ev ) );
		Assert.False( env.Tool.LeftClick( Click( ne ) ) );
	}

	[Fact]
	public void ValveToolUnlinksTheFirstClickedDevice()
	{
		var env = Mk( "rd3_dev_link_valve" );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		d.LinkTo( n.NetId );
		env.Tool.LeftClick( Click( de ) );
		Assert.Equal( 0, d.Network );
	}

	[Fact]
	public void EntityValveToolLinksANodeAndAnEntity()
	{
		var env = Mk( "rd3_dev_link_en_valve" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var valve = new RdEntValve( env.World ) { Range = 200 };
		var ve = Prop( env, valve, new Vec3( 100, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 150, 0, 0 ) );

		env.Tool.LeftClick( Click( ne ) );
		Assert.True( env.Tool.LeftClick( Click( ve ) ) );
		Assert.Same( n, valve.Node );

		env.Tool.LeftClick( Click( ve ) );
		Assert.True( env.Tool.LeftClick( Click( de ) ) );
		Assert.Same( d, valve.Ent );

		env.Tool.LeftClick( Click( de ) );
		env.Tool.LeftClick( Click( ve ) );
		Assert.Same( d, valve.Ent );
	}

	[Fact]
	public void EntityValveToolNotesTooFarAndInvalid()
	{
		var env = Mk( "rd3_dev_link_en_valve" );
		var valve = new RdEntValve( env.World ) { Range = 10 };
		var ve = Prop( env, valve, new Vec3( 0, 0, 0 ) );
		var (de, _) = Dev( env, new Vec3( 500, 0, 0 ) );
		env.Tool.LeftClick( Click( ve ) );
		Assert.True( env.Tool.LeftClick( Click( de ) ) );
		Assert.Null( valve.Ent );
		Assert.Contains( "The Entity and Valve are too far apart!", env.Notes );

		var (ne, _) = Node( env, new Vec3( 600, 0, 0 ), 5 );
		env.Tool.LeftClick( Click( ne ) );
		env.Tool.LeftClick( Click( ve ) );
		Assert.Contains( "The Resource Node and Valve are too far apart!", env.Notes );

		var a = Prop( env, null, new Vec3( 1, 0, 0 ) );
		env.Tool.LeftClick( Click( a ) );
		Assert.False( env.Tool.LeftClick( Click( ve ) ) );
		Assert.Contains( "Invalid Combination!", env.Notes );
	}

	[Fact]
	public void EntityValveToolRightClickUnlinks()
	{
		var env = Mk( "rd3_dev_link_en_valve" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var valve = new RdEntValve( env.World );
		valve.SetNode( n );
		var ve = Prop( env, valve, new Vec3( 10, 0, 0 ) );
		env.Tool.RightClick( Click( ve ) );
		env.Tool.RightClick( Click( ne ) );
		Assert.Null( valve.Node );
	}

	[Fact]
	public void Link2MarksDevicesBlueAndLinksThemToTheClickedNode()
	{
		var env = Mk( "rd3_dev_link2" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (a, da) = Dev( env, new Vec3( 50, 0, 0 ) );
		var (b, db) = Dev( env, new Vec3( 60, 0, 0 ) );
		var plain = Prop( env, null, new Vec3( 70, 0, 0 ) );
		Assert.True( env.Tool.LeftClick( Click( a ) ) );
		env.Tool.LeftClick( Click( b ) );
		env.Tool.LeftClick( Click( plain ) );
		Assert.Equal( new WireColor( 0, 0, 255, 200 ), a.Color );
		Assert.Equal( 2, ((RdLinkTool)env.Tool).NumObjects );
		Assert.True( env.Tool.RightClick( Click( ne ) ) );
		Assert.Equal( n.NetId, da.Network );
		Assert.Equal( n.NetId, db.Network );
		Assert.Equal( new WireColor( 255, 255, 255, 255 ), a.Color );
		Assert.Equal( 0, ((RdLinkTool)env.Tool).NumObjects );
	}

	[Fact]
	public void Link2NotesWithoutANodeAndFarDevices()
	{
		var env = Mk( "rd3_dev_link2" );
		var (de, d) = Dev( env, new Vec3( 5000, 0, 0 ) );
		var (ne, _) = Node( env, new Vec3( 0, 0, 0 ), 100 );
		env.Tool.RightClick( Click( de ) );
		Assert.Contains( "You didn't click on a Resource node to link to!", env.Notes );
		env.Tool.LeftClick( Click( de ) );
		env.Tool.RightClick( Click( ne ) );
		Assert.Equal( 0, d.Network );
		Assert.Contains( "The Entity and the Node are too far apart!", env.Notes );
	}

	[Fact]
	public void Link2LinksNodesAndPumpsAndReloadClears()
	{
		var env = Mk( "rd3_dev_link2" );
		var (te, t) = Node( env, new Vec3( 0, 0, 0 ) );
		var (ae, a) = Node( env, new Vec3( 100, 0, 0 ) );
		var pump = new RdPump( env.World );
		var pe = Prop( env, pump, new Vec3( 10, 0, 0 ) );
		env.Tool.LeftClick( Click( ae ) );
		env.Tool.LeftClick( Click( pe ) );
		env.Tool.RightClick( Click( te ) );
		Assert.Same( t, pump.Node );
		Assert.Contains( t.NetId, RD.Of( env.World ).getConnectedNets( a.NetId ) );

		var (de, _) = Dev( env, new Vec3( 1, 0, 0 ) );
		env.Tool.LeftClick( Click( de ) );
		Assert.True( env.Tool.Reload( Click( de ) ) );
		Assert.Equal( 0, ((RdLinkTool)env.Tool).NumObjects );
		Assert.Equal( new WireColor( 255, 255, 255, 255 ), de.Color );
	}

	[Fact]
	public void Link3AutoLinksOnlyUnlinkedDevicesOfTheSameOwner()
	{
		var env = Mk( "rd3_dev_link3" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ), 300 );
		var (mine, dm) = Dev( env, new Vec3( 10, 0, 0 ) );
		var (taken, dt) = Dev( env, new Vec3( 20, 0, 0 ) );
		var (theirs, dth) = Dev( env, new Vec3( 30, 0, 0 ) );
		theirs.Owner = new FakePlayer( 77, "Other" );
		var (_, other) = Node( env, new Vec3( 900, 0, 0 ) );
		dt.LinkTo( other.NetId );
		env.Game.Found = new List<IGameEntity> { mine, taken, theirs };
		Assert.True( env.Tool.LeftClick( Click( ne ) ) );
		Assert.Equal( 600, env.Game.LastFind!.Value.R );
		Assert.Equal( n.NetId, dm.Network );
		Assert.Equal( other.NetId, dt.Network );
		Assert.Equal( 0, dth.Network );
	}

	[Fact]
	public void Link3NeedsANodeAndUnlinksLikeLink()
	{
		var env = Mk( "rd3_dev_link3" );
		var (de, d) = Dev( env, new Vec3( 0, 0, 0 ) );
		Assert.True( env.Tool.LeftClick( Click( de ) ) );
		Assert.Contains( "You need to select a Resource Node to auto-link!", env.Notes );
		Assert.False( env.Tool.LeftClick( Click( env.Player ) ) );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		d.LinkTo( n.NetId );
		env.Tool.RightClick( Click( de ) );
		env.Tool.RightClick( Click( de ) );
		Assert.Equal( 0, d.Network );
	}

	[Fact]
	public void ResDebugPrintsTheResourceTable()
	{
		var env = Mk( "rd3_resdebug" );
		var (de, d) = Dev( env, new Vec3( 0, 0, 0 ) );
		var log = new List<string>();
		env.World.Log = log.Add;
		Assert.True( env.Tool.LeftClick( Click( de ) ) );
		Assert.Contains( "energy", string.Join( "\n", log ) ); // RD.PrintDebug(ent): PrintTable of the entity table on the server console
		log.Clear();
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		Assert.True( env.Tool.LeftClick( Click( ne ) ) );
		Assert.NotEmpty( log ); // PrintTable(nettable)
		Assert.Empty( env.Player.Messages ); // the original prints to the console only
		Assert.True( env.Tool.RightClick( Click( de ) ) );
		Assert.True( env.Tool.Reload( Click( de ) ) );
		var dead = new FakeEntity( 999, "x" ) { IsValid = false };
		Assert.False( env.Tool.LeftClick( Click( dead ) ) );
		Assert.False( env.Tool.RightClick( Click( dead ) ) );
		Assert.False( env.Tool.Reload( Click( dead ) ) );
	}

	[Fact]
	public void StartupToolOnlyValidatesTheEntity()
	{
		var env = Mk( "startup_tool" );
		var e = Prop( env, null, default );
		Assert.True( env.Tool.LeftClick( Click( e ) ) );
		Assert.True( env.Tool.RightClick( Click( e ) ) );
		Assert.True( env.Tool.Reload( Click( e ) ) );
		var dead = new FakeEntity( 998, "x" ) { IsValid = false };
		Assert.False( env.Tool.LeftClick( Click( dead ) ) );
		Assert.False( env.Tool.RightClick( Click( dead ) ) );
		Assert.False( env.Tool.Reload( Click( dead ) ) );
	}

	[Fact]
	public void GravPlateMarksTheSurface()
	{
		var env = Mk( "grav_plate" );
		var e = Prop( env, null, default );
		var sb = SbSystem.Of( env.World );
		Assert.True( env.Tool.LeftClick( Click( e ) ) );
		Assert.True( sb.IsGravPlated( e ) );
		Assert.Contains( "Surface has received Gravity Plating.", env.Notes );
		Assert.Equal( "gravplating", env.Modifiers.Last().Name );
		Assert.Equal( 1.0, env.Modifiers.Last().Data["GravPlating"] );
	}

	[Fact]
	public void GravPlateRightClickKeepsTheUpstreamTruthyZero()
	{
		var env = Mk( "grav_plate" );
		var e = Prop( env, null, default );
		env.Tool.LeftClick( Click( e ) );
		Assert.True( env.Tool.RightClick( Click( e ) ) );
		Assert.Contains( "Gravity Plating removed from surface.", env.Notes );
		Assert.Equal( 0.0, env.Modifiers.Last().Data["GravPlating"] );
		Assert.True( SbSystem.Of( env.World ).IsGravPlated( e ) );
	}

	[Fact]
	public void GravPlateRefusesWorldPlayersNpcsAndInvalid()
	{
		var env = Mk( "grav_plate" );
		Assert.False( env.Tool.LeftClick( Click( env.Player ) ) );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakeEntity( 0, "worldspawn" ) { World = true }, default, Up ) ) );
		Assert.False( env.Tool.LeftClick( Click( new FakeEntity( 5, "npc_x" ) { Npc = true } ) ) );
		Assert.False( env.Tool.RightClick( Click( new FakeEntity( 6, "x" ) { IsValid = false } ) ) );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, default, Up ) ) );
	}
}

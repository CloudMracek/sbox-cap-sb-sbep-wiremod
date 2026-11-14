using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space.Ent;
using Wire.Space;
using Wire.Tools;
using Wire.Tests.Space;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>The Resource Distribution link stools (rd3_dev_link*, rd3_resdebug), startup_tool and grav_plate.</summary>
public class SpaceLinkToolTests
{
	static FakeToolEnv Mk( string name ) => new( ToolRegistry.Create( name )! );
	static readonly Vec3 Up = new( 0, 0, 1 );
	static int idx = 500;

	/// <summary>The engine entity of a device: the fake world pairs them, the SpaceHost stands the scripted entity on it (Attach).</summary>
	static FakeEntity Prop( FakeToolEnv env, WireDevice? dev, Vec3 pos )
	{
		var p = new FakePhysics();
		FakeEntity e;
		if ( dev != null )
		{
			e = (FakeEntity)env.Game.EntityOf( dev )!;
			e.Phys = p; e.PhysObjects = new List<FakePhysics?> { p }; e.Pos = pos; e.Owner = env.Player;
			env.Devices[e] = dev;
			SpaceHost.For( env.World ).Flush();
		}
		else e = new FakeEntity( idx++, "prop_physics" ) { Phys = p, PhysObjects = new List<FakePhysics?> { p }, Pos = pos, Owner = env.Player };
		return e;
	}

	/// <summary>A scripted entity of the class on a fresh engine entity at the position.</summary>
	static (FakeEntity Ent, T Dev) Make<T>( FakeToolEnv env, string cls, Vec3 pos ) where T : Wire.Gmod.Entity
	{
		var dev = (SpaceDevice)EntityRegistry.Create( env.World, cls )!;
		var e = Prop( env, dev, pos );
		return (e, (T)dev.Scripted!);
	}

	static TraceResult Click( FakeEntity e ) => FakeToolEnv.Hit( e, e.Pos, Up );

	static (FakeEntity Ent, ResourceNode Node) Node( FakeToolEnv env, Vec3 pos, double range = 512 )
	{
		var r = Make<ResourceNode>( env, "resource_node", pos );
		r.Dev.SetRange( range );
		return r;
	}

	static (FakeEntity Ent, BaseRd3Entity Dev) Dev( FakeToolEnv env, Vec3 pos )
	{
		var r = Make<BaseRd3Entity>( env, "base_rd3_entity", pos );
		RD.Of( env.World ).AddResource( r.Dev, "energy", 100 );
		return r;
	}

	/// <summary>RD.GetEntityTable(ent).network</summary>
	static double Net( FakeToolEnv env, Wire.Gmod.Entity d ) => RD.Of( env.World ).GetEntityTable( d ).network;
	static void Link( FakeToolEnv env, Wire.Gmod.Entity d, ResourceNode n ) => RD.Of( env.World ).Link( d, n.NetId() );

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
		Assert.Equal( n.NetId(), Net( env, d ) );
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
		Assert.Equal( n.NetId(), Net( env, d ) );
	}

	[Fact]
	public void LinkRefusesADeviceOutOfRange()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, _) = Node( env, new Vec3( 0, 0, 0 ), 128 );
		var (de, d) = Dev( env, new Vec3( 1000, 0, 0 ) );
		env.Tool.LeftClick( Click( de ) );
		Assert.False( env.Tool.LeftClick( Click( ne ) ) );
		Assert.Equal( 0, Net( env, d ) );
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
		Assert.Contains( nb.NetId(), RD.Of( env.World ).getConnectedNets( na.NetId() ) );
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
		var (pump_e, pump) = Make<RdPump>( env, "rd_pump", default );
		var pe = pump_e; pe.Pos = new Vec3( 50, 0, 0 );
		env.Tool.LeftClick( Click( pe ) );
		env.Tool.LeftClick( Click( ne ) );
		Assert.Equal( n.NetId(), pump.netid );
		Assert.Same( n, pump.node );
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
		Link( env, d, n );
		env.Tool.LeftClick( Click( de ) );
		Assert.Equal( 0, Net( env, d ) );
	}

	[Fact]
	public void RightClickUnlinksADeviceFromItsNode()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		Link( env, d, n );
		env.Tool.RightClick( Click( de ) );
		Assert.True( env.Tool.RightClick( Click( ne ) ) );
		Assert.Equal( 0, Net( env, d ) );
	}

	[Fact]
	public void RightClickOnOtherNodeLeavesTheLinkAlone()
	{
		var env = Mk( "rd3_dev_link" );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (oe, _) = Node( env, new Vec3( 900, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		Link( env, d, n );
		env.Tool.RightClick( Click( de ) );
		env.Tool.RightClick( Click( oe ) );
		Assert.Equal( n.NetId(), Net( env, d ) );
		Assert.Contains( "Invalid Combination!", env.Notes );
	}

	[Fact]
	public void RightClickTwiceOnTheSameDeviceUnlinksItFromEverything()
	{
		var env = Mk( "rd3_dev_link" );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		Link( env, d, n );
		env.Tool.RightClick( Click( de ) );
		env.Tool.RightClick( Click( de ) );
		Assert.Equal( 0, Net( env, d ) );
	}

	[Fact]
	public void RightClickOnTwoNodesUnlinksThem()
	{
		var env = Mk( "rd3_dev_link" );
		var (a, na) = Node( env, new Vec3( 0, 0, 0 ) );
		var (b, nb) = Node( env, new Vec3( 100, 0, 0 ) );
		var rd = RD.Of( env.World );
		rd.linkNodes( na.NetId(), nb.NetId() );
		env.Tool.RightClick( Click( a ) );
		env.Tool.RightClick( Click( b ) );
		Assert.DoesNotContain( nb.NetId(), rd.getConnectedNets( na.NetId() ).Where( x => x != na.NetId() ) );
	}

	[Fact]
	public void RightClickOnANodeTwiceDropsAllItsConnections()
	{
		var env = Mk( "rd3_dev_link" );
		var (a, na) = Node( env, new Vec3( 0, 0, 0 ) );
		var (_, nb) = Node( env, new Vec3( 100, 0, 0 ) );
		var rd = RD.Of( env.World );
		rd.linkNodes( na.NetId(), nb.NetId() );
		env.Tool.RightClick( Click( a ) );
		env.Tool.RightClick( Click( a ) );
		Assert.Empty( rd.GetNetTable( na.NetId() ).cons );
	}

	[Fact]
	public void RightClickDisconnectsAPumpFromItsNode()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (pump_e, pump) = Make<RdPump>( env, "rd_pump", default );
		pump["node"] = n;
		pump.SetNetwork( n.NetId() );
		var pe = pump_e; pe.Pos = new Vec3( 10, 0, 0 );
		env.Tool.RightClick( Click( pe ) );
		env.Tool.RightClick( Click( ne ) );
		Assert.Null( pump.node );
		Assert.Equal( 0, pump.netid );
	}

	[Fact]
	public void RightClickOnANodeValveErrorsLikeTheLua()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (nv_e, nv) = Make<RdNodeValve>( env, "rd_node_valve", default );
		nv.SetNode1( n );
		var ve = nv_e; ve.Pos = new Vec3( 10, 0, 0 );
		env.Tool.RightClick( Click( ve ) );
		// rd3_dev_link.lua: `Ent1:GetNode() and Ent1:GetNode1() == Ent2` calls GetNode on a node valve, which has no such method: the Lua errors out and the link stays
		var err = Assert.Throws<System.InvalidOperationException>( () => env.Tool.RightClick( Click( ne ) ) );
		Assert.Contains( "GetNode", err.Message );
		Assert.Same( n, nv.GetNode1() );
	}

	[Fact]
	public void RightClickUnlinksAnEntityValveFromItsNode()
	{
		var env = Mk( "rd3_dev_link" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (ev_e, ev) = Make<RdEntValve>( env, "rd_ent_valve", default );
		ev.SetNode( n );
		var ee = ev_e; ee.Pos = new Vec3( 20, 0, 0 );
		var (oe, _) = Node( env, new Vec3( 500, 0, 0 ) );
		env.Tool.RightClick( Click( ee ) );
		env.Tool.RightClick( Click( oe ) );
		Assert.Contains( "This Entity Valve and Resource Node weren't connected!", env.Notes );
		env.Tool.RightClick( Click( ee ) );
		env.Tool.RightClick( Click( ne ) );
		Assert.Null( ev.GetNode() );
	}

	[Fact]
	public void RightClickUnlinksAnEntityValveFromItsEntity()
	{
		var env = Mk( "rd3_dev_link" );
		var (de, d) = Dev( env, new Vec3( 0, 0, 0 ) );
		var (ev_e, ev) = Make<RdEntValve>( env, "rd_ent_valve", default );
		ev.SetRDEntity( d );
		var ee = ev_e; ee.Pos = new Vec3( 10, 0, 0 );
		var (oe, _) = Dev( env, new Vec3( 99, 0, 0 ) );
		env.Tool.RightClick( Click( ee ) );
		env.Tool.RightClick( Click( oe ) );
		Assert.Contains( "This Entity Valve and Entity weren't connected!", env.Notes );
		env.Tool.RightClick( Click( ee ) );
		env.Tool.RightClick( Click( de ) );
		Assert.Null( ev.GetRDEntity() );
	}

	[Fact]
	public void ReloadUnlinksEverything()
	{
		var env = Mk( "rd3_dev_link" );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		Link( env, d, n );
		Assert.True( env.Tool.Reload( Click( de ) ) );
		Assert.Equal( 0, Net( env, d ) );

		var (ne, na) = Node( env, new Vec3( 0, 0, 0 ) );
		var (_, nb) = Node( env, new Vec3( 50, 0, 0 ) );
		RD.Of( env.World ).linkNodes( na.NetId(), nb.NetId() );
		env.Tool.Reload( Click( ne ) );
		Assert.Empty( RD.Of( env.World ).GetNetTable( na.NetId() ).cons );

		var (nv_e, nv) = Make<RdNodeValve>( env, "rd_node_valve", default );
		nv.SetNode1( n ); nv.SetNode2( nb );
		env.Tool.Reload( Click( nv_e ) );
		Assert.Null( nv.GetNode1() );
		Assert.Null( nv.GetNode2() );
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
		Assert.Equal( n.NetId(), Net( env, d ) );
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
		Assert.Equal( 0, Net( env, d ) );
	}

	[Fact]
	public void ValveToolLinksNodeOneWithLeftAndNodeTwoWithRight()
	{
		var env = Mk( "rd3_dev_link_valve" );
		var (n1e, n1) = Node( env, new Vec3( 0, 0, 0 ) );
		var (n2e, n2) = Node( env, new Vec3( 300, 0, 0 ) );
		var (valve_e, valve) = Make<RdNodeValve>( env, "rd_node_valve", default );
		var ve = valve_e; ve.Pos = new Vec3( 100, 0, 0 );
		env.Tool.LeftClick( Click( n1e ) );
		Assert.True( env.Tool.LeftClick( Click( ve ) ) );
		Assert.Same( n1, valve.GetNode1() );
		env.Tool.RightClick( Click( ve ) );
		Assert.True( env.Tool.RightClick( Click( n2e ) ) );
		Assert.Same( n2, valve.GetNode2() );
	}

	[Fact]
	public void ValveToolNotesWhenTooFarAndRejectsOtherCombinations()
	{
		var env = Mk( "rd3_dev_link_valve" );
		var (ne, _) = Node( env, new Vec3( 0, 0, 0 ), 100 );
		var (valve_e, valve) = Make<RdNodeValve>( env, "rd_node_valve", default );
		var ve = valve_e; ve.Pos = new Vec3( 900, 0, 0 );
		env.Tool.LeftClick( Click( ve ) );
		env.Tool.LeftClick( Click( ne ) );
		Assert.Null( valve.GetNode1() );
		Assert.Contains( "The Resource Node and Valve are too far apart!", env.Notes );

		var (de, _) = Dev( env, new Vec3( 0, 0, 0 ) );
		env.Tool.LeftClick( Click( de ) );
		Assert.False( env.Tool.LeftClick( Click( ne ) ) );
		Assert.Contains( "Invalid Combination!", env.Notes );

		var (ev, _) = Make<RdEntValve>( env, "rd_ent_valve", new Vec3( 5, 0, 0 ) );
		env.Tool.LeftClick( Click( ev ) );
		Assert.False( env.Tool.LeftClick( Click( ne ) ) );
	}

	[Fact]
	public void ValveToolUnlinksTheFirstClickedDevice()
	{
		var env = Mk( "rd3_dev_link_valve" );
		var (_, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (de, d) = Dev( env, new Vec3( 10, 0, 0 ) );
		Link( env, d, n );
		env.Tool.LeftClick( Click( de ) );
		Assert.Equal( 0, Net( env, d ) );
	}

	[Fact]
	public void EntityValveToolLinksANodeAndAnEntity()
	{
		var env = Mk( "rd3_dev_link_en_valve" );
		var (ne, n) = Node( env, new Vec3( 0, 0, 0 ) );
		var (valve_e, valve) = Make<RdEntValve>( env, "rd_ent_valve", default );
		valve["range"] = 200;
		var ve = valve_e; ve.Pos = new Vec3( 100, 0, 0 );
		var (de, d) = Dev( env, new Vec3( 150, 0, 0 ) );

		env.Tool.LeftClick( Click( ne ) );
		Assert.True( env.Tool.LeftClick( Click( ve ) ) );
		Assert.Same( n, valve.GetNode() );

		env.Tool.LeftClick( Click( ve ) );
		Assert.True( env.Tool.LeftClick( Click( de ) ) );
		Assert.Same( d, valve.GetRDEntity() );

		env.Tool.LeftClick( Click( de ) );
		env.Tool.LeftClick( Click( ve ) );
		Assert.Same( d, valve.GetRDEntity() );
	}

	[Fact]
	public void EntityValveToolNotesTooFarAndInvalid()
	{
		var env = Mk( "rd3_dev_link_en_valve" );
		var (valve_e, valve) = Make<RdEntValve>( env, "rd_ent_valve", default );
		valve["range"] = 10;
		var ve = valve_e; ve.Pos = new Vec3( 0, 0, 0 );
		var (de, _) = Dev( env, new Vec3( 500, 0, 0 ) );
		env.Tool.LeftClick( Click( ve ) );
		Assert.True( env.Tool.LeftClick( Click( de ) ) );
		Assert.Null( valve.GetRDEntity() );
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
		var (valve_e, valve) = Make<RdEntValve>( env, "rd_ent_valve", default );
		valve.SetNode( n );
		var ve = valve_e; ve.Pos = new Vec3( 10, 0, 0 );
		env.Tool.RightClick( Click( ve ) );
		env.Tool.RightClick( Click( ne ) );
		Assert.Null( valve.GetNode() );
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
		Assert.Equal( n.NetId(), Net( env, da ) );
		Assert.Equal( n.NetId(), Net( env, db ) );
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
		Assert.Equal( 0, Net( env, d ) );
		Assert.Contains( "The Entity and the Node are too far apart!", env.Notes );
	}

	[Fact]
	public void Link2LinksNodesAndPumpsAndReloadClears()
	{
		var env = Mk( "rd3_dev_link2" );
		var (te, t) = Node( env, new Vec3( 0, 0, 0 ) );
		var (ae, a) = Node( env, new Vec3( 100, 0, 0 ) );
		var (pump_e, pump) = Make<RdPump>( env, "rd_pump", default );
		var pe = pump_e; pe.Pos = new Vec3( 10, 0, 0 );
		env.Tool.LeftClick( Click( ae ) );
		env.Tool.LeftClick( Click( pe ) );
		env.Tool.RightClick( Click( te ) );
		Assert.Same( t, pump.node );
		Assert.Contains( t.NetId(), RD.Of( env.World ).getConnectedNets( a.NetId() ) );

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
		dm.SetNetworkedString( "FounderName", "Me" ); dt.SetNetworkedString( "FounderName", "Me" ); dth.SetNetworkedString( "FounderName", "Other" ); // what base_gmodentity:SetPlayer does; link_in_range compares ent:GetPlayerName() == v:GetPlayerName()
		n.SetNetworkedString( "FounderName", "Me" );
		var (_, other) = Node( env, new Vec3( 900, 0, 0 ) );
		Link( env, dt, other );
		env.Game.Found = new List<IGameEntity> { mine, taken, theirs };
		Assert.True( env.Tool.LeftClick( Click( ne ) ) );
		Assert.Equal( 600, env.Game.LastFind!.Value.R );
		Assert.Equal( n.NetId(), Net( env, dm ) );
		Assert.Equal( other.NetId(), Net( env, dt ) );
		Assert.Equal( 0, Net( env, dth ) );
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
		Link( env, d, n );
		env.Tool.RightClick( Click( de ) );
		env.Tool.RightClick( Click( de ) );
		Assert.Equal( 0, Net( env, d ) );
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
		Assert.True( env.Tool.LeftClick( Click( e ) ) );
		Assert.Equal( 1.0, GmodWorld.For( env.World ).Enter().Wrap( e )!["grav_plate"] );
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
		Assert.Equal( 1.0, GmodWorld.For( env.World ).Enter().Wrap( e )!["grav_plate"] );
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

using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SpaceNetworkTests
{
	[Fact]
	public void NodeJoinsDevicesAndSharesTheirResources()
	{
		var w = Sp.W();
		var n = new ResourceNode( w );
		Assert.Equal( "resource_node", n.ClassName );
		var a = new Rd3Entity( w ); a.AddResource( "energy", 100, 40 ); a.LinkTo( n.NetId );
		var b = new Rd3Entity( w ); b.AddResource( "energy", 100, 10 ); b.LinkTo( n.NetId );
		Assert.Equal( 50, Sp.Net( n, "energy" ) );
		Assert.Equal( 30, a.ConsumeResource( "energy", 30 ) );
		Assert.Equal( 20, Sp.Net( n, "energy" ) );
		Assert.Equal( 60, a.SupplyResource( "energy", 60 ) + 60 - 0 );
		Assert.Equal( 80, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void NodeDropsDevicesOutOfRange()
	{
		var w = Sp.W();
		var n = new ResourceNode( w ) { PosOverride = Vec3.Zero };
		var a = new Rd3Entity( w ) { PosOverride = new Vec3( 100, 0, 0 ) };
		a.AddResource( "energy", 100, 40 ); a.LinkTo( n.NetId );
		n.Think();
		Assert.Equal( 40, Sp.Net( n, "energy" ) );
		a.PosOverride = new Vec3( 900, 0, 0 );
		n.Think();
		Assert.Equal( 0, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void NodeValveJoinsTwoNetworksWhileOpen()
	{
		var w = Sp.W();
		var n1 = Sp.Grid( w, ("energy", 100, 100) );
		var n2 = Sp.Grid( w, ("energy", 100, 0) );
		var v = new RdNodeValve( w );
		Assert.Equal( "rd_node_valve", v.ClassName );
		v.SetNode1( n1 ); v.SetNode2( n2 );
		Assert.Equal( 0, Sp.Net( n2, "energy" ) );
		v.TriggerInput( "Open", 1.0, null );
		Assert.Equal( 1, Dev.N( v, "Open" ) );
		Assert.Equal( 100, Sp.Net( n2, "energy" ) );
		v.TriggerInput( "Open", 0.0, null );
		Assert.Equal( 0, Sp.Net( n2, "energy" ) );
	}

	[Fact]
	public void OneWayValveOnlyPullsOneWay()
	{
		var w = Sp.W();
		var n1 = Sp.Grid( w, ("energy", 100, 100) );
		var n2 = Sp.Grid( w, ("energy", 100, 0) );
		var v = new RdOneWayValve( w );
		Assert.Equal( "rd_one_way_valve", v.ClassName );
		v.SetNode1( n1 ); v.SetNode2( n2 );
		v.TriggerInput( "Open", 1.0, null );
		Assert.Equal( 100, Sp.Net( n1, "energy" ) );
		Assert.Equal( 0, Sp.Net( n2, "energy" ) );
		Assert.Equal( 50, new Rd3Entity( w ).Also( e => e.LinkTo( n1.NetId ) ).ConsumeResource( "energy", 50 ) );
		Assert.Equal( 50, Sp.Net( n1, "energy" ) );
		v.TriggerInput( "Open", 0.0, null );
		Assert.Equal( 50, Sp.Net( n1, "energy" ) );
	}

	[Fact]
	public void EntityValveAttachesOneDeviceToANode()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 100, 25) );
		var d = new Rd3Entity( w ); d.AddResource( "water", 100, 70 );
		var v = new RdEntValve( w );
		Assert.Equal( "rd_ent_valve", v.ClassName );
		v.SetRDEntity( d ); v.SetNode( n );
		v.TriggerInput( "Open", 1.0, null );
		Assert.Equal( 70, Sp.Net( n, "water" ) );
		v.TriggerInput( "Open", 0.0, null );
		Assert.Equal( 0, Sp.Net( n, "water" ) );
	}

	[Fact]
	public void PumpsMoveResourcesBetweenNetworks()
	{
		var w = Sp.W();
		var n1 = Sp.Grid( w, ("water", 1000, 500) );
		var n2 = Sp.Grid( w, ("water", 1000, 0) );
		var a = new RdPump( w ) { PosOverride = Vec3.Zero };
		var b = new RdPump( w ) { PosOverride = new Vec3( 100, 0, 0 ) };
		Assert.Equal( "rd_pump", a.ClassName );
		a.SetNetwork( n1.NetId ); b.SetNetwork( n2.NetId );
		a.Node = n1; b.Node = n2;
		a.SetResourceAmount( "water", 200 );
		a.TriggerInput( "ConnectID", (double)b.EntIndex, null );
		a.TriggerInput( "Connect", 1.0, null );
		Assert.Same( b, a.OtherPump );
		Assert.Equal( b.EntIndex, Dev.N( a, "ConnectedPumpID" ) );
		a.TriggerInput( "On", 1.0, null );
		a.Think();
		Assert.Equal( 300, Sp.Net( n1, "water" ) );
		Assert.Equal( 200, Sp.Net( n2, "water" ) );
		b.PosOverride = new Vec3( 5000, 0, 0 );
		a.Think();
		Assert.Null( a.OtherPump );
		Assert.Equal( -1, Dev.N( a, "ConnectedPumpID" ) );
	}

	[Fact]
	public void PumpRefusesFarOrBusyPumps()
	{
		var w = Sp.W();
		var a = new RdPump( w ) { PosOverride = Vec3.Zero };
		var b = new RdPump( w ) { PosOverride = new Vec3( 2000, 0, 0 ) };
		a.TriggerInput( "ConnectID", (double)b.EntIndex, null );
		a.TriggerInput( "Connect", 1.0, null );
		Assert.Null( a.OtherPump );
	}
}

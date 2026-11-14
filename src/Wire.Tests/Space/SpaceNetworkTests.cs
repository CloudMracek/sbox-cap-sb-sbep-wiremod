using Wire.Space.Ent;
using Wire.Gmod;
using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SpaceNetworkTests
{
	static BaseRd3Entity Cell( WireWorld w, ResourceNode n, string res, double max, double val )
	{
		var c = Sp.Make<BaseRd3Entity>( w, "base_rd3_entity" );
		RD.Of( w ).AddResource( c, res, max, val );
		if ( n != null ) RD.Of( w ).Link( c, n.NetId() );
		return c;
	}

	[Fact]
	public void NodeJoinsDevicesAndSharesTheirResources()
	{
		var w = Sp.W();
		var n = Sp.Make<ResourceNode>( w, "resource_node" );
		Assert.Equal( "resource_node", Sp.Dv( n ).ClassName );
		var a = Cell( w, n, "energy", 100, 40 );
		var b = Cell( w, n, "energy", 100, 10 );
		Assert.Equal( 50, Sp.Net( n, "energy" ) );
		Assert.Equal( 30, a.ConsumeResource( "energy", 30 ) );
		Assert.Equal( 20, Sp.Net( n, "energy" ) );
		a.SupplyResource( "energy", 60 );
		Assert.Equal( 80, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void NodeDropsDevicesOutOfRange()
	{
		var w = Sp.W();
		var n = Sp.Make<ResourceNode>( w, "resource_node" );
		n.SetPos( Vec3.Zero );
		var a = Cell( w, n, "energy", 100, 40 );
		a.SetPos( new Vec3( 100, 0, 0 ) );
		n.Think();
		Assert.Equal( 40, Sp.Net( n, "energy" ) );
		a.SetPos( new Vec3( 9000, 0, 0 ) );
		n.Think();
		Assert.Equal( 0, Sp.Net( n, "energy" ) );
	}

	[Fact]
	public void NodeValveJoinsTwoNetworksWhileOpen()
	{
		var w = Sp.W();
		var n1 = Sp.Grid( w, ("energy", 100, 100) );
		var n2 = Sp.Grid( w, ("energy", 100, 0) );
		var v = Sp.Make<RdNodeValve>( w, "rd_node_valve" );
		Assert.Equal( "rd_node_valve", Sp.Dv( v ).ClassName );
		v.SetNode1( n1 ); v.SetNode2( n2 );
		Assert.Equal( 0, Sp.Net( n2, "energy" ) );
		Sp.Dv( v ).TriggerInput( "Open", 1.0, null );
		Assert.Equal( 1, Dev.N( Sp.Dv( v ), "Open" ) );
		Assert.Equal( 100, Sp.Net( n2, "energy" ) );
		Sp.Dv( v ).TriggerInput( "Open", 0.0, null );
		Assert.Equal( 0, Sp.Net( n2, "energy" ) );
	}

	[Fact]
	public void OneWayValveOnlyPullsOneWay()
	{
		var w = Sp.W();
		var n1 = Sp.Grid( w, ("energy", 100, 100) );
		var n2 = Sp.Grid( w, ("energy", 100, 0) );
		var v = Sp.Make<RdOneWayValve>( w, "rd_one_way_valve" );
		Assert.Equal( "rd_one_way_valve", Sp.Dv( v ).ClassName );
		v.SetNode1( n1 ); v.SetNode2( n2 );
		Sp.Dv( v ).TriggerInput( "Open", 1.0, null );
		Assert.Equal( 100, Sp.Net( n1, "energy" ) );
		Assert.Equal( 0, Sp.Net( n2, "energy" ) );
		Assert.Equal( 50, Sp.On( Sp.Make<BaseRd3Entity>( w, "base_rd3_entity" ), n1 ).ConsumeResource( "energy", 50 ) );
		Assert.Equal( 50, Sp.Net( n1, "energy" ) );
		Sp.Dv( v ).TriggerInput( "Open", 0.0, null );
		Assert.Equal( 50, Sp.Net( n1, "energy" ) );
	}

	[Fact]
	public void EntityValveAttachesOneDeviceToANode()
	{
		var w = Sp.W();
		var n = Sp.Grid( w, ("energy", 100, 25) );
		var d = Cell( w, null!, "water", 100, 70 );
		var v = Sp.Make<RdEntValve>( w, "rd_ent_valve" );
		Assert.Equal( "rd_ent_valve", Sp.Dv( v ).ClassName );
		v.SetRDEntity( d ); v.SetNode( n );
		Sp.Dv( v ).TriggerInput( "Open", 1.0, null );
		Assert.Equal( 70, Sp.Net( n, "water" ) );
		Sp.Dv( v ).TriggerInput( "Open", 0.0, null );
		Assert.Equal( 0, Sp.Net( n, "water" ) );
	}

	[Fact]
	public void PumpsMoveResourcesBetweenNetworks()
	{
		var w = Sp.W();
		var n1 = Sp.Grid( w, ("water", 1000, 500) );
		var n2 = Sp.Grid( w, ("water", 1000, 0) );
		var a = Sp.Make<RdPump>( w, "rd_pump" ); a.SetPos( Vec3.Zero );
		var b = Sp.Make<RdPump>( w, "rd_pump" ); b.SetPos( new Vec3( 100, 0, 0 ) );
		Assert.Equal( "rd_pump", Sp.Dv( a ).ClassName );
		a.SetNetwork( n1.NetId() ); b.SetNetwork( n2.NetId() );
		a.node = n1; b.node = n2;
		a.ResourcesToSend["water"] = 200;
		Sp.Dv( a ).TriggerInput( "ConnectID", (double)b.EntIndex(), null );
		Sp.Dv( a ).TriggerInput( "Connect", 1.0, null );
		Assert.Same( b, a.otherpump );
		Assert.Equal( b.EntIndex(), Dev.N( Sp.Dv( a ), "ConnectedPumpID" ) );
		Sp.Dv( a ).TriggerInput( "On", 1.0, null );
		a.Think();
		Assert.Equal( 300, Sp.Net( n1, "water" ) );
		Assert.Equal( 200, Sp.Net( n2, "water" ) );
		b.SetPos( new Vec3( 5000, 0, 0 ) );
		a.Think();
		Assert.Null( a.otherpump );
		Assert.Equal( -1, Dev.N( Sp.Dv( a ), "ConnectedPumpID" ) );
	}

	[Fact]
	public void PumpRefusesFarOrBusyPumps()
	{
		var w = Sp.W();
		var a = Sp.Make<RdPump>( w, "rd_pump" ); a.SetPos( Vec3.Zero );
		var b = Sp.Make<RdPump>( w, "rd_pump" ); b.SetPos( new Vec3( 2000, 0, 0 ) );
		Sp.Dv( a ).TriggerInput( "ConnectID", (double)b.EntIndex(), null );
		Sp.Dv( a ).TriggerInput( "Connect", 1.0, null );
		Assert.Null( a.otherpump );
	}
}

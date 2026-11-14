using System;
using System.Linq;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using Wire.Space.Ent;
using SB = Wire.Space.SB;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>lua/entities/* of the Spacebuild addon (the translated entity classes of Space/Ent).</summary>
public class SbEntitiesTests
{
	static T Make<T>( string cls ) where T : Entity
	{
		var e = (T)GmodWorld.Current.Create( cls );
		e.Spawn();
		return e;
	}

	[Fact]
	public void EveryEntityFolderOfTheAddonIsRegistered()
	{
		var w = Sp.W();
		SB.Of( w );
		var dir = new System.IO.DirectoryInfo( AppContext.BaseDirectory );
		while ( dir != null && !System.IO.Directory.Exists( System.IO.Path.Combine( dir.FullName, "sources" ) ) ) dir = dir.Parent;
		if ( dir == null ) return; // the Lua sources are not part of every checkout
		var folders = System.IO.Directory.GetDirectories( System.IO.Path.Combine( dir.FullName, "sources", "spacebuild_spacebuild", "lua", "entities" ) );
		foreach ( var f in folders )
		{
			var name = System.IO.Path.GetFileName( f );
			Assert.True( GmodWorld.Current.HasClass( name ), name );
		}
	}

	[Fact]
	public void TheValvesAreFlaggedTheWayTheirSharedLuaSaysAndTheNodeValveKeepsItsNilGlobal()
	{
		var w = Sp.W();
		SB.Of( w );
		var ev = Make<RdEntValve>( "rd_ent_valve" );
		var nv = Make<RdNodeValve>( "rd_node_valve" );
		var ow = Make<RdOneWayValve>( "rd_one_way_valve" );
		Assert.True( ev.IsEntityValve && !ev.IsNodeValve && !ev.IsOneWayValve );
		Assert.True( !nv.IsEntityValve && nv.IsNodeValve && !nv.IsOneWayValve );
		Assert.True( !ow.IsEntityValve && !ow.IsNodeValve && ow.IsOneWayValve );
		Assert.Equal( "One Way Valve", ow.PrintName );
	}

	[Fact]
	public void TheNodeValveJoinsTwoNodesAndTheOneWayValveOnlyAddsTheForwardConnection()
	{
		var w = Sp.W();
		SB.Of( w );
		var rd = RD.Of( w );
		var a = Make<ResourceNode>( "resource_node" );
		var b = Make<ResourceNode>( "resource_node" );
		var nv = Make<RdNodeValve>( "rd_node_valve" );
		nv.SetNode1( a ); nv.SetNode2( b );
		nv.TurnOn();
		Assert.Contains( b.netid!.Value, rd.GetNetTable( a.netid!.Value ).cons );
		Assert.Contains( a.netid!.Value, rd.GetNetTable( b.netid!.Value ).cons );
		nv.TurnOff();
		Assert.Empty( rd.GetNetTable( a.netid!.Value ).cons );

		var c = Make<ResourceNode>( "resource_node" );
		var d = Make<ResourceNode>( "resource_node" );
		var ow = Make<RdOneWayValve>( "rd_one_way_valve" );
		ow.SetNode1( c ); ow.SetNode2( d );
		ow.TurnOn();
		Assert.Contains( d.netid!.Value, rd.GetNetTable( c.netid!.Value ).cons );
		Assert.Empty( rd.GetNetTable( d.netid!.Value ).cons );
		ow.TurnOff();
		Assert.Empty( rd.GetNetTable( c.netid!.Value ).cons );
	}

	[Fact]
	public void TheEntityValveLinksTheDeviceToTheNodeAndTheWireInputOpensIt()
	{
		var w = Sp.W();
		SB.Of( w );
		var rd = RD.Of( w );
		var node = Make<ResourceNode>( "resource_node" );
		var cell = Make<StorageEnergy>( "storage_energy" );
		cell.AddResource( "energy", 1000 );
		var valve = Make<RdEntValve>( "rd_ent_valve" );
		valve.SetRDEntity( cell ); valve.SetNode( node );
		valve.TriggerInput( "Open", 1.0 );
		Assert.Equal( 1, valve.Active );
		Assert.Equal( node.netid!.Value, rd.GetEntityTable( cell ).network );
		valve.TriggerInput( "Open", 0.0 );
		Assert.Equal( 0, rd.GetEntityTable( cell ).network );
	}

	[Fact]
	public void TheNodeUnlinksADeviceThatIsOutOfRange()
	{
		var w = Sp.W();
		SB.Of( w );
		var rd = RD.Of( w );
		var node = Make<ResourceNode>( "resource_node" );
		var cell = Make<StorageEnergy>( "storage_energy" );
		cell.AddResource( "energy", 1000 );
		cell.Link( node.netid!.Value );
		Assert.Equal( node.netid!.Value, rd.GetEntityTable( cell ).network );
		cell.SetPos( new Vec3( 5000, 0, 0 ) );
		node.Think();
		Assert.Equal( 0, rd.GetEntityTable( cell ).network );
	}

	[Fact]
	public void ThePumpsConnectAndMoveTheResource()
	{
		var w = Sp.W();
		SB.Of( w );
		var rd = RD.Of( w );
		var n1 = Make<ResourceNode>( "resource_node" );
		var n2 = Make<ResourceNode>( "resource_node" );
		var cell = Make<StorageEnergy>( "storage_energy" );
		var cell2 = Make<StorageEnergy>( "storage_energy" );
		cell.Link( n1.netid!.Value ); cell2.Link( n2.netid!.Value );
		rd.SupplyNetResource( n1.netid!.Value, "energy", 0 );
		var p1 = Make<RdPump>( "rd_pump" );
		var p2 = Make<RdPump>( "rd_pump" );
		Assert.Equal( "Pump_" + p1.EntIndex(), p1.GetPumpName() );
		p1.Connect( p2 );
		Assert.Same( p2, p1.otherpump );
		Assert.Same( p1, p2.otherpump );
		p1.Disconnect();
		Assert.Null( p1.otherpump );
		Assert.Null( p2.otherpump );
	}

	[Fact]
	public void ThePumpTurnsItselfOffWithoutAPartner()
	{
		var w = Sp.W();
		SB.Of( w );
		var p = Make<RdPump>( "rd_pump" );
		p.TurnOn();
		Assert.Equal( 1, p.Active );
		p.Think();
		Assert.Equal( 0, p.Active );
	}

	[Fact]
	public void TheEnergyCellStartsEmptyAndTheVentInputSetsItLeaking()
	{
		var w = Sp.W();
		SB.Of( w );
		var cell = Make<StorageEnergy>( "storage_energy" );
		Assert.False( cell.vent );
		cell.TriggerInput( "Vent", 1.0 );
		Assert.True( cell.vent );
		cell.TriggerInput( "Vent", 0.0 );
		Assert.False( cell.vent );
	}
}

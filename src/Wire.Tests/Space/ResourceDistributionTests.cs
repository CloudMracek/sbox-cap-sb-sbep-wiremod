using Wire.Space.Ent;
using Wire.Gmod;
using System.Linq;
using Wire.Entities;
using Wire.Space;
using Wire.Space.Caf;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>caf/addons/server/resourcedistribution.lua, behaviour of the translated functions (quirks of the original included).</summary>
public class ResourceDistributionTests
{
	[Fact]
	public void TheAddonIsRegisteredAndStartedByCaf()
	{
		var w = Sp.W();
		var caf = CAF2.Of( w );
		Assert.True( caf.GetAddonStatus( "Resource Distribution" ) );
		Assert.Equal( 3.1, RD.Of( w ).GetVersion().Version );
	}

	[Fact]
	public void SupplyReturnsTheStoredAmountWhenTheStorageIsPartlyFull()
	{
		// RD.SupplyNetResource: `amount = max - value` is the part that fitted, and `left = amount` returns that, not what did not fit
		var w = Sp.W();
		var node = Sp.Grid( w, ("energy", 100, 90) );
		var left = RD.Of( w ).SupplyNetResource( node.NetId(), "energy", 25 );
		Assert.Equal( 10, left );
		Assert.Equal( 100, Sp.Net( node, "energy" ) );
	}

	[Fact]
	public void GetConnectedNetsSkipsTheEntryThatShiftedDown()
	{
		var w = Sp.W();
		var rd = RD.Of( w );
		var a = Sp.Make<ResourceNode>( w, "resource_node" ); var b = Sp.Make<ResourceNode>( w, "resource_node" ); var c = Sp.Make<ResourceNode>( w, "resource_node" );
		rd.linkNodes( a.NetId(), b.NetId() ); rd.linkNodes( a.NetId(), c.NetId() );
		var all = rd.getConnectedNets( a.NetId() );
		Assert.Equal( new[] { a.NetId(), b.NetId(), c.NetId() }.OrderBy( x => x ), all.OrderBy( x => x ) );
	}

	[Fact]
	public void LinkNodesIsUndoneFromBothSides()
	{
		var w = Sp.W();
		var rd = RD.Of( w );
		var a = Sp.Make<ResourceNode>( w, "resource_node" ); var b = Sp.Make<ResourceNode>( w, "resource_node" );
		Assert.True( rd.linkNodes( a.NetId(), b.NetId() ) );
		Assert.False( rd.linkNodes( a.NetId(), b.NetId() ) );
		Assert.True( rd.UnlinkNodes( a.NetId(), b.NetId() ) );
		Assert.Empty( rd.GetNetTable( a.NetId() ).cons );
		Assert.Empty( rd.GetNetTable( b.NetId() ).cons );
	}

	[Fact]
	public void UnknownNetworkAnswersAnEmptyTable()
	{
		var rd = RD.Of( Sp.W() );
		Assert.False( rd.GetNetTable( 999 ).exists );
		Assert.Equal( 0, rd.GetNetResourceAmount( 999, "energy" ) );
	}
}

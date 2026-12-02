using System.Linq;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Space;

/// <summary>caf/addons/client/resourcedistribution.lua and the client CAF (cl_caf_autostart.lua), against the server side.</summary>
public class ResourceDistributionClientTests
{
	[Fact]
	public void TheClientAddonIsRegisteredByTheClientCaf()
	{
		var w = Sp.W();
		var caf = CAF2.OfClient( w );
		Assert.True( caf.IsClient );
		Assert.NotSame( caf, CAF2.Of( w ) );
		Assert.NotNull( RdClient.Of( w ) );
		// the addon is enabled by the server's CAF_Addon_Construct message, not by the client file itself
		Assert.False( caf.GetAddonStatus( "Resource Distribution" ) );
		GmodWorld.For( w ).LocalPlayerProvider = () => Sp.Make<global::Wire.Space.Ent.ResourceNode>( w, "resource_node" );
		GmodWorld.For( w ).ReceiveNetClient( "CAF_Addon_Construct", "Resource Distribution" );
		Assert.True( caf.GetAddonStatus( "Resource Distribution" ) );
	}

	[Fact]
	public void TheClientCachesWhatTheServerSendsAfterTheRequest()
	{
		var w = Sp.W();
		var g = GmodWorld.For( w );
		var node = Sp.Grid( w, ("energy", 100, 90) );
		var rd = RdClient.Of( w );
		g.OnNet += ( name, target, args ) => g.ReceiveNetClient( name, args.ToArray() );
		g.LocalPlayerProvider = () => node;
		var ply = node;
		Gmod.Gmod.RunConsoleCommandHook = ( cmd, args ) => g.RunConCommand( ply, cmd, args );
		try
		{
			g.Enter();
			// first call: nothing cached, the request goes out and the answer fills the cache
			Assert.False( rd.GetNetTable( node.NetId() ).exists );
			var t = rd.GetNetTable( node.NetId() );
			Assert.True( t.exists );
			Assert.Equal( 90, t.resources!["energy"].value );
			Assert.Equal( (90.0, null), rd.GetNetResourceAmount( node.NetId(), "energy" ) );
			Assert.Equal( (100.0, null), rd.GetNetNetworkCapacity( node.NetId(), "energy" ) );
			Assert.Equal( (0.0, "Resource not available"), rd.GetNetResourceAmount( node.NetId(), "oxygen" ) );
		}
		finally { Gmod.Gmod.RunConsoleCommandHook = null; }
	}

	[Fact]
	public void ThePopupIsDrawnByTheHudPaintHook()
	{
		var w = Sp.W();
		var caf = CAF2.OfClient( w );
		var g = GmodWorld.For( w );
		g.LocalPlayerProvider = () => Sp.Make<global::Wire.Space.Ent.ResourceNode>( w, "resource_node" );
		g.Enter();
		ClientDraw.Calls.Clear();
		caf.AddPopup( "hello", "left", null, 2 );
		hook.Call( "HUDPaint" );
		Assert.Contains( ClientDraw.Calls, c => c.StartsWith( "draw.DrawText(hello,GModCAFNotify," ) );
		// the popup is cleared after its time and the slot is free again
		w.SetTime( w.CurTime + 2.5 ); w.Timers.Run( ( name, ex ) => throw ex );
		ClientDraw.Calls.Clear();
		hook.Call( "HUDPaint" );
		Assert.DoesNotContain( ClientDraw.Calls, c => c.StartsWith( "draw.DrawText(hello" ) );
	}

	[Fact]
	public void TheMainMenuHasTheSheetsOfTheLua()
	{
		var w = Sp.W();
		var caf = CAF2.OfClient( w );
		var g = GmodWorld.For( w );
		g.LocalPlayerProvider = () => Sp.Make<global::Wire.Space.Ent.ResourceNode>( w, "resource_node" );
		g.Enter();
		caf.OpenMainMenu();
		var sheet = caf.MainFrame!.Children.Single( c => c.Class == "DPropertySheet" );
		Assert.Equal( new[] { "Installed Addons", "Info and Help", "Message Log", "About" }, ( (DPropertySheet)sheet ).Items.Select( x => x.Name ).Where( n => n != "Server Settings" ) );
		Assert.Equal( "Custom Addon Framework Main Menu", caf.MainFrame.Title );
	}
}

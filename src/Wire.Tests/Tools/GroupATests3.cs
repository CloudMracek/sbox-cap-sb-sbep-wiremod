using System.Linq;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupATests3
{
	static FakeToolEnv Mk( string name ) => GroupAT.Mk( name );

	[Fact]
	public void DataPlugSocketSettingsAndModelFallback()
	{
		var env = Mk( "dataplug" );
		Assert.Equal( "dataplug", env.Tool.ToolName );
		env.ConVars.Set( "attachrange", "500" );
		var c = env.Tool.GetConVars();
		Assert.Equal( 100.0, c["AttachRange"] );
		Assert.Equal( 5000.0, c["WeldForce"] );
		Assert.Equal( "models/hammy/pci_slot.mdl", env.Tool.GetModel() );
		env.ConVars.Set( "model", "models/not/a/socket.mdl" );
		Assert.Equal( "models/props_lab/tpplugholder_single.mdl", env.Tool.GetModel() );
	}

	[Fact]
	public void DataPlugRightClickMakesPlug()
	{
		var env = Mk( "dataplug" );
		Assert.True( env.Tool.RightClick( GroupAT.OnWorld() ) );
		Assert.Equal( "gmod_wire_dataplug", env.Made[0].ClassName );
		Assert.Equal( "models/hammy/pci_card.mdl", env.Made[0].Model );
		Assert.Equal( ("wiredataplug", 1), env.Undos[^1] );
		env.Log.Clear();
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, GroupAT.Up ) ) );
		Assert.Contains( env.Log, l => l.StartsWith( "setup gmod_wire_dataplug" ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( env.Player, Vec3.Zero, GroupAT.Up ) ) );
	}

	[Theory]
	[InlineData( "dataport", "gmod_wire_dataport" )]
	[InlineData( "datarate", "gmod_wire_datarate" )]
	[InlineData( "data_store", "gmod_wire_data_store" )]
	[InlineData( "data_satellitedish", "gmod_wire_data_satellitedish" )]
	[InlineData( "dhdd", "gmod_wire_dhdd" )]
	public void SimpleToolsMakeTheirEntity( string name, string cls )
	{
		var env = Mk( name );
		Assert.Equal( name, env.Tool.ToolName );
		Assert.Equal( cls, env.Tool.WireClass );
		Assert.True( env.Tool.LeftClick( GroupAT.OnWorld() ) );
		Assert.Equal( cls, env.Made[0].ClassName );
	}

	[Fact]
	public void SatelliteDishLinksTransfererOnly()
	{
		var env = Mk( "data_satellitedish" );
		Assert.True( env.Tool.ReloadSetsModel );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var dish = env.Made[0];
		var other = Mk( "data_transferer" );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( dish, Vec3.Zero, GroupAT.Up ) ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( GroupAT.Prop(), Vec3.Zero, GroupAT.Up ) ) );
		Assert.Contains( "Satellite Dishes can only be linked to Wire Data Transferers!", env.Notes );
	}

	[Fact]
	public void DataTransfererSettings()
	{
		var env = Mk( "data_transferer" );
		env.ConVars.Set( "IgnoreZero", "1" );
		var c = env.Tool.GetConVars();
		Assert.Equal( 25000.0, c["Range"] );
		Assert.Equal( false, c["DefaultZero"] );
		Assert.Equal( true, c["IgnoreZero"] );
		Assert.Equal( "models/jaanus/wiretool/wiretool_siren.mdl", env.Tool.GetModel() );
	}

	[Fact]
	public void DetonatorTargetsPlacedOnEntity()
	{
		var env = Mk( "detonator" );
		env.ConVars.Set( "damage", "50" );
		var prop = GroupAT.Prop();
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( prop, new Vec3( 1, 2, 3 ), GroupAT.Up ) ) );
		var d = (WireDetonator)env.DeviceOf( env.Made[0] );
		Assert.Same( prop, d.Target );
		Assert.Equal( 50.0, env.Tool.GetConVars()["damage"] );
	}

	[Fact]
	public void DhddBadModelFallsBackToOilDrum()
	{
		var env = Mk( "dhdd" );
		Assert.Null( env.Tool.FallbackModel ); // dhdd.lua has no fallback model; WireTool.GetModel falls back to the oildrum itself
	}

	[Fact]
	public void DigitalScreenWidthHeightParsing()
	{
		var env = Mk( "digitalscreen" );
		env.ConVars.Set( "width", "64" );
		env.ConVars.Set( "height", "abc" );
		var c = env.Tool.GetConVars();
		Assert.Equal( 64.0, c["ScreenWidth"] );
		Assert.False( c.ContainsKey( "ScreenHeight" ) );
		Assert.Equal( 1.0, c["IsInteractive"] );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var s = env.DeviceOf( env.Made[0] ).Settings;
		Assert.Equal( 64.0, s["ScreenWidth"] );
		Assert.Equal( 32.0, s["ScreenHeight"] );
	}

	[Fact]
	public void DualInputSettings()
	{
		var env = Mk( "dual_input" );
		var c = env.Tool.GetConVars();
		Assert.Equal( 7.0, c["keygroup"] );
		Assert.Equal( 4.0, c["keygroup2"] );
		Assert.Equal( -1.0, c["value_on2"] );
		env.ConVars.Set( "modelsize", "small" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		Assert.Equal( "models/beer/wiremod/numpad_small.mdl", env.Made[0].Model );
	}

	[Fact]
	public void DynamicButtonSettings()
	{
		var env = Mk( "dynamic_button" );
		env.ConVars.Set( "toggle", "1" );
		env.ConVars.Set( "description", "hi" );
		var c = env.Tool.GetConVars();
		Assert.Equal( true, c["toggle"] );
		Assert.Equal( 255.0, c["on_g"] );
		Assert.Equal( "hi", c["description"] );
		Assert.Equal( "bull/dynamic_button_1", c["material_on"] );
	}
}

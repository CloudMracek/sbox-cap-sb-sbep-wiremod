using System.Linq;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupBTests4
{
	[Fact]
	public void HoloEmitterLinkFlow()
	{
		var env = GBT.Mk( "holoemitter" );
		Assert.Equal( "holoemitter", env.Tool.ToolName );
		var ctl = GBT.Spawn( env );
		var he = (WireHoloEmitter)env.DeviceOf( ctl );
		var target = GBT.Prop( 100 );
		Assert.False( env.Tool.RightClick( GBT.Hit( target ) ) );
		Assert.Equal( "That's not a holoemitter.", env.Player.Chat.Last() );
		Assert.True( env.Tool.RightClick( GBT.Hit( ctl ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.False( env.Tool.Reload( GBT.Hit( ctl ) ) ); // cancels
		Assert.Equal( 0, env.Tool.Stage );
		env.Tool.RightClick( GBT.Hit( ctl ) );
		Assert.True( env.Tool.RightClick( GBT.Hit( target ) ) );
		Assert.Same( target, he.LinkedEntity );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.StartsWith( "Holoemitter linked to entity (", env.Player.Chat.Last() );
		// second pass on the world (or itself) unlinks
		env.Tool.RightClick( GBT.Hit( ctl ) );
		Assert.True( env.Tool.RightClick( GBT.Hit( GBT.World() ) ) );
		Assert.Null( he.LinkedEntity );
		Assert.Equal( "Holoemitter unlinked.", env.Player.Chat.Last() );
	}

	[Fact]
	public void HoloGridUseGpsAndLinkingButNoReload()
	{
		var env = GBT.Mk( "hologrid" );
		Assert.Equal( "hologrid", env.Tool.ToolName );
		Assert.Equal( false, env.Tool.GetConVars()["usegps"] );
		env.ConVars.Set( "usegps", "1" );
		Assert.Equal( true, env.Tool.GetConVars()["usegps"] );
		var grid = GBT.Spawn( env );
		Assert.IsType<GmodWireHologrid>( ((WireEntDevice)env.DeviceOf( grid )).Scripted );
		Assert.False( env.Tool.RightClick( GBT.Hit( GBT.Prop( 101 ) ) ) );
		Assert.Equal( "That's not a holoemitter.", env.Player.Chat.Last() );
		// the Lua TOOL.Reload is dot-defined and errors out: nothing happens
		Assert.False( env.Tool.Reload( GBT.Hit( grid ) ) );
		Assert.Equal( 0, env.Tool.Stage );
	}

	[Fact]
	public void HoverballClampsAngleAndGhostMin()
	{
		var env = GBT.Mk( "hoverball" );
		Assert.Equal( "hoverball", env.Tool.ToolName );
		Assert.Equal( 30, env.Tool.MaxDefault );
		env.ConVars.Set( "resistance", "50" );
		env.ConVars.Set( "strength", "0" );
		env.ConVars.Set( "speed", "3" );
		env.ConVars.Set( "starton", "2" ); // only exactly 1 is true
		var s = env.Tool.GetConVars();
		Assert.Equal( 20.0, s["resistance"] );
		Assert.Equal( 0.1, s["strength"] );
		Assert.Equal( 3.0, s["speed"] );
		Assert.Equal( false, s["starton"] );
		env.ConVars.Set( "starton", "1" );
		Assert.Equal( true, env.Tool.GetConVars()["starton"] );
		Assert.Equal( new Ang( 0, 0, 0 ), env.Tool.GetAngle( GBT.Hit( GBT.World() ) ) );
		var e = GBT.Spawn( env );
		Assert.IsType<WireHoverball>( env.DeviceOf( e ) );
		Assert.Equal( new Vec3( 0, 0, 8 ), env.Tool.PlacePos( e, GBT.Hit( GBT.World() ) ) ); // -8 on the world
		Assert.Equal( new Vec3( 0, 0, 0 ), env.Tool.PlacePos( e, GBT.Hit( GBT.Prop( 102 ) ) ) );
	}

	[Fact]
	public void IgniterSettings()
	{
		var env = GBT.Mk( "igniter" );
		Assert.Equal( "igniter", env.Tool.ToolName );
		var s = env.Tool.GetConVars();
		Assert.Equal( false, s["TargetPlayers"] );
		Assert.Equal( 2048.0, s["Range"] );
		env.ConVars.Set( "trgply", "1" );
		env.ConVars.Set( "range", "300" );
		var e = GBT.Spawn( env );
		var ig = (WireIgniter)env.DeviceOf( e );
		Assert.True( ig.TargetPlayers );
		Assert.Equal( 300, ig.BeamLength );
	}

	[Fact]
	public void IndicatorClampsStoresMaterialAndHandlesClockModels()
	{
		var env = GBT.Mk( "indicator" );
		Assert.Equal( "indicator", env.Tool.ToolName );
		Assert.Equal( 21, env.Tool.MaxDefault );
		env.ConVars.Set( "ar", "300" );
		env.ConVars.Set( "bg", "-5" );
		var s = env.Tool.GetConVars();
		Assert.Equal( 255.0, s["ar"] );
		Assert.Equal( 0.0, s["bg"] );
		Assert.Equal( 1.0, s["b"] );
		var e = GBT.Spawn( env );
		var ind = (WireIndicator)env.DeviceOf( e );
		Assert.Equal( 255, ind.Ar );
		Assert.Equal( 0, ind.Bg );
		var m = Assert.Single( env.Modifiers );
		Assert.Equal( "material", m.Name );
		Assert.Equal( "models/debug/debugwhite", m.Data["MaterialOverride"] );
		// default: the pitch is raised by 90; the clock models roll by rotate90 * 90 and use OBBMins.x
		Assert.Equal( 360.0, env.Tool.GetAngle( GBT.Hit( GBT.World() ) ).P );
		env.ConVars.Set( "model", "models/segment.mdl" );
		env.ConVars.Set( "rotate90", "1" );
		Assert.Equal( 90.0, env.Tool.GetAngle( GBT.Hit( GBT.World() ) ).R );
		Assert.Equal( new Vec3( 0, 0, 1 ), env.Tool.PlacePos( e, GBT.Hit( GBT.World() ) ) ); // OBBMins.x is -1
	}
}

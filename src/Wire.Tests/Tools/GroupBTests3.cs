using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupBTests3
{
	[Fact]
	public void GpsUsesModelSizeVariants()
	{
		var env = GBT.Mk( "gps" );
		Assert.Equal( "gps", env.Tool.ToolName );
		Assert.Equal( "GPSs", env.Tool.PluralName );
		Assert.Equal( 10, env.Tool.MaxDefault );
		Assert.Equal( "models/beer/wiremod/gps.mdl", env.Tool.GetModel() );
		env.ConVars.Set( "modelsize", "mini" );
		// the size goes before the extension first, then before the file name
		Assert.Equal( "models/beer/wiremod/gps_mini.mdl", env.Tool.GetModel() );
		Assert.IsType<GmodWireGps>( ((WireEntDevice)env.DeviceOf( GBT.Spawn( env ) )).Scripted );
		// validity is cached per tool, so use a fresh one for the fallback variant
		var env2 = GBT.Mk( "gps" );
		env2.BadModels.Add( "models/beer/wiremod/gps_mini.mdl" );
		env2.ConVars.Set( "modelsize", "mini" );
		Assert.Equal( "models/beer/wiremod/mini_gps.mdl", env2.Tool.GetModel() );
	}

	[Fact]
	public void GpuLibSwitcherRefusesLeftClickOnItselfAndLinksAScreen()
	{
		var env = GBT.Mk( "gpulib_switcher" );
		Assert.Equal( "gpulib_switcher", env.Tool.ToolName );
		Assert.Equal( "gmod_wire_gpulib_controller", env.Tool.WireClass );
		Assert.Equal( "screen", env.Tool.LinkedName );
		var ctl = GBT.Spawn( env );
		Assert.False( env.Tool.LeftClick( GBT.Hit( ctl ) ) ); // NoLeftOnClass
		Assert.Single( env.Made );
		var gl = (WireGpuLibController)env.DeviceOf( ctl );
		var screen = GBT.Prop( 90 );
		Assert.True( env.Tool.RightClick( GBT.Hit( ctl ) ) );
		Assert.True( env.Tool.RightClick( GBT.Hit( screen ) ) );
		Assert.Same( screen, gl.Screen );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.True( env.Tool.Reload( GBT.Hit( ctl ) ) );
		Assert.Null( gl.Screen );
		Assert.Equal( "Unlinked GPULib Switcher", env.Notes[^1] );
	}

	[Fact]
	public void GrabberSettingsAndPropLink()
	{
		var env = GBT.Mk( "grabber" );
		Assert.Equal( "grabber", env.Tool.ToolName );
		var s = env.Tool.GetConVars();
		Assert.Equal( 100.0, s["Range"] );
		Assert.Equal( true, s["Gravity"] );
		env.ConVars.Set( "Range", "500" );
		env.ConVars.Set( "Gravity", "0" );
		var ctl = GBT.Spawn( env );
		var g = (WireGrabber)env.DeviceOf( ctl );
		Assert.Equal( 500.0, g.Settings["Range"] );
		Assert.Equal( false, g.Settings["Gravity"] );
		var prop = GBT.Prop( 91 );
		env.Tool.RightClick( GBT.Hit( ctl ) );
		Assert.True( env.Tool.RightClick( GBT.Hit( prop ) ) );
		Assert.Same( prop, g.ExtraProp );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.Equal( new Vec3( 0, 0, 3 ), env.Tool.PlacePos( ctl, GBT.Hit( GBT.World() ) ) );
		env.ConVars.Set( "model", "models/jaanus/wiretool/wiretool_grabber_forcer.mdl" );
		Assert.Equal( new Vec3( 0, 0, -17 ), env.Tool.PlacePos( ctl, GBT.Hit( GBT.World() ) ) );
	}

	[Fact]
	public void GraphicsTabletDataTablesAndFlatPlacement()
	{
		var env = GBT.Mk( "graphics_tablet" );
		Assert.Equal( "graphics_tablet", env.Tool.ToolName );
		var dt = env.Tool.GetDataTables();
		Assert.Equal( true, dt["DrawBackground"] );
		Assert.Equal( false, dt["CursorMode"] );
		env.ConVars.Set( "outmode", "1" );
		env.ConVars.Set( "draw_background", "0" );
		dt = env.Tool.GetDataTables();
		Assert.Equal( false, dt["DrawBackground"] );
		Assert.Equal( true, dt["CursorMode"] );
		var e = GBT.Spawn( env );
		Assert.IsType<WireGraphicsTablet>( env.DeviceOf( e ) );
		// createflat 1 and no pcb/hunter model: no extra pitch, and the device sits at HitPos + normal * OBBMaxs.x
		Assert.Contains( "make gmod_wire_graphics_tablet models/kobilica/wiremonitorbig.mdl pos=0 0 0 ang=270 0 0", env.Log );
		Assert.Equal( new Vec3( 0, 0, 4 ), e.Pos );
	}

	[Fact]
	public void GyroscopeOut180()
	{
		var env = GBT.Mk( "gyroscope" );
		Assert.Equal( "gyroscope", env.Tool.ToolName );
		Assert.Equal( false, env.Tool.GetConVars()["out180"] );
		env.ConVars.Set( "out180", "1" );
		var e = GBT.Spawn( env );
		Assert.True( ((GmodWireGyroscope)((WireEntDevice)env.DeviceOf( e )).Scripted!).GetOut180() );
		env.ConVars.Set( "out180", "0" );
		Assert.True( env.Tool.LeftClick( GBT.Hit( e ) ) ); // update in place
		Assert.False( ((GmodWireGyroscope)((WireEntDevice)env.DeviceOf( e )).Scripted!).GetOut180() );
		Assert.Single( env.Made );
	}
}

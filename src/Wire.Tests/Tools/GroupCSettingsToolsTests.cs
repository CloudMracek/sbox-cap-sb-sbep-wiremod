using System.Collections.Generic;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>Group C stools that only translate convars to a device's settings (and spawn it).</summary>
public class GroupCSettingsToolsTests
{
	static FakeToolEnv Mk( string name ) => new( ToolRegistry.Create( name )! );
	static readonly Vec3 Up = new( 0, 0, 1 );
	static FakeEntity World() => new( 0, "worldspawn" ) { World = true };

	/// <summary>Left click on the floor: the made entity and its device.</summary>
	static (FakeEntity Ent, WireDevice Dev) Spawn( FakeToolEnv env )
	{
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( World(), new Vec3( 10, 20, 30 ), Up ) ) );
		var e = Assert.Single( env.Made );
		return (e, env.DeviceOf( e ));
	}

	[Fact]
	public void LeverMinMaxAndFixedModel()
	{
		var env = Mk( "lever" );
		Assert.Equal( "lever", env.Tool.ToolName );
		env.ConVars.Set( "min", "-3" );
		env.ConVars.Set( "max", "7.5" );
		var s = env.Tool.GetConVars();
		Assert.Equal( -3.0, s["Min"] );
		Assert.Equal( 7.5, s["Max"] );
		var (e, dev) = Spawn( env );
		Assert.Equal( "models/props_wasteland/tram_leverbase01.mdl", e.Model );
		var lever = Assert.IsType<WireLever>( dev );
		Assert.Equal( -3, lever.Min );
		Assert.Equal( 7.5, lever.Max );
	}

	[Fact]
	public void NumpadAndOutputKeys()
	{
		var env = Mk( "numpad" );
		Assert.Equal( "numpad", env.Tool.ToolName );
		// toggle is "== 1", not "~= 0"
		env.ConVars.Set( "toggle", "2" );
		Assert.Equal( false, env.Tool.GetConVars()["toggle"] );
		env.ConVars.Set( "toggle", "1" );
		env.ConVars.Set( "value_on", "9" );
		var s = env.Tool.GetConVars();
		Assert.Equal( true, s["toggle"] );
		Assert.Equal( 0.0, s["value_off"] );
		Assert.Equal( 9.0, s["value_on"] );
		var (_, dev) = Spawn( env );
		Assert.Equal( true, Assert.IsType<GmodWireNumpad>( Assert.IsType<WireEntDevice>( dev ).Scripted ).toggle );

		var o = Mk( "output" );
		Assert.Equal( "output", o.Tool.ToolName );
		o.ConVars.Set( "keygroup", "5" );
		Assert.Equal( 5.0, o.Tool.GetConVars()["key"] );
		Assert.IsType<GmodWireOutput>( Assert.IsType<WireEntDevice>( Spawn( o ).Dev ).Scripted );
	}

	[Fact]
	public void PainterAndMaterializerPassStringAndRange()
	{
		var p = Mk( "painter" );
		Assert.Equal( "painter", p.Tool.ToolName );
		p.ConVars.Set( "decal", "Smallscorch" );
		p.ConVars.Set( "range", "100" );
		var s = p.Tool.GetConVars();
		Assert.Equal( "Smallscorch", s["Decal"] );
		Assert.Equal( 100.0, s["Range"] );
		var painter = Assert.IsType<WirePainter>( Spawn( p ).Dev );
		Assert.Equal( 100, painter.BeamLength );

		var m = Mk( "materializer" );
		Assert.Equal( "materializer", m.Tool.ToolName );
		Assert.Equal( "debug/env_cubemap_model", m.Tool.GetConVars()["Material"] );
		m.ConVars.Set( "material", "models/wireframe" );
		var mat = Assert.IsType<WireMaterializer>( Spawn( m ).Dev );
		Assert.Equal( "models/wireframe", mat.Material );
		Assert.Equal( 2048, mat.BeamLength );
	}

	[Fact]
	public void NailerForceLimitAndBeam()
	{
		var env = Mk( "nailer" );
		Assert.Equal( "nailer", env.Tool.ToolName );
		env.ConVars.Set( "forcelim", "500" );
		env.ConVars.Set( "beam", "0" );
		var s = env.Tool.GetConVars();
		Assert.Equal( 500.0, s["Flim"] );
		Assert.Equal( 100.0, s["Range"] );
		Assert.Equal( false, s["ShowBeam"] );
		var n = Assert.IsType<WireNailer>( Spawn( env ).Dev );
		Assert.Equal( 500, n.Flim );
		Assert.False( n.ShowBeam );
	}

	[Fact]
	public void RadioChannelIsAStringAndSecureABool()
	{
		var env = Mk( "radio" );
		Assert.Equal( "radio", env.Tool.ToolName );
		env.ConVars.Set( "channel", "42" );
		env.ConVars.Set( "secure", "1" );
		var s = env.Tool.GetConVars();
		Assert.Equal( "42", s["Channel"] );
		Assert.Equal( 4.0, s["values"] );
		Assert.Equal( true, s["Secure"] );
		var radio = Assert.IsType<GmodWireRadio>( Assert.IsType<WireEntDevice>( Spawn( env ).Dev ).Scripted );
		Assert.True( radio.Secure );
		Assert.Equal( 4.0, radio.values );
	}

	[Fact]
	public void RangerFlagsAreNonZeroTests()
	{
		var env = Mk( "ranger" );
		Assert.Equal( "ranger", env.Tool.ToolName );
		env.ConVars.Set( "range", "800" );
		env.ConVars.Set( "default_zero", "0" );
		env.ConVars.Set( "out_pos", "3" );
		var s = env.Tool.GetConVars();
		Assert.Equal( 800.0, s["range"] );
		Assert.Equal( false, s["default_zero"] );
		Assert.Equal( true, s["show_beam"] );
		Assert.Equal( true, s["out_pos"] );
		Assert.Equal( true, s["out_dist"] );
		Assert.Equal( false, s["hires"] );
		var r = Assert.IsType<WireRanger>( Spawn( env ).Dev );
		Assert.Equal( 800, r.BeamLength );
		Assert.True( r.OutPos );
		Assert.False( r.DefaultZero );
	}

	[Fact]
	public void RelayKeysAndPoles()
	{
		var env = Mk( "relay" );
		Assert.Equal( "relay", env.Tool.ToolName );
		env.ConVars.Set( "keygroup3", "9" );
		env.ConVars.Set( "poles", "2" );
		env.ConVars.Set( "nokey", "1" );
		var s = env.Tool.GetConVars();
		Assert.Equal( 1.0, s["keygroup1"] );
		Assert.Equal( 9.0, s["keygroup3"] );
		Assert.Equal( 0.0, s["keygroupoff"] );
		Assert.Equal( true, s["toggle"] );
		Assert.Equal( true, s["nokey"] );
		Assert.Equal( 2.0, s["poles"] );
		var relay = Assert.IsType<GmodWireRelay>( Assert.IsType<WireEntDevice>( Spawn( env ).Dev ).Scripted );
		Assert.Equal( 2.0, relay.poles );
		Assert.Equal( 2.0, relay.throws );
	}

	[Fact]
	public void RtCameraAndScreenPassTheirStrings()
	{
		var c = Mk( "rt_camera" );
		Assert.Equal( "rt_camera", c.Tool.ToolName );
		c.ConVars.Set( "default_fov", "60" );
		Assert.Equal( 60.0, c.Tool.GetConVars()["CamFOV"] );
		Assert.Equal( 60, Assert.IsType<WireRtCamera>( Spawn( c ).Dev ).CamFOV );

		var s = Mk( "rt_screen" );
		Assert.Equal( "rt_screen", s.Tool.ToolName );
		Assert.Equal( "normal", s.Tool.GetConVars()["ScreenMaterial"] );
		s.ConVars.Set( "screenmaterial", "green" );
		Assert.Equal( "green", s.Tool.GetConVars()["ScreenMaterial"] );
		Assert.Equal( "green", Assert.IsType<WireRtScreen>( Spawn( s ).Dev ).ScreenMaterial );
	}

	[Fact]
	public void SimpleExplosiveSettingsAndReloadCopiesModel()
	{
		var env = Mk( "simple_explosive" );
		Assert.Equal( "simple_explosive", env.Tool.ToolName );
		env.ConVars.Set( "trigger", "3" );
		env.ConVars.Set( "removeafter", "1" );
		var s = env.Tool.GetConVars();
		Assert.Equal( 3.0, s["key"] );
		Assert.Equal( 200.0, s["damage"] );
		Assert.Equal( true, s["removeafter"] );
		Assert.Equal( 300.0, s["radius"] );
		var (e, dev) = Spawn( env );
		var ex = Assert.IsType<WireSimpleExplosive>( dev );
		Assert.Equal( 3, ex.Key );
		Assert.True( ex.RemoveAfter );
		// reload: copies the model to the model convar of the tool
		var prop = new FakeEntity( 7, "prop_physics" ) { Model = "models/props_junk/gascan001a.mdl", Phys = new FakePhysics() };
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( prop, Vec3.Zero, Up ) ) );
		Assert.Contains( "convar wire_simple_explosive_model=models/props_junk/gascan001a.mdl", env.Log );
		Assert.Equal( "removeafter", "removeafter" );
		Assert.Equal( 1, env.Made.Count );
		Assert.NotNull( e );
	}

	[Fact]
	public void OscilloscopeInteractiveIsANumber()
	{
		var env = Mk( "oscilloscope" );
		Assert.Equal( "oscilloscope", env.Tool.ToolName );
		Assert.Equal( 1.0, env.Tool.GetConVars()["IsInteractive"] );
		env.ConVars.Set( "interactive", "0" );
		Assert.Equal( 0.0, env.Tool.GetConVars()["IsInteractive"] );
		Assert.IsType<WireOscilloscope>( Spawn( env ).Dev );
	}

	[Fact]
	public void ScreenSettingsAreNetworkVarsTested_EqualsOne()
	{
		var env = Mk( "screen" );
		Assert.Equal( "screen", env.Tool.ToolName );
		Assert.Empty( env.Tool.GetConVars() );
		env.ConVars.Set( "singlevalue", "1" );
		env.ConVars.Set( "texta", "Speed" );
		env.ConVars.Set( "floor", "2" ); // "== 1" only
		var d = env.Tool.GetDataTables();
		Assert.Equal( true, d["SingleValue"] );
		Assert.Equal( true, d["SingleBigFont"] );
		Assert.Equal( "Speed", d["TextA"] );
		Assert.Equal( "Value B", d["TextB"] );
		Assert.Equal( false, d["Floor"] );
		Assert.Equal( false, d["FormatTime"] );
		Assert.IsType<WireScreen>( Spawn( env ).Dev );
	}

	[Fact]
	public void PlainToolsSpawnTheirDevice()
	{
		var las = Mk( "las_receiver" );
		Assert.Equal( "las_receiver", las.Tool.ToolName );
		Assert.Equal( "models/jaanus/wiretool/wiretool_range.mdl", Spawn( las ).Ent.Model );

		var loc = Mk( "locator" );
		Assert.Equal( "locator", loc.Tool.ToolName );
		var (e, dev) = Spawn( loc );
		Assert.Equal( "gmod_wire_locator", dev.ClassName );
		// createflat = 1 and the model is not a pcb/hunter model: placed along the surface by OBBMaxs.x (4) with the surface angle
		Assert.Equal( new Vec3( 10, 20, 34 ), e.Pos );
		Assert.Equal( 30, loc.Tool.MaxDefault );
	}

	[Fact]
	public void PixelRefusesLeftClickOnItself()
	{
		var env = Mk( "pixel" );
		Assert.Equal( "pixel", env.Tool.ToolName );
		var (e, _) = Spawn( env );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( e, Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
		Assert.DoesNotContain( "setup gmod_wire_pixel", env.Log );
	}
}

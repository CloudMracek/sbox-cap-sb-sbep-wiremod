using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupDTests2
{
	static readonly Vec3 Up = new( 0, 0, 1 );
	static FakeEntity WorldEnt() => new( 0, "worldspawn" ) { World = true };

	[Fact]
	public void TextEntryLinksAndClearsAVehicle()
	{
		var env = new DEnv( "textentry" );
		Assert.Equal( "textentry", env.Tool.ToolName );
		Assert.Equal( true, env.Tool.SingleLink );
		env.ConVars.Set( "hold", "0" );
		Assert.Equal( 0.0, env.Tool.GetConVars()["hold"] );
		Assert.Equal( 1.0, env.Tool.GetConVars()["disableuse"] );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var ctrl = Assert.Single( env.Made );
		var dev = Assert.IsType<WireTextEntry>( env.DeviceOf( ctrl ) );
		var car = new FakeEntity( 50, "prop_vehicle_jeep" ) { Vehicle = true };

		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( ctrl, Vec3.Zero, Up ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( car, Vec3.Zero, Up ) ) );
		Assert.Same( car, dev.Vehicle );
		Assert.Equal( 0, env.Tool.Stage ); // single link: back to stage 0

		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( ctrl, Vec3.Zero, Up ) ) );
		Assert.Null( dev.Vehicle );
		Assert.Contains( "All entities unlinked from the Text Entry", env.Inner.Notes );
		// a non-vehicle is refused with the entity's message
		env.Tool.RightClick( FakeToolEnv.Hit( ctrl, Vec3.Zero, Up ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( new FakeEntity( 51, "prop_physics" ), Vec3.Zero, Up ) ) );
		Assert.Contains( "Entity must be a vehicle", env.Inner.Notes );
	}

	[Fact]
	public void TextReceiverSettingsAndCopy()
	{
		var env = new DEnv( "textreceiver" );
		Assert.Equal( "textreceiver", env.Tool.ToolName );
		var d = env.Tool.GetConVars();
		Assert.Equal( true, d["CaseInsensitive"] );
		Assert.Equal( false, d["UseLuaPatterns"] );
		Assert.Equal( "Hello World", d["Matches"] );

		env.ConVars.Set( "num_matches", "2" );
		env.ConVars.Set( "match1", "a" );
		env.ConVars.Set( "match2", "b" );
		env.ConVars.Set( "match3", "ignored" );
		env.ConVars.Set( "case_insensitive", "0" );
		env.ConVars.Set( "use_lua_patterns", "1" );
		d = env.Tool.GetConVars();
		Assert.Equal( "a\nb", d["Matches"] );
		Assert.Equal( false, d["CaseInsensitive"] );
		Assert.Equal( true, d["UseLuaPatterns"] );

		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		var dev = Assert.IsType<WireTextReceiver>( env.DeviceOf( e ) );
		Assert.True( dev.UseLuaPatterns );
		Assert.False( dev.CaseInsensitive );
		Assert.Equal( new[] { "a", "b" }, dev.Matches );

		// right click copies the settings of the device into the convars; the Lua returns nil
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, Up ) ) );
		Assert.Contains( "convar wire_textreceiver_use_lua_patterns=1", env.Log );
		Assert.Contains( "convar wire_textreceiver_case_insensitive=0", env.Log );
		Assert.Contains( "convar wire_textreceiver_match1=a", env.Log );
		Assert.Contains( "convar wire_textreceiver_match2=b", env.Log );
		Assert.DoesNotContain( "convar wire_textreceiver_match3=", env.Log.ConvertAll( l => l.Length > 33 ? l.Substring( 0, 33 ) : l ) );
		Assert.Contains( "Text receiver settings copied.", env.Player.Chat );

		env.ConVars.Set( "num_matches", "0" );
		Assert.Equal( "", env.Tool.GetConVars()["Matches"] );
	}

	[Fact]
	public void TextScreenSettingsAndCopy()
	{
		var env = new DEnv( "textscreen" );
		Assert.Equal( "textscreen", env.Tool.ToolName );
		env.ConVars.Set( "text", "hi" );
		env.ConVars.Set( "tsize", "12" );
		env.ConVars.Set( "tred", "300" );
		env.ConVars.Set( "tgreen", "-5" );
		env.ConVars.Set( "tblue", "100" );
		env.ConVars.Set( "tbgred", "7" );
		var d = env.Tool.GetConVars();
		Assert.Equal( "hi", d["text"] );
		Assert.Equal( 4.0, d["chrPerLine"] ); // 16 - tsize
		Assert.Equal( 1.0, d["textJust"] );
		Assert.Equal( "Arial", d["tfont"] );
		Assert.Equal( 255.0, d["fgr"] ); // clamped
		Assert.Equal( 0.0, d["fgg"] );
		Assert.Equal( 100.0, d["fgb"] );
		Assert.Equal( 7.0, d["bgr"] );

		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		var dev = Assert.IsType<WireTextScreen>( env.DeviceOf( e ) );
		Assert.Equal( "hi", dev.Text );
		Assert.Equal( 4, dev.CharsPerLine );

		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, Up ) ) );
		Assert.Contains( "convar wire_textscreen_text=hi", env.Log );
		Assert.Contains( "convar wire_textscreen_tsize=12", env.Log );
		Assert.Contains( "convar wire_textscreen_tred=255", env.Log );
		Assert.Contains( "convar wire_textscreen_tgreen=0", env.Log );
		Assert.Contains( "convar wire_textscreen_tfont=Arial", env.Log );
		Assert.Contains( "convar wire_textscreen_tbgred=7", env.Log );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( env.Player, Vec3.Zero, Up ) ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
	}

	[Fact]
	public void ThrusterSettings()
	{
		var env = new DEnv( "thruster" );
		Assert.Equal( "thruster", env.Tool.ToolName );
		var d = env.Tool.GetConVars();
		Assert.Equal( 1500.0, d["force"] );
		Assert.Equal( 0.0, d["force_min"] );
		Assert.Equal( 10000.0, d["force_max"] );
		Assert.Equal( "fire", d["oweffect"] );
		Assert.Equal( "same", d["uweffect"] );
		Assert.Equal( true, d["owater"] );
		Assert.Equal( true, d["bidir"] );
		Assert.Equal( "", d["soundname"] );
		env.ConVars.Set( "force", "2000" );
		env.ConVars.Set( "bidir", "0" );
		env.ConVars.Set( "soundname", "ambient/fire.wav" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "models/props_c17/lampShade001a.mdl", e.Model );
		var s = env.DeviceOf( e ).Settings;
		Assert.Equal( 2000.0, s["force"] );
		Assert.Equal( false, s["bidir"] );
		Assert.Equal( "ambient/fire.wav", s["soundname"] );
	}

	[Fact]
	public void TrailPassesTheMaterialAndFallsBackToTheRangeModel()
	{
		var env = new DEnv( "trail" );
		Assert.Equal( "trail", env.Tool.ToolName );
		Assert.Equal( "", env.Tool.GetConVars()["Material"] );
		env.ConVars.Set( "material", "trails/laser" );
		Assert.Equal( "trails/laser", env.Tool.GetConVars()["Material"] );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( WorldEnt(), Vec3.Zero, Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( "gmod_wire_trail", e.ClassName );
		// no model convar: the tool's own model
		Assert.Equal( "models/jaanus/wiretool/wiretool_range.mdl", e.Model );
	}
}

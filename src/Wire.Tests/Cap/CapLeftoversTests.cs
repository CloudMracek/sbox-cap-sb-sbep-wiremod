using System.Collections.Generic;
using Wire.Cap.Dakara;
using Wire.Cap.E2;
using Wire.Cap.Settings;
using Wire.Gmod;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>autorun/stargate.lua, cl_stargate.lua, ship_settings.lua, dakara_wave.lua and the data files of the CAP leftovers.</summary>
public class CapLeftoversTests
{
	static GmodWorld World()
	{
		var w = new WireWorld();
		w.Game = new FakeWorld(); w.TickInterval = 0.05;
		var gw = GmodWorld.For( w );
		gw.Enter();
		return gw;
	}

	[Theory]
	[InlineData( "", "0" )]
	[InlineData( "12", "12" )]
	[InlineData( "Version 1.5.3", "1.5" )]
	[InlineData( "r 7", "7" )]
	public void ParseVersion_keeps_two_numbers(string text, string expected)
	{
		Assert.Equal( expected, StarGate.ParseVersion( text ) );
	}

	[Fact]
	public void Load_mounts_cap_res_req_and_the_data_files()
	{
		var gw = World();
		StarGate.Load();
		Assert.Equal( "42", gmfile.Read( "lua/cap_res_req.lua", "GAME" ) );
		Assert.True( gmfile.Exists( "lua/data/starfall/cap_shared/test_sg.lua", "GAME" ) );
		Assert.True( gmfile.Exists( "lua/data/expression2/cap_shared/glebqip/sgc_chat.lua", "GAME" ) );
		Assert.NotNull( gw );
	}

	[Fact]
	public void ClStargate_inserts_the_fonts_before_the_wire_ones_and_sets_descriptions()
	{
		var d = new Dictionary<string, string>();
		var fonts = new List<string> { "Roboto", "WireEGP_a", "WireEGP_b" };
		ClStargate.Run( d, fonts );
		Assert.Equal( new[] { "Roboto", "Stargate Address Glyphs SG1", "Stargate Address Glyphs Concept", "Stargate Address Glyphs U", "Stargate Address Glyphs Atl", "Anquietas", "Quiver", "WireEGP_a", "WireEGP_b" }, fonts );
		Assert.Equal( "Close stargate or abort dialling.", d["stargateClose"] );
		ClStargate.Run( null, fonts );
		Assert.Equal( 9, fonts.Count );
	}

	[Fact]
	public void DaedalusSettings_lists_the_keys_and_eight_rockets()
	{
		World();
		var p = new ToolPanel();
		ShipSettings.DaedalusSettings( p );
		Assert.Equal( 7 + 3 + 1 + 8, p.Panels.Count );
		var last = (SKeyboardKey)p.Panels[^1];
		Assert.Equal( "Daedalus", last.Layout );
		Assert.Equal( "8", last.Key );
	}

	[Fact]
	public void DakaraWave_is_registered_with_its_defaults()
	{
		var gw = World();
		DakaraWave.Register( gw );
		var wave = (DakaraWave)gw.Create( "dakara_wave" );
		Assert.Equal( 20000, wave.MaxRadius );
		Assert.Equal( 0.1, wave.cycleInterval );
		wave.Target = new List<string> { "prop_" };
		Assert.False( wave.IsEntityATarget( gw.Create( "dakara_wave" ) ) );
	}
}

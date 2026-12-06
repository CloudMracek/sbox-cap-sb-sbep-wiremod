using System.Linq;
using Wire.Cap.Stargate;
using Wire.Gmod;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>lua/stargate/client/menu.lua (Gmod/StarGateClientMenu.cs) and the help panels of lua/stargate/vgui/init.lua.</summary>
public class StarGateClientMenuTests
{
	static GmodWorld World()
	{
		var w = new WireWorld();
		w.Game = new FakeWorld(); w.TickInterval = 0.05;
		var gw = GmodWorld.For( w );
		gw.Enter();
		var ply = new FakePlayer( 1, "ply" ) { Pos = new Vec3( 0, 0, 0 ), HealthValue = 100 };
		( (FakeWorld)w.Game ).Players.Add( ply ); ( (FakeWorld)w.Game ).All.Add( ply );
		StargateVguiInit.Load();
		return gw;
	}

	[Fact]
	public void Visuals_need_the_master_switch_unless_ignored()
	{
		var gw = World();
		gw.ClientConVarDefaults["cl_stargate_dynlights"] = "1";
		gw.ClientConVarDefaults["cl_stargate_visualsmisc"] = "0";
		Assert.False( StarGate.VisualsMisc( "cl_stargate_dynlights" ) );
		Assert.True( StarGate.VisualsMisc( "cl_stargate_dynlights", true ) );
		Assert.True( StarGate.ConvarSetting( "cl_stargate_dynlights" ) );
		gw.ClientConVarDefaults["cl_stargate_visualsmisc"] = "1";
		Assert.True( StarGate.VisualsMisc( "cl_stargate_dynlights" ) );
	}

	[Fact]
	public void ResetDynamicLights_turns_the_lights_off_once_on_menu()
	{
		var gw = World();
		StarGate.LoadClientMenu();
		gw.ClientConVarDefaults["cl_zat_dynlights"] = "1";
		hook.Call( "PlayerBindPress", null, "+attack", true );
		Assert.Equal( "1", gw.ClientConVarDefaults["cl_zat_dynlights"] );
		hook.Call( "PlayerBindPress", null, "+menu", true );
		Assert.Equal( "0", gw.ClientConVarDefaults["cl_zat_dynlights"] );
		Assert.Equal( "0", gw.ClientConVarDefaults["cl_oribeam_dynlights"] );
		Assert.Equal( "1", gw.ClientConVarDefaults["cl_reset_dynamic_lights"] );
		gw.ClientConVarDefaults["cl_zat_dynlights"] = "1";
		hook.Call( "PlayerBindPress", null, "+menu", true ); // the hook removed itself
		Assert.Equal( "1", gw.ClientConVarDefaults["cl_zat_dynlights"] );
	}

	[Fact]
	public void Visual_master_switch_disables_the_listed_controls()
	{
		World();
		var p = new ToolPanel();
		p.Help( "old" );
		StarGate.WeaponVisualSettings( p );
		Assert.DoesNotContain( p.Controls, c => c.Data.TryGetValue( "Text", out var t ) && (string?)t == "old" ); // ClearControls
		var conf = p.Controls[0];
		Assert.Equal( "cl_stargate_visualsweapon", conf.Data["Command"] );
		var zat = p.Controls.Single( c => c.Data.TryGetValue( "Command", out var cmd ) && (string?)cmd == "cl_zat_dynlights" );
		var hud = p.Controls.Count( c => c.Type == "CheckBox" );
		Assert.Equal( 21, hud ); // the master switch and the 20 effect boxes (staff 4, zat 3, drone 1, nuke 5, overloader 3, asuran 2, dakara 2)
		conf.Toggle( false );
		Assert.True( zat.Disabled );
		Assert.Equal( "0", GmodWorld.Current.ClientConVarDefaults["cl_stargate_visualsweapon"] );
		conf.Toggle( true );
		Assert.False( zat.Disabled );
		Assert.Equal( SGLanguage.GetMessage( "vis_fps_high" ), zat.ToolTip );
	}

	[Fact]
	public void Misc_panel_has_the_reset_button_and_leaves_the_huds_switchable()
	{
		World();
		var p = new ToolPanel();
		StarGate.MiscVisualSettings( p );
		Assert.Equal( "Button", p.Controls[0].Type );
		Assert.Equal( "stargate_reset_menu", p.Controls[0].Data["Command"] );
		p.Controls[1].Toggle( false );
		var huds = p.Controls.Single( c => c.Data.TryGetValue( "Command", out var cmd ) && (string?)cmd == "cl_draw_huds" );
		Assert.False( huds.Disabled ); // not in the disable list
		var stool = p.Controls.Single( c => c.Type == "Help" && (string?)c.Data["Text"] == SGLanguage.GetMessage( "stool_cat" ) );
		Assert.True( stool.Disabled ); // the Help label is in it
	}

	[Fact]
	public void HasLatestVersion_warns_only_when_the_latest_is_newer()
	{
		World();
		var oldL = StarGate.LATEST_VERSION; var oldC = StarGate.CURRENT_VERSION;
		try
		{
			var p = new ToolPanel();
			StarGate.LATEST_VERSION = "481.5"; StarGate.CURRENT_VERSION = "481.4";
			StarGate.HasLatestVersion( p );
			Assert.Equal( 4, p.Controls.Count );
			Assert.Equal( new WireColor( 255, 0, 0, 255 ), p.Controls[1].TextColor );
			Assert.EndsWith( " 481.5", (string)p.Controls[2].Data["Text"]! );
			p = new ToolPanel();
			StarGate.LATEST_VERSION = 0.0; StarGate.CURRENT_VERSION = 0.0;
			StarGate.HasLatestVersion( p );
			Assert.Empty( p.Controls );
			StarGate.LATEST_VERSION = "481.5";
			Assert.Throws<LuaError>( () => StarGate.HasLatestVersion( p ) ); // string > number is the Lua error
		}
		finally { StarGate.LATEST_VERSION = oldL; StarGate.CURRENT_VERSION = oldC; }
	}

	[Fact]
	public void Update_check_without_internet_offers_the_internet_box()
	{
		World();
		var old = StarGate.HasInternet;
		try
		{
			StarGate.HasInternet = false;
			var p = new ToolPanel();
			StarGate.Update_Check( p );
			Assert.Contains( p.Controls, c => c.Type == "CheckBox" && (string?)c.Data["Command"] == "cl_has_internet" );
			Assert.Equal( 2, p.Panels.Count ); // the image and the donate button
			var donate = Assert.IsType<SHelpButton>( p.Panels[1] );
			Assert.Equal( StarGate.HTTP.DONATE, donate.URL );
			Assert.True( donate.Steam );
			Assert.Equal( "3.0 Unported License.", p.Controls[^1].Data["Text"] );
		}
		finally { StarGate.HasInternet = old; }
	}

	[Fact]
	public void Update_check_with_internet_marks_an_outdated_version()
	{
		World();
		var oldI = StarGate.HasInternet; var oldL = StarGate.LATEST_VERSION; var oldC = StarGate.CURRENT_VERSION;
		try
		{
			StarGate.HasInternet = true; StarGate.LATEST_VERSION = "482.1"; StarGate.CURRENT_VERSION = "481.1";
			var p = new ToolPanel();
			StarGate.Update_Check( p );
			var img = Assert.IsType<DImage>( p.Panels[2] );
			Assert.Equal( "gui/update_checker/cap_not", img.ImageName );
			StarGate.CURRENT_VERSION = "482.1";
			p = new ToolPanel();
			StarGate.Update_Check( p );
			Assert.Equal( "gui/update_checker/cap_is", ( (DImage)p.Panels[2] ).ImageName );
			Assert.Contains( p.Controls, c => c.TextColor == new WireColor( 0, 255, 0, 255 ) && ( (string)c.Data["Text"]! ).EndsWith( " 482.1 :)" ) );
		}
		finally { StarGate.HasInternet = oldI; StarGate.LATEST_VERSION = oldL; StarGate.CURRENT_VERSION = oldC; }
	}

	[Fact]
	public void CAP_Outdated_runs_with_the_GetAddonList_of_a_gmod13()
	{
		// a_gmod13.lua defines GetAddonList (the addons folder of GMod 13, none here), so the Lua does not error
		World();
		Assert.NotNull( Wire.Gmod.Gmod.GetAddonList );
		StarGate.CAP_Outdated();
	}

	[Fact]
	public void Help_button_opens_the_html_help_with_the_url_or_the_wiki_page()
	{
		World();
		var b = (SHelpButton)vgui.Create( "SHelpButton" );
		Assert.Equal( "Help", b.Topic );
		b.SetTopic( "#Topic" );
		b.SetHelp( "config/visual" );
		b.OnMousePressed( 107 );
		var help = Assert.IsType<SHTMLHelp>( vgui.Roots.Last( r => r is SHTMLHelp ) );
		Assert.Equal( "https://github.com/RafaelDeJongh/cap/wiki/config/visual", help.VGUI.HTML.Url );
		Assert.Equal( "Topic", help.VGUI.TitleLabel.GetText() );
		Assert.True( help.Popup );
		b.SetURL( "http://x" );
		b.OnMousePressed( 107 );
		Assert.True( help.Removed ); // the previous help frame goes
		var help2 = (SHTMLHelp)vgui.Roots.Last( r => r is SHTMLHelp );
		Assert.Equal( "http://x", help2.VGUI.HTML.Url );
		b.SetURL( "http://steam", true );
		gui.OpenedUrls.Clear();
		b.OnMousePressed( 107 );
		Assert.Equal( "http://steam", Assert.Single( gui.OpenedUrls ) );
	}

	[Fact]
	public void HSVToColor_converts_the_sectors()
	{
		Assert.Equal( new WireColor( 229, 0, 0, 255 ), Gmod.Gmod.HSVToColor( 0, 1, 0.9 ) );
		Assert.Equal( new WireColor( 0, 229, 0, 255 ), Gmod.Gmod.HSVToColor( 120, 1, 0.9 ) );
		Assert.Equal( new WireColor( 229, 229, 0, 255 ), Gmod.Gmod.HSVToColor( 60, 1, 0.9 ) );
	}
}

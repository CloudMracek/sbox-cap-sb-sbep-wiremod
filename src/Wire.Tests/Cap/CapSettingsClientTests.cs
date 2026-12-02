using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Settings;
using Wire.Cap.Vgui;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The client half of stargate/shared/cap_settings.lua: the stargate_settings command, _sg_convars, _sg_config and the panel they build.</summary>
public class CapSettingsClientTests
{
	static (GmodWorld gw, List<(string name, object?[] args)> sent, Entity ply) Client( bool admin = true )
	{
		var w = new WireWorld();
		w.Game = new FakeWorld(); w.TickInterval = 0.05;
		var gw = GmodWorld.For( w );
		gw.IsClient = true;
		gw.Enter();
		var fp = new FakePlayer( 1, "ply" ) { Pos = new Vec3( 0, 0, 0 ), HealthValue = 100, Admin = admin };
		( (FakeWorld)w.Game ).Players.Add( fp ); ( (FakeWorld)w.Game ).All.Add( fp );
		var ply = gw.Wrap( fp );
		gw.LocalPlayerProvider = () => ply;
		var sent = new List<(string, object?[])>();
		gw.OnNet += ( n, _, a ) => sent.Add( (n, a.ToArray()) );
		DMultiChoice.Register(); DOldNumSlider.Register(); DProperty_CapNumber.Register(); // the vgui files StargateMenus.Load registers on a client
		CapSettings.Load( gw );
		return (gw, sent, ply);
	}

	/// <summary>A _sg_convars mode 0 message with the convars given as (name, value, default).</summary>
	static void Open( GmodWorld gw, params (string n, int v, int d)[] c )
	{
		var a = new List<object?> { 0, c.Length };
		foreach ( var (n, v, d) in c ) { a.Add( n ); a.Add( v ); a.Add( d ); }
		gw.ReceiveNetClient( "_sg_convars", a.ToArray() );
	}

	static IEnumerable<Panel> All( Panel p ) => new[] { p }.Concat( p.Children.SelectMany( All ) );

	static Panel Root() => vgui.Roots.Last( c => c.Class == "EditablePanel" );

	[Fact]
	public void Settings_command_asks_the_server_for_the_convars()
	{
		var (gw, sent, ply) = Client();
		gw.RunConCommand( ply, "stargate_settings", new string[0] );
		var m = sent.Single( s => s.name == "_sg_convars" ).args;
		Assert.Equal( new object?[] { true }, m );
	}

	[Fact]
	public void Settings_command_of_a_non_admin_sends_nothing()
	{
		var (gw, sent, ply) = Client( false );
		gw.RunConCommand( ply, "stargate_settings", new string[0] );
		Assert.Empty( sent );
	}

	[Fact]
	public void Convars_message_opens_the_menu_with_five_tabs()
	{
		var (gw, sent, _) = Client();
		Open( gw, ("stargate_has_rd", 1, 0), ("stargate_protect", 1, 1), ("CAP_ioncannon_max", 3, 6) );
		var sheet = All( Root() ).OfType<DPropertySheet>().First();
		Assert.Equal( 5, sheet.Items.Count );
		var protect = All( Root() ).OfType<DCheckBoxLabel>().First( c => c.Label!.Text == SGLanguage.GetMessage( "stargate_menu_21" ) );
		Assert.False( protect.GetChecked() ); // flag 1: the convar 1 shows unchecked
		var slider = All( Root() ).OfType<DOldNumSlider>().First( s => s["ConvarID"] != null && s.Label.Text == SGLanguage.GetMessage( "stargate_cap_menu_04" ) );
		Assert.Equal( 3, slider.Wang.GetValue() );
	}

	[Fact]
	public void A_checkbox_sends_the_convar_and_inverts_the_flagged_ones()
	{
		var (gw, sent, _) = Client();
		Open( gw, ("stargate_has_rd", 1, 0), ("stargate_protect", 0, 0) );
		sent.Clear();
		var protect = All( Root() ).OfType<DCheckBoxLabel>().First( c => c.Label!.Text == SGLanguage.GetMessage( "stargate_menu_21" ) );
		protect.SetValue( false );
		var m = sent.Last( s => s.name == "_sg_convars" ).args;
		Assert.Equal( new object?[] { false, "stargate_protect", 1 }, m );
	}

	[Fact]
	public void A_non_admin_cannot_set_a_convar()
	{
		var (gw, sent, _) = Client( true );
		Open( gw, ("stargate_has_rd", 1, 0) );
		sent.Clear();
		var admin = false;
		gw.IsAdmin = _ => admin;
		var cb = All( Root() ).OfType<DCheckBoxLabel>().First( c => c.Label!.Text == SGLanguage.GetMessage( "stargate_menu_04" ) );
		cb.SetValue( true );
		Assert.Empty( sent );
	}

	[Fact]
	public void Mode_one_refreshes_the_limit_sliders_without_sending()
	{
		var (gw, sent, _) = Client();
		Open( gw, ("stargate_has_rd", 1, 0), ("CAP_ioncannon_max", 3, 6) );
		sent.Clear();
		gw.ReceiveNetClient( "_sg_convars", 1, 1, "CAP_ioncannon_max", 5 );
		var slider = All( Root() ).OfType<DOldNumSlider>().First( s => s.Label.Text == SGLanguage.GetMessage( "stargate_cap_menu_04" ) );
		Assert.Equal( 5, slider.Wang.GetValue() );
		Assert.Empty( sent );
	}

	[Fact]
	public void Config_messages_fill_the_editor_and_the_save_button_writes_them_back()
	{
		var (gw, sent, _) = Client();
		Open( gw, ("stargate_has_rd", 1, 0) );
		gw.ReceiveNetClient( "_sg_config", 0 );
		gw.ReceiveNetClient( "_sg_config", 1, "stargate_sets", 2, "a", 0, 4.5, "b", 1, true );
		gw.ReceiveNetClient( "_sg_config", 2 );
		var props = All( Root() ).OfType<DProperties>().Single();
		Assert.NotNull( props );
		sent.Clear();
		var save = All( Root() ).OfType<DButton>().Where( b => b.Text == SGLanguage.GetMessage( "stargate_cfg_save" ) ).First();
		save.DoClick!( save );
		Assert.Equal( new object?[] { 1, "stargate_sets", 2, "a", 0, 4.5, "b", 1, true }, sent[0].args );
		Assert.Equal( new object?[] { 2 }, sent[1].args );
	}

	[Fact]
	public void The_backup_list_fills_from_the_server_and_delete_sends_the_selection()
	{
		var (gw, sent, _) = Client();
		Open( gw, ("stargate_has_rd", 1, 0) );
		gw.ReceiveNetClient( "_sg_config", 5, 0, new Dictionary<string, object?> { ["b.txt"] = true, ["a.txt"] = true } );
		var list = All( Root() ).OfType<DListView>().First( l => l.GetLines().Values.Any( v => (string)v.GetColumnText( 1 )! == "a.txt" ) );
		Assert.Equal( 2, list.GetLines().Count );
		sent.Clear();
		list.SelectItem( list.GetLines().Values.First( v => (string)v.GetColumnText( 1 )! == "a.txt" ) );
		var del = All( Root() ).OfType<DButton>().First( b => b.Text == SGLanguage.GetMessage( "stargate_cfg_backup_delete" ) );
		del.DoClick!( del );
		var m = sent.Single().args;
		Assert.Equal( 11, m[0] ); Assert.Equal( 1, m[1] );
	}
}

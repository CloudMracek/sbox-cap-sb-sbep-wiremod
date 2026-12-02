using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Wire.Cap.Stargate;
using Wire.Cap.Vgui;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Settings;

/// <summary>
/// The CLIENT block of lua/stargate/shared/cap_settings.lua (<c>else -- CLIENT ... end</c>, lines 435-2506): the Stargate Settings menu
/// (<c>stargate_settings</c>), its panel tree, and the receivers of _sg_convars and _sg_config.
/// GAPs of this port, each one at its call: GAMEMODE:AddNotify and surface.PlaySound are recorded (notification.Legacy, the sound event) for the
/// engine layer; draw.RoundedBox is recorded in the paint calls of the panel; the matBlurScreen background of AdminFrame is commented out in the Lua.
/// list "CAP.Entity" holds the class name where the Lua has the ENT table (see <see cref="NameTable"/>); list "CAP.Tool" is filled by no port.
/// </summary>
public static class CapSettingsClient
{
	/// <summary>A row of limits / sboxlimits / allowdialgroup / sgsettings / dhdsettings after SetupConvars: {message, convar, default, flag}.</summary>
	sealed record Row( string Msg, string Name, double Def, int? Flag );

	/// <summary>The locals and globals of the CLIENT block: sg_convars, sg_def_convars, CapPanel, CFGEditor and the global lastWarn.</summary>
	sealed class ClientState
	{
		public Dictionary<string, int> sg_convars = new();
		public Dictionary<string, int> sg_def_convars = new();
		public Panel? CapPanel;
		public Dictionary<string, Dictionary<string, object?>> CFGEditor = new();
		/// <summary>The `lastWarn` of the "restore convars" button: it is used before the first `local lastWarn` of the file below it, so it is the global one.</summary>
		public Panel? lastWarn;
	}

	/// <summary>NOTIFY_GENERIC / NOTIFY_ERROR (the engine enum NOTIFY_*: 0 generic, 1 error).</summary>
	const int NOTIFY_GENERIC = 0, NOTIFY_ERROR = 1;

	static readonly ConditionalWeakTable<GmodWorld, ClientState> states = new();

	static ClientState St => states.GetValue( GmodWorld.Current, _ => new ClientState() );

	static string tostring( object? v ) => Wire.Gates.G.Tostr( v );

	/// <summary>tonumber(v) of a number or a string (nil: null).</summary>
	static double? tonum( object? v ) => v switch { double d => d, int i => i, string s => tonumber( s ), _ => null };

	/// <summary>s:Trim().</summary>
	static string Trim( string s ) => s.Trim();

	/// <summary>s:sub(i, j) with the Lua clamping of the indices (1 based, negative from the end).</summary>
	static string sub( string s, int i, int j = -1 )
	{
		var l = s.Length;
		if ( i < 0 ) i = Math.Max( l + i + 1, 1 ); else if ( i == 0 ) i = 1;
		if ( j < 0 ) j = l + j + 1; else if ( j > l ) j = l;
		return i > j ? "" : s.Substring( i - 1, j - i + 1 );
	}

	/// <summary>
	/// s:TrimExplode(sep) (StarGate.String.TrimExplode, lua/stargate/shared/lib.lua): the separator found: the leading space gone, string.Explode, every part trimmed;
	/// else {s}. The only separators here are "," and "" (string.Explode("", s) is the characters).
	/// </summary>
	static string[] TrimExplode( string s, string sep )
	{
		if ( LuaPattern.Find( s, sep ) != null )
		{
			s = s.TrimStart( ' ', '\t', '\n', '\r', '\f', '\v' ); // s:gsub("^[%s]+", "")
			if ( sep == "" ) return StargateMenus.TrimExplodeChars( s ).Select( p => p.Trim() ).ToArray();
			return s.Split( sep ).Select( p => p.Trim() ).ToArray();
		}
		return new[] { s };
	}

	/// <summary>The keys of a table the server sent (net.WriteTable): a Dictionary of any value type.</summary>
	static List<string> KeysOf( object? t ) => t is System.Collections.IDictionary d ? d.Keys.Cast<object>().Select( k => tostring( k ) ).ToList() : new();

	public static void Load()
	{
		// local sg_convars = {}; local sg_def_convars = {}; CapPanel = CapPanel or nil;
		concommand.Add( "stargate_settings", ( _, _, _ ) => SG_Settings_Open() );

		net.Receive( "_sg_convars", len => ConvarsReceive() );
		net.Receive( "_sg_config", len => ConfigReceive() );
	}

	// ---------------------------------------------------------------------------------------------------------------------------------------

	static double SGGetConvar( string convar )
	{
		var st = St;
		return st.sg_convars.TryGetValue( convar, out var v ) ? v : 0; // sg_convars[convar] or 0
	}

	/// <summary>SGSetConvar(convar, value): the value is a number, or a string of digits (Format("%d", data)) that net.WriteUInt coerces; nil is 0.</summary>
	static void SGSetConvar( string convar, object? value = null )
	{
		if ( LocalPlayer().IsAdmin() )
		{
			net.Start( "_sg_convars" );
			net.WriteBit( false );
			net.WriteString( convar );
			net.WriteUInt( tonum( value ) ?? 0, 20 );
			net.SendToServer();
		}
		else
		{
			GAMEMODE.AddNotify( "You are not admin!", NOTIFY_ERROR, 5 ); surface.PlaySound( "buttons/button2.wav" );
		}
	}

	static void SG_Settings_Open()
	{
		var st = St;
		if ( !LocalPlayer().IsAdmin() ) { GAMEMODE.AddNotify( "You are not admin!", NOTIFY_ERROR, 5 ); surface.PlaySound( "buttons/button2.wav" ); return; }
		if ( st.CapPanel != null && IsValid( st.CapPanel ) ) st.CapPanel.Remove();

		st.sg_convars = new();
		net.Start( "_sg_convars" );
		net.WriteBit( true );
		net.SendToServer();
	}

	/// <summary>
	/// SetupConvars(tbl, prep, app): the Lua rewrites the entries of the table in place to {message, prep..name..app, default, flag}; here the table of
	/// {message key, name, flag} gives the rewritten rows.
	/// </summary>
	static List<Row> SetupConvars( (string Msg, string Name, int? Flag)[] tbl, string? prep = null, string? app = null )
	{
		var st = St;
		prep ??= "";
		app ??= "";
		var rtbl = new List<Row>();
		foreach ( var val in tbl )
		{
			var name = prep + val.Name + app;
			rtbl.Add( new Row( SGLanguage.GetMessage( val.Msg ), name, st.sg_def_convars.TryGetValue( name, out var d ) ? d : 0, val.Flag ) );
		}
		return rtbl;
	}

	/// <summary>The Lua: `local name = vgui.Create(cls, parent)`.</summary>
	static T Create<T>( string cls, Panel? parent = null ) where T : Panel => (T)vgui.Create( cls, parent );

	/// <summary>The three-line paint every frame of this menu has: the rounded box of the border colour, then the inner one.</summary>
	static void Box( double bor, double x, double y, double w, double h, double diff, WireColor col, WireColor col2 )
	{
		draw.RoundedBox( bor, x - diff, y - diff, w + 2 * diff, h + 2 * diff, col );
		draw.RoundedBox( bor, x, y, w, h, col2 );
	}

	/// <summary>The PerformLayout every checkbox of the settings replaces (14x14 button, label 20 right of it).</summary>
	static void BoxLayout( Panel p, double w, double h )
	{
		var self = (DCheckBoxLabel)p;
		var x = self.m_iIndent ?? 0;
		self.Button!.SetSize( 14, 14 );
		self.Button.SetPos( x, 0 );
		if ( self.Label != null )
		{
			self.Label.SizeToContents();
			self.Label.SetPos( x + 10 + 10, 0 );
		}
	}

	/// <summary>The three choices of a DMultiChoice of the menu (2, 1, 0 as data) and the one the convar picks.</summary>
	static DMultiChoice ThreeChoice( Panel parent, string tip, string convar, double x, double y, double w, string a, string b, string c )
	{
		var select = Create<DMultiChoice>( "DMultiChoice", parent );
		select.SetToolTip( tip + " " + SGLanguage.GetMessage( "stargate_menu_hint", convar ) );
		select.SetPos( x, y );
		select.SetSize( w, 20 );
		select.SetEditable( false );
		select.AddChoice( a, "2" );
		select.AddChoice( b, "1" );
		select.AddChoice( c, "0" );
		if ( SGGetConvar( convar ) == 2 ) select.ChooseOptionID( 1 );
		else if ( SGGetConvar( convar ) == 1 ) select.ChooseOptionID( 2 );
		else select.ChooseOptionID( 3 );
		select.OnSelect = ( panel, index, value, data ) => SGSetConvar( convar, data ); // Format("%d", data)
		return select;
	}

	/// <summary>list.Get("CAP.Entity") / "CAP.Weapon" / "CAP.NPC" / "CAP.Tool" as name_tbl of the group editor (class -> print name).</summary>
	static Dictionary<string, Dictionary<string, string>> NameTable()
	{
		var name_tbl = new Dictionary<string, Dictionary<string, string>>();
		// GAP: the CAP ports store the class name in list "CAP.Entity" (key = the PrintName) where the Lua stores the ENT table (ENT.ClassName, ENT.PrintName).
		var cap_ents = new (string, IReadOnlyDictionary<string, object?>)[] { ("ent", list.Get( "CAP.Entity" )), ("swep", list.Get( "CAP.Weapon" )) };
		foreach ( var (c, e) in cap_ents )
		{
			name_tbl[c] = new();
			foreach ( var (k, v) in e )
			{
				string? ClassName, PrintName;
				if ( v is string cls ) { ClassName = cls; PrintName = k; }
				else if ( v is Swep sw ) { ClassName = sw.ClassName; PrintName = sw.PrintName; }
				else { ClassName = null; PrintName = null; }
				if ( !string.IsNullOrEmpty( ClassName ) )
				{
					name_tbl[c][ClassName] = string.IsNullOrEmpty( PrintName ) ? c : PrintName; // v.PrintName or c
				}
			}
		}

		name_tbl["npc"] = new();
		foreach ( var (k, v) in list.Get( "CAP.NPC" ) )
		{
			if ( v is IDictionary<string, object?> d && d.TryGetValue( "Name", out var n ) && n is string name )
			{
				name_tbl["npc"][k] = name;
			}
		}

		name_tbl["tool"] = new();
		foreach ( var (k, v) in list.Get( "CAP.Tool" ) )
		{
			if ( v is IDictionary<string, object?> d && d.TryGetValue( "Name", out var n ) && n is string name )
			{
				name_tbl["tool"][k] = name;
			}
		}
		return name_tbl;
	}

	/// <summary>The "are you sure" frame of the restore buttons: label, error icon, cancel and ok buttons; surface.PlaySound("buttons/button2.wav").</summary>
	static DFrame ConfirmFrame( Panel parent, double w, double h, double x, double y, string title, string desc, string cancel, string ok, Action onOk, double okx = 210 )
	{
		var edit = Create<DFrame>( "DFrame", parent );
		edit.SetSize( w, h );
		edit.SetPos( x, y );
		edit.SetTitle( title );
		edit.RequestFocus();

		var label = Create<DLabel>( "DLabel", edit );
		label.SetPos( 35, 35 );
		label.SetText( desc );
		label.SizeToContents();

		var img = Create<DImage>( "DImage", edit );
		img.SetPos( 10, 47 );
		img.SetImage( "icon16/error.png" );
		img.SetSize( 16, 16 );

		var butt = Create<DButton>( "DButton", edit );
		butt.SetPos( 40, 85 );
		butt.SetText( cancel );
		butt.SetSize( 150, 25 );
		butt.DoClick = self => edit.Remove();

		butt = Create<DButton>( "DButton", edit );
		butt.SetPos( okx, 85 );
		butt.SetText( ok );
		butt.SetSize( 150, 25 );
		butt.DoClick = self => onOk();
		return edit;
	}

	static void SG_Settings_OpenNet()
	{
		var st = St;
		double sizew = 600, sizeh = 460;

		var limits = SetupConvars( new (string, string, int?)[]
		{
			("stargate_cap_menu_01", "destsmall", null),
			("stargate_cap_menu_02", "destmedium", null),
			("stargate_cap_menu_03", "destmain", null),
			("stargate_cap_menu_04", "ioncannon", null),
			("stargate_cap_menu_05", "shiprail", null),
			("stargate_cap_menu_06", "statrail", null),
			("stargate_cap_menu_08", "launchdrone", null),
			("stargate_cap_menu_09", "minidrone", null),
			("stargate_cap_menu_10", "asgbeam", null),
			("stargate_cap_menu_11", "ag3", null),
			("stargate_cap_menu_12", "overloader", null),
			("stargate_cap_menu_13", "asuran_beam", null),
			("stargate_cap_menu_15", "ori_beam", null),
			("stargate_cap_menu_16", "dakara", null),
			("stargate_cap_menu_17", "dirn", null),
			("stargate_cap_menu_18", "horizon", null),
			("stargate_cap_menu_19", "ori", null),
			("stargate_cap_menu_20", "staffstat", null),
			("stargate_cap_menu_21", "dispenser", null),
			("stargate_cap_menu_22", "destcon", null),
			("stargate_cap_menu_23", "applecore", null),
			("stargate_cap_menu_24", "lantholo", null),
			("stargate_cap_menu_25", "shieldcore", null),
			("stargate_cap_menu_26", "sod_obelisk", null),
			("stargate_cap_menu_27", "anc_obelisk", null),
			("entity_mcd", "mcd", null),
			("stargate_cap_menu_39", "ships", null),
			("stargate_cap_menu_40", "iris_comp", null),
			("weapon_misc_virus", "agv", null),
		}, "CAP_", "_max" );

		var sboxlimits = SetupConvars( new (string, string, int?)[]
		{
			("stargate_cap_sbox_01", "anim_ramps", null),
			("stargate_cap_sbox_02", "ramp", null),
			("stargate_cap_sbox_03", "asuran_zpm_hub", null),
			("stargate_cap_menu_07", "ashen_defence", null),
			("stargate_cap_sbox_04", "zpmhub", null),
			("stargate_cap_sbox_05", "sgc_zpm_hub", null),
			("stargate_cap_sbox_06", "bearing", null),
			("stargate_cap_sbox_07", "brazier", null),
			("stargate_cap_sbox_08", "cap_doors_contr", null),
			("stargate_cap_sbox_09", "cap_doors_frame", null),
			("stargate_cap_sbox_10", "cap_console", null),
			("stool_controlpanel", "control_panel", null),
			("stargate_cap_sbox_11", "drone_launcher", null),
			("stargate_cap_sbox_12", "floorchevron", null),
			("stargate_cap_sbox_13", "stargate_iris", null),
			("stargate_cap_sbox_28", "goauld_iris", null),
			("stargate_cap_sbox_14", "gravitycontroller", null),
			("stargate_cap_sbox_15", "jamming_device", null),
			("stargate_cap_sbox_16", "naq_gen_mks", null),
			("stargate_cap_menu_14", "naquadah_bomb", null),
			("stargate_cap_sbox_17", "staff_weapon_glider", null),
			("stargate_cap_sbox_18", "cloaking_generator", null),
			("stargate_cap_sbox_19", "mobile_dhd", null),
			("stargate_cap_sbox_27", "supergate_dhd", null),
			("stargate_cap_sbox_20", "shield_generator", null),
			("stargate_cap_sbox_21", "tampered_zpm", null),
			("stargate_cap_sbox_22", "tokra_emmiter", null),
			("stargate_cap_sbox_23", "tokra_key", null),
			("stargate_cap_sbox_24", "tollan_disabler", null),
			("stargate_cap_sbox_25", "wraith_harvester", null),
			("stargate_cap_sbox_26", "zpm_mk3", null),
			("stool_naq_bottle", "naquadah_bottle", null),
			("stool_sgcscreen", "sgc_monitor", null),
			("stool_sgcscreen_srv", "sgc_server", null),
		}, "sbox_max" );

		var allowdialgroup = SetupConvars( new (string, string, int?)[]
		{
			("stargate_menu_01", "stargate_candial_groups_menu", null),
			("stargate_menu_02", "stargate_candial_groups_dhd", null),
			("stargate_menu_03", "stargate_candial_groups_wire", null),
		} );

		var sgsettings = SetupConvars( new (string, string, int?)[]
		{
			("stargate_menu_04", "stargate_different_dial_menu", null),
			("stargate_menu_05", "stargate_energy_dial", null),
			("stargate_menu_06", "stargate_energy_dial_spawner", null),
			("stargate_menu_28", "stargate_energy_target", null),
			("stargate_menu_21", "stargate_protect", 1),
			("stargate_menu_22", "stargate_protect_spawner", 1),
			("stargate_menu_33", "stargate_atlantis_override", null),
			("stargate_menu_34", "stargate_gatespawner_enabled", null),
			("stargate_menu_34b", "stargate_gatespawner_protect", null),
			("stargate_menu_38", "stargate_model_clipping", null),
			("stargate_menu_36", "stargate_physics_clipping", null),
			("stargate_menu_41", "stargate_random_address", null),
		} );

		var dhdsettings = SetupConvars( new (string, string, int?)[]
		{
			("stargate_menu_07", "stargate_dhd_protect", 1),
			("stargate_menu_08", "stargate_dhd_protect_spawner", 1),
			("stargate_menu_09", "stargate_dhd_destroyed_energy", null),
			("stargate_menu_10", "stargate_dhd_close_incoming", null),
			("stargate_menu_31", "stargate_dhd_menu", null),
			("stargate_menu_32", "stargate_dhd_letters", null),
			("stargate_menu_35", "stargate_dhd_ring", null),
		} );

		var CapPanel = vgui.Create( "EditablePanel" );
		st.CapPanel = CapPanel;
		CapPanel.SetPaintBackgroundEnabled( false );
		CapPanel.SetPaintBorderEnabled( false );
		CapPanel.SetSize( sizew + 10, sizeh + 10 );
		CapPanel.Center();
		CapPanel.MakePopup();

		var PropertySheet = Create<DPropertySheet>( "DPropertySheet", CapPanel );
		PropertySheet.SetPos( 5, 5 );
		PropertySheet.SetSize( sizew, sizeh );
		PropertySheet.tabScroller.DockMargin( 0, 0, 20, 0 );
		// fix for fade
		Action<DermaAnim, double, Dictionary<string, object?>> CrossFade = ( anim, delta, data ) =>
		{
			var old = ( (DTab)data["OldTab"]! ).GetPanel()!;
			var @new = ( (DTab)data["NewTab"]! ).GetPanel()!;
			if ( anim.Finished )
			{
				old.SetVisible( false );
				@new.SetAlpha( 255 );

				old.SetZPos( 0 );
				@new.SetZPos( 0 );
				return;
			}

			if ( anim.Started )
			{
				old.SetZPos( 0 );
				@new.SetZPos( 1 );

				old.SetAlpha( 255 );
				@new.SetAlpha( 0 );
			}

			old.SetVisible( true );
			@new.SetVisible( true );

			old.SetAlpha( 255 * ( 1 - delta ) );
			@new.SetAlpha( 255 * delta );
		};
		PropertySheet.animFade = Derma_Anim( "Fade", PropertySheet, CrossFade );

		PropertySheet.CloseButton = Create<DImageButton>( "DImageButton", CapPanel );
		PropertySheet.CloseButton.SetImage( "icon16/cross.png" );
		//PropertySheet.CloseButton:SetColor( Color( 10, 10, 10, 200 ) );
		//PropertySheet.CloseButton:DockMargin( 0, 0, 0, 12 )
		PropertySheet.CloseButton.SetSize( 16, 16 );
		//PropertySheet.CloseButton:Dock( RIGHT )
		PropertySheet.CloseButton.SetPos( sizew - 12, 7 );
		PropertySheet.CloseButton.DoClick = _ => CapPanel.Remove();

		var AdminFrame = Create<DPanel>( "DPanel" );
		AdminFrame.PaintFunc = ( self, w, h ) =>
		{
			// Thanks Overv, http://www.facepunch.com/threads/1041686-What-are-you-working-on-V4-John-Lua-Edition

			// Background
			// GAP: the matBlurScreen background (surface.SetMaterial( matBlurScreen ) ... surface.DrawOutlinedRect) is commented out in the Lua.

			// Small frames
			var alpha = self.GetAlpha();
			var col = Color( 170, 170, 170, alpha );
			var col2 = Color( 100, 100, 100, alpha );
			var bor = 6;
			var diff = 2;

			Box( bor, 5, 5, 200, 120, diff, col, col2 );
			Box( bor, 5, 135, 200, 90, diff, col, col2 );
		};

		var laber = Create<DLabel>( "DLabel", AdminFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 10, 10 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_44" ) );
		laber.SetSize( 190, 15 );
		laber.SetContentAlignment( 5 );

		double offset = 30;
		var closeall = Create<DButton>( "DButton", AdminFrame );
		closeall.SetText( SGLanguage.GetMessage( "stargate_menu_37" ) );
		closeall.SetPos( 10, offset );
		closeall.SetSize( 190, 25 );
		closeall.DoClick = btn =>
		{
			SGSetConvar( "stargate_close_all" );
			GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_menu_37b" ), NOTIFY_GENERIC, 5 );
			surface.PlaySound( "buttons/button9.wav" );
		};
		offset = offset + 30;

		closeall = Create<DButton>( "DButton", AdminFrame );
		closeall.SetText( SGLanguage.GetMessage( "stargate_menu_42" ) );
		closeall.SetPos( 10, offset );
		closeall.SetSize( 190, 25 );
		closeall.DoClick = btn =>
		{
			SGSetConvar( "stargate_open_all_iris" );
			GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_menu_42b" ), NOTIFY_GENERIC, 5 );
			surface.PlaySound( "buttons/button9.wav" );
		};
		offset = offset + 30;

		closeall = Create<DButton>( "DButton", AdminFrame );
		closeall.SetText( SGLanguage.GetMessage( "stargate_menu_43" ) );
		closeall.SetPos( 10, offset );
		closeall.SetSize( 190, 25 );
		closeall.DoClick = btn =>
		{
			SGSetConvar( "stargate_shutdown_shields" );
			GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_menu_43b" ), NOTIFY_GENERIC, 5 );
			surface.PlaySound( "buttons/button9.wav" );
		};
		offset = offset + 50;

		laber = Create<DLabel>( "DLabel", AdminFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 10, offset );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_45" ) );
		laber.SetSize( 190, 15 );
		laber.SetContentAlignment( 5 );
		offset = offset + 20;

		var dospawner = Create<DButton>( "DButton", AdminFrame );
		dospawner.SetText( SGLanguage.GetMessage( "stargate_menu_19" ) );
		dospawner.SetPos( 10, offset );
		dospawner.SetSize( 190, 25 );
		dospawner.DoClick = btn =>
		{
			SGSetConvar( "stargate_gatespawner_createfile" );
			GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_menu_20" ), NOTIFY_GENERIC, 5 );
			surface.PlaySound( "buttons/button9.wav" );
		};
		offset = offset + 30;

		var reloadbut = Create<DButton>( "DButton", AdminFrame );
		reloadbut.SetText( SGLanguage.GetMessage( "stargate_menu_40" ) );
		reloadbut.SetPos( 10, offset );
		reloadbut.SetSize( 190, 25 );
		reloadbut.DoClick = btn =>
		{
			SGSetConvar( "stargate_gatespawner_reload" );
			GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_menu_40b" ), NOTIFY_GENERIC, 5 );
			surface.PlaySound( "buttons/button9.wav" );
		};

		var GroupConvarFrame = Create<DPanel>( "DPanel" );
		GroupConvarFrame.PaintFunc = ( self, w, h ) =>
		{
			// Small frames
			var alpha = self.GetAlpha();
			var col = Color( 170, 170, 170, alpha );
			var col2 = Color( 100, 100, 100, alpha );
			var bor = 6;
			var diff = 2;

			Box( bor, 5, 5, 200, 280, diff, col, col2 );
			Box( bor, 210, 5, 200, 180, diff, col, col2 );
			Box( bor, 210, 190, 200, 95, diff, col, col2 );
			Box( bor, 415, 5, 165, 87, diff, col, col2 );
			Box( bor, 415, 97, 165, 45, diff, col, col2 );
		};

		// Energy check
		var has_energy = util.tobool( SGGetConvar( "stargate_has_rd" ) );

		Action<Panel, double, double> FramePaint = ( self, w, h ) =>
		{
			// Small frames
			var alpha = self.GetAlpha();
			var col = Color( 170, 170, 170, alpha );
			var col2 = Color( 100, 100, 100, alpha );
			var bor = 6;
			var diff = 2;
			draw.RoundedBox( bor, 0, 0, self.GetWide(), self.GetTall(), col );
			draw.RoundedBox( bor, diff, diff, self.GetWide() - 2 * diff, self.GetTall() - 2 * diff, col2 );
		};

		var frame = Create<DPanel>( "DPanel", GroupConvarFrame );
		frame.PaintFunc = FramePaint;

		var img = Create<DImage>( "DImage", frame );
		img.SetPos( 8, 0 );
		if ( has_energy )
		{
			img.SetImage( "icon16/accept.png" );
		}
		else
		{
			img.SetImage( "icon16/error.png" );
		}
		img.SetSize( 16, 16 );

		laber = Create<DLabel>( "DLabel", frame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 30, 0 );
		if ( has_energy )
		{
			laber.SetText( SGLanguage.GetMessage( "stargate_menu_25b" ) );
		}
		else
		{
			laber.SetText( SGLanguage.GetMessage( "stargate_menu_25" ) );
		}
		laber.SizeToContents();

		frame.SizeToChildren( true, true );
		frame.SetSize( frame.GetWide() + 15, frame.GetTall() + 15 );
		frame.SetPos( sizew / 2 - frame.GetWide() / 2, 305 );

		var (x, y) = laber.GetSize();
		laber.SetPos( 30, frame.GetTall() / 2 - y / 2 );
		img.SetPos( 8, frame.GetTall() / 2 - 7 );

		// End of energy check

		frame = Create<DPanel>( "DPanel", GroupConvarFrame );
		frame.PaintFunc = FramePaint;

		img = Create<DImage>( "DImage", frame );
		img.SetPos( 8, 0 );
		img.SetImage( "icon16/information.png" );
		img.SetSize( 16, 16 );

		laber = Create<DLabel>( "DLabel", frame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 30, 0 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_info" ) );
		laber.SizeToContents();

		frame.SizeToChildren( true, true );
		frame.SetSize( frame.GetWide() + 15, frame.GetTall() + 15 );
		frame.SetPos( sizew / 2 - frame.GetWide() / 2, 360 );

		(x, y) = laber.GetSize();
		laber.SetPos( 30, frame.GetTall() / 2 - y / 2 );
		img.SetPos( 8, frame.GetTall() / 2 - 7 );

		laber = Create<DLabel>( "DLabel", GroupConvarFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 20, 10 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_12" ) );
		laber.SizeToContents();

		// A checkbox of the settings: SetPos, SetText, the font, the value (a flag of 1 inverts it), SizeToContents, the layout, the tooltip.
		DCheckBoxLabel NewBox( Panel parent, Row val, double bx, double by, string tip )
		{
			var box = Create<DCheckBoxLabel>( "DCheckBoxLabel", parent );
			box.SetPos( bx, by );
			box.SetText( val.Msg );
			box.Label!.SetFont( "OldDefaultSmall" );
			if ( val.Flag == 1 )
			{
				var v = 1;
				if ( SGGetConvar( val.Name ) == 1 ) v = 0;
				box.SetValue( (double)v );
			}
			else
			{
				box.SetValue( SGGetConvar( val.Name ) );
			}
			box.SizeToContents();
			return box;
		}

		var i = 0;
		var boxes = new Dictionary<int, DCheckBoxLabel>();
		for ( var k = 1; k <= sgsettings.Count; k++ )
		{
			var val = sgsettings[k - 1];
			var kk = k;
			i = i + 1;

			var box = NewBox( GroupConvarFrame, val, 15, 10 + 16 * i, "" );
			boxes[i] = box;
			box.PerformLayoutFn = BoxLayout;
			if ( k == 7 )
			{
				box.SetToolTip( SGLanguage.GetMessage( "stargate_menu_33_tip" ) + " " + SGLanguage.GetMessage( "stargate_menu_hint", val.Name ) );
			}
			else if ( k == 10 )
			{
				box.SetToolTip( SGLanguage.GetMessage( "stargate_menu_36_tip" ) + " " + SGLanguage.GetMessage( "stargate_menu_hint", val.Name ) );
			}
			else
			{
				box.SetToolTip( SGLanguage.GetMessage( "stargate_menu_hint", val.Name ) );
			}
			if ( ( k == 2 || k == 3 || k == 4 ) && !has_energy )
			{
				box.SetDisabled( true );
				box.SetTextColor( Color( 128, 128, 128 ) );
				box.SetValue( 0.0 );
			}
			else if ( ( k == 3 || k == 6 || k == 9 || k == 11 ) && !boxes[k - 1].GetChecked() )
			{
				box.SetDisabled( true );
			}
			box.OnChange = ( b, fValue ) =>
			{
				var fval = fValue;
				if ( val.Flag == 1 ) fval = !fval;
				var v = 0;
				if ( fval ) v = 1;
				SGSetConvar( val.Name, v );
				if ( kk == 2 || kk == 5 || kk == 8 || kk == 10 )
				{
					boxes[kk + 1].SetDisabled( !fValue );
				}
			};
		}

		offset = 10 + 16 * i;

		laber = Create<DLabel>( "DLabel", GroupConvarFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 20, offset + 15 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_13" ) );
		laber.SizeToContents();

		var slider = Create<DOldNumSlider>( "DOldNumSlider", GroupConvarFrame );
		slider.SetPos( 15, offset + 30 );
		slider.SetSize( 185, 50 );
		slider.SetText( SGLanguage.GetMessage( "stargate_menu_14" ) );
		slider.SetMin( 0 );
		slider.SetMax( 32000 );
		slider.SetValue( SGGetConvar( "stargate_sgu_find_range" ) );
		slider.SetDecimals( 0 );
		slider.SetToolTip( SGLanguage.GetMessage( "stargate_menu_hint", "stargate_sgu_find_range" ) );
		( (Panel)slider ).OnValueChanged = ( Size_x, fValue ) =>
		{
			SGSetConvar( "stargate_sgu_find_range", fValue );
		};
		var sguSlider = slider;
		slider.Wang.OnTextChanged = self =>
		{
			sguSlider.ValueChanged( sguSlider.Wang.GetValue() );
		};
		laber = Create<DLabel>( "DLabel", GroupConvarFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 15, offset + 65 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_15" ) );
		laber.SizeToContents();

		laber = Create<DLabel>( "DLabel", GroupConvarFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 220, 10 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_16" ) );
		laber.SizeToContents();

		i = 0;
		boxes = new Dictionary<int, DCheckBoxLabel>();
		for ( var k = 1; k <= dhdsettings.Count; k++ )
		{
			var val = dhdsettings[k - 1];
			var kk = k;
			i = i + 1;

			var box = NewBox( GroupConvarFrame, val, 215, 10 + 17 * i, "" );
			boxes[i] = box;
			box.SetToolTip( SGLanguage.GetMessage( "stargate_menu_hint", val.Name ) );
			box.PerformLayoutFn = BoxLayout;
			if ( k == 3 && !has_energy )
			{
				box.SetDisabled( true );
				box.SetTextColor( Color( 128, 128, 128 ) );
				box.SetValue( 0.0 );
			}
			else if ( k == 2 && !boxes[k - 1].GetChecked() )
			{
				box.SetDisabled( true );
			}
			var thisBoxes = boxes;
			box.OnChange = ( b, fValue ) =>
			{
				var fval = fValue;
				if ( val.Flag == 1 ) fval = !fval;
				var v = 0;
				if ( fval ) v = 1;
				SGSetConvar( val.Name, v );
				if ( kk == 1 )
				{
					thisBoxes[kk + 1].SetDisabled( !fValue );
				}
			};
		}

		offset = 10 + 17 * i;

		laber = Create<DLabel>( "DLabel", GroupConvarFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 220, offset + 17 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_17" ) );
		laber.SizeToContents();

		ThreeChoice( GroupConvarFrame, SGLanguage.GetMessage( "stargate_menu_18" ), "stargate_show_inbound_address", 215, offset + 32, 190,
			SGLanguage.GetMessage( "stargate_menu_18a" ), SGLanguage.GetMessage( "stargate_menu_18b" ), SGLanguage.GetMessage( "stargate_menu_18c" ) );

		laber = Create<DLabel>( "DLabel", GroupConvarFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 220, offset + 65 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_11" ) );
		laber.SizeToContents();

		i = 0;
		foreach ( var val in allowdialgroup )
		{
			i = i + 1;

			var box = NewBox( GroupConvarFrame, val, 215, offset + 63 + 22 * i, "" );
			box.SetToolTip( SGLanguage.GetMessage( "stargate_menu_hint", val.Name ) );
			box.PerformLayoutFn = BoxLayout;
			box.OnChange = ( b, fValue ) =>
			{
				var v = 0;
				if ( fValue ) v = 1;
				SGSetConvar( val.Name, v );
			};
		}

		laber = Create<DLabel>( "DLabel", GroupConvarFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 425, 10 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_26" ) );
		laber.SizeToContents();

		ThreeChoice( GroupConvarFrame, SGLanguage.GetMessage( "stargate_menu_27" ), "stargate_block_address", 420, 25, 155,
			SGLanguage.GetMessage( "stargate_menu_27a" ), SGLanguage.GetMessage( "stargate_menu_27b" ), SGLanguage.GetMessage( "stargate_menu_27c" ) );

		laber = Create<DLabel>( "DLabel", GroupConvarFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 425, 50 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_29" ) );
		laber.SizeToContents();

		ThreeChoice( GroupConvarFrame, SGLanguage.GetMessage( "stargate_menu_30" ), "stargate_vgui_glyphs", 420, 65, 155,
			SGLanguage.GetMessage( "stargate_menu_30a" ), SGLanguage.GetMessage( "stargate_menu_30b" ), SGLanguage.GetMessage( "stargate_menu_30c" ) );

		laber = Create<DLabel>( "DLabel", GroupConvarFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 425, 100 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_23" ) );
		laber.SizeToContents();

		var system = Create<DMultiChoice>( "DMultiChoice", GroupConvarFrame );
		system.SetToolTip( SGLanguage.GetMessage( "stargate_menu_24" ) + " " + SGLanguage.GetMessage( "stargate_menu_hint", "stargate_group_system" ) );
		system.SetPos( 420, 115 );
		system.SetSize( 150, 20 );
		system.SetEditable( false );
		system.AddChoice( "Group System", "1" );
		system.AddChoice( "Galaxy System", "0" );
		if ( SGGetConvar( "stargate_group_system" ) == 1 )
		{
			system.ChooseOptionID( 1 );
		}
		else
		{
			system.ChooseOptionID( 2 );
		}
		system.OnSelect = ( panel, index, value, data ) =>
		{
			//if (SGGetConvar("stargate_group_system")!=data) then
			LocalPlayer().ChatPrint( SGLanguage.GetMessage( "stargate_reload_start" ) );
			SGSetConvar( "stargate_group_system", data ); // Format("%d", data)
			//end
		};

		var imgb = Create<DImageButton>( "DImageButton", GroupConvarFrame );
		imgb.SetPos( 428, 145 );
		imgb.SetSize( 140, 140 );
		imgb.SetImage( "gui/update_checker/cap" );
		imgb.SetToolTip( SGLanguage.GetMessage( "stargate_menu_48" ) );
		imgb.DoClick = _ =>
		{
			gui.OpenURL( StarGate.HTTP.NEWS );
		};

		/*GroupConvarFrame.OnKeyCodePressed = function(self,key)
			if (key==64) then self:Close(); end
		end*/

		var CapConvarFrame = Create<DPanel>( "DPanel" );
		CapConvarFrame.PaintFunc = ( self, w, h ) =>
		{
			// Small frames
			var alpha = self.GetAlpha();
			var col = Color( 170, 170, 170, alpha );
			var col2 = Color( 100, 100, 100, alpha );
			var bor = 6;
			var diff = 2;

			Box( bor, 5, 20, 280, sizeh - 93, diff, col, col2 );
			Box( bor, 300, 20, 280, sizeh - 93, diff, col, col2 );
		};

		var CapConvarsTbl = new Dictionary<string, Dictionary<string, double>>();
		void SetCapConvar( string typ, int id, string convar, double value )
		{
			var tbl = limits; var cat = "cap_convars";
			if ( typ == "sbox" ) { tbl = sboxlimits; cat = "cap_convars"; }
			if ( !CapConvarsTbl.ContainsKey( cat ) ) CapConvarsTbl[cat] = new();
			if ( id >= 1 && id <= tbl.Count ) // tbl[id] and tbl[id][3]: the default is a number, and 0 is true in Lua
			{
				var val = value; // tonumber(value) or tbl[id][3]
				if ( tbl[id - 1].Def != val )
				{
					CapConvarsTbl[cat][convar] = value;
				}
				else
				{
					CapConvarsTbl[cat].Remove( convar );
				}
			}
		}

		var limit_sliders = new Dictionary<string, DOldNumSlider>();

		DOldNumSlider LimitSlider( Panel parent, Row val, int k, double idx, string typ )
		{
			var convar = val.Name;

			var sl = Create<DOldNumSlider>( "DOldNumSlider", parent );
			sl["ConvarID"] = k;
			limit_sliders[convar] = sl;
			sl.SetPos( 5, 5 + 40 * idx );
			sl.SetSize( 245, 50 );
			sl.SetText( val.Msg );
			sl.SetMin( 0 );
			sl.SetMax( val.Def * 5 );
			sl.SetDecimals( 0 );
			sl.Wang.SetText( tostring( SGGetConvar( convar ) ) );
			sl.SetToolTip( SGLanguage.GetMessage( "stargate_menu_hint", convar ) );
			( (Panel)sl ).OnValueChanged = ( self, fValue ) =>
			{
				if ( self["NoSend"] is not true )
				{
					SGSetConvar( convar, fValue );
				}
				SetCapConvar( typ, (int)self["ConvarID"]!, convar, fValue );
			};
			return sl;
		}

		var DVScrollBar = Create<DScrollPanel>( "DScrollPanel", CapConvarFrame );
		DVScrollBar.SetPos( 10, 20 );
		DVScrollBar.SetSize( 270, sizeh - 93 );
		DVScrollBar.VBar.DockMargin( 0, 5, 0, 5 );
		double idx = 0;
		for ( var k = 1; k <= limits.Count; k++ )
		{
			var val = limits[k - 1];
			var convar = val.Name;

			var sl = LimitSlider( DVScrollBar, val, k, idx, "cap" );
			var theSlider = sl;
			sl.Wang.OnTextChanged = self =>
			{
				theSlider.ValueChanged( theSlider.Wang.GetValue() );
			};
			SetCapConvar( "cap", k, convar, SGGetConvar( convar ) );
			idx = idx + 1;
		}

		var lframe = Create<DPanel>( "DPanel", CapConvarFrame );
		lframe.SetPos( 15, 0 );
		lframe.SetSize( 250, 15 );

		laber = Create<DLabel>( "DLabel", lframe );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 15, 0 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_46" ) );
		laber.SizeToContents();
		laber.SetColor( Color( 0, 0, 0 ) );
		laber.Center();

		lframe = Create<DPanel>( "DPanel", CapConvarFrame );
		lframe.SetPos( 310, 0 );
		lframe.SetSize( 250, 15 );

		laber = Create<DLabel>( "DLabel", lframe );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 15, 0 );
		laber.SetText( SGLanguage.GetMessage( "stargate_menu_47" ) );
		laber.SizeToContents();
		laber.SetColor( Color( 0, 0, 0 ) );
		laber.Center();

		DVScrollBar = Create<DScrollPanel>( "DScrollPanel", CapConvarFrame );
		DVScrollBar.SetPos( 305, 20 );
		DVScrollBar.SetSize( 270, sizeh - 93 );
		DVScrollBar.VBar.DockMargin( 0, 5, 0, 5 );
		idx = 0;

		if ( game.SinglePlayer() )
		{
			img = Create<DImage>( "DImage", DVScrollBar );
			img.SetPos( 0, 10 );
			img.SetImage( "icon16/information.png" );
			img.SetSize( 16, 16 );

			laber = Create<DLabel>( "DLabel", DVScrollBar );
			laber.SetFont( "OldDefaultSmall" );
			laber.SetPos( 19, 10 );
			laber.SetText( SGLanguage.GetMessage( "stargate_menu_sp" ) );
			laber.SizeToContents();
			//laber:SetColor(Color(0,0,0));
			//laber:Center();
			idx = idx + 1;
		}

		for ( var k = 1; k <= sboxlimits.Count; k++ )
		{
			var val = sboxlimits[k - 1];
			var convar = val.Name;

			var sl = LimitSlider( DVScrollBar, val, k, idx, "sbox" );
			var theSlider = sl;
			sl.Wang.OnTextChanged = self =>
			{
				if ( self["NoSend"] is true ) return;
				theSlider.ValueChanged( theSlider.Wang.GetValue() );
			};
			SetCapConvar( "sbox", k, convar, SGGetConvar( convar ) );
			idx = idx + 1;
		}

		CapPanel["LimitSliders"] = limit_sliders;

		var Frame = (Panel)CapConvarFrame;
		var cfgbutton = Create<DButton>( "DButton", Frame );
		cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_restore_con" ) );
		cfgbutton.SetImage( "icon16/server_delete.png" );
		cfgbutton.SetPos( 0, 395 );
		cfgbutton.SetSize( 290, 28 );
		cfgbutton.DoClick = btn =>
		{
			if ( st.lastWarn != null && IsValid( st.lastWarn ) ) st.lastWarn.Remove();
			DFrame? edit = null;
			edit = ConfirmFrame( Frame, 400, 120, sizew / 2 - 200, sizeh / 2 - 130, SGLanguage.GetMessage( "stargate_cfg_restore_con" ),
				SGLanguage.GetMessage( "stargate_cfg_restore_desc_con" ), SGLanguage.GetMessage( "stargate_cfg_restore_cancel" ), SGLanguage.GetMessage( "stargate_cfg_restore_ok" ),
				() =>
				{
					net.Start( "_sg_config" );
					net.WriteUInt( 10, 8 );
					net.SendToServer();
					foreach ( var val in limits )
					{
						limit_sliders[val.Name].SetValue( val.Def );
					}
					foreach ( var val in sboxlimits )
					{
						limit_sliders[val.Name].SetValue( val.Def );
					}
					GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_cfg_restored_con" ), NOTIFY_GENERIC, 5 );
					surface.PlaySound( "buttons/button9.wav" );
					edit!.Remove();
				} );
			st.lastWarn = edit;
			surface.PlaySound( "buttons/button2.wav" );
		};

		cfgbutton = Create<DButton>( "DButton", Frame );
		cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_save_con" ) );
		cfgbutton.SetImage( "icon16/disk.png" );
		cfgbutton.SetPos( 294, 395 );
		cfgbutton.SetSize( 290, 28 );
		cfgbutton.DoClick = btn =>
		{
			net.Start( "_sg_config" );
			net.WriteUInt( 9, 8 );
			net.WriteUInt( CapConvarsTbl.Count, 8 );
			foreach ( var (name, cfg) in CapConvarsTbl )
			{
				net.WriteString( name );
				net.WriteUInt( cfg.Count, 16 );
				foreach ( var (convar, value) in cfg )
				{
					net.WriteString( convar );
					net.WriteDouble( value );
				}
			}
			net.SendToServer();
			GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_cfg_saved_con" ), NOTIFY_GENERIC, 5 );
			surface.PlaySound( "buttons/button9.wav" );
		};

		var CfgFrame = Create<DPanel>( "DPanel" );
		CfgFrame.PaintFunc = ( self, w, h ) => { };

		var CfgPropertySheet = Create<DPropertySheet>( "DPropertySheet", CfgFrame );
		CfgPropertySheet.SetPos( 1, 0 );
		CfgPropertySheet.SetSize( sizew - 17, sizeh - 36 );
		// fix for fade
		CfgPropertySheet.animFade = Derma_Anim( "Fade", CfgPropertySheet, CrossFade ); // CfgPropertySheet.CrossFade = PropertySheet.CrossFade;

		var CfgEditorFrame = Create<DPanel>( "DPanel" );
		CfgEditorFrame.PaintFunc = ( self, w, h ) => { };

		var cust = new[] { "ent_groups_only", "swep_groups_only", "npc_groups_only", "tool_groups_only", "cap_disabled_ent", "cap_disabled_swep", "cap_disabled_npc", "cap_disabled_tool" };

		// CfgFrame.CfgTable, CfgFrame.SetCfg, CfgFrame.UpdateRest and CfgEditorFrame.DProperties: the fields the Lua puts on the panels
		Dictionary<string, Dictionary<string, object?>> CfgFrame_CfgTable = null!;
		DProperties? CfgEditorFrame_DProperties = null;
		Action UpdateRest = null!;
		Action<string[], object?> SetCfg = ( v, val ) =>
		{
			if ( v[2] == "number" ) val = tonum( val );
			else if ( v[2] == "boolean" ) val = util.tobool( val );
			CfgFrame_CfgTable[v[0]][v[1]] = val;
		};

		Action<Panel, Dictionary<string, Dictionary<string, object?>>> CfgEditor = ( self, tbl ) =>
		{
			if ( CfgEditorFrame_DProperties != null ) CfgEditorFrame_DProperties.Clear();
			CfgFrame_CfgTable = tbl;
			UpdateRest();
			CfgEditorFrame_DProperties = Create<DProperties>( "DProperties", CfgEditorFrame );
			CfgEditorFrame_DProperties.SetPos( 0, 0 );
			CfgEditorFrame_DProperties.SetSize( 567, sizeh - 100 );
			foreach ( var (name, t) in table.SortedPairs( CfgFrame_CfgTable ) )
			{
				if ( table.HasValue( cust, name ) ) continue;
				var lang_name = name;
				if ( SGLanguage.ValidMessage( "sg_sets[" + name + "]" ) )
				{
					lang_name = SGLanguage.GetMessage( "sg_sets[" + name + "]" );
				}
				foreach ( var (k, v) in t )
				{
					if ( k == "SYNC" ) continue;
					var lang_key = k;
					if ( SGLanguage.ValidMessage( "sg_sets[" + name + "][" + k + "]" ) )
					{
						lang_key = SGLanguage.GetMessage( "sg_sets[" + name + "][" + k + "]" );
					}
					else if ( SGLanguage.ValidMessage( "sg_sets_global[" + k + "]" ) )
					{
						lang_key = SGLanguage.GetMessage( "sg_sets_global[" + k + "]" );
					}
					var typ = v is bool ? "boolean" : v is double || v is int ? "number" : "string";
					var row = CfgEditorFrame_DProperties.CreateRow( lang_name, lang_key );
					var cat = CfgEditorFrame_DProperties.GetCategory( lang_name );
					if ( cat != null )
					{
						cat.Expand.SetVisible( false );
						cat.Container.DockMargin( 5, 0, 0, 0 );
						if ( SGLanguage.ValidMessage( "sg_sets[" + name + "][desc]" ) )
						{
							cat.SetToolTip( SGLanguage.GetMessage( "sg_sets[" + name + "][desc]" ) );
						}
					}
					if ( typ == "boolean" )
					{
						row.Setup( "Boolean" );
					}
					else if ( typ == "number" )
					{
						row.Setup( "CapNumber" );
					}
					else
					{
						row.Setup( "Generic", new Dictionary<string, object?>() ); // ??? whats wrong? why needed second parameter now?
					}
					if ( SGLanguage.ValidMessage( "sg_sets[" + name + "][" + k + "][desc]" ) )
					{
						row.SetToolTip( SGLanguage.GetMessage( "sg_sets[" + name + "][" + k + "][desc]" ) );
					}
					else if ( SGLanguage.ValidMessage( "sg_sets_global[" + k + "][desc]" ) )
					{
						row.SetToolTip( SGLanguage.GetMessage( "sg_sets_global[" + k + "][desc]" ) );
					}
					row.SetValue( v );
					row.KeyType = new[] { name, k, typ };
					row.DataChanged = ( self2, val ) =>
					{
						SetCfg( (string[])self2.KeyType!, val );
					};
				}
			}
		};
		CapPanel["CfgEditor"] = CfgEditor;

		var CfgRestFrame = Create<DPanel>( "DPanel" );
		CfgRestFrame.PaintFunc = ( self, w, h ) => { };

		Panel? lastWarn = null; // local lastWarn;

		for ( var i_ = 1; i_ <= 2; i_++ )
		{
			var Frame2 = (Panel)CfgEditorFrame;
			if ( i_ == 2 ) Frame2 = CfgRestFrame;

			cfgbutton = Create<DButton>( "DButton", Frame2 );
			cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_restore" ) );
			cfgbutton.SetImage( "icon16/database_delete.png" );
			cfgbutton.SetPos( 0, 363 );
			cfgbutton.SetSize( 187, 25 );
			cfgbutton.DoClick = btn =>
			{
				if ( lastWarn != null && IsValid( lastWarn ) ) lastWarn.Remove();
				DFrame? edit = null;
				edit = ConfirmFrame( Frame2, 400, 120, sizew / 2 - 200, sizeh / 2 - 130, SGLanguage.GetMessage( "stargate_cfg_restore" ),
					SGLanguage.GetMessage( "stargate_cfg_restore_desc" ), SGLanguage.GetMessage( "stargate_cfg_restore_cancel" ), SGLanguage.GetMessage( "stargate_cfg_restore_ok" ),
					() =>
					{
						net.Start( "_sg_config" );
						net.WriteUInt( 3, 8 );
						net.SendToServer();
						GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_cfg_restored" ), NOTIFY_GENERIC, 5 );
						surface.PlaySound( "buttons/button9.wav" );
						edit!.Remove();
					} );
				lastWarn = edit;
				surface.PlaySound( "buttons/button2.wav" );
			};

			cfgbutton = Create<DButton>( "DButton", Frame2 );
			cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_reload" ) );
			cfgbutton.SetImage( "icon16/database_refresh.png" );
			cfgbutton.SetPos( 190, 363 );
			cfgbutton.SetSize( 187, 25 );
			cfgbutton.DoClick = btn =>
			{
				net.Start( "_sg_config" );
				net.WriteUInt( 4, 8 );
				net.SendToServer();
				GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_cfg_reloaded" ), NOTIFY_GENERIC, 5 );
				surface.PlaySound( "buttons/button9.wav" );
			};

			cfgbutton = Create<DButton>( "DButton", Frame2 );
			cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_save" ) );
			cfgbutton.SetImage( "icon16/disk.png" );
			cfgbutton.SetPos( 380, 363 );
			cfgbutton.SetSize( 187, 25 );
			cfgbutton.DoClick = btn =>
			{
				if ( lastWarn != null && IsValid( lastWarn ) ) lastWarn.Remove();

				foreach ( var (name, cfg) in CfgFrame_CfgTable.ToList() )
				{
					net.Start( "_sg_config" );
					net.WriteUInt( 1, 8 );
					net.WriteString( name );
					// due to bug with floats in writetable i must use this until it will be fixed
					net.WriteUInt( cfg.Count, 16 );
					foreach ( var (k, v) in cfg )
					{
						net.WriteString( k );
						if ( v is double || v is int )
						{
							net.WriteUInt( 0, 8 );
							net.WriteDouble( tonum( v )! .Value );
						}
						else if ( v is bool bv )
						{
							net.WriteUInt( 1, 8 );
							net.WriteBit( bv );
						}
						else
						{
							net.WriteUInt( 2, 8 );
							net.WriteString( (string)v! );
						}
					}
					//net.WriteTable(cfg);
					net.SendToServer();
				}
				net.Start( "_sg_config" );
				net.WriteUInt( 2, 8 );
				net.SendToServer();
				GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_cfg_saved" ), NOTIFY_GENERIC, 5 );
				surface.PlaySound( "buttons/button9.wav" );

				var edit = Create<DFrame>( "DFrame", Frame2 );
				edit.SetSize( 490, 120 );
				edit.SetPos( sizew / 2 - 265, sizeh / 2 - 130 );
				edit.SetTitle( SGLanguage.GetMessage( "stargate_cfg_saved" ) );
				edit.RequestFocus();
				lastWarn = edit;

				var label = Create<DLabel>( "DLabel", edit );
				label.SetPos( 35, 35 );
				label.SetText( SGLanguage.GetMessage( "stargate_cfg_saved_desc" ) );
				label.SizeToContents();

				var img2 = Create<DImage>( "DImage", edit );
				img2.SetPos( 10, 47 );
				img2.SetImage( "icon16/information.png" );
				img2.SetSize( 16, 16 );

				var butt = Create<DButton>( "DButton", edit );
				butt.SetPos( 10, 85 );
				butt.SetText( SGLanguage.GetMessage( "stargate_cfg_saved_restart" ) );
				butt.SetSize( 150, 25 );
				butt.DoClick = self =>
				{
					net.Start( "_sg_config" );
					net.WriteUInt( 8, 8 );
					net.SendToServer();
					edit.Remove();
				};

				butt = Create<DButton>( "DButton", edit );
				butt.SetPos( 170, 85 );
				butt.SetText( SGLanguage.GetMessage( "stargate_cfg_saved_reload" ) );
				butt.SetSize( 150, 25 );
				butt.DoClick = self =>
				{
					SGSetConvar( "stargate_reload" );
					surface.PlaySound( "buttons/button9.wav" );
					edit.Remove();
				};

				butt = Create<DButton>( "DButton", edit );
				butt.SetPos( 330, 85 );
				butt.SetText( SGLanguage.GetMessage( "stargate_cfg_saved_close" ) );
				butt.SetSize( 150, 25 );
				butt.DoClick = self =>
				{
					edit.Remove();
				};
			};
		}

		var CfgGroupFrame = Create<DPanel>( "DPanel" );
		CfgGroupFrame.PaintFunc = ( self, w, h ) => { };

		var name_tbl = NameTable();

		var RestScrollBar = Create<DScrollPanel>( "DScrollPanel", CfgRestFrame );
		RestScrollBar.SetPos( 0, 0 );
		RestScrollBar.SetSize( 567, sizeh - 100 );

		var rest_types = new Dictionary<string, string> { ["ent_groups_only"] = "ent", ["swep_groups_only"] = "swep", ["npc_groups_only"] = "npc", ["tool_groups_only"] = "tool" };
		double y_pos = 0;
		var RestLists = new Dictionary<string, DListView>();
		var RestListsD = new Dictionary<string, DListView>();

		Panel? lastLine = null; // the first `local lastLine;`, the restrictions

		// The two checkboxes (shield, exclude_mod) of the restriction frames.
		DCheckBoxLabel RestCheck( Panel edit, double cy, string msg, string? tip, bool value )
		{
			var check = Create<DCheckBoxLabel>( "DCheckBoxLabel", edit );
			check.SetPos( 10, cy );
			check.SetText( msg );
			if ( tip != null ) check.SetToolTip( tip );
			check.SetValue( value );
			check.SizeToContents();
			return check;
		}

		foreach ( var (restk, rest) in rest_types.ToList() )
		{
			var yp = y_pos;
			lframe = Create<DPanel>( "DPanel", RestScrollBar );
			lframe.SetPos( 0, yp );
			lframe.SetSize( 547, 15 );

			laber = Create<DLabel>( "DLabel", lframe );
			laber.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_" + rest ) );
			laber.SizeToContents();
			laber.SetColor( Color( 0, 0, 0 ) );
			laber.Center();

			var RestList = Create<DListView>( "DListView", RestScrollBar );
			RestLists[rest + "_groups_only"] = RestList;
			RestList.SetMultiSelect( true );
			RestList.SetPos( 0, yp + 20 );
			RestList.SetSize( 547, 200 );
			RestList.AddColumn( SGLanguage.GetMessage( "stargate_cfg_rest_name" ) );
			RestList.AddColumn( SGLanguage.GetMessage( "stargate_cfg_rest_group" ) );
			RestList.DoDoubleClick = ( self, line, data ) =>
			{
				if ( lastLine != null && IsValid( lastLine ) ) lastLine.Remove();
				var edit = Create<DFrame>( "DFrame", CfgRestFrame );
				edit.SetSize( 400, 150 );
				edit.SetPos( sizew / 2 - 200, sizeh / 2 - 130 );
				//local x,y = data:GetPos();
				//edit:SetPos(sizew/2-200,y)
				edit.SetTitle( tostring( data.GetColumnText( 1 ) ) );
				edit.RequestFocus();
				edit["line"] = data;
				lastLine = edit;

				var value = TrimExplode( tostring( data.GetColumnText( 2 ) ), "," );
				string groups = ""; bool add_shield = false, exclude = false;
				foreach ( var val in value )
				{
					if ( val == "add_shield" ) { add_shield = true; continue; }
					if ( val == "exclude_mod" ) { exclude = true; continue; }
					if ( groups != "" ) { groups = groups + ","; }
					groups = groups + val;
				}

				var label = Create<DLabel>( "DLabel", edit );
				label.SetPos( 15, 30 );
				label.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_ugroup" ) );
				label.SizeToContents();

				var text = Create<DTextEntry>( "DTextEntry", edit );
				text.SetValue( groups );
				text.SetPos( 10, 50 );
				text.SetSize( 380, 20 );

				var check = RestCheck( edit, 80, SGLanguage.GetMessage( "stargate_cfg_rest_shield" ), null, add_shield );
				var check_exc = RestCheck( edit, 100, SGLanguage.GetMessage( "stargate_cfg_rest_exclud" ), SGLanguage.GetMessage( "stargate_cfg_rest_exclud_desc" ), exclude );

				var butt = Create<DButton>( "DButton", edit );
				butt.SetPos( 130, 120 );
				butt.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_save" ) );
				butt.SetSize( 150, 25 );
				butt.DoClick = self2 =>
				{
					var val = Trim( text.GetValue() );
					if ( val != "" )
					{
						if ( check.GetChecked() )
						{
							val = val + ",add_shield";
						}
						if ( check_exc.GetChecked() )
						{
							val = val + ",exclude_mod";
						}
						var eline = (DListView_Line)edit["line"]!;
						eline.SetColumnText( 2, val );
						if ( !CfgFrame_CfgTable.ContainsKey( rest + "_groups_only" ) ) CfgFrame_CfgTable[rest + "_groups_only"] = new();
						CfgFrame_CfgTable[rest + "_groups_only"][tostring( eline.GetColumnText( 3 ) )] = val;
						edit.Remove();
					}
				};
			};

			var RestDel = Create<DButton>( "DButton", RestScrollBar );
			RestDel.SetPos( 0, yp + 225 );
			RestDel.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_del" ) );
			RestDel.SetImage( "icon16/table_delete.png" );
			RestDel.SetSize( 270, 25 );
			RestDel.DoClick = self =>
			{
				if ( lastLine != null && IsValid( lastLine ) ) lastLine.Remove();
				var lines = RestList.GetSelected();
				foreach ( var v in lines.ToList() )
				{
					CfgFrame_CfgTable[rest + "_groups_only"][tostring( v.GetColumnText( 3 ) )] = "";
					RestList.RemoveLine( v.GetID() );
				}
			};

			lframe = Create<DPanel>( "DPanel", RestScrollBar );
			lframe.SetPos( 0, yp + 255 );
			lframe.SetSize( 547, 15 );

			laber = Create<DLabel>( "DLabel", lframe );
			laber.SetText( SGLanguage.GetMessage( "stargate_cfg_restd_" + rest ) );
			laber.SizeToContents();
			laber.SetColor( Color( 0, 0, 0 ) );
			laber.Center();

			var RestListD = Create<DListView>( "DListView", RestScrollBar );
			RestListsD["cap_disabled_" + rest] = RestListD;
			RestListD.SetMultiSelect( true );
			RestListD.SetPos( 0, yp + 275 );
			RestListD.SetSize( 547, 200 );
			RestListD.AddColumn( SGLanguage.GetMessage( "stargate_cfg_rest_name" ) );

			RestDel = Create<DButton>( "DButton", RestScrollBar );
			RestDel.SetPos( 0, yp + 480 );
			RestDel.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_del" ) );
			RestDel.SetImage( "icon16/table_delete.png" );
			RestDel.SetSize( 270, 25 );
			RestDel.DoClick = self =>
			{
				if ( lastLine != null && IsValid( lastLine ) ) lastLine.Remove();
				var lines = RestListD.GetSelected();
				foreach ( var v in lines.ToList() )
				{
					CfgFrame_CfgTable["cap_disabled_" + rest][tostring( v.GetColumnText( 2 ) )] = "";
					RestListD.RemoveLine( v.GetID() );
				}
			};

			var RestAdd = Create<DButton>( "DButton", RestScrollBar );
			RestAdd.SetPos( 277, yp + 225 );
			RestAdd.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_add_" + rest ) );
			RestAdd.SetImage( "icon16/table_add.png" );
			RestAdd.SetSize( 270, 25 );
			RestAdd.DoClick = self =>
			{
				if ( lastLine != null && IsValid( lastLine ) ) lastLine.Remove();
				var edit = Create<DFrame>( "DFrame", CfgRestFrame );
				edit.SetSize( 400, 170 );
				edit.SetPos( sizew / 2 - 200, sizeh / 2 - 130 );
				edit.SetTitle( SGLanguage.GetMessage( "stargate_cfg_rest_add_" + rest ) );
				edit.RequestFocus();
				lastLine = edit;

				var sel = Create<DComboBox>( "DComboBox", edit );
				sel.SetPos( 10, 30 );
				sel.SetSize( 380, 20 );
				sel.SetValue( SGLanguage.GetMessage( "stargate_cfg_rest_sel_" + rest ) );

				var exs_tbl = new HashSet<string>();
				foreach ( var v in RestList.GetLines().Values )
				{
					exs_tbl.Add( tostring( v.GetColumnText( 3 ) ) );
				}
				foreach ( var v in RestListD.GetLines().Values )
				{
					exs_tbl.Add( tostring( v.GetColumnText( 2 ) ) );
				}

				foreach ( var (k, v) in table.SortedPairsByValue( name_tbl[rest] ) )
				{
					var key = table.KeyFromValue( name_tbl[rest], v )!;
					if ( !exs_tbl.Contains( key ) )
					{
						sel.AddChoice( v + " (" + key + ")", key );
					}
				}
				sel.OnSelectData = ( self2, index, name, key ) =>
				{
					self2["key"] = key;
					self2["value"] = name;
				};

				var label = Create<DLabel>( "DLabel", edit );
				label.SetPos( 15, 55 );
				label.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_ugroup" ) );
				label.SizeToContents();

				var text = Create<DTextEntry>( "DTextEntry", edit );
				text.SetValue( "admin,superadmin" );
				text.SetPos( 10, 75 );
				text.SetSize( 380, 20 );

				var check = RestCheck( edit, 100, SGLanguage.GetMessage( "stargate_cfg_rest_shield" ), null, true );
				var check_exc = RestCheck( edit, 120, SGLanguage.GetMessage( "stargate_cfg_rest_exclud" ), SGLanguage.GetMessage( "stargate_cfg_rest_exclud_desc" ), false );

				var butt = Create<DButton>( "DButton", edit );
				butt.SetPos( 130, 140 );
				butt.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_add" ) );
				butt.SetSize( 150, 25 );
				butt.DoClick = self2 =>
				{
					var name = sel["value"] as string;
					if ( name == null ) return;
					var key = (string)sel["key"]!;
					var val = Trim( text.GetValue() );
					if ( val != "" )
					{
						if ( check.GetChecked() )
						{
							val = val + ",add_shield";
						}
						if ( check_exc.GetChecked() )
						{
							val = val + ",exclude_mod";
						}
						RestList.AddLine( name, val, key );
						if ( !CfgFrame_CfgTable.ContainsKey( rest + "_groups_only" ) ) CfgFrame_CfgTable[rest + "_groups_only"] = new();
						CfgFrame_CfgTable[rest + "_groups_only"][key] = val;
						edit.Remove();
					}
				};
			};

			var DRestAdd = Create<DButton>( "DButton", RestScrollBar );
			DRestAdd.SetPos( 277, yp + 480 );
			DRestAdd.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_dis_" + rest ) );
			DRestAdd.SetImage( "icon16/table_add.png" );
			DRestAdd.SetSize( 270, 25 );
			DRestAdd.DoClick = self =>
			{
				if ( lastLine != null && IsValid( lastLine ) ) lastLine.Remove();
				var edit = Create<DFrame>( "DFrame", CfgRestFrame );
				edit.SetSize( 400, 90 );
				edit.SetPos( sizew / 2 - 200, sizeh / 2 - 130 );
				edit.SetTitle( SGLanguage.GetMessage( "stargate_cfg_rest_dis_" + rest ) );
				edit.RequestFocus();
				lastLine = edit;

				var sel = Create<DComboBox>( "DComboBox", edit );
				sel.SetPos( 10, 30 );
				sel.SetSize( 380, 20 );
				sel.SetValue( SGLanguage.GetMessage( "stargate_cfg_rest_sel_" + rest ) );

				var exs_tbl = new HashSet<string>();
				foreach ( var v in RestListD.GetLines().Values )
				{
					exs_tbl.Add( tostring( v.GetColumnText( 2 ) ) );
				}

				foreach ( var (k, v) in table.SortedPairsByValue( name_tbl[rest] ) )
				{
					var key = table.KeyFromValue( name_tbl[rest], v )!;
					if ( !exs_tbl.Contains( key ) )
					{
						sel.AddChoice( v + " (" + key + ")", key );
					}
				}
				sel.OnSelectData = ( self2, index, name, key ) =>
				{
					self2["key"] = key;
					self2["value"] = name;
				};

				var butt = Create<DButton>( "DButton", edit );
				butt.SetPos( 130, 60 );
				butt.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_add" ) );
				butt.SetSize( 150, 25 );
				butt.DoClick = self2 =>
				{
					var name = sel["value"] as string;
					if ( name == null ) return;
					var key = (string)sel["key"]!;
					RestListD.AddLine( name, key );
					if ( !CfgFrame_CfgTable.ContainsKey( "cap_disabled_" + rest ) ) CfgFrame_CfgTable["cap_disabled_" + rest] = new();
					CfgFrame_CfgTable["cap_disabled_" + rest][key] = true;
					edit.Remove();
					foreach ( var v in RestList.GetLines().Values.ToList() )
					{
						if ( tostring( v.GetColumnText( 3 ) ) == key )
						{
							CfgFrame_CfgTable[rest + "_groups_only"][tostring( v.GetColumnText( 3 ) )] = "";
							RestList.RemoveLine( v.GetID() );
						}
					}
				};
			};

			y_pos = 510 + y_pos;
		}

		UpdateRest = () =>
		{
			// local rest_types = rest_types; (the same table)
			rest_types["cap_disabled_ent"] = "ent";
			rest_types["cap_disabled_swep"] = "swep";
			rest_types["cap_disabled_npc"] = "npc";
			rest_types["cap_disabled_tool"] = "tool";
			foreach ( var (restk, rest) in rest_types.ToList() )
			{
				DListView RList; var dis = false;
				if ( restk.StartsWith( "cap_disabled_" ) ) { RList = RestListsD[restk]; dis = true; } // restk:find("cap_disabled_")
				else RList = RestLists[restk];
				RList.Clear();
				if ( CfgFrame_CfgTable.TryGetValue( restk, out var cfgT ) )
				{
					foreach ( var (k, v) in cfgT.ToList() )
					{
						if ( v is "" || dis && v is false ) continue;
						var cat_name = name_tbl[rest].TryGetValue( k, out var cn ) ? cn : k;
						if ( cat_name != k ) cat_name = cat_name + " (" + k + ")";
						if ( dis )
						{
							RList.AddLine( cat_name, k );
						}
						else
						{
							RList.AddLine( cat_name, v, k );
						}
					}
				}
			}
		};

		y_pos = 0;
		Panel? lastLineG = null; // the second `local lastLine;`, the groups
		var GroupLists = new Dictionary<string, DListView>();
		var dgrp = new Dictionary<int, string[]> { [1] = new[] { "M@", "P@", "I@", "OT", "O@" }, [2] = new[] { "U@#", "SGI", "DST" } };
		Dictionary<string, Dictionary<string, object?>> CfgGroupFrame_CfgTable = null!;

		for ( var i_ = 1; i_ <= 2; i_++ )
		{
			var ii = i_;
			string grp_type = "stargate_custom_groups", grp_lang = "";
			if ( ii == 2 ) { grp_type = "stargate_custom_types"; grp_lang = "u"; }
			var yp = y_pos;

			lframe = Create<DPanel>( "DPanel", CfgGroupFrame );
			lframe.SetPos( 0, yp );
			lframe.SetSize( 567, 15 );

			laber = Create<DLabel>( "DLabel", lframe );
			laber.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_title" + grp_lang ) );
			laber.SizeToContents();
			laber.SetColor( Color( 0, 0, 0 ) );
			laber.Center();

			var GroupList = Create<DListView>( "DListView", CfgGroupFrame );
			GroupLists[grp_type] = GroupList;
			GroupList.SetMultiSelect( true );
			GroupList.SetPos( 0, yp + 20 );
			GroupList.SetSize( 567, 125 );
			GroupList.AddColumn( SGLanguage.GetMessage( "stargate_cfg_grp_addr" ) );
			GroupList.AddColumn( SGLanguage.GetMessage( "stargate_cfg_grp_name" ) );
			var gt = grp_type; var gl = grp_lang;
			GroupList.DoDoubleClick = ( self, line, data ) =>
			{
				if ( lastLineG != null && IsValid( lastLineG ) ) lastLineG.Remove();
				var val = tostring( data.GetColumnText( 1 ) );
				var nams = tostring( data.GetColumnText( 2 ) );
				var shar = false;
				if ( sub( nams, -8 ) == " !SHARED" )
				{
					shar = true;
					nams = sub( nams, 0, -9 );
				}
				var edit = Create<DFrame>( "DFrame", CfgGroupFrame );
				if ( ii == 2 )
				{
					edit.SetSize( 400, 110 );
				}
				else
				{
					edit.SetSize( 400, 90 );
				}
				edit.SetPos( sizew / 2 - 200, sizeh / 2 - 130 );
				edit.SetTitle( val );
				edit.RequestFocus();
				lastLineG = edit;
				edit["line"] = data;

				var label = Create<DLabel>( "DLabel", edit );
				label.SetPos( 15, 35 );
				label.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_add2" + gl ) );
				label.SizeToContents();

				var name = Create<DTextEntry>( "DTextEntry", edit );
				name.SetPos( label.GetWide() + 20, 33 );
				name.SetSize( 370 - label.GetWide(), 20 );
				name.SetText( nams );
				name.SetAllowNonAsciiCharacters( true );

				DCheckBoxLabel? shared = null;
				if ( ii == 2 )
				{
					shared = Create<DCheckBoxLabel>( "DCheckBoxLabel", edit );
					shared.SetPos( 15, 60 );
					shared.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_shared" ) );
					shared.SetToolTip( SGLanguage.GetMessage( "stargate_cfg_grp_shared_desc" ) );
					shared.SetValue( shar );
					shared.SizeToContents();
				}

				var butt = Create<DButton>( "DButton", edit );
				if ( ii == 2 )
				{
					butt.SetPos( 130, 80 );
				}
				else
				{
					butt.SetPos( 130, 60 );
				}
				butt.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_save" ) );
				butt.SetSize( 150, 25 );
				butt.DoClick = self2 =>
				{
					var nam = Trim( name.GetValue() );
					if ( nam != "" )
					{
						if ( ii == 2 && shared!.GetChecked() )
						{
							nam = nam + " !SHARED";
						}
						( (DListView_Line)edit["line"]! ).SetColumnText( 2, nam );
						if ( !CfgGroupFrame_CfgTable.ContainsKey( gt ) ) CfgGroupFrame_CfgTable[gt] = new();
						CfgGroupFrame_CfgTable[gt][val] = nam;
						edit.Remove();
					}
					else
					{
						surface.PlaySound( "buttons/button2.wav" );
					}
				};
			};

			var RestDel = Create<DButton>( "DButton", CfgGroupFrame );
			RestDel.SetPos( 0, yp + 150 );
			RestDel.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_del" ) );
			RestDel.SetImage( "icon16/table_delete.png" );
			RestDel.SetSize( 280, 25 );
			RestDel.DoClick = self =>
			{
				if ( lastLineG != null && IsValid( lastLineG ) ) lastLineG.Remove();
				var lines = GroupList.GetSelected();
				foreach ( var v in lines.ToList() )
				{
					CfgGroupFrame_CfgTable[gt].Remove( tostring( v.GetColumnText( 1 ) ) );
					GroupList.RemoveLine( v.GetID() );
				}
			};

			var RestAdd = Create<DButton>( "DButton", CfgGroupFrame );
			RestAdd.SetPos( 287, yp + 150 );
			RestAdd.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_add" + grp_lang ) );
			RestAdd.SetImage( "icon16/table_add.png" );
			RestAdd.SetSize( 280, 25 );
			RestAdd.DoClick = self =>
			{
				if ( lastLineG != null && IsValid( lastLineG ) ) lastLineG.Remove();
				var edit = Create<DFrame>( "DFrame", CfgGroupFrame );
				if ( ii == 2 )
				{
					edit.SetSize( 400, 130 );
				}
				else
				{
					edit.SetSize( 400, 110 );
				}
				edit.SetPos( sizew / 2 - 200, sizeh / 2 - 130 );
				edit.SetTitle( SGLanguage.GetMessage( "stargate_cfg_grp_add" + gl ) );
				edit.RequestFocus();
				lastLineG = edit;

				var exs_tbl = new HashSet<string>();
				foreach ( var v in GroupList.GetLines().Values )
				{
					exs_tbl.Add( tostring( v.GetColumnText( 1 ) ) );
				}

				var label = Create<DLabel>( "DLabel", edit );
				label.SetPos( 15, 30 );
				label.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_add1" + gl ) );
				label.SizeToContents();

				var warn = Create<DLabel>( "DLabel", edit );
				warn.SetPos( label.GetWide() + 60 + ( ii - 1 ) * 10, 30 );
				warn.SetText( "" );
				warn.SizeToContents();
				warn.SetVisible( false );

				var text = Create<DTextEntry>( "DTextEntry", edit );
				text.SetPos( label.GetWide() + 20, 28 );
				if ( ii == 2 )
				{
					text.SetSize( 40, 20 );
				}
				else
				{
					text.SetSize( 30, 20 );
				}
				text.SetToolTip( SGLanguage.GetMessage( "stargate_cfg_grp_desc" + gl, string.Join( ", ", dgrp[ii] ) ) );
				text.OnTextChanged = TextEntry =>
				{
					var txt = ( (DTextEntry)TextEntry ).GetValue();
					var pos = ( (DTextEntry)TextEntry ).GetCaretPos();
					var len = txt.Length;
					var letters = TrimExplode( LuaPattern.Gsub( txt.ToUpperInvariant(), "[^0-9A-Z@#]", "" ).Result, "" ); // Upper, remove invalid chars and split!
					txt = ""; // Wipe
					foreach ( var v in letters )
					{
						if ( LuaPattern.Find( txt, v ) == null )
						{
							txt = txt + v;
						}
					}
					txt = sub( txt, 1, 3 );
					if ( ii == 2 )
					{
						if ( letters.Length >= 1 && letters[0] == "#" ) txt = "";
						if ( letters.Length >= 2 && letters[1] == "#" ) txt = sub( txt, 1, 1 );
					}
					if ( table.HasValue( dgrp[ii], txt ) || exs_tbl.Contains( txt ) )
					{
						txt = sub( txt, 1, ii );
						surface.PlaySound( "buttons/button2.wav" );
						warn.SetVisible( true );
						warn.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_err" ) );
						warn.SizeToContents();
					}
					else
					{
						warn.SetVisible( false );
					}
					TextEntry.SetText( txt );
					TextEntry.SetCaretPos( (int)math.Clamp( pos - ( len - ( letters.Length == 1 && letters[0] == "" ? 0 : letters.Length ) ), 0, txt.Length ) ); // Reset the caretpos!
				};

				label = Create<DLabel>( "DLabel", edit );
				label.SetPos( 15, 55 );
				label.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_add2" + gl ) );
				label.SizeToContents();

				var name = Create<DTextEntry>( "DTextEntry", edit );
				name.SetPos( label.GetWide() + 20, 53 );
				name.SetSize( 370 - label.GetWide(), 20 );
				name.SetAllowNonAsciiCharacters( true );

				DCheckBoxLabel? shared = null;
				if ( ii == 2 )
				{
					shared = Create<DCheckBoxLabel>( "DCheckBoxLabel", edit );
					shared.SetPos( 15, 80 );
					shared.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_shared" ) );
					shared.SetToolTip( SGLanguage.GetMessage( "stargate_cfg_grp_shared_desc" ) );
					shared.SetValue( true );
					shared.SizeToContents();
				}

				var butt = Create<DButton>( "DButton", edit );
				if ( ii == 2 )
				{
					butt.SetPos( 130, 100 );
				}
				else
				{
					butt.SetPos( 130, 80 );
				}
				butt.SetText( SGLanguage.GetMessage( "stargate_cfg_rest_add" ) );
				butt.SetSize( 150, 25 );
				butt.DoClick = self2 =>
				{
					var val = Trim( text.GetValue() );
					var nam = Trim( name.GetValue() );
					if ( val.Length == ( ii + 1 ) && nam != "" )
					{
						if ( ii == 2 && shared!.GetChecked() )
						{
							nam = nam + " !SHARED";
						}
						GroupList.AddLine( val, nam );
						if ( !CfgGroupFrame_CfgTable.ContainsKey( gt ) ) CfgGroupFrame_CfgTable[gt] = new();
						CfgGroupFrame_CfgTable[gt][val] = nam;
						edit.Remove();
					}
					else
					{
						warn.SetVisible( true );
						warn.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_err2" ) );
						warn.SizeToContents();
						surface.PlaySound( "buttons/button2.wav" );
					}
				};
			};

			y_pos = 180;
		}

		cfgbutton = Create<DButton>( "DButton", CfgGroupFrame );
		cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_reload" ) );
		cfgbutton.SetImage( "icon16/database_refresh.png" );
		cfgbutton.SetPos( 0, 360 );
		cfgbutton.SetSize( 280, 28 );
		cfgbutton.DoClick = btn =>
		{
			net.Start( "_sg_config" );
			net.WriteUInt( 7, 8 );
			net.SendToServer();
			GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_cfg_grp_reloaded" ), NOTIFY_GENERIC, 5 );
			surface.PlaySound( "buttons/button9.wav" );
		};

		cfgbutton = Create<DButton>( "DButton", CfgGroupFrame );
		cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_grp_save" ) );
		cfgbutton.SetImage( "icon16/disk.png" );
		cfgbutton.SetPos( 287, 360 );
		cfgbutton.SetSize( 280, 28 );
		cfgbutton.DoClick = btn =>
		{
			foreach ( var (name, cfg) in CfgGroupFrame_CfgTable.ToList() )
			{
				net.Start( "_sg_config" );
				net.WriteUInt( 1, 8 );
				net.WriteString( name );
				net.WriteUInt( cfg.Count, 16 );
				foreach ( var (k, v) in cfg )
				{
					net.WriteString( k );
					net.WriteUInt( 2, 8 );
					net.WriteString( (string)v! );
				}
				//net.WriteTable(cfg);
				net.SendToServer();
			}
			net.Start( "_sg_config" );
			net.WriteUInt( 6, 8 );
			net.SendToServer();
			GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_cfg_grp_saved" ), NOTIFY_GENERIC, 5 );
			surface.PlaySound( "buttons/button9.wav" );
		};

		Action<Panel, Dictionary<string, Dictionary<string, object?>>> CfgGrpEditor = ( self, tbl ) =>
		{
			CfgGroupFrame_CfgTable = tbl;
			foreach ( var (cat, cfg) in tbl.ToList() )
			{
				var RList = GroupLists[cat];
				RList.Clear();
				foreach ( var (k, v) in cfg )
				{
					RList.AddLine( k, v );
				}
			}
		};
		CapPanel["CfgGrpEditor"] = CfgGrpEditor;

		var CfgSheetSended = false; // CfgPropertySheet.CFGSended
		CfgPropertySheet.SetActiveTabFn = ( self, active ) =>
		{
			if ( !CfgSheetSended && active!.GetText() == SGLanguage.GetMessage( "stargate_cfg_tab3" ) )
			{
				CfgSheetSended = true;
				net.Start( "_sg_config" );
				net.WriteUInt( 5, 8 );
				net.SendToServer();
			}
			CfgPropertySheet.PanelSetActiveTab( active ); // CfgPropertySheet:__SetActiveTab(active)
		};

		CfgPropertySheet.AddSheet( SGLanguage.GetMessage( "stargate_cfg_tab1" ), CfgEditorFrame, "icon16/script_edit.png", false, false, null );
		CfgPropertySheet.AddSheet( SGLanguage.GetMessage( "stargate_cfg_tab2" ), CfgRestFrame, "icon16/server_edit.png", false, false, null );
		CfgPropertySheet.AddSheet( SGLanguage.GetMessage( "stargate_cfg_tab3" ), CfgGroupFrame, "icon16/world_edit.png", false, false, null );

		var BackupFrame = Create<DPanel>( "DPanel" );
		BackupFrame.PaintFunc = ( self, w, h ) =>
		{
			// Small frames
			var alpha = self.GetAlpha();
			var col = Color( 170, 170, 170, alpha );
			var col2 = Color( 100, 100, 100, alpha );
			var bor = 6;
			var diff = 2;

			Box( bor, 5, 5, 577, 385, diff, col, col2 );
		};

		laber = Create<DLabel>( "DLabel", BackupFrame );
		laber.SetFont( "OldDefaultSmall" );
		laber.SetPos( 10, 10 );
		laber.SetText( SGLanguage.GetMessage( "stargate_cfg_backup_title" ) );
		laber.SetSize( 567, 15 );
		laber.SetContentAlignment( 5 );
		//laber:CenterHorizontal()

		var CfgList = Create<DListView>( "DListView", BackupFrame );
		object? CfgList_CfgTable = null; // CfgList.CfgTable
		CfgList.SetMultiSelect( true );
		CfgList.SetPos( 10, 30 );
		CfgList.SetSize( 567, sizeh - 105 );
		CfgList.AddColumn( SGLanguage.GetMessage( "stargate_cfg_backup_file" ) );
		Action<Panel, string, string> OpenCfgView = null!;
		CfgList.DoDoubleClick = ( self, line, data ) =>
		{
			var val = tostring( data.GetColumnText( 1 ) );
			OpenCfgView( CapPanel, val, SGLanguage.GetMessage( "stargate_cfg_backup_loading" ) );
			net.Start( "_sg_config" );
			net.WriteUInt( 11, 8 );
			net.WriteUInt( 2, 4 );
			net.WriteString( val );
			net.SendToServer();
		};

		cfgbutton = Create<DButton>( "DButton", BackupFrame );
		cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_backup_delete" ) );
		cfgbutton.SetImage( "icon16/drive_delete.png" );
		cfgbutton.SetPos( 10, 395 );
		cfgbutton.SetSize( 185, 28 );
		cfgbutton.DoClick = btn =>
		{
			var rmf = new Dictionary<string, object?>();
			var lines = CfgList.GetSelected();
			foreach ( var v in lines.ToList() )
			{
				rmf[tostring( v.GetColumnText( 1 ) )] = true;
				( (System.Collections.IDictionary)CfgList_CfgTable! ).Remove( tostring( v.GetColumnText( 1 ) ) );
				CfgList.RemoveLine( v.GetID() );
			}
			if ( rmf.Count > 0 )
			{
				net.Start( "_sg_config" );
				net.WriteUInt( 11, 8 );
				net.WriteUInt( 1, 4 );
				net.WriteTable( rmf );
				net.SendToServer();
			}
		};

		cfgbutton = Create<DButton>( "DButton", BackupFrame );
		cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_backup_view" ) );
		cfgbutton.SetImage( "icon16/drive_magnify.png" );
		cfgbutton.SetPos( 201, 395 );
		cfgbutton.SetSize( 185, 28 );
		cfgbutton.DoClick = btn =>
		{
			var lines = CfgList.GetSelected();
			for ( var k = 0; k < lines.Count; k++ )
			{
				CfgList.DoDoubleClick!( CfgList, k + 1, lines[k] );
				break;
			}
		};

		cfgbutton = Create<DButton>( "DButton", BackupFrame );
		cfgbutton.SetText( SGLanguage.GetMessage( "stargate_cfg_backup_load" ) );
		cfgbutton.SetImage( "icon16/drive_go.png" );
		cfgbutton.SetPos( 392, 395 );
		cfgbutton.SetSize( 185, 28 );
		Panel? lastWarnB = null; // the `local lastWarn` of the backup frame
		cfgbutton.DoClick = btn =>
		{
			if ( lastWarnB != null && IsValid( lastWarnB ) ) lastWarnB.Remove();

			var lines = CfgList.GetSelected();
			var fil = "";
			for ( var k = 0; k < lines.Count; k++ )
			{
				fil = tostring( lines[k].GetColumnText( 1 ) );
				break;
			}
			if ( fil == "" ) return;

			var edit = Create<DFrame>( "DFrame", BackupFrame );
			edit.SetSize( 400, 120 );
			edit.Center();
			//local x,y = data:GetPos();
			//edit:SetPos(sizew/2-200,y)
			edit.SetTitle( SGLanguage.GetMessage( "stargate_cfg_backup_con" ) );
			edit.RequestFocus();
			lastWarnB = edit;

			var label = Create<DLabel>( "DLabel", edit );
			label.SetPos( 35, 35 );
			label.SetText( SGLanguage.GetMessage( "stargate_cfg_backup_desc_con", fil ) );
			label.SizeToContents();

			var img2 = Create<DImage>( "DImage", edit );
			img2.SetPos( 10, 47 );
			img2.SetImage( "icon16/error.png" );
			img2.SetSize( 16, 16 );

			var butt = Create<DButton>( "DButton", edit );
			butt.SetPos( 40, 85 );
			butt.SetText( SGLanguage.GetMessage( "stargate_cfg_backup_cancel" ) );
			butt.SetSize( 150, 25 );
			butt.DoClick = self =>
			{
				edit.Remove();
			};

			butt = Create<DButton>( "DButton", edit );
			butt.SetPos( 210, 85 );
			butt.SetText( SGLanguage.GetMessage( "stargate_cfg_backup_ok" ) );
			butt.SetSize( 150, 25 );
			butt.DoClick = self =>
			{
				net.Start( "_sg_config" );
				net.WriteUInt( 11, 8 );
				net.WriteUInt( 3, 4 );
				net.WriteString( fil );
				net.SendToServer();
				GAMEMODE.AddNotify( SGLanguage.GetMessage( "stargate_cfg_backup_loaded" ), NOTIFY_GENERIC, 5 );
				surface.PlaySound( "buttons/button9.wav" );
				edit.Remove();
				CapPanel["CFGSended"] = false;
				net.Start( "_sg_config" );
				net.WriteUInt( 5, 8 );
				net.SendToServer();
			};
			surface.PlaySound( "buttons/button2.wav" );
		};

		Action<Panel, object?> CfgListFn = ( self, tbl ) =>
		{
			CfgList_CfgTable = tbl;
			CfgList.Clear();
			foreach ( var k in KeysOf( tbl ) )
			{
				CfgList.AddLine( k );
			}
			CfgList.SortByColumn( 1 );
		};
		CapPanel["CfgList"] = CfgListFn;

		//local lastView
		OpenCfgView = ( self, name, data ) =>
		{
			if ( CapPanel["lastCfgView"] is Panel lcv && IsValid( lcv ) ) lcv.Remove();
			var edit = Create<DFrame>( "DFrame", BackupFrame );
			edit.SetSize( 550, 350 );
			//edit:SetPos(sizew/2-200,sizeh/2-200);
			edit.SetTitle( name );
			edit.Center();
			edit.RequestFocus();
			CapPanel["lastCfgView"] = edit;

			var label = Create<DTextEntry>( "DTextEntry", edit );
			label.SetPos( 10, 35 );
			label.SetText( data );
			label.Text = data;
			label.SizeToContents();
			label.Dock( FILL );
			label.SetEditable( true );
			label.SetMultiline( true );
			label.SetVerticalScrollbarEnabled( true );

			edit["TxtField"] = label;
		};
		CapPanel["OpenCfgView"] = OpenCfgView;

		// PropertySheet.__SetActiveTab = PropertySheet.SetActiveTab;
		PropertySheet.SetActiveTabFn = ( self, active ) =>
		{
			if ( CapPanel["CFGSended"] is not true && active!.GetText() == SGLanguage.GetMessage( "stargate_menu_t4" ) )
			{
				CapPanel["CFGSended"] = true;
				net.Start( "_sg_config" );
				net.WriteUInt( 0, 8 );
				net.SendToServer();
			}
			if ( CapPanel["CFGBackupSended"] is not true && active!.GetText() == SGLanguage.GetMessage( "stargate_menu_t6" ) )
			{
				//CapPanel.CFGBackupSended = true;
				net.Start( "_sg_config" );
				net.WriteUInt( 11, 8 );
				net.WriteUInt( 0, 4 );
				net.SendToServer();
			}
			PropertySheet.PanelSetActiveTab( active ); // PropertySheet:__SetActiveTab(active)
		};

		PropertySheet.AddSheet( SGLanguage.GetMessage( "stargate_menu_t1" ), GroupConvarFrame, "gui/cap_logo", false, false, null );
		PropertySheet.AddSheet( SGLanguage.GetMessage( "stargate_menu_t2" ), CapConvarFrame, "icon16/server.png", false, false, null );
		PropertySheet.AddSheet( SGLanguage.GetMessage( "stargate_menu_t4" ), CfgFrame, "icon16/wrench.png", false, false, null );
		PropertySheet.AddSheet( SGLanguage.GetMessage( "stargate_menu_t5" ), AdminFrame, "icon16/shield.png", false, false, null );
		PropertySheet.AddSheet( SGLanguage.GetMessage( "stargate_menu_t6" ), BackupFrame, "icon16/drive_disk.png", false, false, null );
	}

	// ---------------------------------------------------------------------------------------------------------------------------------------

	static void ConvarsReceive()
	{
		var st = St;
		var mode = net.ReadUInt( 4 );
		var count = net.ReadUInt( 8 );
		var rf = new Dictionary<string, int>();
		for ( var i = 1; i <= count; i++ )
		{
			var name = net.ReadString();
			st.sg_convars[name] = net.ReadUInt( 20 );
			if ( mode == 0 )
			{
				st.sg_def_convars[name] = net.ReadUInt( 20 );
			}
			else
			{
				rf[name] = st.sg_convars[name];
			}
		}
		if ( mode == 1 )
		{
			if ( st.CapPanel != null && st.CapPanel["LimitSliders"] is Dictionary<string, DOldNumSlider> sliders )
			{
				foreach ( var (k, v) in rf )
				{
					var slider = sliders[k];
					slider["NoSend"] = true;
					slider.SetValue( (double)v );
					slider["NoSend"] = false;
				}
			}
		}
		else
		{
			SG_Settings_OpenNet();
		}
	}

	static void ConfigReceive()
	{
		var st = St;
		var CapPanel = st.CapPanel;
		var typ = net.ReadUInt( 8 );
		if ( typ == 0 )
		{
			st.CFGEditor = new();
		}
		else if ( typ == 1 )
		{
			// due to bug with floats in writetable i must use this until it will be fixed
			var cat = net.ReadString();
			st.CFGEditor[cat] = new();
			var count = net.ReadUInt( 16 );
			for ( var i = 1; i <= count; i++ )
			{
				var name = net.ReadString();
				var typ2 = net.ReadUInt( 8 );
				if ( typ2 == 0 )
				{
					st.CFGEditor[cat][name] = net.ReadDouble();
				}
				else if ( typ2 == 1 )
				{
					st.CFGEditor[cat][name] = util.tobool( net.ReadBit() );
				}
				else
				{
					st.CFGEditor[cat][name] = net.ReadString();
				}
			}
			//CFGEditor[net.ReadString()] = net.ReadTable();
		}
		else if ( typ == 2 )
		{
			if ( CapPanel != null && CapPanel["CfgEditor"] is Action<Panel, Dictionary<string, Dictionary<string, object?>>> f )
			{
				f( CapPanel, st.CFGEditor );
			}
		}
		else if ( typ == 3 )
		{
			if ( CapPanel != null && CapPanel["CfgGrpEditor"] is Action<Panel, Dictionary<string, Dictionary<string, object?>>> f )
			{
				f( CapPanel, st.CFGEditor );
			}
		}
		else if ( typ == 4 )
		{
			st.CFGEditor = new();
			st.CFGEditor["stargate_custom_groups"] = new();
			st.CFGEditor["stargate_custom_types"] = new();
		}
		else if ( typ == 5 )
		{
			if ( CapPanel != null && CapPanel["CfgList"] is Action<Panel, object?> f )
			{
				var action = net.ReadUInt( 4 );
				if ( action == 1 )
				{
					if ( CapPanel["lastCfgView"] is Panel view && IsValid( view ) )
					{
						var str = net.ReadString();
						if ( str.Length > 0 && str[0] == '#' )
						{
							str = "#" + str; // special fix
						}
						var field = (DTextEntry)view["TxtField"]!;
						field.SetText( str );
						field.OnTextChanged = self => { ( (DTextEntry)self ).SetText( str ); return; };
					}
				}
				else
				{
					f( CapPanel, net.ReadTable() );
				}
			}
		}
	}
}

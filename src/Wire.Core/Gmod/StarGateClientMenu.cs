using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Cap.Vgui;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

/*
	Stargate Lib for GarrysMod10
	Copyright (C) 2007-2009  aVoN

	This program is free software: you can redistribute it and/or modify
	it under the terms of the GNU General Public License as published by
	the Free Software Foundation, either version 3 of the License, or
	(at your option) any later version.

	This program is distributed in the hope that it will be useful,
	but WITHOUT ANY WARRANTY; without even the implied warranty of
	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
	GNU General Public License for more details.

	You should have received a copy of the GNU General Public License
	along with this program.  If not, see <http://www.gnu.org/licenses/>.
	Copyright (C) 2010  Llapp
*/

/// <summary>
/// lua/stargate/client/menu.lua: the visual convar checks, the dynamic light reset, the version help, the credits / settings panels of the tool
/// menu and the CAP_Outdated frame. <see cref="LoadClientMenu"/> runs the file's top level (hook.Add, concommand.Add).
/// The panels are filled into a <see cref="ToolPanel"/> (the DForm of the tool menu, recorded for the Razor panel); a vgui panel made with
/// the form as parent (vgui.Create("SHelpButton",Panel)) has no parent here: GAP, the form is no vgui Panel (see SHelpButton.Init).
/// </summary>
public static partial class StarGate
{
	//################# Loads the menues #################
	//################ Check for visuals (used in effects) @aVoN
	public static bool VisualsShips( string str )
	{
		var lp = LocalPlayer();
		if ( lp != null && util.tobool( lp.GetInfo( "cl_stargate_visualsship" ) ) && util.tobool( lp.GetInfo( str ) ) )
		{
			return true;
		}
		return false;
	}

	public static bool VisualsWeapons( string str )
	{
		var lp = LocalPlayer();
		if ( lp != null && util.tobool( lp.GetInfo( "cl_stargate_visualsweapon" ) ) && util.tobool( lp.GetInfo( str ) ) )
		{
			return true;
		}
		return false;
	}

	public static bool VisualsMisc( string str, bool ignore = false )
	{
		var lp = LocalPlayer();
		if ( lp != null && ( util.tobool( lp.GetInfo( "cl_stargate_visualsmisc" ) ) || ignore ) && util.tobool( lp.GetInfo( str ) ) )
		{
			return true;
		}
		return false;
	}

	public static bool ConvarSetting( string str )
	{
		var lp = LocalPlayer();
		if ( lp != null && util.tobool( lp.GetInfo( str ) ) )
		{
			return true;
		}
		return false;
	}

	//################ Reset values to 0, if this user just updated to this version @aVoN
	// The reason is, some dynamic lights crash players. So I want to have them disabled by default.
	// But sadly they already have the necessary CVAR set to 1. So I reset it to 0 once.
	// Now if they reset it to 1 it will keep of course at 1.
	static ConVar? ResetDynamicLightsVar; // local ResetDynamicLights = CreateClientConVar("cl_reset_dynamic_lights",0,true,false);
	/// <summary>StarGate.Hook.ResetDynamicLights(_, key): the PlayerBindPress hook that runs once, on the first +menu.</summary>
	public static void ResetDynamicLights( object? _, string? key )
	{
		if ( key != "+menu" ) return;
		if ( !ResetDynamicLightsVar!.GetBool() )
		{
			var dynlights = new[]
			{
				"cl_stargate_dynlights",
				"cl_shield_dynlights",
				"cl_harvester_dynlights",
				"cl_supergate_dynlights",
				"cl_applecore_light",
				"cl_jumper_dynlights",
				"cl_chair_dynlights",
				"cl_zat_dynlights",
				"cl_staff_dynlights",
				"cl_staff_dynlights_flight",
				"cl_gate_nuke_dynlights",
				"cl_overloader_dynlights",
				"cl_asuran_dynlights",
				"cl_oribeam_dynlights",
			};

			foreach ( var v in dynlights )
			{
				RunConsoleCommand( v, "0" );
			}
			RunConsoleCommand( "cl_reset_dynamic_lights", "1" );
		}
		hook.Remove( "PlayerBindPress", "StarGate.Hook.ResetDynamicLights" );
	}

	// The spawnmenu.AddContentType blocks, StargateAddTab, the StargateTab populate hook, info_page and StarGate.Hook.AddToolTab
	// (AddToolMenuTabs) are in StarGateClientMenuSpawn.cs.

	public static string global_menu_prefix = "StarGate.";

	// a > b of Lua on a number or a string (StarGate.LATEST_VERSION / CURRENT_VERSION): numbers by value, strings by bytes, mixed is the Lua error.
	static bool LuaGt( object a, object b ) => (a, b) switch
	{
		(double x, double y) => x > y,
		(string x, string y) => string.CompareOrdinal( x, y ) > 0,
		_ => throw new LuaError( "attempt to compare " + LuaType( b ) + " with " + LuaType( a ) ),
	};
	static string LuaType( object o ) => o is double ? "number" : "string";

	//################ This is used in every tool or config to tell the people, that the version of stargate they use is out of date. @aVoN
	// This is called in the BaseTool and where it's necessary (StarGate.ConfigMenu);
	public static void HasLatestVersion( ToolPanel Panel )
	{
		if ( LuaGt( LATEST_VERSION, CURRENT_VERSION ) )
		{
			var RED = new WireColor( 255, 0, 0, 255 );
			Panel.Help( "" );
			Panel.Help( SGLanguage.GetMessage( "stool_update_01" ) ).SetTextColor( RED );
			Panel.Help( SGLanguage.GetMessage( "stool_update_02" ) + " " + VerStr( LATEST_VERSION ) ).SetTextColor( RED );
			Panel.Help( SGLanguage.GetMessage( "stool_update_03" ) );
		}
	}

	/*
		Pack Version (packversion.lua)
		Copyright (C) 2011 Madman07
	*/

	public static void Update_Check( ToolPanel Panel )
	{
		var LAYOUT = SGLanguage.GetMessage( "stargate_credits_01" );
		var GREEN = new WireColor( 0, 255, 0, 255 );
		var ORANGE = new WireColor( 255, 128, 0, 255 );

		if ( HasInternet )
		{
			var VGUI = (SHelpButton)vgui.Create( "SHelpButton" ); // vgui.Create("SHelpButton",Panel): GAP, the form is no vgui Panel
			// VGUI:SetHelp("credits");
			VGUI.SetTopic( SGLanguage.GetMessage( "stargate_credits_01" ) );
			VGUI.SetText( SGLanguage.GetMessage( "stargate_credits_01" ) );
			VGUI.SetImage( "icon16/star.png" );
			VGUI.SetURL( HTTP.CREDITS );
			Panel.AddPanel( VGUI );

			Panel.Help( SGLanguage.GetMessage( "stargate_credits_02", HTTP.BUGS ) );
			VGUI = (SHelpButton)vgui.Create( "SHelpButton" );
			VGUI.SetTopic( SGLanguage.GetMessage( "stargate_credits_13" ) );
			VGUI.SetText( SGLanguage.GetMessage( "stargate_credits_13" ) );
			VGUI.SetImage( "icon16/exclamation.png" );
			VGUI.SetURL( HTTP.BUGS );
			Panel.AddPanel( VGUI );

			var VGUImg = vgui.Create( "DImage" ); // vgui.Create("DImage",Panel)
			VGUImg.SetSize( 210, 210 );
			VGUImg.SetImage( "gui/update_checker/cap" );
			Panel.AddPanel( VGUImg );

			if ( LATEST_VERSION is double lv && lv == 0 )
			{
				Panel.Help( SGLanguage.GetMessage( "stargate_credits_03" ) ).SetTextColor( ORANGE );
			}
			else if ( CURRENT_VERSION is double cv && cv == 0 )
			{
				Panel.Help( SGLanguage.GetMessage( "stargate_credits_04" ) ).SetTextColor( ORANGE );
			}
			else if ( LATEST_VERSION is double lv2 && lv2 == 0 && CURRENT_VERSION is double cv2 && cv2 == 0 )
			{
				Panel.Help( SGLanguage.GetMessage( "stargate_credits_01" ) ).SetTextColor( ORANGE );
				Panel.Help( SGLanguage.GetMessage( "stargate_credits_04" ) ).SetTextColor( ORANGE );
			}
			else
			{
				var last_ver = LATEST_VERSION;
				if ( WorkShop ) { last_ver = Lua.Num( Math.Floor( VerNum( last_ver ) ) ); } // display "CAP Outdated" only if main version higher that subversion for workshop clients
				// yes i know tonumber then tostring is ugly way
				// Workshop users should NEVER receive "beta" updates from github, so no need to write "CAP Outdated" in this case
				if ( !CompareVersion( last_ver, CURRENT_VERSION ) )
				{
					Panel.Help( SGLanguage.GetMessage( "stargate_credits_05" ) + " " + VerStr( CURRENT_VERSION ) + " :)" ).SetTextColor( GREEN );
					VGUImg.SetImage( "gui/update_checker/cap_is" );
				}
				else
				{
					Panel.Help( SGLanguage.GetMessage( "stargate_credits_06", VerStr( CURRENT_VERSION ), VerStr( LATEST_VERSION ) ) ).SetTextColor( ORANGE );
					Panel.Help( SGLanguage.GetMessage( "stargate_credits_07" ) );
					VGUImg.SetImage( "gui/update_checker/cap_not" );
				}
			}

			VGUI = (SHelpButton)vgui.Create( "SHelpButton" );
			VGUI.SetText( "CAP GitHub" );
			VGUI.SetImage( "icon16/star.png" );
			VGUI.SetURL( HTTP.SITE );
			Panel.AddPanel( VGUI );

			VGUI = (SHelpButton)vgui.Create( "SHelpButton" );
			VGUI.SetText( "www.facepunch.com/threads/1162629" );
			VGUI.SetImage( "icon16/star.png" );
			VGUI.SetURL( HTTP.FACEPUNCH );
			Panel.AddPanel( VGUI );

		}
		else
		{
			var VGUImg = vgui.Create( "DImage" );
			VGUImg.SetSize( 210, 210 );
			VGUImg.SetImage( "gui/update_checker/cap" );
			Panel.AddPanel( VGUImg );

			Panel.Help( SGLanguage.GetMessage( "stargate_credits_08" ) );
			Panel.CheckBox( SGLanguage.GetMessage( "stargate_credits_09" ), "cl_has_internet" ).SetToolTip( SGLanguage.GetMessage( "stargate_credits_10" ) );
		}
		Panel.Help( SGLanguage.GetMessage( "stargate_credits_14" ) );
		var donate = (SHelpButton)vgui.Create( "SHelpButton" );
		donate.SetText( SGLanguage.GetMessage( "stargate_credits_15" ) );
		donate.SetImage( "icon16/money_add.png" );
		donate.SetURL( HTTP.DONATE, true );
		Panel.AddPanel( donate );
		Panel.Help( SGLanguage.GetMessage( "stargate_credits_11" ) );
		Panel.Help( "" );
		Panel.Help( SGLanguage.GetMessage( "stargate_credits_12" ) );
		Panel.Help( "Creative Commons Attribution-NonCommercial-NoDerivs" );
		Panel.Help( "3.0 Unported License." );
	}

	/// <summary>The global CAP_Outdated() (the console command of the same name).</summary>
	public static void CAP_Outdated()
	{
		// GetAddonList is nil since GMod 13: the call is the Lua error "attempt to call global 'GetAddonList'", and the frame below never opens
		var addons = ( GetAddonList ?? throw new LuaError( "attempt to call global 'GetAddonList' (a nil value)" ) )( true );
		if ( HasInternet && InstalledOnClient() )
		{
			var UpdateFrame = vgui.Create( "DFrame" );
			UpdateFrame.SetPos( ScrW() - 540, 100 );
			UpdateFrame.SetSize( 440, 130 );
			UpdateFrame.SetTitle( SGLanguage.GetMessage( "stargate_updater_01" ) );
			UpdateFrame.SetVisible( true );
			UpdateFrame.SetDraggable( true );
			UpdateFrame.ShowCloseButton( true );
			UpdateFrame.SetBackgroundBlur( false );
			UpdateFrame.MakePopup();
			UpdateFrame.Paint = () =>
			{

				// Thanks Overv, http://www.facepunch.com/threads/1041686-What-are-you-working-on-V4-John-Lua-Edition
				var matBlurScreen = Material( "pp/blurscreen" );

				// Background
				surface.SetMaterial( matBlurScreen );
				surface.SetDrawColor( 255, 255, 255, 255 );

				matBlurScreen.SetFloat( "$blur", 5 );
				render.UpdateScreenEffectTexture();

				surface.DrawTexturedRect( -ScrW() / 10, -ScrH() / 10, ScrW(), ScrH() );

				surface.SetDrawColor( 100, 100, 100, 150 );
				surface.DrawRect( 0, 0, ScrW(), ScrH() );

				// Border
				surface.SetDrawColor( 50, 50, 50, 255 );
				surface.DrawOutlinedRect( 0, 0, UpdateFrame.GetWide(), UpdateFrame.GetTall() );

				draw.DrawText( SGLanguage.GetMessage( "stargate_updater_02", VerStr( CURRENT_VERSION ), VerStr( LATEST_VERSION ) ) + "\n" + SGLanguage.GetMessage( "stargate_updater_03" ), "ScoreboardText", 220, 30, new WireColor( 255, 255, 255, 255 ), TEXT_ALIGN_CENTER );
			};

			var close = vgui.Create( "DButton", UpdateFrame );
			close.SetText( SGLanguage.GetMessage( "stargate_updater_04" ) );
			close.SetPos( 340, 95 );
			close.SetSize( 80, 25 );
			close.DoClick = btn =>
			{
				UpdateFrame.CloseFrame();
			};


		}
	}

	//########################
	// cl_visualssettings.lua
	//########################

	// conf.OnChange of the three visual panels: the controls in disable follow the master switch.
	static Action<ToolPanelControl, bool> DisableAll( List<ToolPanelControl> disable ) => ( self, val ) =>
	{
		foreach ( var v in disable )
		{
			if ( val )
			{
				v.SetDisabled( false );
			}
			else
			{
				v.SetDisabled( true );
			}
		}
	};

	public static void MiscVisualSettings( ToolPanel Panel )
	{
		var high = SGLanguage.GetMessage( "vis_fps_high" );
		var medium = SGLanguage.GetMessage( "vis_fps_medium" );
		var low = SGLanguage.GetMessage( "vis_fps_low" );

		Panel.ClearControls();
		// The HELP Button
		/*if(StarGate.HasInternet) then
			local VGUI = vgui.Create("SHelpButton",Panel);
			VGUI:SetHelp("config/visual");
			VGUI:SetTopic("Help:  Visual Settings");
			Panel:AddPanel(VGUI);
		end */
		// Configuration
		var disable = new List<ToolPanelControl>();

		Panel.Button( SGLanguage.GetMessage( "vis_reset_menu" ), "stargate_reset_menu" );

		var conf = Panel.CheckBox( SGLanguage.GetMessage( "vis_title" ), "cl_stargate_visualsmisc" );
		conf.SetToolTip( SGLanguage.GetMessage( "vis_title_desc" ) );
		conf.OnChange = DisableAll( disable );
		Panel.Help( "" );
		// Stargates
		disable.Add( Panel.Help( SGLanguage.GetMessage( "stool_cat" ) ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_stargate_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		if ( gmfile.Exists( "materials/zup/stargate/effect_03.vmt", "GAME" ) )
		{
			disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_ripple" ), "cl_stargate_ripple" ) );
			table.GetLastValue( disable ).SetToolTip( medium );
		}
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_kawoosh_eff" ), "cl_stargate_kenter" ) );
		table.GetLastValue( disable ).SetToolTip( low );
		Panel.CheckBox( SGLanguage.GetMessage( "vis_kawoosh_mat" ), "cl_kawoosh_material" ).SetToolTip( SGLanguage.GetMessage( "vis_kawoosh_mat_desc" ) );
		Panel.CheckBox( SGLanguage.GetMessage( "vis_stargate_eff" ), "cl_stargate_effects" ).SetToolTip( SGLanguage.GetMessage( "vis_stargate_eff_desc", medium ) );
		// Stargate Universe
		Panel.Help( SGLanguage.GetMessage( "stargate_universe" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_stargate_un_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		// SuperGate
		Panel.Help( SGLanguage.GetMessage( "stargate_supergate" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_supergate_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		// Shield
		Panel.Help( SGLanguage.GetMessage( "stool_shield" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_shield_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_shield_bubble" ), "cl_shield_bubble" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_hit_refl" ), "cl_shield_hitradius" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_hit_eff" ), "cl_shield_hiteffect" ) );
		table.GetLastValue( disable ).SetToolTip( low );
		// Atl Shield
		Panel.Help( SGLanguage.GetMessage( "vis_atl_shield" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_refl" ), "cl_shieldcore_refract" ) );
		table.GetLastValue( disable ).SetToolTip( SGLanguage.GetMessage( "vis_refl_desc", low ) );
		// Harvester
		Panel.Help( SGLanguage.GetMessage( "stool_harvester" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_harvester_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		// Cloaking
		Panel.Help( SGLanguage.GetMessage( "stool_cloak" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_cloak_pass" ), "cl_cloaking_hitshader" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_cloak_eff" ), "cl_cloaking_shader" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		// Apple Core
		Panel.Help( SGLanguage.GetMessage( "entity_apple_core" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_applecore_light" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_smoke" ), "cl_applecore_smoke" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		// Huds
		Panel.Help( SGLanguage.GetMessage( "vis_hud_title" ) );
		Panel.CheckBox( SGLanguage.GetMessage( "vis_hud_energy" ), "cl_draw_huds" ).SetToolTip( SGLanguage.GetMessage( "vis_hud_energy_desc", low ) );
		Panel.CheckBox( SGLanguage.GetMessage( "vis_dhd_glyphs" ), "cl_dhd_letters" ).SetToolTip( SGLanguage.GetMessage( "vis_dhd_glyphs_desc", low ) );
	}

	public static void ShipVisualSettings( ToolPanel Panel )
	{
		var high = SGLanguage.GetMessage( "vis_fps_high" );
		var medium = SGLanguage.GetMessage( "vis_fps_medium" );
		var low = SGLanguage.GetMessage( "vis_fps_low" );

		Panel.ClearControls();
		// The HELP Button
		/*if(StarGate.HasInternet) then
			local VGUI = vgui.Create("SHelpButton",Panel);
			VGUI:SetHelp("config/visual");
			VGUI:SetTopic("Help:  Visual Settings");
			Panel:AddPanel(VGUI);
		end */
		// Configuration
		var disable = new List<ToolPanelControl>();
		var conf = Panel.CheckBox( SGLanguage.GetMessage( "vis_title" ), "cl_stargate_visualsship" );
		conf.SetToolTip( SGLanguage.GetMessage( "vis_title_desc" ) );
		conf.OnChange = DisableAll( disable );
		Panel.Help( "" );
		// Jumper
		Panel.Help( SGLanguage.GetMessage( "entity_jumper" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_jumper_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_heatwave" ), "cl_jumper_heatwave" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_sprites" ), "cl_jumper_sprites" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		// F302
		Panel.Help( SGLanguage.GetMessage( "entity_f302" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_heatwave" ), "cl_F302_heatwave" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_sprites" ), "cl_F302_sprites" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		// Shuttle
		Panel.Help( SGLanguage.GetMessage( "entity_dest_shuttle" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_heatwave" ), "cl_shuttle_heatwave" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_sprites" ), "cl_shuttle_sprites" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		// Wraith Dart
		Panel.Help( SGLanguage.GetMessage( "entity_dart" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_heatwave" ), "cl_dart_heatwave" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		// Control Chair
		Panel.Help( SGLanguage.GetMessage( "entity_control_chair" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_chair_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
	}

	public static void WeaponVisualSettings( ToolPanel Panel )
	{
		var high = SGLanguage.GetMessage( "vis_fps_high" );
		var medium = SGLanguage.GetMessage( "vis_fps_medium" );
		var low = SGLanguage.GetMessage( "vis_fps_low" );

		Panel.ClearControls();
		// The HELP Button
		/*if(StarGate.HasInternet) then
			local VGUI = vgui.Create("SHelpButton",Panel);
			VGUI:SetHelp("config/visual");
			VGUI:SetTopic("Help:  Visual Settings");
			Panel:AddPanel(VGUI);
		end */
		// Configuration
		var disable = new List<ToolPanelControl>();
		var conf = Panel.CheckBox( SGLanguage.GetMessage( "vis_title" ), "cl_stargate_visualsweapon" );
		conf.SetToolTip( SGLanguage.GetMessage( "vis_title_desc" ) );
		conf.OnChange = DisableAll( disable );
		Panel.Help( "" );
		// Staff Weapon and Dexgun
		Panel.Help( SGLanguage.GetMessage( "vis_weap_title" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_hit_dyn_light" ), "cl_staff_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_fly_dyn_light" ), "cl_staff_dynlights_flight" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_smoke" ), "cl_staff_smoke" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_wall" ), "cl_staff_scorch" ) );
		table.GetLastValue( disable ).SetToolTip( low );
		// Zat'nik'tel
		Panel.Help( SGLanguage.GetMessage( "weapon_zat" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_zat_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_hit_eff" ), "cl_zat_hiteffect" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_diss_eff" ), "cl_zat_dissolveeffect" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		// Drones
		Panel.Help( SGLanguage.GetMessage( "stool_drones" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_glow" ), "cl_drone_glow" ) );
		table.GetLastValue( disable ).SetToolTip( low );
		// Naquadah Bomb
		Panel.Help( SGLanguage.GetMessage( "stool_naq_bomb" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_sunbeams" ), "cl_gate_nuke_sunbeams" ) );
		table.GetLastValue( disable ).SetToolTip( SGLanguage.GetMessage( "vis_sunbeams_desc", high ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_part_rings" ), "cl_gate_nuke_rings" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_shield_part" ), "cl_gate_nuke_shieldrings" ) );
		table.GetLastValue( disable ).SetToolTip( SGLanguage.GetMessage( "vis_shield_part_desc", high ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_plasma" ), "cl_gate_nuke_plasma" ) );
		table.GetLastValue( disable ).SetToolTip( SGLanguage.GetMessage( "vis_plasma_desc", low ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_plasma_light" ), "cl_gate_nuke_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( SGLanguage.GetMessage( "vis_plasma_desc", medium ) );
		// Stargate Overloader
		Panel.Help( SGLanguage.GetMessage( "entity_overloader" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_refl_rings" ), "cl_overloader_refract" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_part_rings" ), "cl_overloader_particle" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_overloader_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		// Asuran Gun
		Panel.Help( SGLanguage.GetMessage( "entity_asuran_weapon" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_sm_laser" ), "cl_asuran_laser" ) );
		table.GetLastValue( disable ).SetToolTip( low );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_dyn_light" ), "cl_asuran_dynlights" ) );
		table.GetLastValue( disable ).SetToolTip( high );
		// Dakara Super Weapon
		Panel.Help( SGLanguage.GetMessage( "entity_dakara" ) );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_charge_up" ), "cl_dakara_rings" ) );
		table.GetLastValue( disable ).SetToolTip( low );
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "vis_refl_sphere" ), "cl_dakara_refract" ) );
		table.GetLastValue( disable ).SetToolTip( medium );
	}

	public static void ClientSettings( ToolPanel Panel )
	{
		Panel.ClearControls();
		// Configuration

		var disable = new List<ToolPanelControl>();

		// Stargates
		disable.Add( Panel.CheckBox( SGLanguage.GetMessage( "cl_sets_dropweapon" ), "cl_stargate_dropweapon" ) );
	}

	/*
	function CAP_NotLegal()
		if StarGate.HasInternet then
			local LegalFrame = vgui.Create("DFrame");
			LegalFrame:SetPos(100, 100);
			LegalFrame:SetSize(400,150);
			LegalFrame:SetTitle("Cap Legality Checker");
			LegalFrame:SetVisible(true);
			LegalFrame:SetDraggable(false);
			LegalFrame:ShowCloseButton(false);
			LegalFrame:SetBackgroundBlur(false);
			LegalFrame:MakePopup();
			LegalFrame.Paint = function()

				// Thanks Overv, http://www.facepunch.com/threads/1041686-What-are-you-working-on-V4-John-Lua-Edition
				local matBlurScreen = Material( "pp/blurscreen" )

				// Background
				surface.SetMaterial( matBlurScreen )
				surface.SetDrawColor( 255, 255, 255, 255 )

				matBlurScreen:SetFloat( "$blur", 5 )
				render.UpdateScreenEffectTexture()

				surface.DrawTexturedRect( -ScrW()/10, -ScrH()/10, ScrW(), ScrH() )

				surface.SetDrawColor( 100, 100, 100, 150 )
				surface.DrawRect( 0, 0, ScrW(), ScrH() )

				// Border
				surface.SetDrawColor( 50, 50, 50, 255 )
				surface.DrawOutlinedRect( 0, 0, LegalFrame:GetWide(), LegalFrame:GetTall() )

				draw.DrawText("An error occured. If your Steam profile is private, please\nturn it to Public mode in order to use Carter Addon Pack.\nIf your copy of Garry's Mod is illegal, your Steam ID will be\nreported. Please buy a legal copy of Garry's Mod.", "ScoreboardText", 200, 30, Color(255, 255, 255, 255),TEXT_ALIGN_CENTER);
			end;

			LegalFrame.Count = RealTime()+15;

			local close = vgui.Create("DButton", LegalFrame);
			close:SetText("15");
			close:SetPos(300, 115);
			close:SetSize(80, 25);
			close.DoClick = function (btn)
				local rel = LegalFrame.Count - RealTime();
				if (rel < 0) then LegalFrame:Close(); end
			end

			function LegalFrame:Think()
				local rel = LegalFrame.Count - RealTime();
				if (rel > 0) then close:SetText(Format("Wait %i sec.", rel));
				else close:SetText("Close"); end
			end

		end
	end
	concommand.Add("CAP_NotLegal",CAP_NotLegal)*/

	//##############
	// settings.lua
	//##############

	/*
		Created by AlexALX (c) 2012
		Small settings tab
		For some functions what come from my addon
	*/

	/// <summary>The global StarGate_Settings(Panel).</summary>
	public static void StarGate_Settings( ToolPanel Panel )
	{
		var LAYOUT = "Convars/Limits/Language";
		var GREEN = new WireColor( 0, 255, 0, 255 );
		var ORANGE = new WireColor( 255, 128, 0, 255 );
		var RED = new WireColor( 255, 0, 0, 255 );
		var DGREEN = new WireColor( 0, 182, 0, 255 );

		if ( LocalPlayer().IsAdmin() )
		{
			var convarsmenu = vgui.Create( "DButton" ); // vgui.Create("DButton", Panel)
			convarsmenu.SetText( SGLanguage.GetMessage( "stargate_settings_01" ) );
			convarsmenu.SetSize( 150, 25 );
			convarsmenu.SetImage( "icon16/wrench.png" );
			convarsmenu.DoClick = btn =>
			{
				RunConsoleCommand( "stargate_settings" );
			};
			Panel.AddPanel( convarsmenu );
		}
		Panel.Help( "" );
		Panel.Help( SGLanguage.GetMessage( "stargate_settings_06" ) ).SetTextColor( DGREEN );
		var clientlang = (DMultiChoice)vgui.Create( "DMultiChoice" ); // vgui.Create("DMultiChoice",Panel)
		clientlang.SetSize( 50, 20 );
		var lg = SGLanguage.GetLanguageName( SGLanguage.GetClientLanguage() );
		if ( lg != "Error" )
		{
			clientlang.SetText( lg );
		}
		else
		{
			clientlang.SetText( SGLanguage.GetClientLanguage() );
		}
		clientlang.TextEntry.SetTooltip( SGLanguage.GetMessage( "stargate_settings_07" ) );
		clientlang.TextEntry.OnTextChanged = p =>
		{
			var TextEntry = (DTextEntry)p;
			var pos = TextEntry.GetCaretPos();
			var text = TextEntry.GetValue();
			var len = text.Length;
			var letters = System.Text.RegularExpressions.Regex.Replace( text.ToLowerInvariant(), "[^a-z-]", "" ); // Lower, remove invalid chars and split!
			TextEntry.SetText( letters );
			TextEntry.SetCaretPos( (int)Math.Clamp( pos - ( len - letters.Length ), 0, text.Length ) ); // Reset the caretpos!
			timer.Remove( "SG.lang_check" );
			timer.Create( "SG.lang_check", 0.4, 1, () =>
			{
				var lg = SGLanguage.GetLanguageName( letters );
				if ( TextEntry.IsValid() && lg != "Error" )
				{
					TextEntry.SetText( lg );
					TextEntry.SetCaretPos( lg.Length ); // Reset the caretpos!
				}
				if ( letters != "" ) { SGLanguage.SetClientLanguage( letters ); }
			} );
		};
		clientlang.OnSelect = ( panel, index, value, _ ) =>
		{
			if ( value != "" )
			{
				var lg = SGLanguage.GetLanguageFromName( value );
				SGLanguage.SetClientLanguage( lg );
			}
		};
		// add exists languages
		var langs = gmfile.Find( "lua/data/language/*", "GAME" ).Directories;
		var (en_count, en_msgs) = SGLanguage.CountMessagesInLanguage( "en", true );
		var lng_arr = new Dictionary<string, (string Name, double Count)>();
		foreach ( var lang in langs )
		{
			var (cnt, msgs) = SGLanguage.CountMessagesInLanguage( lang, true );
			double count = cnt;
			if ( lang != "en"/* and (not msgs["global_lang_similar"] or msgs["global_lang_similar"]=="false")*/ )
			{
				foreach ( var (k, v) in msgs )
				{
					if ( !en_msgs.ContainsKey( k )/* or v==en_msgs[k]*/ ) { count = count - 1; } // stop cheating!
				}
			}
			count = math.Round( count * 100 / en_count );
			lng_arr[lang] = (SGLanguage.GetLanguageName( lang ), count);
			clientlang.AddChoice( SGLanguage.GetLanguageName( lang ) );
		}
		Panel.AddPanel( clientlang );
		Panel.Help( SGLanguage.GetMessage( "stargate_settings_07" ) );
		Panel.Help( SGLanguage.GetMessage( "stargate_settings_03" ) ).SetTextColor( DGREEN );
		var VGUI = vgui.Create( "DPanel" );
		VGUI.SetBackgroundColor( new WireColor( 120, 120, 120, 255 ) );
		double i = 5;
		foreach ( var (k, v) in table.SortedPairs( lng_arr ) )
		{
			var count = v.Count;
			var col = HSVToColor( ( count / 100 ) * 120, 1, 0.9 );
			var p = vgui.Create( "DLabel", VGUI );
			p.SetPos( 10, i );
			p.SetText( v.Name + " (" + k + ") - " + Lua.Num( count ) + "%" );
			p.SetSize( 150, 15 );
			( (DLabel)p ).SetAutoStretchVertical( true );
			p.SetTextColor( col );
			p.SetTall( 10 );
			p.DockMargin( 0, 0, 0, 0 );
			i = i + 15;
		}
		VGUI.SetSize( 150, i + 5 );
		Panel.AddPanel( VGUI );
		Panel.Help( SGLanguage.GetMessage( "stargate_settings_04" ) );
		Panel.Help( "" );
		Panel.Help( SGLanguage.GetMessage( "stargate_settings_05" ) );
		var VGUIb = vgui.Create( "DButton" );
		VGUIb.SetText( SGLanguage.GetMessage( "stargate_settings_02" ) );
		VGUIb.SetImage( "icon16/group.png" );
		VGUIb.SetSize( 150, 25 );
		VGUIb.DoClick = _ =>
		{
			var help = (SHTMLHelp)vgui.Create( "SHTMLHelp" );
			help.SetURL( HTTP.TRANSLATE );
			help.SetText( SGLanguage.GetMessage( "stargate_settings_02t" ) );
			help.SetVisible( true );
		};
		Panel.AddPanel( VGUIb );
		Panel.Help( "" );
		Panel.Help( SGLanguage.GetMessage( "stargate_settings_08" ) );
		Panel.Help( SGLanguage.GetMessage( "stargate_settings_09" ) );

	}

	/// <summary>The top level of lua/stargate/client/menu.lua (the convar, hook.Add and concommand.Add calls), in file order.</summary>
	public static void LoadClientMenu()
	{
		Gmod13Fonts(); // a_gmod13.lua (autorun, before the stargate files): if (CLIENT) then the fonts SandboxLabel and ScoreboardText
		ResetDynamicLightsVar = CreateClientConVar( "cl_reset_dynamic_lights", "0", true, false );
		hook.Add( "PlayerBindPress", "StarGate.Hook.ResetDynamicLights", a => { ResetDynamicLights( a.Length > 0 ? a[0] : null, a.Length > 1 ? a[1] as string : null ); return null; } );
		concommand.Add( "CAP_Outdated", ( _, _, _ ) => CAP_Outdated() );
		LoadClientMenuSpawn();
	}
}

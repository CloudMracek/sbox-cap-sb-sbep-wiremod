using System;
using System.Collections.Generic;
using static Wire.Gmod.Gmod;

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
*/
/*
	Stargate Lib for GarrysMod10
	Copyright (C) 2010 Madman07
*/

/// <summary>
/// lua/stargate/client/init.lua: StarGate.HTTP, the version check (CompareVersion, Hook.GetInternetStatus), the synced config (CFG.GetSYNC),
/// LifeSupportAndWire, MaterialFromVMT / MaterialCopy, the group system type, InstalledOnClient, ShowCapMotd, the CAP_GATESPAWNER message and
/// the client convars (cl_convars.lua). <see cref="LoadClientInit"/> runs the file's top level (the hook.Add / net.Receive calls).
/// GAPS (shim, ShimClientInit.cs): http.Fetch is the engine layer's (<see cref="GmodWorld.HttpFetch"/>, unset: no answer, as without internet);
/// GetAddonList / GetAddonInfo are nil since GMod 13; StarGate.CAP_WS_ADDONS and StarGate_Group.ErrorMSG are capcheck.lua's (not ported).
/// </summary>
public static partial class StarGate
{
	//################# Header ###################
	public static class HTTP
	{
		public const string FORUM = "http://steamcommunity.com/sharedfiles/filedetails/discussions/180077636";
		public const string BUGS = "https://github.com/RafaelDeJongh/cap/issues";
		public const string VER = "https://raw.github.com/RafaelDeJongh/cap/master/lua/cap_ver.lua";
		public const string SITE = "https://github.com/RafaelDeJongh/cap";
		public const string NEWS = "https://github.com/RafaelDeJongh/cap/commits/master";
		public const string WIKI = "https://github.com/RafaelDeJongh/cap/wiki";
		//MULTI = "http://sg-carterpack.com/forums/forum/support/multi-language-support/", -- this is used by default for all languages, if not defined another url in language file.
		public const string FACEPUNCH = "http://www.facepunch.com/threads/1250181";
		public const string CREDITS = "https://github.com/RafaelDeJongh/cap/wiki#credits";
		public const string DONATE = "http://www.paypal.com/cgi-bin/webscr?cmd=_donations&business=rafael_boba_fett%40msn%2ecom&lc=US&item_name=Carter%20Addon%20Pack&no_note=0&currency_code=EUR&bn=PP&2dDonationsBF&3adonate&2epng&3aNonHostedGuest";
		public const string TRANSLATE = "https://github.com/RafaelDeJongh/cap/wiki/How-to-translate-cap";
	}
	/// <summary>StarGate.LATEST_VERSION: the number 0 until the version check sets the parsed version string.</summary>
	public static object LATEST_VERSION = 0.0;
	/// <summary>StarGate.CURRENT_VERSION: the number 0 until GetInternetStatus copies StarGate.CapVer.</summary>
	public static object CURRENT_VERSION = 0.0;

	//################# CODE ###################

	//#########################################
	//						Internet communication
	//#########################################

	// tonumber(x) of a version piece: a number stays, a string is parsed; nil (no number) is a Lua error on the comparison.
	static double VerNum( object? v ) => v switch
	{
		double d => d,
		string s => Lua.ToNumber( s ) ?? throw new InvalidOperationException( "attempt to compare nil with number" ),
		_ => throw new InvalidOperationException( "attempt to compare nil with number" ),
	};
	static string VerStr( object v ) => v is double d ? Lua.Num( d ) : (string)v;

	// compare two digit versions @AlexALX
	public static bool CompareVersion( object ver, object verc, double? add = null )
	{
		var v1t = new List<object?>( gmstring.Explode( ".", VerStr( ver ) ) );
		var v2t = new List<object?>( gmstring.Explode( ".", VerStr( verc ) ) );
		if ( add != null ) { v2t[0] = VerNum( v2t[0] ) - add.Value; }
		if ( v2t.Count < 2 )
		{
			return VerNum( ver is double ? ver : VerStr( ver ) ) > VerNum( v2t[0] );
		}
		else if ( v1t.Count < 2 )
		{
			return VerNum( v1t[0] ) > VerNum( verc is double ? verc : VerStr( verc ) );
		}
		if ( VerNum( v2t[0] ) < VerNum( v1t[0] ) || VerNum( v2t[0] ) == VerNum( v1t[0] ) && VerNum( v1t[1] ) > VerNum( v2t[1] ) )
		{
			return true;
		}
		return false;
	}

	// Do we have internet?
	static ConVar? InternetCheck; // Some percentage crashes by this online help check. Now we check this if they crash once during this check, this check will be disabled permanently for them
	public static bool HasInternet = false;
	/// <summary>StarGate.Hook.GetInternetStatus(_, key): the PlayerBindPress hook that runs once, on the first +menu.</summary>
	public static void GetInternetStatus( object? _, string? key )
	{
		if ( key != "+menu" ) return;
		hook.Remove( "PlayerBindPress", "StarGate.Hook.GetInternetStatus" );

		CURRENT_VERSION = CapVer;

		var installed = InstalledOnClient();

		// displaying warning message when user have dxlevel 81 or lower
		if ( installed && GetConVar( "mat_dxlevel" ).GetInt() < 90 )
		{
			LocalPlayer().ConCommand( "CAP_dxlevel" );
		}

		if ( installed && StarGate_Group.Error == true && !game.SinglePlayer() )
		{
			net.Start( "CL_CAP_ERROR" );
			net.WriteTable( StarGate_Group.ErrorMSG );
			net.WriteTable( StarGate_Group.ErrorMSG_HTML );
			net.SendToServer();
			timer.Create( "CL_CAP_ERROR", 1200.0, 0, () =>
			{
				net.Start( "CL_CAP_ERROR" );
				net.WriteTable( StarGate_Group.ErrorMSG );
				net.WriteTable( StarGate_Group.ErrorMSG_HTML );
				net.SendToServer();
			} );
		}

		var mode = InternetCheck!.GetString();
		if ( mode == "1" ) // Manual override
		{
			HasInternet = true;
			http.Fetch( HTTP.VER,
				( html, size ) =>
				{
					var version = ParseVersion( html );
					if ( version != null )
					{
						LATEST_VERSION = version;

						if ( installed && ( !WorkShop || CompareVersion( LATEST_VERSION, CURRENT_VERSION, -8 ) ) && CompareVersion( LATEST_VERSION, CURRENT_VERSION ) )
						{
							LocalPlayer().ConCommand( "CAP_Outdated" );
						}
					}
				}
			);
		}
		else if ( mode != "false" ) // Not checked yet
		{
			RunConsoleCommand( "cl_has_internet", "false" );

			// Do we have the latest version of SG installed?
			http.Fetch( HTTP.VER,
				( html, size ) =>
				{
					var version = ParseVersion( html );
					if ( version != null )
					{
						HasInternet = true;
						LATEST_VERSION = version;

						if ( installed && !WorkShop && CompareVersion( LATEST_VERSION, CURRENT_VERSION ) )
						{
							LocalPlayer().ConCommand( "CAP_Outdated" );
						}
					}
					// Delete the "http-crash" file, but in here, to be sure, it has been deleted AFTER the "online-check" has been performed (fights delay/ping the HTTPRequest needs)
					RunConsoleCommand( "cl_has_internet", "0" );
				}
			);
		}
	}

	//#########################################
	//						Config Part
	//#########################################

	public static partial class CFG
	{
		//################# Getting synced data from the server @aVoN
		/// <summary>
		/// StarGate.CFG.GetSYNC(len): StarGate.CFG[name][k] is the "name.k" entry of <see cref="GmodWorld.Cfg"/> that StarGate.CFG:Get
		/// (<see cref="StarGateCfg.Get"/>) reads. Numbers are Lua numbers (double).
		/// </summary>
		public static void GetSYNC( int len )
		{
			var cfg = GmodWorld.Current.Cfg;
			var name = net.ReadString();
			// fix for reload
			if ( name == "_CFG_RELOAD_" )
			{
				// if (StarGate.CFG.Get and type(StarGate.CFG.Get)=="function"): Get is the method of the shim, always there
				// local copy = StarGate.CFG.Get; StarGate.CFG = {}; StarGate.CFG.Get = copy;
				cfg.Clear();
				return;
			}
			// StarGate.CFG[name] = {};
			foreach ( var key in new List<string>( cfg.Keys ) ) if ( key.StartsWith( name + "." ) ) cfg.Remove( key );
			var count = net.ReadUInt( 8 );
			for ( var i = 1; i <= count; i++ )
			{
				var k = net.ReadString();
				var t = net.ReadUInt( 8 ); // What type are we?
				if ( t == 0 )
				{
					cfg[name + "." + k] = net.ReadBit(); // util.tobool(net.ReadBit())
				}
				else if ( t == 1 )
				{
					cfg[name + "." + k] = net.ReadString();
				}
				else if ( t == 2 )
				{
					cfg[name + "." + k] = net.ReadDouble();
				}
				else if ( t == 3 )
				{
					cfg[name + "." + k] = (double)net.ReadInt( 8 );
				}
				else if ( t == 4 )
				{
					cfg[name + "." + k] = (double)net.ReadInt( 16 );
				}
				else if ( t == 5 )
				{
					cfg[name + "." + k] = (double)net.ReadInt( 32 );
				}
			}
		}
	}

	//################# Adds LifeSupport,ResourceDistribution and WireSupport to an entity when getting called - HAS TO BE CALLED BEFORE ANY OTHERTHING IS DONE IN A SENT (like includes) @aVoN
	// My suggestion is to put this on the really top of the shared.lua
	public static void LifeSupportAndWire( object? ENT )
	{
		// Currently a dummy, but maybe I need this sometime later?
	}

	//#########################################
	//						Material Helpers
	//#########################################

	//################# Creates a new Material according to a given VMT String @aVoN
	// This is necessary, because sometimes you need to edit a material in an effect which results into conflicts with other scripts using that material too
	public static MaterialRef MaterialFromVMT( string? name, string? VMT )
	{
		if ( VMT == null || name == null ) return Gmod.Material( " " ); // Return a dummy Material
		var t = util.KeyValuesToTable( "\"material\"{" + VMT + "}" );
		foreach ( var (shader, pars) in t )
			return Gmod.CreateMaterial( name, shader, pars as Dictionary<string, object?> ?? new() );
		return Gmod.Material( " " ); // the Lua returns nothing here
	}

	//################# Creates a copy of an existing Material and returns it @aVoN
	public static MaterialRef MaterialCopy( string? name, string? filename )
	{
		if ( filename == null || name == null ) return Gmod.Material( " " ); // Return a dummy Material
		filename = filename.Trim();
		if ( filename.EndsWith( ".vmt" ) ) filename = filename.Substring( 0, filename.Length - 4 );
		filename = "materials/" + filename + ".vmt";
		return MaterialFromVMT( name, GmodWorld.Current.FileRead?.Invoke( filename ) ); // file.Read(filename,"GAME")
	}

	/// <summary>StarGate.GroupSystem = StarGate.GroupSystem or 1; the server's stargate_systemtype message sets it (net.ReadBit: 0 or 1).</summary>
	public static double GroupSystem = 1;

	/// <summary>StarGate.InstalledOnCl: the cache of InstalledOnClient (nil until the first call).</summary>
	public static bool? InstalledOnCl = null;
	public static bool InstalledOnClient()
	{
		if ( InstalledOnCl != null ) return InstalledOnCl.Value; // cache
		InstalledOnCl = false;
		var addonlist = new List<object?>();
		if ( GetAddonList != null )
		{
			foreach ( var v in GetAddonList( true ) )
			{
				foreach ( var (k, c) in GetAddonInfo!( v ) )
				{
					if ( k == "Name" )
					{
						table.insert( addonlist, c );
					}
				}
			}
		}
		var ws_addonlist = new Dictionary<double, string>();
		var cap_installed = false;
		var tbl = CAP_WS_ADDONS ?? new Dictionary<double, string>();
		foreach ( var v in engine.GetAddons() )
		{
			if ( v.mounted )
			{
				var wsid = Lua.ToNumber( v.wsid );
				if ( wsid != null ) ws_addonlist[wsid.Value] = v.title;
				if ( !cap_installed && wsid != null && tbl.ContainsKey( wsid.Value ) ) { cap_installed = true; break; }
			}
		}
		if ( ws_addonlist.ContainsKey( 175394472 ) || cap_installed ) { InstalledOnCl = true; return true; }
		if ( table.HasValue( addonlist, "Carter Addon Pack" ) || table.HasValue( addonlist, "Carter Addon Pack - Resources" ) ) { InstalledOnCl = true; return true; }
		return false;
	}

	public static void ShowCapMotd( string title, string text )
	{
		var TACFrame = vgui.Create( "DFrame" );
		TACFrame.SetPos( 50, 50 );
		TACFrame.SetSize( ScrW() - 100, ScrH() - 100 );
		//TACFrame:SetSize(Width, Height);
		TACFrame.SetTitle( title );
		TACFrame.SetVisible( true );
		TACFrame.SetDraggable( false );
		TACFrame.ShowCloseButton( true );
		TACFrame.SetBackgroundBlur( false );
		TACFrame.MakePopup();
		//TACFrame:Center();
		TACFrame.Paint = () =>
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
			surface.DrawOutlinedRect( 0, 0, TACFrame.GetWide(), TACFrame.GetTall() );

			surface.SetDrawColor( 50, 50, 50, 255 );
			surface.DrawRect( 20, 35, TACFrame.GetWide() - 40, TACFrame.GetTall() - 55 );

		};

		var MOTDHTMLFrame = vgui.Create( "HTML", TACFrame );
		MOTDHTMLFrame.SetPos( 25, 40 );
		MOTDHTMLFrame.SetSize( TACFrame.GetWide() - 50, TACFrame.GetTall() - 65 );
		// background-image: url(http://sg-carterpack.com/wp-content/uploads/2013/09/bg1.jpg);
		var html = @"<html>
	<head>
	<style type='text/css'>
		body {
			background-color: #171717;
			background-repeat: repeat;
			font-family: Verdana, Geneva, sans-serif;
			color: #FFF;
		}
		a:link {
			text-decoration: underline;
			color: #e5e5e5;
		}
		a:visited {
			text-decoration: underline;
			color: #e5e5e5;
		}
		a:active {
			text-decoration: underline;
		}
		a:hover {
			text-decoration: underline;
			color: #FFF;
		}
		#nav {
			padding: 0px;
			margin: 0px;
			text-align: center;
		}

		#nav li {
			display: inline-block;
			list-style-type: none;

		}
	</style>
	</head>
	<body><hr><ul id=""nav"">
		<li><a href=""https://github.com/RafaelDeJongh/cap"">Home</a> |</li>
	    <li><a href=""https://github.com/RafaelDeJongh/cap/commits/master"">News</a> |</li>
	    <li><a href=""https://github.com/RafaelDeJongh/cap/wiki"">Wiki</a> |</li>
	    <li><a href=""http://steamcommunity.com/sharedfiles/filedetails/discussions/180077636"">Support</a></li>
	</ul><hr>" + text + "</body></html>";

		MOTDHTMLFrame.SetHTML( html );
	}

	/// <summary>The top level of stargate/client/init.lua: the hook, the convar and the net receivers (the client convars: <see cref="ClientConVars"/>).</summary>
	public static void LoadClientInit()
	{
		InternetCheck = CreateClientConVar( "cl_has_internet", "0", true, false );
		HasInternet = false;
		hook.Add( "PlayerBindPress", "StarGate.Hook.GetInternetStatus", a => { GetInternetStatus( a.Length > 0 ? a[0] : null, a.Length > 1 ? a[1] as string : null ); return null; } );
		net.Receive( "StarGate_CFG", CFG.GetSYNC );
		// Get stargate system type
		net.Receive( "stargate_systemtype", len =>
		{
			GroupSystem = net.ReadBit() ? 1 : 0;
		} );
		net.Receive( "CAP_GATESPAWNER", length =>
		{
			var map = net.ReadString();
			var path = net.ReadString();

			ShowCapMotd( SGLanguage.GetMessage( "sg_gtsp_title" ), SGLanguage.GetMessage( "sg_stsp_text", map, map, path ) );
		} );
		ClientConVars();
	}

	//################
	// cl_convars.lua
	//################

	//################################ DON'T EDIT THIS FILE YOU CAN MAKE CHANGES IN THE GAME!!!!!!!!!!!!!

	/// <summary>The CreateClientConVar block of stargate/client/init.lua.</summary>
	public static void ClientConVars()
	{
		// -- Defines
		CreateClientConVar( "cl_stargate_visualsship", 1, true, false ); // Global - Turns on or off all visuals which may suck FPS. Turning this to off will turn of all. If it's on, the one below will be used
		CreateClientConVar( "cl_stargate_visualsmisc", 1, true, false ); // Global - Turns on or off all visuals which may suck FPS. Turning this to off will turn of all. If it's on, the one below will be used
		CreateClientConVar( "cl_stargate_visualsweapon", 1, true, false ); // Global - Turns on or off all visuals which may suck FPS. Turning this to off will turn of all. If it's on, the one below will be used

		CreateClientConVar( "cl_stargate_dynlights", 0, true, false );
		CreateClientConVar( "cl_stargate_un_dynlights", 0, true, false );
		CreateClientConVar( "cl_stargate_ripple", 0, true, false );
		CreateClientConVar( "cl_stargate_kenter", 1, true, false );
		CreateClientConVar( "cl_stargate_effects", 1, true, false );
		CreateClientConVar( "cl_kawoosh_material", 1, true, false );

		CreateClientConVar( "cl_stargate_dropweapon", 1, true, false );

		CreateClientConVar( "cl_draw_huds", 1, true, false );
		CreateClientConVar( "cl_dhd_letters", 1, true, false );

		CreateClientConVar( "cl_shield_hitradius", 1, true, false );
		CreateClientConVar( "cl_shield_hiteffect", 1, true, false );
		CreateClientConVar( "cl_shield_dynlights", 0, true, false );
		CreateClientConVar( "cl_shield_bubble", 1, true, false );
		CreateClientConVar( "cl_harvester_dynlights", 1, true, false );
		CreateClientConVar( "cl_cloaking_shader", 1, true, false );
		CreateClientConVar( "cl_cloaking_hitshader", 1, true, false );
		CreateClientConVar( "cl_supergate_dynlights", 0, true, false );
		CreateClientConVar( "cl_applecore_light", 1, true, false );
		CreateClientConVar( "cl_applecore_smoke", 1, true, false );
		CreateClientConVar( "cl_shieldcore_refract", 1, true, false );

		CreateClientConVar( "cl_jumper_dynlights", 1, true, false );
		CreateClientConVar( "cl_jumper_heatwave", 1, true, false );
		CreateClientConVar( "cl_jumper_sprites", 1, true, false );
		CreateClientConVar( "cl_f302_heatwave", 1, true, false );
		CreateClientConVar( "cl_f302_sprites", 1, true, false );
		CreateClientConVar( "cl_shuttle_heatwave", 1, true, false );
		CreateClientConVar( "cl_shuttle_sprites", 1, true, false );
		CreateClientConVar( "cl_dart_heatwave", 1, true, false );
		CreateClientConVar( "cl_chair_dynlights", 1, true, false );

		CreateClientConVar( "cl_zat_dynlights", 1, true, false );
		CreateClientConVar( "cl_zat_hiteffect", 1, true, false );
		CreateClientConVar( "cl_zat_dissolveeffect", 1, true, false );
		CreateClientConVar( "cl_staff_dynlights", 0, true, false );
		CreateClientConVar( "cl_staff_dynlights_flight", 0, true, false );
		CreateClientConVar( "cl_staff_scorch", 1, true, false );
		CreateClientConVar( "cl_staff_smoke", 1, true, false );
		CreateClientConVar( "cl_drone_glow", 1, true, false );
		CreateClientConVar( "cl_gate_nuke_sunbeams", 1, true, false );
		CreateClientConVar( "cl_gate_nuke_rings", 1, true, false );
		CreateClientConVar( "cl_gate_nuke_shieldrings", 1, true, false );
		CreateClientConVar( "cl_gate_nuke_dynlights", 0, true, false );
		CreateClientConVar( "cl_gate_nuke_plasma", 1, true, false );
		CreateClientConVar( "cl_overloader_refract", 1, true, false );
		CreateClientConVar( "cl_overloader_particle", 1, true, false );
		CreateClientConVar( "cl_overloader_dynlights", 0, true, false );
		CreateClientConVar( "cl_asuran_laser", 1, true, false );
		CreateClientConVar( "cl_asuran_dynlights", 0, true, false );
		CreateClientConVar( "cl_dakara_rings", 1, true, false );
		CreateClientConVar( "cl_dakara_refract", 1, true, false );
	}
}

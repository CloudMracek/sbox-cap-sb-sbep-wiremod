using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// ======================================================================================================================================
// lua/autorun/stargate.lua (CAP); also lua/autorun/z_mac_fix.lua and lua/cap_res_req.lua
// ======================================================================================================================================
// Small library loader! Therefore no GPL Header (but it's GPLed)

/// <summary>An entry of engine.GetAddons(): the mounted workshop addons (title, wsid, mounted).</summary>
public sealed record AddonEntry( string title, string wsid, bool mounted );

public sealed partial class GmodWorld
{
	/// <summary>engine.GetAddons(): the workshop addons of the game; the engine layer fills it (none by default).</summary>
	public readonly List<AddonEntry> Addons = new();
}

public static partial class engine
{
	/// <summary>engine.GetAddons().</summary>
	public static List<AddonEntry> GetAddons() => GmodWorld.Current.Addons;
}

/// <summary>lua/autorun/stargate.lua: the library loader (StarGate.Load, StarGate.ParseVersion, StarGate.CallReload).</summary>
public static partial class StarGate
{
	// StarGate = StarGate or {};
	public static bool CAP = true; // StarGate.CAP = true; -- for some scripts
	// Find out, if the stargate is attempt to getting loaded on a server, which does not have it installed.
	public static bool Installed = true;
	public static bool Loading = false;
	public static bool WorkShop = false;
	/// <summary>StarGate.CapVer: the number 0 until StarGate.Load() sets the parsed version string.</summary>
	public static object CapVer = 0.0;

	/// <summary>The include(path) of the Lua: the engine layer runs the file; null here (the C# files of lua/stargate/* are compiled in, not loaded). GAP.</summary>
	[ThreadStatic] public static Action<string>? IncludeFile;
	/// <summary>StarGate.Hook.PlayerInitialSpawn(p) of stargate/server/*.lua: the host of that file sets it (not ported here yet). GAP.</summary>
	[ThreadStatic] public static Action<Entity>? PlayerInitialSpawnHook;

	// Only loads serverside files on server,clientside files on client, shared on both and vgui on client
	static bool ValidToInclude( string state )
	{
		return ( state == "server" && Gmod.SERVER ) || ( ( state == "client" || state == "vgui" ) && Gmod.CLIENT ) || state == "shared";
	}

	// This code commented right now, it was made for workshop, but due to size limit we still can't use it(
	/*
	local ws_addons = {}
	for _,v in pairs(engine.GetAddons()) do
		if (v.mounted) then table.insert(ws_addons, v.title); end
	end
	local addonlist = {}
	for _,v in pairs(GetAddonList(true)) do
		for k,c in pairs(GetAddonInfo(v)) do
			if (k == "Name") then
				table.insert(addonlist, c);
			end
		end
	end

	local function CheckModule(module)
		if (table.HasValue(ws_addons,module) or table.HasValue(addonlist,"Carter Addon Pack - Resources")) then return true end
		return false;
	end      */

	static bool ValidToExecute( string fl, string state )
	{
		/*
		local files = {
			code = {
				module="StarGate CAP - Base Code",
				server="any",
				client={"cl_convars.lua","cl_visualssettings.lua","keyboard.lua","menu.lua","packversion.lua","settings.lua"},
				shared={"bullets.lua","cap.lua","keyboard.lua","lib.lua","matrix.lua","misc.lua","print_r.lua","protection.lua","stargateextras.lua","tracelines.lua"},
				vgui={"shelpbutton.lua","shtmlhelp.lua"}
			},
			base = {
				module="StarGate CAP - Base Content",
				client={"malpsettings.lua"},
				shared={"ramps.lua"},
				vgui={"custom_groups.lua","msghooks.lua","saddresspanel.lua","saddressselect.lua","scontrolepanel.lua","scontrolepaneldhd.lua","scontrolepanelgate.lua","skeyboardkey.lua"}
			},
			energy = {
				module="CAP - Energy",
				client={"energy.lua"}
			}
		}
		for k,v in pairs(files) do
			if (not CheckModule(v.module) and (SERVER or not file.Exists("stargate/"..state.."/"..fl,"LUA"))) then continue end
			if (v[state]=="any") then return true end
			if (v[state] and table.HasValue(v[state],fl) or CLIENT and file.Exists("stargate/"..state.."/"..fl,"LUA")) then return true end
		end

		return false; */
		return true;
	}
	// lua/autorun/z_mac_fix.lua: if SERVER then AddCSLuaFile() end; if (Gmod13Lib==nil) then include("a_gmod13.lua") end
	// (fixing file.FindInLua on mac; the rest of the file is commented out in the Lua. a_gmod13.lua is compiled in as the shim, so Gmod13Lib is never nil here.)
	// function file.FindInLua(path): the commented FindInLua wrapper is not ported, the Lua does not run it either.

	static StarGate()
	{
		foreach ( var v in engine.GetAddons() )
		{
			if ( v.mounted && Lua.ToNumber( v.wsid ) == 175394472 )
			{
				WorkShop = true;
				break;
			}
		}
	}

	public static string ParseVersion( string vert )
	{
		// support two numbers in version with safe-parse numbers
		var ver = "0";
		var i = 0;
		foreach ( var m in gmstring.gmatch( vert, "[0-9]+" ) )
		{
			var v = (string)m[0];
			if ( i == 0 )
			{
				ver = v;
			}
			else if ( i == 1 )
			{
				ver = ver + "." + v;
				break; // only two numbers support
			}
			i = i + 1;
		}

		return ver;
	}

	static void CheckVersion()
	{
		var vert = "";
		if ( gmfile.Exists( "lua/cap_ver.lua", "GAME" ) )
		{
			vert = gmfile.Read( "lua/cap_ver.lua", "GAME" ) ?? "";
		}
		else if ( gmfile.Exists( "addons/cap/ver.txt", "GAME" ) ) // for old clients compatibility in mp
		{
			vert = gmfile.Read( "addons/cap/ver.txt", "GAME" ) ?? "";
		}
		// else if (StarGate.Workshop and CLIENT): StarGate.Workshop (not WorkShop) is never set in the Lua, so this branch is dead there too

		CapVer = ParseVersion( vert );

		if ( Gmod.SERVER )
		{
			var capver = Gmod.CreateConVar( "stargate_cap_version", (string)CapVer ); // {FCVAR_GAMEDLL,FCVAR_NOTIFY}
			if ( capver.GetString() != (string)CapVer )
			{
				Gmod.RunConsoleCommand( "stargate_cap_version", (string)CapVer );
			}
		}
	}

	//################# Loads the libraries @aVoN
	public static void Load()
	{
		// lua/cap_res_req.lua (one line, content "42"): mounted in the GAME path like the data files
		gmfile.AddGame( "lua/cap_res_req.lua", "42" );
		Wire.Cap.Data.CapDataFiles.Load();
		CheckVersion();
		Gmod.MsgN( "=======================================================" );
		Gmod.MsgN( "Stargate Carter Addon Pack: Initializing" );
		if ( WorkShop )
		{
			Gmod.MsgN( "Initializing workshop version" );
		}
		else
		{
			Gmod.MsgN( "Initializing git version" );
		}
		// if (ver==0): ver is a global nobody sets, nil == 0 is false, so the version line is always printed
		Gmod.MsgN( "CAP Version: " + (string)CapVer );

		// Addons check
		if ( gmfile.Exists( "stargate/shared/capcheck.lua", "LUA" ) )
		{
			IncludeFile?.Invoke( "stargate/shared/capcheck.lua" );
		}

		foreach ( var state in new[] { "shared", "server", "client", "vgui" } )
		{
			// Init always comes at first!
			if ( ValidToInclude( state ) && gmfile.Find( "stargate/" + state + "/init.lua", "LUA" ).Files.Count == 1 )
			{
				Gmod.MsgN( "Loading: stargate/" + state + "/init.lua" );
				IncludeFile?.Invoke( "stargate/" + state + "/init.lua" );
			}
			foreach ( var v in gmfile.Find( "stargate/" + state + "/*.lua", "LUA" ).Files )
			{
				if ( Gmod.SERVER && state != "server" && ( v == "init.lua" || ValidToExecute( v, state ) ) )
				{
					// AddCSLuaFile("stargate/"..state.."/"..v); -- Add clientside files (the engine layer's: no client Lua files are sent)
				}
				if ( ValidToInclude( state ) && ValidToExecute( v, state ) && v.ToLowerInvariant() != "init.lua" && v.ToLowerInvariant() != "capcheck.lua" )
				{
					Gmod.MsgN( "Loading: stargate/" + state + "/" + v );
					IncludeFile?.Invoke( "stargate/" + state + "/" + v );
				}
			}
		}
		if ( Gmod.SERVER )
		{
			// AddCSLuaFile("autorun/stargate.lua"); -- Ourself of course!
			// AddCSLuaFile("weapons/gmod_tool/stargate_base_tool.lua"); -- Special GMOD Basetool
		}
		Gmod.MsgN( "=======================================================" );
	}
	// StarGate.Load();   (the host calls it when it creates the world)

	//################# For the concommand @aVoN
	public static void CallReload( Entity p, string cmd = "", string[]? args = null ) // Override is called in stargate_base/init.lua if someone calls lua_reloadents
	{
		if ( !Gmod.IsValid( p ) || game.SinglePlayer() || p.IsAdmin() )
		{
			Load();
			foreach ( var v in player.GetAll() )
			{
				v.SendLua( "StarGate.Load()" );
			}
		}
		else
		{
			p.SendLua( "StarGate.Load()" );
			timer.Simple( 0, () => PlayerInitialSpawnHook?.Invoke( p ) ); // fix for reload cfg
		}
	}

	/// <summary>if SERVER then concommand.Add("stargate_reload",StarGate.CallReload) end: called by the host once per world.</summary>
	public static void RegisterReload()
	{
		if ( Gmod.SERVER )
		{
			concommand.Add( "stargate_reload", ( p, cmd, args ) => CallReload( p, cmd, args ) );
		}
	}
}

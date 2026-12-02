using System;
using System.Collections.Generic;
using System.Globalization;

namespace Wire.Gmod;

// ======================================================================================================================================
// What stargate/shared/cap_settings.lua (Cap/Settings/CapSettings.cs) needs of the GMod / CAP environment, under the names of the Lua:
// file.Delete, net.WriteDouble / ReadDouble, and the two convar helpers of lua/stargate/server/convars.lua
// (StarGate.CAP_Convars, StarGate.LoadConvars). StarGate.LoadConfig / LoadGroupConfig (lua/stargate/server/init.lua) stay GAPs, see below.
// ======================================================================================================================================

public static partial class gmfile
{
	/// <summary>The engine layer's file.Delete(path) (DATA); null: the in-memory files.</summary>
	public static Action<string>? DeleteFile;

	/// <summary>file.Delete(path): the file of the data folder goes (a file that is not there is not an error).</summary>
	public static void Delete( string path )
	{
		if ( DeleteFile != null ) { DeleteFile( path ); return; }
		files.Remove( path );
	}
}

public static partial class net
{
	/// <summary>net.WriteDouble(d): the shim keeps the value as it is.</summary>
	public static void WriteDouble( double d ) => written?.Add( d );
	/// <summary>net.ReadDouble().</summary>
	public static double ReadDouble() { var v = Next(); return v is double d ? d : v is int i ? i : 0; }
}

public static partial class StarGate
{
	/// <summary>StarGate.CAP_Convars (lua/stargate/server/convars.lua): name -> default; the entity limits of the settings menu.</summary>
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> CAP_Convars = new();

	/// <summary>
	/// The limits loop of lua/stargate/server/convars.lua: CreateConVar("CAP_"..val[2].."_max", tostring(val[3]), {FCVAR_NEVER_AS_STRING}) and
	/// StarGate.CAP_Convars["CAP_"..val[2].."_max"] = val[3] for each entry. The flags are GAP, see <see cref="CreateSGConvars"/>.
	/// </summary>
	public static void CreateCapConvars()
	{
		var limits = new (string, string, double)[]
		{
			("Destiny Small Turret", "destsmall", 4),
			("Destiny Medium Turret", "destmedium", 2),
			("Destiny MainWeapon", "destmain", 1),
			("Tollana Ion Cannon", "ioncannon", 6),
			("Ship Railgun", "shiprail", 6),
			("Stationary Railgun", "statrail", 2),
			//{"Ashend Defence System", "ashen", 20},
			("Drone Launcher", "launchdrone", 2),
			("MiniDrone Platform", "minidrone", 2),
			("Asgard Turret", "asgbeam", 2),
			("AG-3 Sattelites", "ag3", 6),
			("Gate Overloader", "overloader", 1),
			("Asuran Gate Weapon", "asuran_beam", 1),
			("Ori Beam Weapon", "ori_beam", 2),
			("Dakara Device", "dakara", 1),
			("Shaped Charge", "dirn", 1),
			("Horizon Platform", "horizon", 1),
			("Ori Sattelite", "ori", 1),
			("Staff Stationary", "staffstat", 2),
			("KINO Dispenser", "dispenser", 1),
			("Destiny Console", "destcon", 5),
			("Destiny Apple Core", "applecore", 1),
			("Lantean Holo Device", "lantholo", 1),
			("Shield Core", "shieldcore", 1),
			("Sodan Obelisk", "sod_obelisk", 4),
			("Ancient Obelisk", "anc_obelisk", 4),
			("MCD", "mcd", 1),
			("CAP Ships", "ships", 10),
			("Iris Computer", "iris_comp", 2),
			("AGV", "agv", 2),
		};
		foreach ( var val in limits )
		{
			Gmod.CreateConVar( "CAP_" + val.Item2 + "_max", val.Item3.ToString( CultureInfo.InvariantCulture ) );
			CAP_Convars["CAP_" + val.Item2 + "_max"] = val.Item3;
		}
	}

	/// <summary>
	/// StarGate.LoadConvars() of lua/stargate/server/convars.lua: reads stargate/cfg/convars.txt and runs the convars of its cap_convars block
	/// (only the CAP ones and sbox_max*, "for security"); returns what it ran, nil (null) when the file is not there.
	/// </summary>
	public static Dictionary<string, string>? LoadConvars()
	{
		if ( !gmfile.Exists( "stargate/cfg/convars.txt", "DATA" ) ) return null;

		var rtbl = new Dictionary<string, string>();
		var ini = INIParser.@new( "stargate/cfg/convars.txt", false );
		if ( ini != null )
		{
			if ( ini.nodes.TryGetValue( "cap_convars", out var node ) && node.Count > 0 )
			{
				foreach ( var kv in node[0] )
				{
					var k = kv.Key; var v = kv.Value;
					if ( CAP_Convars.ContainsKey( k ) || LuaPattern.Find( k, "sbox_max" ) != null ) // for security
					{
						Gmod.RunConsoleCommand( k, v );
						rtbl[k] = v;
					}
				}
			}
		}
		return rtbl;
	}

	/// <summary>
	/// GAP: StarGate.LoadConfig(p, cmd, args) of lua/stargate/server/init.lua (the INI config of stargate/cfg/config.txt + custom_config.txt into
	/// StarGate.CFG, the SYNC table, the disabled tools) is not translated; the host that has it sets this. cap_settings.lua calls it after it
	/// wrote custom_config.txt or when config.txt is missing.
	/// </summary>
	public static Action? LoadConfigHost;
	public static void LoadConfig() => LoadConfigHost?.Invoke();

	/// <summary>
	/// GAP: StarGate.LoadGroupConfig() of lua/stargate/server/init.lua (stargate/cfg/custom_groups.txt into StarGate.CUSTOM_GROUPS / CUSTOM_TYPES and
	/// the _SGCUSTOM_GROUPS net message) is not translated; the host that has it sets this.
	/// </summary>
	public static Action? LoadGroupConfigHost;
	public static void LoadGroupConfig() => LoadGroupConfigHost?.Invoke();
}

public static partial class gui
{
	/// <summary>The urls gui.OpenURL was given, the newest last. GAP: no browser; the engine layer opens the page.</summary>
	public static readonly List<string> OpenedUrls = new();
	/// <summary>gui.OpenURL(url): GAP, recorded in <see cref="OpenedUrls"/>.</summary>
	public static void OpenURL( string url ) => OpenedUrls.Add( url );
}

public static partial class table
{
	/// <summary>table.KeyFromValue(tbl, val): the key of the first pair with that value (the iteration order of the table), nil (null) when there is none.</summary>
	public static string? KeyFromValue( IEnumerable<KeyValuePair<string, string>> tbl, string val )
	{
		foreach ( var kv in tbl ) if ( kv.Value == val ) return kv.Key;
		return null;
	}
}

public static partial class StarGate
{
	/// <summary>
	/// StarGate.HTTP of lua/stargate/client/init.lua (the header of that file; the rest of that file is not ported by this file's port, the table is
	/// needed by cap_settings.lua: StarGate.HTTP.NEWS).
	/// </summary>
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
}

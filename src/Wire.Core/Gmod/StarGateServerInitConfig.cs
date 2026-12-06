using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;

namespace Wire.Gmod;

// ======================================================================================================================================
// lua/stargate/server/init.lua, the config system: StarGate.LoadGroupConfig, StarGate.LoadConfig (the file level calls and the
// stargate_reloadconfig command are in StargateServerInit.Register, in the order of the Lua).
// ======================================================================================================================================

public static partial class StarGate
{
	/// <summary>StarGate.CUSTOM_GROUPS / CUSTOM_TYPES: group -> {name} or {name, true} (the second value is "shared" of a type).</summary>
	public static Dictionary<string, object?[]> CUSTOM_GROUPS = new();
	public static Dictionary<string, object?[]> CUSTOM_TYPES = new();

	static void SendCustomGroups( bool broadcast, Entity? ply )
	{
		net.Start( "_SGCUSTOM_GROUPS" );
		net.WriteTable( CUSTOM_GROUPS );
		net.WriteTable( CUSTOM_TYPES );
		if ( broadcast ) net.Broadcast(); else net.Send( ply );
	}

	public static void LoadGroupConfig()
	{
		if ( !gmfile.Exists( "stargate/cfg/custom_groups.txt", "DATA" ) && gmfile.Exists( "lua/data/stargate/custom_groups.lua", "GAME" ) )
		{
			gmfile.Write( "stargate/cfg/custom_groups.txt", gmfile.Read( "lua/data/stargate/custom_groups.lua", "GAME" ) ?? "" );
		}

		CUSTOM_GROUPS = new();
		CUSTOM_TYPES = new();

		var ini = INIParser.@new( "stargate/cfg/custom_groups.txt", false, false, true );
		if ( ini != null )
		{
			if ( ini.nodes.TryGetValue( "stargate_custom_groups", out var groups ) && groups.Count > 0 )
			{
				foreach ( var (k, v) in groups[0] )
				{
					CUSTOM_GROUPS[k] = new object?[] { v };
				}
			}
			if ( ini.nodes.TryGetValue( "stargate_custom_types", out var types ) && types.Count > 0 )
			{
				foreach ( var (k, v) in types[0] )
				{
					if ( v.Length >= 8 && v.Substring( v.Length - 8 ) == " !SHARED" )
					{
						CUSTOM_TYPES[k] = new object?[] { v.Substring( 0, v.Length - 8 ), true }; // v:sub(0,-9)
					}
					else
					{
						CUSTOM_TYPES[k] = new object?[] { v };
					}
				}
			}

			hook.Add( "PlayerInitialSpawn", "SG_INIT_CUSTOM_GROUPS", a => { SendCustomGroups( false, a[0] as Entity ); return null; } );

			// if reload config
			timer.Simple( 1.0, () => SendCustomGroups( true, null ) );
		}
	}

	//################# Loads the config @aVoN
	public static void LoadConfig() => LoadConfig( null!, null!, null! );

	public static void LoadConfig( Entity p, string cmd, string[] args )
	{
		if ( !Gmod.IsValid( p ) || p.IsAdmin() || game.SinglePlayer() )
		{
			var world = GmodWorld.Current;
			// fix for cleaning old values on reload (StarGate.CFG = {}; the Get method and DTOOL stay)
			world.Cfg.Clear();
			StargateServerInit.CFG_SYNC = new(); // They sync keys
			// Loads the config only ONE time and not always when I press "sent_reload" (Increases loading times)
			// if(not INIParser) then include("ini_parser.lua") end;  (StarGateServerIniParser.cs)
			if ( !gmfile.IsDir( "stargate/cfg", "DATA" ) )
			{
				gmfile.CreateDir( "stargate/cfg" );
				// add old configs
				if ( gmfile.Exists( "stargate/custom_config.txt", "DATA" ) )
				{
					gmfile.Write( "stargate/cfg/custom_config.txt", gmfile.Read( "stargate/custom_config.txt", "DATA" ) ?? "" );
					gmfile.Delete( "stargate/custom_config.txt" );
				}
				if ( gmfile.Exists( "stargate/custom_groups.txt", "DATA" ) )
				{
					gmfile.Write( "stargate/cfg/custom_groups.txt", gmfile.Read( "stargate/custom_groups.txt", "DATA" ) ?? "" );
					gmfile.Delete( "stargate/custom_groups.txt" );
				}
				if ( gmfile.Exists( "stargate/convars.txt", "DATA" ) )
				{
					gmfile.Write( "stargate/cfg/convars.txt", gmfile.Read( "stargate/convars.txt", "DATA" ) ?? "" );
					gmfile.Delete( "stargate/convars.txt" );
				}
				gmfile.Delete( "stargate/config.txt" );
				gmfile.Delete( "stargate/how to create your own config.txt" );
			}
			if ( gmfile.Exists( "lua/data/stargate/config.lua", "GAME" ) )
			{
				gmfile.Write( "stargate/cfg/config.txt", gmfile.Read( "lua/data/stargate/config.lua", "GAME" ) ?? "" );
			}
			if ( gmfile.Exists( "lua/data/stargate/how to create your own config.lua", "GAME" ) )
			{
				gmfile.Write( "stargate/cfg/how to create your own config.txt", gmfile.Read( "lua/data/stargate/how to create your own config.lua", "GAME" ) ?? "" );
			}
			var ini = INIParser.@new( "stargate/cfg/config.txt", false );
			var custom_config = INIParser.@new( "stargate/cfg/custom_config.txt", false );
			// GAP: the Lua indexes ini.nodes of a config.txt that is not there (an error); the shim has no config.lua in the GAME path of a test world
			if ( ini == null ) return;
			// Merge our custom config with the default one
			if ( custom_config != null )
			{
				foreach ( var (node, datas) in custom_config.nodes )
				{
					if ( !ini.nodes.TryGetValue( node, out var inode ) ) ini.nodes[node] = inode = new();
					for ( var num = 0; num < datas.Count; num++ )
					{
						while ( inode.Count <= num ) inode.Add( new() );
						foreach ( var (k, v) in datas[num] )
						{
							inode[num][k] = v;
						}
					}
				}
			}
			foreach ( var (name, cfg) in ini.get() )
			{
				if ( name != "config" )
				{
					if ( cfg.Count == 0 ) continue;
					var sync = StarGateCfg.TrimExplode( cfg[0].TryGetValue( "SYNC", out var sy ) ? sy : "", "," );
					foreach ( var (k, raw) in cfg[0] )
					{
						var s = raw.Trim();
						object v = s;
						var number = Gmod.tonumber( s );
						if ( number != null )
						{
							v = number.Value;
						}
						else if ( s == "false" || s == "true" )
						{
							v = util.tobool( s );
						}
						world.Cfg[name + "." + k] = v; // StarGate.CFG[name][k] = v;
						// Sync the values with the Client
						if ( Array.IndexOf( sync, k ) >= 0 || name.Contains( "_groups_only" ) || name.Contains( "cap_disabled_" ) )
						{
							if ( !StargateServerInit.CFG_SYNC.TryGetValue( name, out var sn ) ) StargateServerInit.CFG_SYNC[name] = sn = new();
							sn[k] = v;
						}
						// not sure what better - disable it from selecting or show "This tool is disabled on server!" error...
						if ( name == "cap_disabled_tool" )
						{
							if ( util.tobool( v ) )
							{
								Gmod.RunConsoleCommand( "toolmode_allow_" + k, "0" );
								StargateServerInit.CFG_DTOOL[k] = true;
							}
							else
							{
								Gmod.RunConsoleCommand( "toolmode_allow_" + k, "1" );
								StargateServerInit.CFG_DTOOL.Remove( k );
							}
						}
					}
				}
			}
			// fix for tools
			foreach ( var k in new List<string>( StargateServerInit.CFG_DTOOL.Keys ) )
			{
				if ( !world.Cfg.TryGetValue( "cap_disabled_tool." + k, out var dv ) || !util.tobool( dv ) )
				{
					Gmod.RunConsoleCommand( "toolmode_allow_" + k, "1" );
					StargateServerInit.CFG_DTOOL.Remove( k );
				}
			}
			if ( StargateServerInit.HookDefined ) timer.Simple( 0, () => StargateServerInit.PlayerInitialSpawn( null, true ) ); // fix for reload.
			if ( cmd != null ) LoadGroupConfig();
		}
	}
}

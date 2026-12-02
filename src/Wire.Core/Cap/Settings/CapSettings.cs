using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Settings;

/// <summary>
/// lua/stargate/shared/cap_settings.lua: the Stargate Settings menu. The server half (_sg_convars, _sg_config: the limits, the config editor,
/// the group editor, the backups of stargate/cfg) is here; the client half (the net receivers and the panel) is in <see cref="CapSettingsClient"/>.
/// <c>if SERVER then ... else -- CLIENT ... end</c> is <see cref="Load"/>, which runs the branch of the world it is given.
/// </summary>
public static class CapSettings
{
	/// <summary>The locals of the SERVER block: convars_cache and CfgTable.</summary>
	sealed class ServerState
	{
		public Dictionary<string, double> convars_cache = new();
		public Dictionary<string, Dictionary<string, object?>> CfgTable = new();
	}

	static readonly ConditionalWeakTable<GmodWorld, ServerState> states = new();

	static ServerState St => states.GetValue( GmodWorld.Current, _ => new ServerState() );

	/// <summary>The file level of cap_settings.lua: once per world, the branch of its realm.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		if ( SERVER )
		{
			// lua/stargate/server/convars.lua runs at file level in the Lua and fills StarGate.CAP_Convars; it is not a file of its own here, see CreateCapConvars.
			StarGate.CreateCapConvars();
			LoadServer();
		}
		else
		{
			CapSettingsClient.Load();
		}
	}

	// ---------------------------------------------------------------------------------------------------------------------------------------
	// if SERVER then
	// ---------------------------------------------------------------------------------------------------------------------------------------

	static string tostring( object? v ) => Wire.Gates.G.Tostr( v );
	/// <summary>tonumber(v) of a number or a string.</summary>
	static double? tonum( object? v ) => v switch { double d => d, int i => i, string s => tonumber( s ), _ => null };

	// local convars_cache = {}

	/// <summary>The v.Entity table of an entry of list "CAP.Tool" (GAP: no stool port fills that list; the shape is the Lua's: Entity.Class, Entity.Limit, Entity.Limits).</summary>
	static Dictionary<string, object?>? EntityOf( object? v ) => v is IDictionary<string, object?> d && d.TryGetValue( "Entity", out var e ) ? e as Dictionary<string, object?> : null;

	// automatically get default values of convars, now all in one stargate/server/convars.lua file!
	static void build_cache()
	{
		var st = St;
		st.convars_cache = new Dictionary<string, double>
		{
			["stargate_has_rd"] = 0, // not convar
		};
		foreach ( var kv in StarGate.CAP_Convars ) st.convars_cache[kv.Key] = kv.Value; // table.Merge(convars_cache,StarGate.CAP_Convars);
		foreach ( var kv in StarGate.CAP_SGConvars ) st.convars_cache[kv.Key] = kv.Value; // table.Merge(convars_cache,StarGate.CAP_SGConvars);
		var tools = list.Get( "CAP.Tool" );
		foreach ( var kv in tools )
		{
			var ent = EntityOf( kv.Value );
			//if (not v or not v.Entity or not v.Entity.Class or not v.Entity.Limit) then continue end
			st.convars_cache["sbox_max" + tostring( ent!["Class"] )] = tonum( ent["Limit"] ) ?? 0;
			if ( ent.TryGetValue( "Limits", out var limits ) && limits is IDictionary<string, object?> lim )
			{
				foreach ( var cl in lim ) st.convars_cache["sbox_max" + cl.Key] = tonum( cl.Value ) ?? 0;
			}
		}
	}

	static void CfgBackup( string fil )
	{
		if ( !gmfile.IsDir( "stargate/cfg/backup", "DATA" ) )
		{
			gmfile.CreateDir( "stargate/cfg/backup" );
		}
		var cb = tonum( StarGateCfg.Get<object?>( "cap_misc", "cfgbackup", 3.0 ) ) ?? 3;
		if ( cb < 1 ) return;
		for ( var i = (int)cb; i >= 1; i-- )
		{
			var ni = i - 1;
			gmfile.Delete( "stargate/cfg/backup/" + fil + i + ".txt" );
			if ( i != 1 && gmfile.Exists( "stargate/cfg/backup/" + fil + ni + ".txt", "DATA" ) )
			{
				// damn, why there is no rename function? modification time lost =(
				gmfile.Write( "stargate/cfg/backup/" + fil + i + ".txt", gmfile.Read( "stargate/cfg/backup/" + fil + ni + ".txt", "DATA" ) ?? "" );
			}
			if ( i == 1 && gmfile.Exists( "stargate/cfg/" + fil + ".txt", "DATA" ) )
			{
				gmfile.Write( "stargate/cfg/backup/" + fil + i + ".txt", gmfile.Read( "stargate/cfg/" + fil + ".txt", "DATA" ) ?? "" );
			}
		}
	}

	/// <summary>v=v:Trim(); local number = tonumber(v); if(number) then v = number; elseif(v == "false" or v == "true") then v = util.tobool(v); end</summary>
	static object ConfigValue( string v )
	{
		v = gmstring.Trim( v );
		var number = tonumber( v );
		if ( number != null ) return number.Value;
		if ( v == "false" || v == "true" ) return util.tobool( v );
		return v;
	}

	static bool VfilesAllow( string[] vfiles, string name )
	{
		var allow = false;
		foreach ( var vf in vfiles )
		{
			if ( LuaPattern.Find( name, vf ) != null )
			{
				allow = true;
				break;
			}
		}
		return allow;
	}

	static void LoadServer()
	{
		util.AddNetworkString( "_sg_convars" );
		util.AddNetworkString( "_sg_config" );

		net.Receive( "_sg_convars", ( len, ply ) =>
		{
			if ( !IsValid( ply ) || !ply!.IsAdmin() ) return;
			var st = St;
			if ( st.convars_cache.Count == 0 ) build_cache();
			var get = util.tobool( net.ReadBit() );
			if ( get )
			{
				net.Start( "_sg_convars" );
				net.WriteUInt( 0, 4 );
				net.WriteUInt( st.convars_cache.Count, 8 );
				foreach ( var kv in st.convars_cache )
				{
					net.WriteString( kv.Key );
					if ( kv.Key == "stargate_has_rd" )
					{
						net.WriteUInt( StarGate.HasResourceDistribution ? 1 : 0, 20 );
					}
					else
					{
						net.WriteUInt( GetConVarNumber( kv.Key ), 20 );
					}
					net.WriteUInt( kv.Value, 20 );
				}
				net.Send( ply );
			}
			else
			{
				var convar = net.ReadString();
				var value = net.ReadUInt( 20 );
				if ( convar == "stargate_gatespawner_createfile" )
				{
					// if (StarGate and StarGate.GateSpawner and StarGate.GateSpawner.CreateFile): the method of the static class is always there
					StarGate.GateSpawner.CreateFile( ply );
				}
				else
				{
					RunConsoleCommand( convar, value.ToString() );
				}
			}
		} );

		net.Receive( "_sg_config", ( len, ply ) =>
		{
			if ( !IsValid( ply ) || !ply!.IsAdmin() ) return;
			var st = St;
			var typ = net.ReadUInt( 8 );
			if ( typ == 0 || typ == 3 || typ == 4 )
			{
				if ( typ == 3 )
				{
					gmfile.Delete( "stargate/custom_config.txt" );
				}
				if ( typ == 3 || typ == 4 )
				{
					StarGate.LoadConfig();
				}
				var ini = INIParser.@new( "stargate/cfg/config.txt", false, false, false, true );
				if ( ini == null )
				{
					StarGate.LoadConfig();
					ini = INIParser.@new( "stargate/cfg/config.txt", false, false, false, true );
				}
				var custom_config = INIParser.@new( "stargate/cfg/custom_config.txt", false, false, false, true );
				// Merge our custom config with the default one
				if ( ini != null && custom_config != null )
				{
					foreach ( var (node, datas) in custom_config.nodes )
					{
						if ( !ini.nodes.TryGetValue( node, out var inode ) ) ini.nodes[node] = inode = new();
						for ( var num = 0; num < datas.Count; num++ )
						{
							while ( inode.Count <= num ) inode.Add( new() );
							foreach ( var (k, v) in datas[num] ) inode[num][k] = v;
						}
					}
				}

				net.Start( "_sg_config" );
				net.WriteUInt( 0, 8 );
				net.Send( ply );

				if ( ini != null )
				{
					foreach ( var (name, cfg) in ini.get() )
					{
						if ( name != "config" )
						{
							if ( cfg.Count == 0 ) continue;
							var tbl = new Dictionary<string, object>();
							foreach ( var (k, v) in cfg[0] ) tbl[k] = ConfigValue( v );
							net.Start( "_sg_config" );
							net.WriteUInt( 1, 8 );
							net.WriteString( name );
							// due to bug with floats in writetable i must use this until it will be fixed
							net.WriteUInt( tbl.Count, 16 );
							foreach ( var (k, v) in tbl )
							{
								net.WriteString( k );
								if ( v is double d )
								{
									net.WriteUInt( 0, 8 );
									net.WriteDouble( d );
								}
								else if ( v is bool b )
								{
									net.WriteUInt( 1, 8 );
									net.WriteBit( b );
								}
								else
								{
									net.WriteUInt( 2, 8 );
									net.WriteString( (string)v );
								}
							}
							//net.WriteTable(tbl);
							net.Send( ply );
						}
					}
				}

				net.Start( "_sg_config" );
				net.WriteUInt( 2, 8 );
				net.Send( ply );
			}
			else if ( typ == 2 )
			{
				var cust = new[] { "ent_groups_only", "swep_groups_only", "npc_groups_only", "tool_groups_only", "cap_disabled_ent", "cap_disabled_swep", "cap_disabled_npc", "cap_disabled_tool" };
				var ini = INIParser.@new( "stargate/cfg/config.txt", false, false, false, true );
				var write = "# Config generated using Config Editor from Stargate Settings Menu.\r\n";
				write += "# Config generator created by AlexALX (c) 2014\r\n";
				write += "# Carter Addon Pack - http://sg-carterpack.com/\r\n";
				var written = new Dictionary<string, HashSet<string>?>();
				var cust_write = new Dictionary<string, Dictionary<string, object>>();
				if ( ini == null )
				{
					StarGate.LoadConfig();
					ini = INIParser.@new( "stargate/cfg/config.txt", false, false, false, true );
				}
				if ( ini != null )
				{
					foreach ( var (name, cfg) in ini.get() )
					{
						if ( name != "config" )
						{
							if ( cfg.Count == 0 ) continue;
							foreach ( var (k, v0) in cfg[0] )
							{
								var v = ConfigValue( v0 );
								if ( cust.Contains( name ) )
								{
									if ( !cust_write.ContainsKey( name ) )
									{
										cust_write[name] = new();
									}
									cust_write[name][k] = v;
									continue;
								}
								var sent = st.CfgTable[name].TryGetValue( k, out var sv ) ? sv : null; // Lua: indexing CfgTable[name] when the client sent no such category raises
								if ( !Equals( sent, v ) )
								{
									if ( !written.ContainsKey( name ) )
									{
										write += "\r\n[" + name + "]\r\n";
										written[name] = null; // written[name] = true
									}
									write += k + " = " + tostring( sent ) + "\r\n";
								}
							}
						}
					}
					foreach ( var cat in cust )
					{
						var dis = false;
						if ( LuaPattern.Find( cat, "cap_disabled_" ) != null ) dis = true;
						var catTbl = st.CfgTable.TryGetValue( cat, out var ct ) ? ct : new Dictionary<string, object?>();
						foreach ( var (name, val0) in catTbl )
						{
							var val = val0;
							var cw = cust_write.TryGetValue( cat, out var cwc ) && cwc.TryGetValue( name, out var cwv ) ? cwv : null;
							if ( ( ( val is string s && s == "" ) || ( val is false && dis ) ) && cw == null ) continue;
							if ( !st.CfgTable.ContainsKey( cat ) || ( val != null && !( val is false ) ) && cw == null || cw != null && !Equals( val, cust_write[cat][name] ) )
							{
								if ( !written.ContainsKey( cat ) )
								{
									write += "\r\n[" + cat + "]\r\n";
									written[cat] = new HashSet<string>();
								}
								var wc = written[cat] ??= new HashSet<string>(); // written[cat] = true by the category loop above would be a table index on a boolean in the Lua
								if ( !wc.Contains( name ) )
								{
									if ( dis && cw != null ) val = false;
									write += name + " = " + tostring( val ) + "\r\n";
									wc.Add( name );
								}
							}
						}
					}
				}
				CfgBackup( "custom_config" );
				if ( written.Count > 0 )
				{
					gmfile.Write( "stargate/cfg/custom_config.txt", write );
				}
				else
				{
					gmfile.Delete( "stargate/cfg/custom_config.txt" );
				}
				StarGate.LoadConfig();
				st.CfgTable = new();
			}
			else if ( typ == 1 )
			{
				// due to bug with floats in writetable i must use this until it will be fixed
				var cat = net.ReadString();
				st.CfgTable[cat] = new();
				var count = net.ReadUInt( 16 );
				for ( var i = 1; i <= count; i++ )
				{
					var name = net.ReadString();
					var typ2 = net.ReadUInt( 8 );
					if ( typ2 == 0 )
					{
						st.CfgTable[cat][name] = net.ReadDouble();
					}
					else if ( typ2 == 1 )
					{
						st.CfgTable[cat][name] = util.tobool( net.ReadBit() );
					}
					else
					{
						st.CfgTable[cat][name] = net.ReadString();
					}
				}
				//CfgTable[net.ReadString()] = net.ReadTable();
			}
			else if ( typ == 5 || typ == 7 )
			{
				if ( typ == 7 )
				{
					StarGate.LoadGroupConfig();
				}
				var ini = INIParser.@new( "stargate/cfg/custom_groups.txt", false, false, true, true );
				if ( ini == null )
				{
					StarGate.LoadGroupConfig();
					ini = INIParser.@new( "stargate/cfg/custom_groups.txt", false, false, true, true );
				}
				net.Start( "_sg_config" );
				net.WriteUInt( 4, 8 );
				net.Send( ply );

				if ( ini != null )
				{
					foreach ( var (name, cfg) in ini.get() )
					{
						if ( cfg.Count == 0 ) continue;
						var tbl = new Dictionary<string, string>();
						foreach ( var (k, v) in cfg[0] ) tbl[k] = gmstring.Trim( v );
						net.Start( "_sg_config" );
						net.WriteUInt( 1, 8 );
						net.WriteString( name );
						net.WriteUInt( tbl.Count, 16 );
						foreach ( var (k, v) in tbl )
						{
							net.WriteString( k );
							net.WriteUInt( 2, 8 );
							net.WriteString( v );
						}
						//net.WriteTable(tbl);
						net.Send( ply );
					}
				}

				net.Start( "_sg_config" );
				net.WriteUInt( 3, 8 );
				net.Send( ply );
			}
			else if ( typ == 6 )
			{
				var write = "// Config generated using Config Editor from Stargate Settings Menu.\r\n";
				write += "// Config generator created by AlexALX (c) 2014\r\n";
				write += "// Carter Addon Pack - http://sg-carterpack.com/\r\n";
				var written = new HashSet<string>();
				foreach ( var (name, cfg) in st.CfgTable )
				{
					if ( !written.Contains( name ) )
					{
						write += "\r\n[" + name + "]\r\n";
						written.Add( name );
					}
					foreach ( var (k, v) in cfg ) write += k + " = " + tostring( v ) + "\r\n";
				}
				CfgBackup( "custom_groups" );
				if ( written.Count > 0 )
				{
					gmfile.Write( "stargate/cfg/custom_groups.txt", write );
				}
				else
				{
					gmfile.Delete( "stargate/cfg/custom_groups.txt" );
				}
				StarGate.LoadGroupConfig();
				st.CfgTable = new();
			}
			else if ( typ == 8 )
			{
				RunConsoleCommand( "changelevel", game.GetMap() );
			}
			else if ( typ == 9 )
			{
				var ConvarsTbl = new Dictionary<string, Dictionary<string, double>>();
				var cat_count = net.ReadUInt( 8 );
				if ( cat_count > 0 )
				{
					for ( var i = 1; i <= cat_count; i++ )
					{
						var cat = net.ReadString();
						var count = net.ReadUInt( 16 );
						if ( count > 0 )
						{
							ConvarsTbl[cat] = new();
							for ( var c = 1; c <= count; c++ )
							{
								var key = net.ReadString();
								ConvarsTbl[cat][key] = net.ReadDouble();
							}
						}
					}
				}
				var write = "# Config generated using Cap Limits from Stargate Settings Menu.\r\n";
				write += "# Config generator created by AlexALX (c) 2014\r\n";
				write += "# Carter Addon Pack - http://sg-carterpack.com/\r\n";
				var written = new HashSet<string>();
				foreach ( var (name, cfg) in ConvarsTbl )
				{
					if ( !written.Contains( name ) )
					{
						write += "\r\n[" + name + "]\r\n";
						written.Add( name );
					}
					foreach ( var (k, v) in cfg ) write += k + " = " + tostring( v ) + "\r\n";
				}
				CfgBackup( "convars" );
				if ( written.Count > 0 )
				{
					gmfile.Write( "stargate/cfg/convars.txt", write );
				}
				else
				{
					gmfile.Delete( "stargate/cfg/convars.txt" );
				}
			}
			else if ( typ == 10 )
			{
				CfgBackup( "convars" );
				gmfile.Delete( "stargate/cfg/convars.txt" );
			}
			else if ( typ == 11 )
			{
				var action = net.ReadUInt( 4 );
				var vfiles = new[] { "custom_config[%d]+.txt", "custom_groups[%d]+.txt", "convars[%d]+.txt" };
				if ( action == 1 )
				{
					var rmf = (IDictionary<string, object?>)net.ReadTable()!;
					foreach ( var k in rmf.Keys )
					{
						var allow = VfilesAllow( vfiles, k );
						if ( allow )
						{
							gmfile.Delete( "stargate/cfg/backup/" + k );
						}
					}
				}
				else if ( action == 2 )
				{
					var fil = net.ReadString();
					var allow = VfilesAllow( vfiles, fil );
					if ( allow && gmfile.Exists( "stargate/cfg/backup/" + fil, "DATA" ) )
					{
						net.Start( "_sg_config" );
						net.WriteUInt( 5, 8 );
						net.WriteUInt( 1, 4 );
						net.WriteString( gmfile.Read( "stargate/cfg/backup/" + fil, "DATA" ) ?? "" );
						net.Send( ply );
					}
				}
				else if ( action == 3 )
				{
					var fil = net.ReadString();
					var allow = VfilesAllow( vfiles, fil );
					if ( allow && gmfile.Exists( "stargate/cfg/backup/" + fil, "DATA" ) )
					{
						if ( LuaPattern.Find( fil, "custom_config" ) != null )
						{
							gmfile.Write( "stargate/cfg/custom_config.txt", gmfile.Read( "stargate/cfg/backup/" + fil, "DATA" ) ?? "" );
							StarGate.LoadConfig();
						}
						else if ( LuaPattern.Find( fil, "custom_groups" ) != null )
						{
							gmfile.Write( "stargate/cfg/custom_groups.txt", gmfile.Read( "stargate/cfg/backup/" + fil, "DATA" ) ?? "" );
							StarGate.LoadGroupConfig();
						}
						else if ( LuaPattern.Find( fil, "convars" ) != null )
						{
							var oldc = new Dictionary<string, double>();
							var ini = INIParser.@new( "stargate/cfg/convars.txt", false );
							if ( ini != null )
							{
								if ( ini.nodes.TryGetValue( "cap_convars", out var cc ) && cc.Count > 0 )
								{
									foreach ( var (k, v) in cc[0] )
									{
										if ( StarGate.CAP_Convars.ContainsKey( k ) || LuaPattern.Find( k, "sbox_max" ) != null ) // for security
										{
											oldc[k] = st.convars_cache.TryGetValue( k, out var oc ) ? oc : 0; // oldc[k] = convars_cache[k] (nil there; the pair is dropped by the table)
										}
									}
								}
							}
							gmfile.Write( "stargate/cfg/convars.txt", gmfile.Read( "stargate/cfg/backup/" + fil, "DATA" ) ?? "" );
							var rf = StarGate.LoadConvars();
							var rfd = rf ?? throw new LuaError( "attempt to index local 'ref' (a nil value)" );
							foreach ( var k in oldc.Keys.ToList() )
							{
								if ( !rfd.ContainsKey( k ) )
								{
									RunConsoleCommand( k, tostring( st.convars_cache[k] ) );
									rfd[k] = tostring( st.convars_cache[k] );
								}
							}

							net.Start( "_sg_convars" );
							net.WriteUInt( 1, 4 );
							net.WriteUInt( rfd.Count, 8 );
							foreach ( var (k, v) in rfd )
							{
								net.WriteString( k );
								net.WriteUInt( tonumber( v ) ?? 0, 20 );
							}
							net.Send( ply );
						}
					}
				}
				else
				{
					net.Start( "_sg_config" );
					net.WriteUInt( 5, 8 );
					net.WriteUInt( 0, 4 );
					var files = new Dictionary<string, object?>();
					var vfiles2 = new[] { "custom_config*.txt", "custom_groups*.txt", "convars*.txt" };
					foreach ( var vf in vfiles2 )
					{
						var (f, d) = gmfile.Find( "stargate/cfg/backup/" + vf, "DATA" );
						foreach ( var v in f )
						{
							files[v] = true;
						}
					}
					net.WriteTable( files );
					net.Send( ply );
				}
			}
		} );
	}
}

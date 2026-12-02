using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>
/// lua/autorun/server/sv_caf_autostart.lua. The `CAF` global of one world (its declarations here, the functions of sh_general_caf.lua in ShGeneralCaf.cs).
/// </summary>
public sealed partial class CAF2
{
	public const string GlobalKey = "caf.CAF";
	/// <summary>The client CAF of a world (cl_caf_autostart.lua): one process holds both realms, so the two `CAF` globals have their own keys.</summary>
	public const string ClientKey = "caf.CAF.client";
	/// <summary>True for the table cl_caf_autostart.lua makes.</summary>
	public bool IsClient;
	/// <summary>The globals key of this realm's `CAF`.</summary>
	string ThisKey => IsClient ? ClientKey : GlobalKey;
	/// <summary>"CAF_Debug/server/" or "CAF_Debug/client/".</summary>
	string DebugDir => IsClient ? "CAF_Debug/client/" : "CAF_Debug/server/";

	/// <summary>CAF (the global): the table of the world being run.</summary>
	public static CAF2 CAF => Of( GmodWorld.Current.Wire );

	public static CAF2 Of( WireWorld w )
	{
		if ( w.Globals.TryGetValue( GlobalKey, out var o ) ) return (CAF2)o;
		var g = GmodWorld.For( w );
		var c = new CAF2();
		w.Globals[GlobalKey] = c;
		g.Enter();
		c.sv_caf_autostart();
		hook.Call( "InitPostEntity" ); // the map is up: CAF.Start (hook "CAF_Start"), after every file of the addons folder has been included
		return c;
	}

	const double gmod_version_required = 145;
	/// <summary>if ( VERSION < gmod_version_required ) then error(...) end: runs when the file loads (sv_caf_autostart)</summary>
	static void sv_CheckGmodVersion()
	{
		if ( VERSION < gmod_version_required )
		{
			error( "CAF: Your gmod is out of date: found version " ); // error("CAF: Your gmod is out of date: found version ", VERSION, "required ", gmod_version_required)
		}
	}

	// local net_pools = {"CAF_Addon_Construct", "CAF_Addon_Destruct", "CAF_Start_true", "CAF_Start_false", "CAF_Addon_POPUP"};
	static readonly string[] net_pools = { "CAF_Addon_Construct", "CAF_Addon_Destruct", "CAF_Start_true", "CAF_Start_false", "CAF_Addon_POPUP" };

	// Variable Declarations
	// local CAF2 = {}; CAF = CAF2; local CAF3 = {}; CAF2.CAF3 = CAF3;

	public bool StartingUp = false;

	const bool DEBUG = true; // CAF3.DEBUG
	public readonly Dictionary<string, CafAddon> Addons = new(); // CAF3.Addons
	public readonly Dictionary<int, List<string>> addonlevel = new() { [1] = new(), [2] = new(), [3] = new(), [4] = new(), [5] = new() }; // CAF3.addonlevel
	public readonly Dictionary<string, List<CafFunc>> hooks = new()
	{
		["think"] = new(), ["think2"] = new(), ["think3"] = new(), ["OnEntitySpawn"] = new(), ["OnAddonDestruct"] = new(), ["OnAddonConstruct"] = new(),
		["OnAddonExtraOptionChange"] = new(), ["TOOL_Allow_Entity_Spawn"] = new(),
	}; // CAF3.hooks

	public bool AllowSpawn( object? type, object? sub_type, object? @class, object? model )
	{
		foreach ( var v in hooks["TOOL_Allow_Entity_Spawn"].ToArray() )
		{
			// local ok, err = pcall(type, sub_type, class, model): `type` is the first parameter (a string), not the hook function `v`: calling it fails
			// in Lua ("attempt to call a string value"), so every hook only writes the debug line. Kept as it is.
			var ok = false;
			var err = "attempt to call a string value";
			if ( !ok )
			{
				WriteToDebugFile( "CAF_Hooks", "TOOL_Allow_Entity_Spawn Error: " + err + "\n" );
			}
		}
		return true;
	}

	static void ErrorOffStuff( string String )
	{
		Msg( "----------------------------------------------------------------------\n" );
		Msg( "-----------Custom Addon Management Framework Error----------\n" );
		Msg( "----------------------------------------------------------------------\n" );
		Msg( String + "\n" );
	}

	/// <summary>The file.Find + include of the end of the file: translated Lua files register themselves here by their Lua path (the host of the C# port is this registry).</summary>
	public static readonly SortedDictionary<string, Action<CAF2>> Includes = new( new IncludeOrder() )
	{
		["caf/core/server/module_loader.lua"] = ModuleLoader.Include,
		["caf/languagevars/defaults.lua"] = LanguageVarsDefaults.Include,
		["caf/addons/server/resourcedistribution.lua"] = RD.Include,
		["caf/addons/server/spacebuild.lua"] = SB.Include,
		["caf/addons/server/lifesupport.lua"] = LS.Include,
		["caf/addons/server/lsents.lua"] = LsEnts.Include,
	};

	/// <summary>The order the loops of the end of the file run: caf/core/server, caf/languagevars, caf/addons/server, each in file name order (file.Find).</summary>
	sealed class IncludeOrder : IComparer<string>
	{
		static int Rank( string p ) => p.StartsWith( "caf/core/server/" ) || p.StartsWith( "caf/core/client/" ) ? 0 : p.StartsWith( "caf/languagevars/" ) ? 1 : 2;
		public int Compare( string? a, string? b ) => Rank( a! ) != Rank( b! ) ? Rank( a! ).CompareTo( Rank( b! ) ) : string.CompareOrdinal( a, b );
	}

	void sv_caf_autostart()
	{
		sv_CheckGmodVersion();
		foreach ( var v in net_pools )
		{
			print( "Pooling ", v, " for net library" );
			util.AddNetworkString( v );
		}

		// AddCSLuaFile("autorun/client/cl_caf_autostart.lua")
		// include("caf/core/shared/sh_general_caf.lua")
		InitCustomStatusSaving();
		ShGeneralCaf_Load();

		if ( !sql.TableExists( "CAF_AddonStatus" ) )
		{

			sql.Query( "CREATE TABLE IF NOT EXISTS CAF_AddonStatus ( id VARCHAR(50) PRIMARY KEY , status TINYINT(1));" );

		}

		hook.Add( "PlayerSpawnedNPC", "CAF NPC Spawn", args => { NPCSpawn( (Entity?)args[0], (Entity?)args[1] ); return null; } );
		hook.Add( "PlayerInitialSpawn", "CAF PLAYER Spawn", args => { PlayerSpawn( (Entity?)args[0] ); return null; } );
		hook.Add( "PlayerSpawnedProp", "CAF PROP Spawn", args => { SpawnedEnt( (Entity?)args[0], args.Length > 1 ? args[1] as string : null, (Entity?)args[2] ); return null; } );
		hook.Add( "PlayerSpawnedSENT", "CAF SENT Spawn", args => { SpawnedSent( (Entity?)args[0], (Entity?)args[1] ); return null; } );
		hook.Add( "PlayerSpawnedVehicle", "CAF VEHICLE Spawn", args => { SpawnedVehicle( (Entity?)args[0], (Entity?)args[1] ); return null; } );
		hook.Add( "InitPostEntity", "CAF_Start", args => { Start(); return null; } );
		hook.Add( "PlayerInitialSpawn", "CAF_In_Spawn", args => { PlayerSpawn_( (Entity?)args[0] ); return null; } );
		concommand.Add( "CAF_Addon_Construct", AddonConstruct );
		concommand.Add( "CAF_Addon_Destruct", AddonDestruct );

		var gw = GmodWorld.Current;
		var oldcreate = gw.EntsCreate ?? gw.Create; // local oldcreate = ents.Create
		gw.EntsCreate = @class => // ents.Create = function(class)
		{
			var ent = oldcreate( @class );
			EntsCreated( ent );
			return ent;
		};

		// The core files, addons, language files: file.Find + include (translated files registered in Includes, in file name order)
		foreach ( var (path, include) in Includes.ToArray() )
		{
			Msg( "Loading: " + path + "..." );
			try { include( this ); Msg( "Loaded: Successfully\n" ); }
			catch ( Exception PCallError ) { ErrorOffStuff( PCallError.Message ); }
		}
	}

	//function Declarations

	//Local functions

	static void UpdateAddonStatus( string? addon, int? status )
	{
		if ( addon == null || status == null ) return; // false, "Missing parameter(s)"
		var id = sql.SQLStr( addon );
		var stat = sql.SQLStr( (double)status.Value );
		sql.Query( "UPDATE CAF_AddonStatus SET status=" + stat + " WHERE id=" + id + ";" );
	}

	static void SaveAddonStatus( string? addon, int? status )
	{
		if ( addon == null || status == null ) return; // false, "Missing parameter(s)"
		var id = sql.SQLStr( addon );
		var stat = sql.SQLStr( (double)status.Value );
		var data = sql.Query( "INSERT INTO CAF_AddonStatus(id, status) VALUES(" + id + ", " + stat + ");" );
		if ( data != null )
		{
			// Msg("Error making a profile for "..ply:Nick().."\n"..data.."\n") (`ply` is an undefined global in the Lua: nil index error)
			throw new InvalidOperationException( "attempt to index global 'ply' (a nil value)" );
		}
	}

	static bool? LoadAddonStatus( string? addon, bool? defaultstatus )
	{
		if ( addon == null ) return null; // false, "No Addon Given"
		var id = sql.SQLStr( addon );
		var data = sql.Query( "SELECT * FROM CAF_AddonStatus WHERE id = " + id + ";" );
		int defaultstatusN;
		if ( defaultstatus == null )
		{
			defaultstatusN = 1;
		}
		else
		{
			if ( defaultstatus == true )
			{
				defaultstatusN = 1;
			}
			else
			{
				defaultstatusN = 0;
			}
		}
		if ( data == null )
		{
			SaveAddonStatus( addon, defaultstatusN );
		}
		else
		{
			return util.tobool( data[0]["status"] );
		}
		return util.tobool( (double)defaultstatusN );
	}

	/// <summary>The tail of the ents.Create override above: `timer.Simple(0.1, function() OnEntitySpawn(ent, "SENT") end)`. The engine host calls it for an entity it attached to an engine entity instead of creating it.</summary>
	public void EntsCreated( Entity ent ) => timer.Simple( 0.1, () => OnEntitySpawn( ent, "SENT", null ) );

	void OnEntitySpawn( Entity? ent, string enttype, Entity? ply )
	{
		if ( IsValid( ent ) != true )
		{
			return;
		}
		var caf = ent!["caf"] as Dictionary<string, object?> ?? new(); // ent.caf = ent.caf or {}
		ent["caf"] = caf;
		var custom = caf.TryGetValue( "custom", out var cu ) && cu is Dictionary<string, object?> cd ? cd : new(); // ent.caf.custom = ent.caf.custom or {}
		caf["custom"] = custom;
		if ( !custom.ContainsKey( "canreceivedamage" ) || custom["canreceivedamage"] == null )
		{
			custom["canreceivedamage"] = true;
		}
		if ( !custom.ContainsKey( "canreceiveheatdamage" ) || custom["canreceiveheatdamage"] == null )
		{
			custom["canreceiveheatdamage"] = true;
		}
		foreach ( var v in hooks["OnEntitySpawn"].ToArray() )
		{
			try { v( ent, enttype, ply ); }
			catch ( Exception err )
			{
				WriteToDebugFile( "CAF_Hooks", "OnEntitySpawn Error: " + err.Message + "\n" );
			}
		}
	}

	void OnAddonDestruct( string? name )
	{
		if ( name == null ) return;
		net.Start( "CAF_Addon_Destruct" );
		net.WriteString( name );
		net.Broadcast();
		if ( !StartingUp )
		{
			foreach ( var v in hooks["OnAddonDestruct"].ToArray() )
			{
				try { v( name ); }
				catch ( Exception err )
				{
					WriteToDebugFile( "CAF_Hooks", "OnAddonDestruct Error: " + err.Message + "\n" );
				}
			}
		}
	}

	void OnAddonConstruct( string? name )
	{
		if ( name == null ) return;
		net.Start( "CAF_Addon_Construct" );
		net.WriteString( name );
		net.Broadcast();
		if ( !StartingUp )
		{
			foreach ( var v in hooks["OnAddonConstruct"].ToArray() )
			{
				try { v( name ); }
				catch ( Exception err )
				{
					WriteToDebugFile( "CAF_Hooks", "OnAddonConstruct Error: " + err.Message + "\n" );
				}
			}
		}
	}

	void OnAddonExtraOptionChange( string? AddonName, string? OptionName, object? NewStatus )
	{
		if ( AddonName == null || OptionName == null ) return; // nil, "Missing Argument"
		foreach ( var v in hooks["OnAddonExtraOptionChange"].ToArray() )
		{
			try { v( AddonName, OptionName, NewStatus ); }
			catch ( Exception err )
			{
				WriteToDebugFile( "CAF_Hooks", "OnAddonExtraOptionChange Error: " + err.Message + "\n" );
			}
		}
	}

	//Gmod Spawn Hooks

	void SpawnedSent( Entity? ply, Entity? ent )
	{
		//Msg("Sent Spawned\n")
		OnEntitySpawn( ent, "SENT", ply );
	}

	void SpawnedVehicle( Entity? ply, Entity? ent )
	{
		//Msg("Vehicle Spawned\n")
		OnEntitySpawn( ent, "VEHICLE", ply );
	}

	void SpawnedEnt( Entity? ply, string? model, Entity? ent )
	{
		//Msg("Prop Spawned\n")
		OnEntitySpawn( ent, "PROP", ply );
	}

	void PlayerSpawn( Entity? ply )
	{
		//Msg("Prop Spawned\n")
		OnEntitySpawn( ply, "PLAYER", ply );
	}

	void NPCSpawn( Entity? ply, Entity? ent )
	{
		//Msg("Prop Spawned\n")
		OnEntitySpawn( ent, "NPC", ply );
	}

	//Global function

	/*
		WriteToDebugFile
		This function will write the selected message to
			1) the console
			2) the specified file into the CAF_DEBUG/Server/ folder
				If the file doesn't exist it will be created
	*/
	public void WriteToDebugFile( string? filename, string? message )
	{
		if ( filename == null || message == null ) return; // nil, "Missing Argument"
		if ( DEBUG )
		{
			ErrorNoHalt( "Filename: " + filename + ", Message: " + message + "\n" );
		}
		var contents = gmfile.Read( DebugDir + filename + ".txt" );
		contents = contents ?? "";
		contents = contents + message;
		gmfile.Write( DebugDir + filename + ".txt", contents );
	}

	/*
		ClearDebugFile
			This function will clear the given file in the debug folder
			It will return the content that was in the file before it got cleared
	*/
	public string? ClearDebugFile( string? filename )
	{
		if ( filename == null ) return null; // nil, "Missing Argument"
		var contents = gmfile.Read( DebugDir + filename + ".txt" );
		contents = contents ?? "";
		gmfile.Write( DebugDir + filename + ".txt", "" );
		return null; // return content (an undefined global in the Lua: nil)
	}

	/*
		GetSavedAddonStatus
			This function will return the the status that was stored in the SQL file last time to make it easier so admins won't need to disable Addons again every time.
	*/
	public bool? GetSavedAddonStatus( string? addon, bool? defaultstatus )
	{
		return LoadAddonStatus( addon, defaultstatus );
	}

	/*
		Start
			This function loads all the Custom Addons on Startup
	*/
	public void Start()
	{
		Msg( "Starting CAF Addons\n" );
		StartingUp = true;
		net.Start( "CAF_Start_true" );
		net.Broadcast();
		AddServerTag( "CAF" );
		foreach ( var (level, tab) in addonlevel.OrderBy( kv => kv.Key ).ToArray() )
		{
			print( "Loading Level " + level + " Addons\n" );
			foreach ( var v in tab.ToArray() )
			{
				if ( Addons.TryGetValue( v, out var addon ) )
				{
					print( "-->", "Loading addon " + v + "\n" );
					if ( addon.HasAddResourcesToSend )
					{
						try { addon.AddResourcesToSend(); }
						catch ( Exception err )
						{
							WriteToDebugFile( "CAF_ResourceSend", "AddResourcesToSend Error: " + err.Message + "\n" );
						}
					}
					if ( !addon.GetStatus() )
					{
						var ok = true;
						var required = addon.GetRequiredAddons();
						if ( required != null )
						{
							foreach ( var w in required )
							{
								if ( !Addons.ContainsKey( w ) )
								{
									ok = false;
								}
							}
						}
						if ( ok )
						{
							var state = GetSavedAddonStatus( v, addon.DEFAULTSTATUS );
							if ( addon.HasAutoStart )
							{
								try
								{
									addon.__AutoStart( state == true );
									OnAddonConstruct( v );
									print( "-->", "Auto Started Addon: " + v + "\n" );
								}
								catch ( Exception err )
								{
									WriteToDebugFile( "CAF_AutoStart", "Couldn't call AutoStart for " + v + ": " + err.Message + "\n" );
								}
							}
							else if ( state == true )
							{
								try
								{
									addon.__Construct();
									OnAddonConstruct( v );
									print( "-->", "Loaded addon: " + v + "\n" );
								}
								catch ( Exception err )
								{
									WriteToDebugFile( "CAF_Construct", "Couldn't call constructor for " + v + ": " + err.Message + "\n" );
								}
							}
						}
					}
				}
			}
		}
		StartingUp = false;
		net.Start( "CAF_Start_false" );
		net.Broadcast();
	}

	/// <summary>This function will call the destruct function of an addon  and return if it's was succesfull or not (+ the errormessage)</summary>
	public (bool Ok, string? Msg) Destruct( string? addon )
	{
		if ( addon == null ) return (false, "No Addon Name Given");
		if ( !Addons.ContainsKey( addon ) ) return (false, "No Addon Registered With This Name");
		var (ok, mes) = Addons[addon].__Destruct();
		if ( ok )
		{
			OnAddonDestruct( addon );
			UpdateAddonStatus( addon, 0 );
		}
		return (ok, mes);
	}

	/// <summary>This function will call the construct function of an addon  and return if it's was succesfull or not (+ the errormessage)</summary>
	public (bool Ok, string? Msg) Construct( string? addon )
	{
		if ( addon == null ) return (false, null);
		if ( !Addons.ContainsKey( addon ) ) return (false, null);
		var (ok, mes) = Addons[addon].__Construct();
		if ( ok )
		{
			OnAddonConstruct( addon );
			UpdateAddonStatus( addon, 1 );
		}
		return (ok, mes);
	}

	/// <summary>This function will receive the construct info from the clientside VGUI menu</summary>
	void AddonConstruct( Entity ply, string com, string[] args )
	{
		if ( !ply.IsAdmin() ) { ply.ChatPrint( "You are not allowed to Construct a Custom Addon" ); return; }
		if ( args == null ) { ply.ChatPrint( "You forgot to provide arguments" ); return; }
		if ( args.Length < 1 ) { ply.ChatPrint( "You forgot to enter the Addon Name" ); return; }
		if ( args.Length > 1 ) //Construct the Addon name if it had spaces in it
		{
			for ( int k = 1; k < args.Length; k++ )
			{
				args[0] = args[0] + " " + args[k];
			}
		}
		var (ok, mes) = Construct( args[0] );
		if ( ok )
		{
			ply.ChatPrint( "Addon Succesfully Enabled" );
		}
		else
		{
			ply.ChatPrint( "Couldn't Enable the Addon for the following reason: " + (mes ?? "nil") );
		}
	}

	/// <summary>This function will receive the destruct info from the clientside VGUI menu</summary>
	void AddonDestruct( Entity ply, string com, string[] args )
	{
		if ( !ply.IsAdmin() ) { ply.ChatPrint( "You are not allowed to Destruct a Custom Addon" ); return; }
		if ( args == null ) { ply.ChatPrint( "You forgot to provide arguments" ); return; }
		if ( args.Length < 1 ) { ply.ChatPrint( "You forgot to enter the Addon Name" ); return; }
		if ( args.Length > 1 ) //Construct the Addon name if it had spaces in it
		{
			for ( int k = 1; k < args.Length; k++ )
			{
				args[0] = args[0] + " " + args[k];
			}
		}
		var (ok, mes) = Destruct( args[0] );
		if ( ok )
		{
			ply.ChatPrint( "Addon Succesfully Disabled" );
		}
		else
		{
			ply.ChatPrint( "Couldn't Disable the Addon for the following reason: " + (mes ?? "nil") );
		}
	}

	readonly bool kickgarry = false;
	/// <summary>This function will update the Client with all active addons (CAF2.PlayerSpawn)</summary>
	public void PlayerSpawn_( Entity? ply )
	{
		if ( ply == null ) return;
		if ( kickgarry )
		{
			// pcall(function() if ply:SteamID() == "STEAM_0:1:7099" then ply:Kick("We don't want you here!") end end) (kickgarry is false)
		}

		ply.ChatPrint( "This server is using the Custom Addon Framework\n" );
		ply.ChatPrint( "Report any bugs during the beta at https://github.com/spacebuild/spacebuild/issues\n" );

		ply.ChatPrint( "\n\nIf you have any suggestions for future versions of CAF, SB, LS, RD, ... please report them at https://github.com/spacebuild/spacebuild/issues\n\n" );
		ply.ChatPrint( "\n\nNOTE: If you encounter any issues with RD3.1 (alpha) report them at https://github.com/spacebuild/spacebuild/issues\n\n" );

		timer.Simple( 1, () =>
		{
			if ( !IsValid( ply ) ) return;

			foreach ( var (k, v) in Addons.ToArray() )
			{
				if ( v.GetStatus() )
				{
					net.Start( "CAF_Addon_Construct" );
					net.WriteString( k );
					net.Send( ply );
				}
			}
		} );
	}

	//msg, location, color, displaytime
	public void POPUP( Entity? ply, string? msg, string? location = null, WireColor? color = null, double? displaytime = null )
	{
		if ( msg != null )
		{
			location = location ?? "top";
			var c = color ?? colors.white;
			displaytime = displaytime ?? 1;
			net.Start( "CAF_Addon_POPUP" );
			net.WriteString( msg );
			net.WriteString( location );
			net.WriteUInt( c.R, 8 );
			net.WriteUInt( c.G, 8 );
			net.WriteUInt( c.B, 8 );
			net.WriteUInt( c.A, 8 );
			net.WriteUInt( displaytime.Value, 16 );
			net.Send( ply );
		}
	}

	string? servertags = null;
	public void AddServerTag( string tag )
	{
		if ( servertags == null || !StartingUp )
		{
			servertags = GetConVarString( "sv_tags" );
		}
		if ( servertags == null )
		{
			RunConsoleCommand( "sv_tags", tag );
		}
		else if ( !servertags.Contains( tag ) )
		{
			servertags = servertags + "," + tag;
			RunConsoleCommand( "sv_tags", servertags );
		}
	}

	public void RemoveServerTag( string tag )
	{
		if ( servertags == null || !StartingUp )
		{
			servertags = GetConVarString( "sv_tags" );
		}
		if ( servertags != null )
		{
			servertags = servertags.Replace( "," + tag, "" );
			RunConsoleCommand( "sv_tags", servertags );
		}
	}
}

using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/autorun/sbep_global.lua: the global table SBEP (Version and the functions the other files of the addon put into it)
/// and the debug convars and DebugMessage.
/// </summary>
public static class SBEP
{
	//
	// Created by IntelliJ IDEA.
	// User: Sam Elmer (Selekton99)
	// Date: 27/11/12
	// Time: 11:08 AM
	// Last Updated :
	//

	// SBEP = SBEP or {}

	//Version:
	public static string Version = "\"1.1.0\"";

	/// <summary>SBEP.ReplaceTable (sbep_dupe_fix.lua).</summary>
	public static Dictionary<string, object?>? ReplaceTable;
	/// <summary>SBEP.LoadReplaceTable, SBEP.FixDupe, SBEP.RecursiveFix, SBEP.FixAllDupes (sbep_dupe_fix.lua): functions of the table.</summary>
	public static Action? LoadReplaceTable;
	public static Action<Entity?, string?, string[]>? FixDupe;
	public static Action<Entity?, string?, string[]>? RecursiveFix;
	public static Action? FixAllDupes;

	/// <summary>The file level of sbep_global.lua.</summary>
	public static void Load()
	{
		if ( SERVER )
		{

			CreateConVar( "sv_sbep_debug", "0", FCVAR_SERVER_CAN_EXECUTE ); // "Enable Debug Messages for the Server"

		}
		else if ( CLIENT )
		{
			CreateClientConVar( "cl_sbep_debug", 0, true, false );

		}
	}

	/// <summary>The global function DebugMessage(Message).</summary>
	public static void DebugMessage( object? Message )
	{
		if ( CLIENT )
		{
			if ( (GetConVar( "cl_sbep_debug" ).GetInt() == 1) )
			{
				print( "SBEP Debug (CL): " + ToStr( Message ) + "\n" );
			}
		}
		else if ( SERVER )
		{
			if ( (GetConVar( "sv_sbep_debug" ).GetInt() == 1) )
			{
				print( "SBEP Debug (SV): " + ToStr( Message ) + "\n" );

				//TODO: Send Umsg containing errors to SuperAdmins, Admins and Sam (SteamID)

			}
		}

	}

	/// <summary>tostring(v)</summary>
	static string ToStr( object? v ) => v switch { null => "nil", bool b => b ? "true" : "false", double d => Lua.Num( d ), _ => v.ToString()! };
}

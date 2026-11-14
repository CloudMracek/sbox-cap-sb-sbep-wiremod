using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/autorun/client/sbep_dupe_fix.lua: the console commands that replace the renamed models of the SmallBridge parts in dupe files.
/// GAP: file.Read / file.Exists / file.Find / file.Write are the data folder of the engine layer (gmfile), in memory until it sets the providers.
/// </summary>
public static class SbepDupeFix
{
	// SBEP = SBEP or {}

	//fill table from file
	//not run on execution as you don't always need to fix dupes
	//is a console command in case you made changes and want to try it real-time
	public static void SBEP_LoadReplaceTable()
	{
		print( "Loading Filename Changes" );
		var repTab = new Dictionary<string, object?>();
		var tableString = gmfile.Read( "data/sbep/smallbridge_filename_changes.lua", "LUA" );
		if ( tableString == null )
		{
			print( "Couldn't load file lua/data/sbep/smallbridge_filename_changes.lua" );
			return;
		}

		//try exploding by windows style line endings
		var tableRows = gmstring.Explode( "\r\n", tableString );

		//if it failed, try exploding by linux style line endings in case someone checked out the file on linux
		if ( table.Count( tableRows ) == 0 )
		{
			tableRows = gmstring.Explode( "\n", tableString );
		}

		foreach ( var row in tableRows )
		{
			//returns the pair of strings matched by this pattern
			//currently only finds models, if we change entity names as well this will need changing
			var m = gmstring.match( (string)row!, "^[ \t]*(models/[0-9A-Za-z/, _-]*.mdl)[ \t]*|[ \t]*(models/[0-9A-Za-z/, _-]*.mdl)[ \t]*$" );
			var old = m != null && m.Length > 0 ? (string)m[0] : null; // old,new = (globals of the Lua)
			var @new = m != null && m.Length > 1 ? (string)m[1] : null;
			if ( (old != null && @new != null) )
			{
				repTab[gmstring.Trim( gmstring.lower( old ) )] = gmstring.Trim( gmstring.lower( @new ) );
			}
		}
		SBEP_ReplaceTable = repTab;
		SBEP.ReplaceTable = repTab;
	}

	/// <summary>The global SBEP_ReplaceTable.</summary>
	public static Dictionary<string, object?>? SBEP_ReplaceTable;

	//replaces all instances of models in the replace table with
	public static void SBEP_FixDupe( Entity? _, string? __, string[] arg )
	{
		//if the replace table hasn't been made yet, remake it
		SBEP.LoadReplaceTable!();
		if ( SBEP.ReplaceTable == null )
		{
			print( "SBEP_FixDupe failed" );
			return;
		}
		//print("FixDupe called")
		var filePath = string.Join( " ", arg );
		//print("File Path = ",filePath)

		if ( !gmfile.Exists( filePath, "DATA" ) )
		{
			print( "[ERROR] dupe file \"" + filePath + "\" does not exists or contains invalid characters in filename, fix them first, then re-run.\r\n" );
			return;
		}

		var fileString = gmfile.Read( filePath );
		if ( fileString != null )
		{
			var ReplaceTable = new Dictionary<string, string>();
			foreach ( var cap in gmstring.gmatch( fileString, "(models/[0-9A-Za-z/, _-]*.mdl)" ) )
			{
				var w = (string)cap[0];
				var replacement = SBEP.ReplaceTable.GetValueOrDefault( gmstring.lower( w ) ) as string;
				if ( replacement != null )
				{
					//replace file renames
					ReplaceTable[w] = replacement;
				}
				else if ( w != gmstring.lower( w ) && !gmfile.Exists( w, "GAME" ) && gmfile.Exists( gmstring.lower( w ), "GAME" ) )
				{
					//replace every mdl if a lowercased file exists -> case sensitive file systems
					ReplaceTable[w] = gmstring.lower( w );
				}
				else if ( !gmfile.Exists( w, "GAME" ) )
				{
					print( "Model missing on disk: " + w );
				}
			}
			foreach ( var kv in ReplaceTable )
			{
				var old = kv.Key;
				var @new = kv.Value;
				print( "Replacing " + old + " with " + @new );
				fileString = gmstring.Replace( fileString, old, @new );
				if ( !gmfile.Exists( @new, "GAME" ) )
				{
					print( "Model missing on disk: " + @new );
				}
			}

			if ( table.Count( ReplaceTable ) > 0 )
			{
				//don't work on the original in case we messes things up
				gmfile.Write( filePath + ".new.txt", fileString );
				print( filePath + ".new.txt fixed, done." );
			}
			else
			{
				print( "Nothing to replace, done." );
			}
		}
		else
		{
			print( filePath + " is broken, can't do anything" );
		}
	}

	public static void SBEP_RecursiveFix( Entity? _, string? __, string[] args )
	{
		var dir = string.Join( " ", args );
		//print("\nRecursive Fix Called, we are in: "..dir)
		var (files, _d) = gmfile.Find( dir + "/*.txt", "DATA" );
		if ( files != null )
		{
			//print("Files Found: ")
			//PrintTable(files)
			foreach ( var filePath in files )
			{
				SBEP.FixDupe!( null, null, new[] { dir + "/" + filePath } );
			}
		}
		var (files2, directories) = gmfile.Find( dir + "/*", "DATA" );
		if ( directories != null )
		{
			//print("Directories Found: ")
			//PrintTable(directories)
			foreach ( var dirPath in directories )
			{
				SBEP_RecursiveFix( null, null, new[] { dir + "/" + dirPath } );
			}
		}
	}

	public static void SBEP_FixAllDupes()
	{
		//print("Fix Dupes Called")
		SBEP.RecursiveFix!( null, null, new[] { "adv_duplicator" } );
		print( "Done!" );
	}

	/// <summary>The file level of the Lua file: the SBEP.* assignments and the console commands.</summary>
	public static void Load()
	{
		SBEP.LoadReplaceTable = SBEP_LoadReplaceTable;
		concommand.Add( "SBEP_LoadReplaceTable", ( ply, cmd, args ) => SBEP.LoadReplaceTable!() );
		SBEP.FixDupe = SBEP_FixDupe;
		concommand.Add( "SBEP_FixDupe", ( ply, cmd, args ) => SBEP.FixDupe!( ply, cmd, args ) );
		SBEP.RecursiveFix = SBEP_RecursiveFix;
		concommand.Add( "SBEP_FixDupeFolder", ( ply, cmd, args ) => SBEP.RecursiveFix!( ply, cmd, args ) );
		SBEP.FixAllDupes = SBEP_FixAllDupes;
		concommand.Add( "SBEP_FixAllDupes", ( ply, cmd, args ) => SBEP.FixAllDupes!() );
	}
}

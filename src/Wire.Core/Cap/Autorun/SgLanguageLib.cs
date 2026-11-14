using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Data;
using Wire.Gates;

namespace Wire.Gmod;

/*
	INI-Parser to parse .ini files and read out the data
	Copyright (C) 2007  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/autorun/sg_language_lib.lua).

	###################################
	StarGate with Group System
	Created by AlexALX (c) 2011
	###################################
	Small language lib, which lacking in gmod lua functions
	Some lua function not compatiable with language messages (with #),
	and also original language messages can't use in messages other text.
	So i make this small lib.
	###################################
*/

/// <summary>LANGParser of lua/autorun/sg_language_lib.lua: loads a language file (object) and parses it to nodes.</summary>
public sealed class LANGParser
{
	public string file = "";
	public bool notrim;
	public string content = "";
	/// <summary>obj.nodes: node name -> [index] -> key -> value ("messages" is the only node).</summary>
	public Dictionary<string, Dictionary<int, Dictionary<string, string>>> nodes = new();

	/// <summary>obj.messages: the __index of the object reads the nodes directly.</summary>
	public Dictionary<int, Dictionary<string, string>>? messages => nodes.TryGetValue( "messages", out var n ) ? n : null;

	// ############## Loads an ini file (object) @ aVoN
	public static LANGParser? @new( string file_, bool no_autotrim = false )
	{
		var obj = new LANGParser();
		if ( gmfile.Exists( file_, "GAME" ) )
		{
			obj.file = file_;
			obj.notrim = no_autotrim;
			obj.content = gmfile.Read( file_, "GAME" ) ?? ""; // Saves raw content of the file
			obj.nodes = new(); // Stores all nodes of the ini
		}
		else
		{
			Gmod.Msg( "LANGParser:new - File " + file_ + " does not exist!\n" );
			return null;
		}
		obj.parse();
		return obj;
	}

	// ############## Strips comments from a line(string) @ aVoN
	public string StripComment( string line )
	{
		var found_comment = LuaPattern.Find( line, "[/][/]" );
		if ( found_comment is { } fc )
		{
			// line:sub(found_comment-3,found_comment-1)
			var link = Sub( line, fc.Start - 3, fc.Start - 1 );
			if ( link != "tp:" && link != "ps:" )
			{
				line = gmstring.Trim( Sub( line, 1, fc.Start - 1 ) ); // Removes any non neccessayry stuff
			}
		}
		return line;
	}

	/// <summary>string.sub(s, i, j) with the Lua clamping of negative and out of range indices.</summary>
	static string Sub( string s, int i, int j )
	{
		var l = s.Length;
		if ( i < 0 ) i = Math.Max( l + i + 1, 1 ); else if ( i == 0 ) i = 1;
		if ( j < 0 ) j = l + j + 1; else if ( j > l ) j = l;
		return i > j ? "" : s.Substring( i - 1, j - i + 1 );
	}

	// ############## Strips quotes from a string (when an idiot added them...) (string) @ aVoN
	public string StripQuotes( string s )
	{
		// Replaces accidently added quotes from alphanumerical strings
		return LuaPattern.Gsub( s, "^[\"'](.+)[\"']$", "%1" ).Result; //" <-- needed, to make my NotePad++ to show the functions below
	}

	// ############## Parses the inifile to a table (void) @ aVoN
	public void parse()
	{
		var exploded = gmstring.Explode( "\n", content );
		var nodes = new Dictionary<string, Dictionary<int, Dictionary<string, string>>>();
		var cur_node = "messages";
		var cur_node_index = 1;
		var last_key = "";
		var multiline = false;
		var k = 0;
		foreach ( var v in exploded )
		{
			k++;
			var line = gmstring.Trim( LuaPattern.Gsub( StripComment( (string)v! ), "\\n", "\n" ).Result );
			// why this happens if save with notepad in utf8?
			// (the text is decoded here: the byte 239 of the BOM is the character U+FEFF)
			if ( line.Length > 0 && ( line[0] == 239 || line[0] == 0xFEFF ) )
			{
				line = line.Substring( line[0] == 239 ? 3 : 1 );
			}
			//line = line:gsub("([0-9]+%%)","%1%%")); -- support for numbers with percent in translation
			//line = line:gsub("%s([%%])%s"," %1%% ");
			if ( line != "" && !multiline ) // Only add lines with contents (no commented lines)
			{
				if ( !nodes.ContainsKey( cur_node ) ) nodes[cur_node] = new();
				var data = gmstring.Explode( "=", line ).Select( x => (string)x! ).ToList();
				// This is needed, because garry missed to add a limit to string.Explode
				var table_count = data.Count;
				if ( table_count > 2 )
				{
					for ( var kk = 3; kk <= table_count; kk++ )
					{
						data[1] = data[1] + "=" + data[kk - 1];
					}
					data.RemoveRange( 2, table_count - 2 );
					table_count = 2;
				}
				if ( table_count == 2 )
				{
					string key, value;
					if ( notrim )
					{
						key = StripQuotes( data[0] );
						value = StripQuotes( data[1] );
					}
					else
					{
						key = gmstring.Trim( StripQuotes( data[0] ) );
						value = gmstring.Trim( StripQuotes( data[1] ) );
					}
					if ( !nodes[cur_node].ContainsKey( cur_node_index ) ) nodes[cur_node][cur_node_index] = new();
					if ( Sub( value, 1, 2 ) == "[[" )
					{
						last_key = key;
						multiline = true;
						value = Sub( value, 3, -1 );
					}
					nodes[cur_node][cur_node_index][key] = value;
				}
				else
				{
					Gmod.Msg( "LANGParser:parse - Parse error in file " + file + " at line " + k + " near \"" + line + "\": No datablock specified!\n" );
					//self = nil;
					//return;
				}
			}
			else if ( multiline )
			{
				var key = last_key;
				string value;
				if ( notrim )
				{
					value = StripQuotes( line );
				}
				else
				{
					value = gmstring.Trim( StripQuotes( line ) );
				}
				if ( Sub( value, -2, -1 ) == "]]" )
				{
					last_key = "";
					multiline = false;
					value = Sub( value, 0, -3 );
				}
				nodes[cur_node][cur_node_index][key] = nodes[cur_node][cur_node_index][key] + "\n" + value;
			}
		}
		this.nodes = nodes;
		//Msg("LANGParser:parse - File "..self.file.. " successfully parsed\n");
	}

	// ############## Either you index the object directly, when you know, which value to index, or you simply get the full INI content (table) @ aVoN
	public Dictionary<string, Dictionary<int, Dictionary<string, string>>> get()
	{
		return nodes;
	}
}

/// <summary>SGLanguage of lua/autorun/sg_language_lib.lua (the library the whole addon reads its texts through).</summary>
public static class SGLanguage
{
	// it will always return english messages server-side (for lua shared files)

	static Dictionary<string, string> SGLanguage_Messages = new();

	static Dictionary<string, Dictionary<string, string>> lang_names = new() { ["Name"] = new(), ["Lang"] = new() };

	/// <summary>`CLIENT` of the realm this library runs in. GAP: the S&amp;box process is the client and the host at once, so the client language is loaded (a dedicated server sets this false).</summary>
	public static bool CLIENT = true;

	static void LangNames()
	{
		var (fi, fo) = gmfile.Find( "lua/data/language/*", "GAME" );
		foreach ( var lang in fo )
		{
			if ( !gmfile.Exists( "lua/data/language/" + lang + "/stargate.lua", "GAME" ) ) continue;
			var ini = LANGParser.@new( "lua/data/language/" + lang + "/stargate.lua" );
			if ( ini != null && ini.messages != null )
			{
				foreach ( var v in ini.messages.Values )
				{
					if ( v.TryGetValue( "global_lang_name", out var gln ) ) { lang_names["Name"][lang] = gln; lang_names["Lang"][gln] = lang; break; }
				}
			}
		}
	}

	static void LangInit()
	{
		var langfiles = gmfile.Find( "lua/data/language/en/*.lua", "GAME" ).Files;
		foreach ( var f in langfiles )
		{
			ParseFile( "en", f );
		}
		if ( CLIENT )
		{
			langfiles = gmfile.Find( "lua/data/language/" + GetClientLanguage() + "/*.lua", "GAME" ).Files;
			foreach ( var f in langfiles )
			{
				ParseFile( GetClientLanguage(), f );
			}
		}
		LangNames();
	}

	/// <summary>The file level of the Lua (LangInit() at the end) runs once, when the library is first used; the files are the addon's data.</summary>
	static SGLanguage()
	{
		LanguageFiles.Load();
		// if (CLIENT) then CreateClientConVar( "sg_language", GetConVarString("gmod_language") or "en", true, false ) end
		// ... if lang:len()>5 then lg = gmod_language ("uk" -> "ru"); RunConsoleCommand("sg_language",lg) end
		if ( CLIENT && GmodWorld.CurrentOrNull != null )
		{
			var lang = Gmod.GetConVarString( "sg_language" );
			if ( lang == "" ) lang = Gmod.GetConVarString( "gmod_language" ) is { Length: > 0 } gl ? gl : "en";
			if ( lang.Length > 5 )
			{
				var lg = Gmod.GetConVarString( "gmod_language" ) is { Length: > 0 } g2 ? g2 : "en";
				if ( lg == "uk" ) lg = "ru";
				Gmod.RunConsoleCommand( "sg_language", lg );
			}
		}
		LangInit();
	}

	public static string GetClientLanguage()
	{
		if ( !CLIENT ) return "en";
		var lang = GmodWorld.CurrentOrNull != null ? Gmod.GetConVarString( "sg_language" ) : "";
		if ( lang == "" ) lang = "en";
		if ( lang == "uk" ) lang = "ru";
		return lang;
	}

	public static void SetClientLanguage( string lang )
	{
		if ( !CLIENT ) return;
		Gmod.RunConsoleCommand( "sg_language", lang );
		timer.Remove( "SGLanguage.Reload" );
		timer.Create( "SGLanguage.Reload", 0.5, 1, () => { Gmod.RunConsoleCommand( "sg_language_reload" ); } );
	}

	public static string GetMessage( string message, params object?[] args )
	{
		return G.Fmt( SGLanguage_Messages.TryGetValue( message, out var m ) ? m : message, args );
	}

	public static bool ValidMessage( string message )
	{
		if ( SGLanguage_Messages.TryGetValue( message, out var m ) && m != "" )
		{
			return true;
		}
		return false;
	}

	public static void RegisterMessage( string message, string? text, bool @override = false )
	{
		if ( text != null && ( !ValidMessage( message ) || @override ) )
		{
			SGLanguage_Messages[message] = text;
		}
	}

	public static string GetLanguageName( string lang )
	{
		return lang_names["Name"].TryGetValue( lang, out var n ) ? n : "Error";
	}

	public static string GetLanguageFromName( string lang )
	{
		return lang_names["Lang"].TryGetValue( lang, out var n ) ? n : "err";
	}

	public static int CountMessagesInLanguage( string? lang = null ) => CountMessagesInLanguage( lang, false ).Count;

	public static (int Count, Dictionary<string, string> Msgs) CountMessagesInLanguage( string? lang, bool return_msgs )
	{
		lang ??= GetClientLanguage();
		var langfiles = gmfile.Find( "lua/data/language/" + lang + "/*.lua", "GAME" ).Files;
		var msgs = new Dictionary<string, string>();
		foreach ( var f in langfiles )
		{
			var ini = LANGParser.@new( "lua/data/language/" + lang + "/" + f );
			if ( ini != null && ini.messages != null && ini.messages.TryGetValue( 1, out var m1 ) )
			{
				foreach ( var kv in m1 )
				{
					//count = count + table.Count(v);
					msgs[kv.Key] = kv.Value;
				}
			}
		}
		var count = msgs.Count;
		return (count, msgs);
	}

	// if (CLIENT) then
	public static void ReloadSGLanguages( bool no_msg = false )
	{
		SGLanguage_Messages = new();
		lang_names = new() { ["Name"] = new(), ["Lang"] = new() };
		LangInit();
		if ( !no_msg ) Gmod.MsgN( "Languages successfully reloded." );
	}
	// concommand.Add("sg_language_reload", function() SGLanguage.ReloadSGLanguages() end);  (the console command is the engine layer's: it calls ReloadSGLanguages)

	public static void ParseFile( string lang, string file )
	{
		var ini = LANGParser.@new( "lua/data/language/" + lang + "/" + file );
		if ( ini != null && ini.messages != null )
		{
			foreach ( var v in ini.messages.Values )
			{
				foreach ( var kv in v )
				{
					RegisterMessage( kv.Key, kv.Value, true );
				}
			}
		}
	}
}

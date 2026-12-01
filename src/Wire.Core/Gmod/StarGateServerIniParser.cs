using System.Collections.Generic;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// lua/stargate/server/ini_parser.lua (CAP)
// ======================================================================================================================================
/*
	INI-Parser to parse .ini files and read out the data
	Copyright (C) 2007  aVoN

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

/// <summary>INIParser: the object <see cref="new"/> makes. A node is a list of its blocks (nodes[node][i], 1 based in the Lua), a block maps key to value.</summary>
public sealed class INIParser
{
	public string file = "";
	public bool notrim;
	public bool commtype;
	public string content = "";
	/// <summary>self.nodes: stays the empty table <see cref="new"/> made when <see cref="parse"/> fails (its <c>self = nil</c> only clears the local).</summary>
	public Dictionary<string, List<Dictionary<string, string>>> nodes = new();

	/// <summary>
	/// obj[n] through self.__index: nodes[n] when the node exists. GAP: otherwise the Lua answers self[n] (a method or a field of the object);
	/// here that is null, and the gatespawner only indexes node names.
	/// </summary>
	public List<Dictionary<string, string>>? this[string n] => nodes.TryGetValue( n, out var v ) ? v : null;

	// ############## Loads an ini file (object) @ aVoN
	public static INIParser? @new( string file_, bool no_autotrim = false, bool game_folder = false, bool commtype = false, bool no_msg = false )
	{
		var obj = new INIParser();
		var exists = false;
		var mod = true;
		if ( game_folder )
		{
			exists = gmfile.Exists( file_, "MOD" );
			if ( !exists )
			{
				exists = gmfile.Exists( file_, "GAME" );
				mod = false;
			}
		}
		else
		{
			exists = gmfile.Exists( file_, "DATA" );
		}
		if ( exists )
		{
			obj.file = file_;
			obj.notrim = no_autotrim;
			obj.commtype = commtype;
			if ( game_folder )
			{
				obj.content = gmfile.Read( file_, mod ? "MOD" : "GAME" ) ?? ""; // Saves raw content of the file
			}
			else
			{
				obj.content = gmfile.Read( file_, "DATA" ) ?? ""; // Saves raw content of the file
			}
			obj.nodes = new(); // Stores all nodes of the ini
		}
		else
		{
			if ( !no_msg )
			{
				Msg( "INIParser:new - File " + file_ + " does not exist!\n" );
			}
			return null;
		}
		obj.parse( no_msg );
		return obj;
	}

	// ############## Strips comments from a line(string) @ aVoN
	public string StripComment( string line )
	{
		int found_comment = line.IndexOfAny( new[] { ';', '#' } ); // line:find("[;#]")
		if ( commtype )
		{
			found_comment = line.IndexOf( "//", System.StringComparison.Ordinal ); // line:find("[/][/]")
		}
		if ( found_comment >= 0 )
		{
			line = gmstring.Trim( line.Substring( 0, found_comment ) ); // Removes any non neccessayry stuff
		}
		return line;
	}

	// ############## Strips quotes from a string (when an idiot added them...) (string) @ aVoN
	public string StripQuotes( string s )
	{
		// Replaces accidently added quotes from alphanumerical strings
		// s:gsub("^[\"'](.+)[\"']$","%1"): a quote at both ends (either kind) and at least one character between
		if ( s.Length >= 3 && s[0] is ('"' or '\'') && s[^1] is ('"' or '\'') )
		{
			return s.Substring( 1, s.Length - 2 );
		}
		return s;
	}

	// ############## Parses the inifile to a table (void) @ aVoN
	public void parse( bool no_msg )
	{
		var exploded = gmstring.Explode( "\n", content );
		var nodes = new Dictionary<string, List<Dictionary<string, string>>>();
		var cur_node = "";
		var cur_node_index = 1;
		for ( var i = 0; i < exploded.Count; i++ )
		{
			var k = i + 1;
			var v = (string)exploded[i]!;
			var line = gmstring.Trim( StripComment( v ).Replace( "\n", "" ) );
			// line:sub(1,1):byte()==239: a first byte 0xEF is a UTF-8 character from U+F000 to U+FFFF (the BOM), one char of the decoded text;
			// line:sub(4) drops its three bytes
			if ( line.Length > 0 && line[0] >= '' )
			{
				line = line.Substring( 1 );
			}
			if ( line != "" ) // Only add lines with contents (no commented lines)
			{
				if ( line.Substring( 0, 1 ) == "[" ) // Holy shit, it's a node
				{
					var node_end = line.IndexOf( ']' );
					if ( node_end >= 0 )
					{
						var node = line.Substring( 1, node_end - 1 ); // Get single node name
						if ( !nodes.ContainsKey( node ) ) nodes[node] = new();
						cur_node = node;
						cur_node_index = nodes[node].Count + 1;
					}
					else
					{
						Msg( "INIParser:parse - Parse error in file " + file + " at line " + k + " near \"" + line + "\": Expected node!\n" );
						return; // self = nil;
					}
				}
				else
				{
					if ( cur_node == "" )
					{
						Msg( "INIParser:parse - Parse error in file " + file + " at line " + k + " near \"" + line + "\": No node specified!\n" );
						return; // self = nil;
					}
					else
					{
						var data = gmstring.Explode( "=", line );
						// This is needed, because garry missed to add a limit to string.Explode
						var table_count = data.Count;
						if ( table_count > 2 )
						{
							for ( var kk = 3; kk <= table_count; kk++ )
							{
								data[1] = (string)data[1]! + "=" + (string)data[kk - 1]!;
								data[kk - 1] = null;
							}
						}
						// table_count still counts the merged parts, so a line with a second "=" is the parse error below
						if ( table_count == 2 )
						{
							var key = "";
							var value = "";
							if ( notrim )
							{
								key = StripQuotes( (string)data[0]! );
								value = StripQuotes( (string)data[1]! );
							}
							else
							{
								key = gmstring.Trim( StripQuotes( (string)data[0]! ) );
								value = gmstring.Trim( StripQuotes( (string)data[1]! ) );
							}
							var list = nodes[cur_node];
							if ( list.Count < cur_node_index ) list.Add( new() ); // nodes[cur_node][cur_node_index] = nodes[cur_node][cur_node_index] or {};
							list[cur_node_index - 1][key] = value;
						}
						else
						{
							Msg( "INIParser:parse - Parse error in file " + file + " at line " + k + " near \"" + line + "\": No datablock specified!\n" );
							return; // self = nil;
						}
					}
				}
			}
		}
		this.nodes = nodes;
		if ( !no_msg )
		{
			Msg( "INIParser:parse - File " + file + " successfully parsed\n" );
		}
	}

	// ############## Either you index the object directly, when you know, which value to index, or you simply get the full INI content (table) @ aVoN
	public Dictionary<string, List<Dictionary<string, string>>> get()
	{
		return nodes;
	}
}

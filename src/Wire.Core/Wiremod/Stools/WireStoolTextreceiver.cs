using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/textreceiver.lua, whole, in the order of the Lua file.

public static class WireStoolTextreceiver
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output/Keyboard Interaction" );
		var TOOL = WireToolSetup.open( "textreceiver", "Text Receiver", "gmod_wire_textreceiver", null, "Text Receivers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_textreceiver.name", "Text Receiver Tool (Wire)" );
			language.Add( "Tool.wire_textreceiver.desc", "Spawns a text receiver for use with the wire system." );

			language.Add( "Tool_wire_textreceiver_case_insensitive", "Case insensitive" );
			language.Add( "Tool_wire_textreceiver_use_lua_patterns", "Use Lua Patterns" );
			language.Add( "Tool_wire_textreceiver_num_matches", "Number of matches to use" );
			for ( int i = 1; i <= 24; i++ )
			{
				language.Add( "Tool_wire_textreceiver_match" + i, "Match " + i + ":" );
			}

			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ), ( "right", 0, "Copy settings" ) };

			WireToolSetup.setToolMenuIcon( "icon16/textfield_rename.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		TOOL.ClientConVarTbl["case_insensitive"] = "1";
		TOOL.ClientConVarTbl["use_lua_patterns"] = "0";

		TOOL.ClientConVarTbl["num_matches"] = "1";
		TOOL.ClientConVarTbl["match1"] = "Hello World";
		for ( int i = 2; i <= 24; i++ )
		{
			TOOL.ClientConVarTbl["match" + i] = "";
		}

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_range.mdl";

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_textreceiver"] = new[] { "UseLuaPatterns#n", "Matches", "CaseInsensitive#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			// function TOOL:GetConVars()
			TOOL.GetConVarsFn = self =>
			{
				var matches = new List<string>();
				for ( int i = 1; i <= math.Clamp( self.GetClientNumber( "num_matches" ), 0, 24 ); i++ )
				{
					matches.Add( self.GetClientInfo( "match" + i ) ); // matches[i] = ...
				}
				// GAP: the typed device's Setup takes the matches as one newline-joined string; the Lua passes the table (tools/stooldiff/setup_args.tsv)
				return new object?[] { self.GetClientNumber( "use_lua_patterns" ) != 0, string.Join( "\n", matches ), self.GetClientNumber( "case_insensitive" ) != 0 };
			};
		}

		// function TOOL:RightClick( trace )
		TOOL.RightClickFn = ( self, trace ) =>
		{
			if ( trace.Entity is { IsValid: true } e && e.ClassName == "gmod_wire_textreceiver" )
			{
				if ( WireToolSetup.IsClient ) return true;

				// trace.Entity.UseLuaPatterns / .Matches / .CaseInsensitive: the translated entity behind the engine entity (GAP: typed device layer)
				if ( self.Env.World.GameOrEmpty.NodeOf( e ) is not WireTextReceiver tr ) return false;
				var UseLuaPatterns = tr.UseLuaPatterns;
				var Matches = tr.Matches;
				var CaseInsensitive = tr.CaseInsensitive;

				var ply = self.GetOwner();
				self.Env.SetConVar( "wire_textreceiver_use_lua_patterns", UseLuaPatterns ? "1" : "0" ); // WireLib.SetConvar(ply, ...)
				self.Env.SetConVar( "wire_textreceiver_case_insensitive", CaseInsensitive ? "1" : "0" );
				for ( int i = 1; i <= 24; i++ )
				{
					var match = i <= Matches.Count ? Matches[i - 1] : null;
					if ( match != null )
					{
						self.Env.SetConVar( "wire_textreceiver_match" + i, match );
					}
				}

				ply.ChatPrint( "Text receiver settings copied." );
				return false; // (no return value)
			}
			else
			{
				return false;
			}
		};

		if ( WireToolSetup.IsClient )
		{
			// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)
		}

		return WireToolSetup.close();
	}
}

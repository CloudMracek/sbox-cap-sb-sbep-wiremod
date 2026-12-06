using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/screen.lua, whole, in the order of the Lua file.

public static class WireStoolScreen
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Screens" );
		var TOOL = WireToolSetup.open( "screen", "Screen", "gmod_wire_screen", null, "Screens" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_screen.name", "Screen Tool (Wire)" );
			language.Add( "tool.wire_screen.desc", "Spawns a screen that display values." );
			language.Add( "Tool_wire_screen_singlevalue", "Only one value" );
			language.Add( "Tool_wire_screen_singlebigfont", "Use bigger font for single-value screen" );
			language.Add( "Tool_wire_screen_texta", "Text A:" );
			language.Add( "Tool_wire_screen_textb", "Text B:" );
			language.Add( "Tool_wire_screen_leftalign", "Left alignment" );
			language.Add( "Tool_wire_screen_floor", "Floor screen value" );
			language.Add( "Tool_wire_screen_formatnumber", "Format the number into millions, billions, etc" );
			language.Add( "Tool_wire_screen_formattime", "Format the number as a duration, in seconds" );
			language.Add( "Tool_wire_screen_createflat", "Create flat to surface" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/text_list_numbers.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			// function TOOL:GetDataTables()
			TOOL.GetDataTablesFn = self => new Dictionary<string, object>
			{
				["SingleValue"] = self.GetClientNumber( "singlevalue" ) == 1,
				["SingleBigFont"] = self.GetClientNumber( "singlebigfont" ) == 1,
				["TextA"] = self.GetClientInfo( "texta" ),
				["TextB"] = self.GetClientInfo( "textb" ),
				["LeftAlign"] = self.GetClientNumber( "leftalign" ) == 1,
				["Floor"] = self.GetClientNumber( "floor" ) == 1,
				["FormatNumber"] = self.GetClientNumber( "formatnumber" ) == 1,
				["FormatTime"] = self.GetClientNumber( "formattime" ) == 1,
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_lab/monitor01b.mdl",
			["singlevalue"] = "0",
			["singlebigfont"] = "1",
			["texta"] = "Value A",
			["textb"] = "Value B",
			["createflat"] = "1",
			["leftalign"] = "0",
			["floor"] = "0",
			["formatnumber"] = "0",
			["formattime"] = "0",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

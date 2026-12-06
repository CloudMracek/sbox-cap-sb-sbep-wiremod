using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/radio.lua, whole, in the order of the Lua file.

public static class WireStoolRadio
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output/Data Transfer" );
		var TOOL = WireToolSetup.open( "radio", "Radio", "gmod_wire_radio", null, "Radios" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_radio.name", "Radio Tool (Wire)" );
			language.Add( "Tool.wire_radio.desc", "Spawns a radio for use with the wire system." );
			language.Add( "WireRadioTool_channel", "Channel:" );
			language.Add( "WireRadioTool_values", "Values:" );
			language.Add( "WireRadioTool_secure", "Secure" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/transmit.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_radio"] = new[] { "Channel", "values#n", "Secure#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientInfo( "channel" ),
				self.GetClientNumber( "values" ),
				self.GetClientNumber( "secure" ) != 0,
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["channel"] = "1",
			["values"] = "4",
			["secure"] = "0",
			["model"] = "models/props_lab/binderblue.mdl",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

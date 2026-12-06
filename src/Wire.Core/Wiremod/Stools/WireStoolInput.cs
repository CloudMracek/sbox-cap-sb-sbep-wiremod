using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/input.lua, whole, in the order of the Lua file.

public static class WireStoolInput
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output/Keyboard Interaction" );
		var TOOL = WireToolSetup.open( "input", "Numpad Input", "gmod_wire_input", null, "Numpad Inputs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_input.name", "Input Tool (Wire)" );
			language.Add( "tool.wire_input.desc", "Spawns a input for use with the wire system." );
			language.Add( "WireInputTool_keygroup", "Key:" );
			language.Add( "WireInputTool_toggle", "Toggle" );
			language.Add( "WireInputTool_value_on", "Value On:" );
			language.Add( "WireInputTool_value_off", "Value Off:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/calculator.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_input"] = new[] { "keygroup#n", "toggle#n", "value_off#n", "value_on#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "keygroup" ),
				self.GetClientNumber( "toggle" ),
				self.GetClientNumber( "value_off" ),
				self.GetClientNumber( "value_on" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/beer/wiremod/numpad.mdl",
			["modelsize"] = "",
			["keygroup"] = "7",
			["toggle"] = "0",
			["value_off"] = "0",
			["value_on"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

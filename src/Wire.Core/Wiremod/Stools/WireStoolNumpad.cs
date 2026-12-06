using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/numpad.lua, whole, in the order of the Lua file.

public static class WireStoolNumpad
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output/Keyboard Interaction" );
		var TOOL = WireToolSetup.open( "numpad", "Numpad", "gmod_wire_numpad", null, "Numpads" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_numpad.name", "Wired Numpad Tool (Wire)" );
			language.Add( "Tool.wire_numpad.desc", "Spawns a numpad input for use with the wire system." );
			language.Add( "WireNumpadTool_toggle", "Toggle" );
			language.Add( "WireNumpadTool_value_on", "Value On:" );
			language.Add( "WireNumpadTool_value_off", "Value Off:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
			WireToolSetup.setToolMenuIcon( "icon16/calculator.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_numpad"] = new[] { "toggle#n", "value_off#n", "value_on#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "toggle" )==1,
				self.GetClientNumber( "value_off" ),
				self.GetClientNumber( "value_on" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/beer/wiremod/numpad.mdl",
			["modelsize"] = "",
			["toggle"] = "0",
			["value_off"] = "0",
			["value_on"] = "0",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

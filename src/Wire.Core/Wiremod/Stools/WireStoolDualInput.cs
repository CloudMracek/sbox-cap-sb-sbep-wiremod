using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/dual_input.lua, whole, in the order of the Lua file.

public static class WireStoolDualInput
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output/Keyboard Interaction" );
		var TOOL = WireToolSetup.open( "dual_input", "Dual Input", "gmod_wire_dual_input", null, "Dual Inputs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_dual_input.name", "Dual Input Tool (Wire)" );
			language.Add( "tool.wire_dual_input.desc", "Spawns a daul input for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
			language.Add( "WireDualInputTool_keygroup", "Key 1:" );
			language.Add( "WireDualInputTool_keygroup2", "Key 2:" );
			language.Add( "WireDualInputTool_toggle", "Toggle" );
			language.Add( "WireDualInputTool_value_on", "Value 1 On:" );
			language.Add( "WireDualInputTool_value_on2", "Value 2 On:" );
			language.Add( "WireDualInputTool_value_off", "Value Off:" );

			WireToolSetup.setToolMenuIcon( "icon16/calculator.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_dual_input"] = new[] { "keygroup#n", "keygroup2#n", "toggle#n", "value_off#n", "value_on#n", "value_on2#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "keygroup" ),
				self.GetClientNumber( "keygroup2" ),
				self.GetClientNumber( "toggle" ),
				self.GetClientNumber( "value_off" ),
				self.GetClientNumber( "value_on" ),
				self.GetClientNumber( "value_on2" ),
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/beer/wiremod/numpad.mdl",
			["modelsize"] = "",
			["keygroup"] = "7",
			["keygroup2"] = "4",
			["toggle"] = "0",
			["value_off"] = "0",
			["value_on"] = "1",
			["value_on2"] = "-1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

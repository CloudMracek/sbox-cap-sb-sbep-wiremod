using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/adv_input.lua, whole, in the order of the Lua file.

public static class WireStoolAdvInput
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output/Keyboard Interaction" );
		var TOOL = WireToolSetup.open( "adv_input", "Adv. Input", "gmod_wire_adv_input", null, "Adv. Inputs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_adv_input.name", "Adv. Input Tool (Wire)" );
			language.Add( "tool.wire_adv_input.desc", "Spawns a adv. input for use with the wire system." );
			language.Add( "WireAdvInputTool_keymore", "Increase:" );
			language.Add( "WireAdvInputTool_keyless", "Decrease:" );
			language.Add( "WireAdvInputTool_toggle", "Toggle" );
			language.Add( "WireAdvInputTool_value_min", "Minimum:" );
			language.Add( "WireAdvInputTool_value_max", "Maximum:" );
			language.Add( "WireAdvInputTool_value_start", "Start at:" );
			language.Add( "WireAdvInputTool_speed", "Change per second:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/calculator.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_adv_input"] = new[] { "keymore#n", "keyless#n", "toggle#n", "value_min#n", "value_max#n", "value_start#n", "speed#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "keymore" ),
				self.GetClientNumber( "keyless" ),
				self.GetClientNumber( "toggle" ),
				self.GetClientNumber( "value_min" ),
				self.GetClientNumber( "value_max" ),
				self.GetClientNumber( "value_start" ),
				self.GetClientNumber( "speed" ),
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/beer/wiremod/numpad.mdl",
			["modelsize"] = "",
			["keymore"] = "3",
			["keyless"] = "1",
			["toggle"] = "0",
			["value_min"] = "0",
			["value_max"] = "10",
			["value_start"] = "5",
			["speed"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

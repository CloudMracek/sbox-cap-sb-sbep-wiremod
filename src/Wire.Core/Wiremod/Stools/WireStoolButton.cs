using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/button.lua, whole, in the order of the Lua file.

public static class WireStoolButton
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output" );
		var TOOL = WireToolSetup.open( "button", "Button", "gmod_wire_button", null, "Buttons" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_button.name", "Button Tool (Wire)" );
			language.Add( "tool.wire_button.desc", "Spawns a button for use with the wire system." );
			language.Add( "WireButtonTool_toggle", "Toggle" );
			language.Add( "WireButtonTool_entityout", "Output Entity" );
			language.Add( "WireButtonTool_value_on", "Value On:" );
			language.Add( "WireButtonTool_value_off", "Value Off:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/add.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_button"] = new[] { "toggle#n", "value_off#n", "value_on#n", "description", "entityout#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "toggle" ) != 0,
				self.GetClientNumber( "value_off" ),
				self.GetClientNumber( "value_on" ),
				self.GetClientInfo( "description" ),
				self.GetClientNumber( "entityout" ) != 0,
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_c17/clock01.mdl",
			["model_category"] = "button",
			["toggle"] = "0",
			["value_off"] = "0",
			["value_on"] = "1",
			["description"] = "",
			["entityout"] = "0",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/dynamic_button.lua, whole, in the order of the Lua file.

public static class WireStoolDynamicButton
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output" );
		var TOOL = WireToolSetup.open( "dynamic_button", "Dynamic Button", "gmod_wire_dynamic_button", null, "Dynamic Buttons" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_dynamic_button.name", "Dynamic Button Tool (Wire)" );
			language.Add( "tool.wire_dynamic_button.desc", "Spawns a dynamic button for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
			language.Add( "WireDynamicButtonTool_toggle", "Toggle" );
			language.Add( "WireDynamicButtonTool_entityout", "Output Entity" );
			language.Add( "WireDynamicButtonTool_value_on", "Value On:" );
			language.Add( "WireDynamicButtonTool_value_off", "Value Off:" );
			language.Add( "WireDynamicButtonTool_materials_on", "Material On:" );
			language.Add( "WireDynamicButtonTool_materials_off", "Material Off:" );
			language.Add( "WireDynamicButtonTool_colour_on", "Color On:" );
			language.Add( "WireDynamicButtonTool_colour_off", "Color Off:" );

			WireToolSetup.setToolMenuIcon( "icon16/add.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_dynamic_button"] = new[] { "toggle#n", "value_on#n", "value_off#n", "description", "entityout#n", "material_on", "material_off", "on_r#n", "on_g#n", "on_b#n", "off_r#n", "off_g#n", "off_b#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "toggle" ) != 0,
				self.GetClientNumber( "value_on" ),
				self.GetClientNumber( "value_off" ),
				self.GetClientInfo( "description" ),
				self.GetClientNumber( "entityout" ) != 0,
				self.GetClientInfo( "material_on" ),
				self.GetClientInfo( "material_off" ),
				self.GetClientNumber( "on_r" ),
				self.GetClientNumber( "on_g" ),
				self.GetClientNumber( "on_b" ),
				self.GetClientNumber( "off_r" ),
				self.GetClientNumber( "off_g" ),
				self.GetClientNumber( "off_b" ),
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/bull/ranger.mdl",
			["model_category"] = "dynamic_button",
			["toggle"] = "0",
			["value_off"] = "0",
			["value_on"] = "1",
			["description"] = "",
			["entityout"] = "0",
			["material_on"] = "bull/dynamic_button_1",
			["material_off"] = "bull/dynamic_button_0",
			["on_r"] = "0",
			["on_g"] = "255",
			["on_b"] = "0",
			["off_r"] = "255",
			["off_g"] = "0",
			["off_b"] = "0",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

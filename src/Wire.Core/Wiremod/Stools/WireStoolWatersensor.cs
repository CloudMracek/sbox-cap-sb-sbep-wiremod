using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/watersensor.lua, whole, in the order of the Lua file.

public static class WireStoolWatersensor
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection" );
		var TOOL = WireToolSetup.open( "watersensor", "Water Sensor", "gmod_wire_watersensor", null, "Water Sensors" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_watersensor.name", "Water Sensor Tool (Wire)" );
			language.Add( "Tool.wire_watersensor.desc", "Spawns a constant Water Sensor prop for use with the wire system." );
			language.Add( "WireWatersensorTool_watersensor", "Water Sensor:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/water.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/beer/wiremod/watersensor.mdl",
			["modelsize"] = "",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

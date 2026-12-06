using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/data_satellitedish.lua, whole, in the order of the Lua file.

public static class WireStoolDataSatellitedish
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Memory" );
		var TOOL = WireToolSetup.open( "data_satellitedish", "Satellite Dish", "gmod_wire_data_satellitedish", null, "Satellite Dishs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_data_satellitedish.name", "Satellite Dish Tool (Wire)" );
			language.Add( "Tool.wire_data_satellitedish.desc", "Spawns a Satellite Dish." );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl["model"] = "models/props_wasteland/prison_lamp001c.mdl";

		TOOL.ReloadSetsModelField = true;
		WireToolSetup.SetupLinking( true, "Wire Transferer" );

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

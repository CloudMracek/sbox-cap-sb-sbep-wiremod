using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/data_store.lua, whole, in the order of the Lua file.

public static class WireStoolDataStore
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Memory" );
		var TOOL = WireToolSetup.open( "data_store", "Store", "gmod_wire_data_store", null, "Data Stores" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_data_store.name", "Data Store Tool (Wire)" );
			language.Add( "Tool.wire_data_store.desc", "Spawns a data store." );
			language.Add( "WireDataStoreTool_data_store", "Data Store:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_range.mdl";

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

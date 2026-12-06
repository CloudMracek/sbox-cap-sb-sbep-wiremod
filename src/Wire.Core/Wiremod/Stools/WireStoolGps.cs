using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/gps.lua, whole, in the order of the Lua file.

public static class WireStoolGps
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection" );
		var TOOL = WireToolSetup.open( "gps", "GPS", "gmod_wire_gps", null, "GPSs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_gps.name", "GPS Tool (Wire)" );
			language.Add( "Tool.wire_gps.desc", "Spawns a GPS for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/world.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/beer/wiremod/gps.mdl",
			["modelsize"] = "",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

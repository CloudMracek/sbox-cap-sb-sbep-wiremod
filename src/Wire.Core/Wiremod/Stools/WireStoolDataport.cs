using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/dataport.lua, whole, in the order of the Lua file.

public static class WireStoolDataport
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Advanced" );
		var TOOL = WireToolSetup.open( "dataport", "Data - Port", "gmod_wire_dataport", null, "Data Ports" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_dataport.name", "Data port tool (Wire)" );
			language.Add( "Tool.wire_dataport.desc", "Spawns data port consisting of 8 ports" );
			TOOL.Information = new() { ( "left", 0, "Create/Update data port" ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_gate.mdl";

		if ( !WireToolSetup.IsClient )
		{
			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

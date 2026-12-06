using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/datarate.lua, whole, in the order of the Lua file.

public static class WireStoolDatarate
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Advanced" );
		var TOOL = WireToolSetup.open( "datarate", "Data - Transfer Bus", "gmod_wire_datarate", null, "Transfer Buses" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_datarate.name", "Data transfer bus tool (Wire)" );
			language.Add( "Tool.wire_datarate.desc", "Spawns a data transferrer. Data transferrer acts like identity gate for hi-speed and regular links" );
			TOOL.Information = new() { ( "left", 0, "Create/Update data transferrer" ) };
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

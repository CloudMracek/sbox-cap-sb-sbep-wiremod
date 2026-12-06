using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/extbus.lua, whole, in the order of the Lua file.

public static class WireStoolExtbus
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Advanced" );
		var TOOL = WireToolSetup.open( "extbus", "Data - Extended Bus", "gmod_wire_extbus", null, "Extended Buses" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_extbus.name", "Extended bus tool (Wire)" );
			language.Add( "Tool.wire_extbus.desc", "Spawns an extended bus (programmable address bus)" );
			TOOL.Information = new() { ( "left", 0, "Create/Update extended bus" ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_gate.mdl";

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

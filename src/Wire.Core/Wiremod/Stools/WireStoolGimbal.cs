using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/gimbal.lua, whole, in the order of the Lua file.

public static class WireStoolGimbal
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics" );
		var TOOL = WireToolSetup.open( "gimbal", "Gimbal (Facer)", "gmod_wire_gimbal", null, "Gimbals" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_gimbal.name", "Gimbal Tool (Wire)" );
			language.Add( "tool.wire_gimbal.desc", "Spawns a Gimbal (Facer)" );

			TOOL.Information = new() { ( "left", 0, "Create/Update Gimbal" ), ( "reload", 0, "Copy model" ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 8 );

		// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_c17/canister01a.mdl",
		};
		TOOL.ReloadSetsModelField = true;

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

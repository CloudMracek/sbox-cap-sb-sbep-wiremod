using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/vehicle.lua, whole, in the order of the Lua file.

public static class WireStoolVehicle
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Vehicle Control" );
		var TOOL = WireToolSetup.open( "vehicle", "Vehicle Controller", "gmod_wire_vehicle", null, "Vehicle Controllers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_vehicle.name", "Vehicle Controller Tool (Wire)" );
			language.Add( "Tool.wire_vehicle.desc", "Spawn/link a Wire Vehicle controller." );

			WireToolSetup.setToolMenuIcon( "icon16/car.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_siren.mdl";

		WireToolSetup.SetupLinking( true, "vehicle" );

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

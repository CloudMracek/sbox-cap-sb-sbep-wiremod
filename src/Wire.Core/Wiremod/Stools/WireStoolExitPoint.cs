using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/exit_point.lua, whole, in the order of the Lua file.

public static class WireStoolExitPoint
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Vehicle Control" );
		var TOOL = WireToolSetup.open( "exit_point", "Vehicle Exit Point", "gmod_wire_exit_point", null, "Exit Points" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool." + TOOL.Mode + ".name", TOOL.Name + " Tool (Wire)" );
			language.Add( "tool." + TOOL.Mode + ".desc", "Spawns a " + TOOL.Name );

			WireToolSetup.setToolMenuIcon( "icon16/door_out.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 6 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_range.mdl",
		};

		WireToolSetup.SetupLinking( false, "vehicle" );

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

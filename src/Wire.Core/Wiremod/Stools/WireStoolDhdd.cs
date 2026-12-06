using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/dhdd.lua, whole, in the order of the Lua file.

public static class WireStoolDhdd
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Memory" );
		var TOOL = WireToolSetup.open( "dhdd", "DHDD", "gmod_wire_dhdd", null, "DHDDs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_dhdd.name", "DHDD Tool (Wire)" );
			language.Add( "Tool.wire_dhdd.desc", "Spawns a dupeable hard drive gate for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			language.Add( "Tool.wire_dhdd.weld", "Weld the DHDD." );
			language.Add( "Tool.wire_dhdd.weldtoworld", "Weld the DHDD to the world." );
			language.Add( "Tool.wire_dhdd.note", "NOTE: The DHDD only saves the first\n512^2 values to prevent\nmassive dupe files and lag." );

			TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_gate.mdl";

			// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

			WireToolSetup.setToolMenuIcon( "icon16/database.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		return WireToolSetup.close();
	}
}

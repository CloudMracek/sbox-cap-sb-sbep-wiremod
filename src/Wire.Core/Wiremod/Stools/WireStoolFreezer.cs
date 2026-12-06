using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/freezer.lua, whole, in the order of the Lua file.

public static class WireStoolFreezer
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics/Constraints" );
		var TOOL = WireToolSetup.open( "freezer", "Freezer", "gmod_wire_freezer", null, "Freezers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_freezer.name", "Freezer Tool (Wire)" );
			language.Add( "tool.wire_freezer.desc", "Spawns a Freezer Controller for use with the wire system." );
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
		};

		WireToolSetup.SetupLinking();

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

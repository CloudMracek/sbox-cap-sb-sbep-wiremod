using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/adv_emarker.lua, whole, in the order of the Lua file.

public static class WireStoolAdvEmarker
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection" );
		var TOOL = WireToolSetup.open( "adv_emarker", "Adv Entity Marker", "gmod_wire_adv_emarker", null, "Adv Entity Markers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_adv_emarker.name", "Adv Entity Marker Tool (Wire)" );
			language.Add( "tool.wire_adv_emarker.desc", "Spawns an Adv Entity Marker for use with the wire system." );

			WireToolSetup.setToolMenuIcon( "icon16/world_add.png" );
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

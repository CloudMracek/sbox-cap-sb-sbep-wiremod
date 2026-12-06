using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/emarker.lua, whole, in the order of the Lua file.

public static class WireStoolEmarker
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection" );
		var TOOL = WireToolSetup.open( "emarker", "Entity Marker", "gmod_wire_emarker", null, "Entity Markers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_emarker.name", "Entity Marker Tool (Wire)" );
			language.Add( "tool.wire_emarker.desc", "Spawns an Entity Marker for use with the wire system." );

			WireToolSetup.setToolMenuIcon( "icon16/world_add.png" );
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 30 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
		};

		WireToolSetup.SetupLinking( true );

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

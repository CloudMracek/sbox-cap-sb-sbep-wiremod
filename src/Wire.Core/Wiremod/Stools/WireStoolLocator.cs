using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/locator.lua, whole, in the order of the Lua file.

public static class WireStoolLocator
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection/Beacon" );
		var TOOL = WireToolSetup.open( "locator", "Locator", "gmod_wire_locator", null, "Locators" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_locator.name", "Locator Beacon Tool (Wire)" );
			language.Add( "Tool.wire_locator.desc", "Spawns a locator beacon for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 30 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_lab/powerbox02d.mdl",
			["createflat"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

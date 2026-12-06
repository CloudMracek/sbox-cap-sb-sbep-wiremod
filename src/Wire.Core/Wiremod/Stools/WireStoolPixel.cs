using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/pixel.lua, whole, in the order of the Lua file.

public static class WireStoolPixel
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Indicators" );
		var TOOL = WireToolSetup.open( "pixel", "Pixel", "gmod_wire_pixel", null, "Pixels" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_pixel.name", "Pixel Tool (Wire)" );
			language.Add( "tool.wire_pixel.desc", "Spawns a Pixel for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/lightbulb_add.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.NoLeftOnClassField = true;
		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

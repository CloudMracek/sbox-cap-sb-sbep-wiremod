using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/colorer.lua, whole, in the order of the Lua file.

public static class WireStoolColorer
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals" );
		var TOOL = WireToolSetup.open( "colorer", "Colorer", "gmod_wire_colorer", null, "Colorers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_colorer.name", "Colorer Tool (Wire)" );
			language.Add( "Tool.wire_colorer.desc", "Spawns a constant colorer prop for use with the wire system." );
			language.Add( "WireColorerTool_colorer", "Colorer:" );
			language.Add( "WireColorerTool_outColor", "Output Color" );
			language.Add( "WireColorerTool_Range", "Max Range:" );
			language.Add( "WireColorerTool_Model", "Choose a Model:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/color_wheel.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_colorer"] = new[] { "outColor#n", "Range#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "outColor" ) != 0,
				self.GetClientNumber( "range" ),
			};
		}

		TOOL.ClientConVarTbl["Model"] = "models/jaanus/wiretool/wiretool_siren.mdl";
		TOOL.ClientConVarTbl["outColor"] = "0";
		TOOL.ClientConVarTbl["range"] = "2000";

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

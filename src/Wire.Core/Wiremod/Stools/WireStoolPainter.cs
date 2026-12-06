using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/painter.lua, whole, in the order of the Lua file.

public static class WireStoolPainter
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals" );
		var TOOL = WireToolSetup.open( "painter", "Painter", "gmod_wire_painter", null, "Painters" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_painter.name", "Painter Tool (Wire)" );
			language.Add( "tool.wire_painter.desc", "Spawns a painter for use with the wire system." );
			language.Add( "tool.wire_painter.maxrange", "Range:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/paintcan.png" );
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_painter"] = new[] { "Decal", "Range#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientInfo( "decal" ),
				self.GetClientNumber( "range" ),
				self.GetClientInfo( "model" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["decal"] = "Blood",
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
			["range"] = "2048",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

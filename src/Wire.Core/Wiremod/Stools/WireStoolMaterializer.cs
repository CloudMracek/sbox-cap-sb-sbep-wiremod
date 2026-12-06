using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/materializer.lua, whole, in the order of the Lua file.

public static class WireStoolMaterializer
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals" );
		var TOOL = WireToolSetup.open( "materializer", "Materializer", "gmod_wire_materializer", null, "Materializers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_materializer.name", "Materializer Tool (Wire)" );
			language.Add( "tool.wire_materializer.desc", "Spawns a materializer for use with the wire system." );
			language.Add( "tool.wire_materializer.maxrange", "Range:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/picture.png" );
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_materializer"] = new[] { "Material", "Range#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientInfo( "material" ),
				self.GetClientNumber( "range" ),
				self.GetClientInfo( "model" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["material"] = "debug/env_cubemap_model",
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
			["range"] = "2048",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

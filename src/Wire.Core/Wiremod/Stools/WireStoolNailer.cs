using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/nailer.lua, whole, in the order of the Lua file.

public static class WireStoolNailer
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics/Constraints" );
		var TOOL = WireToolSetup.open( "nailer", "Nailer", "gmod_wire_nailer", null, "Nailers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_nailer.name", "Nailer Tool (Wire)" );
			language.Add( "Tool.wire_nailer.desc", "Spawns a constant nailer prop for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_nailer"] = new[] { "Flim#n", "Range#n", "ShowBeam#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "forcelim" ),
				self.GetClientNumber( "range" ),
				self.GetClientNumber( "beam" )==1,
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
			["forcelim"] = "0",
			["range"] = "100",
			["beam"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

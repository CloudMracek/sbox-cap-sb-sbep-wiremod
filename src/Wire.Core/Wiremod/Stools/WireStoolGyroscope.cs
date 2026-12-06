using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/gyroscope.lua, whole, in the order of the Lua file.

public static class WireStoolGyroscope
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection" );
		var TOOL = WireToolSetup.open( "gyroscope", "Gyroscope", "gmod_wire_gyroscope", null, "Gyroscopes" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_gyroscope.name", "Gyroscope Tool (Wire)" );
			language.Add( "Tool.wire_gyroscope.desc", "Spawns a gyroscope for use with the wire system." );
			language.Add( "Tool.wire_gyroscope.out180", "Output -180 to 180 instead of 0 to 360" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_gyroscope"] = new[] { "out180#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "out180" )!=0,
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/bull/various/gyroscope.mdl",
			["out180"] = "0",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

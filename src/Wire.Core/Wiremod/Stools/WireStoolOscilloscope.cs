using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/oscilloscope.lua, whole, in the order of the Lua file.

public static class WireStoolOscilloscope
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Screens" );
		var TOOL = WireToolSetup.open( "oscilloscope", "Oscilloscope", "gmod_wire_oscilloscope", null, "Oscilloscopes" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_oscilloscope.name", "Oscilloscope Tool (Wire)" );
			language.Add( "tool.wire_oscilloscope.desc", "Spawns an oscilloscope that displays line graphs." );
			language.Add( "tool.wire_oscilloscope.interactive", "Interactive (if available):" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/chart_line.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_oscilloscope"] = new[] { "IsInteractive#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "interactive" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_lab/monitor01b.mdl",
			["createflat"] = "0",
			["interactive"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

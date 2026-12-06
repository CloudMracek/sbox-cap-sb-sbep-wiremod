using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/consolescreen.lua, whole, in the order of the Lua file.

public static class WireStoolConsolescreen
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Screens" );
		var TOOL = WireToolSetup.open( "consolescreen", "Console Screen", "gmod_wire_consolescreen", null, "Screens" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_consolescreen.name", "Console Screen Tool (Wire)" );
			language.Add( "tool.wire_consolescreen.desc", "Spawns a console screen" );
			language.Add( "tool.wire_consolescreen.interactive", "Interactive (if available):" );
			TOOL.Information = new() { ( "left", 0, "Create " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/application_xp_terminal.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_consolescreen"] = new[] { "IsInteractive#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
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

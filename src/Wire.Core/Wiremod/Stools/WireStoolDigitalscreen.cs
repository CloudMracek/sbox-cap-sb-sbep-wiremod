using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/digitalscreen.lua, whole, in the order of the Lua file.

public static class WireStoolDigitalscreen
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Screens" );
		var TOOL = WireToolSetup.open( "digitalscreen", "Digital Screen", "gmod_wire_digitalscreen", null, "Digital Screens" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_digitalscreen.name", "Digital Screen Tool (Wire)" );
			language.Add( "tool.wire_digitalscreen.desc", "Spawns a digital screen, which can be used to draw pixel by pixel." );
			language.Add( "tool.wire_digitalscreen.interactive", "Interactive (if available):" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/application_xp_terminal.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_digitalscreen"] = new[] { "ScreenWidth#n", "ScreenHeight#n", "IsInteractive#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientInfo( "width" ),
				self.GetClientInfo( "height" ),
				self.GetClientNumber( "interactive" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_lab/monitor01b.mdl",
			["width"] = "32",
			["height"] = "32",
			["createflat"] = "0",
			["interactive"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

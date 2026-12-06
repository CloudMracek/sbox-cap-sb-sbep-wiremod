using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/characterlcd.lua, whole, in the order of the Lua file.

public static class WireStoolCharacterlcd
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Screens" );
		var TOOL = WireToolSetup.open( "characterlcd", "Character LCD", "gmod_wire_characterlcd", null, "Character LCDs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_characterlcd.name", "Character LCD Tool (Wire)" );
			language.Add( "tool.wire_characterlcd.desc", "Spawns a Character LCD, which can be used to display text" );
			language.Add( "tool.wire_characterlcd.bgcolor", "Background color:" );
			language.Add( "tool.wire_characterlcd.fgcolor", "Text color:" );
			language.Add( "tool.wire_characterlcd.interactive", "Interactive (if available):" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/application_xp_terminal.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_characterlcd"] = new[] { "ScreenWidth", "ScreenHeight", "bgred#n", "bggreen#n", "bgblue#n", "fgred#n", "fggreen#n", "fgblue#n", "IsInteractive#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientInfo( "width" ),
				self.GetClientInfo( "height" ),
				math.Clamp(self.GetClientNumber( "bgred" ), 0, 255),
				math.Clamp(self.GetClientNumber( "bggreen" ), 0, 255),
				math.Clamp(self.GetClientNumber( "bgblue" ), 0, 255),
				math.Clamp(self.GetClientNumber( "fgred" ), 0, 255),
				math.Clamp(self.GetClientNumber( "fggreen" ), 0, 255),
				math.Clamp(self.GetClientNumber( "fgblue" ), 0, 255),
				self.GetClientNumber( "interactive" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_lab/monitor01b.mdl",
			["width"] = "16",
			["height"] = "2",
			["createflat"] = "0",
			["bgred"] = "148",
			["bggreen"] = "178",
			["bgblue"] = "15",
			["fgred"] = "45",
			["fggreen"] = "91",
			["fgblue"] = "45",
			["interactive"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

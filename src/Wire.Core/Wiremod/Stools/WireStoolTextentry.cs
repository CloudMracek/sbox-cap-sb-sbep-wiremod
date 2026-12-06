using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/textentry.lua, whole, in the order of the Lua file.

public static class WireStoolTextentry
{
	public static WireToolObj Load()
	{
		// Author: mitterdoo (with help from Divran)

		WireToolSetup.setCategory( "Input, Output/Keyboard Interaction" );
		var TOOL = WireToolSetup.open( "textentry", "Text Entry", "gmod_wire_textentry", null, "Text Entries" );
		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_textentry.name", "Wire Text Entry" );
			language.Add( "Tool.wire_textentry.desc", "Input strings into a prompt to be used with the wire system." );
			language.Add( "Tool.wire_textentry.disableuse", "Disable use" );
			language.Add( "Tool.wire_textentry.hold", "Hold length" );

			WireToolSetup.setToolMenuIcon( "icon16/textfield.png" );
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/beer/wiremod/keyboard.mdl",
			["hold"] = "1",
			["disableuse"] = "1",
		};

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_textentry"] = new[] { "hold#n", "disableuse#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "hold" ),
				self.GetClientNumber( "disableuse" ),
			};
		}

		WireToolSetup.SetupLinking( true, "vehicle" );

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

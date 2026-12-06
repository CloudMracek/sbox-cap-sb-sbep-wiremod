using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/output.lua, whole, in the order of the Lua file.

public static class WireStoolOutput
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output/Keyboard Interaction" );
		var TOOL = WireToolSetup.open( "output", "Numpad Output", "gmod_wire_output", null, "Numpad Outputs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_output.name", "Output Tool (Wire)" );
			language.Add( "Tool.wire_output.desc", "Spawns an output for use with the wire system." );
			language.Add( "Tool.wire_output.keygroup", "Key:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/calculator.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_output"] = new[] { "key#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "keygroup" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/beer/wiremod/numpad.mdl",
			["modelsize"] = "",
			["keygroup"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/user.lua, whole, in the order of the Lua file.

public static class WireStoolUser
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Other" );
		var TOOL = WireToolSetup.open( "user", "User", "gmod_wire_user", null, "Users" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_user.name", "User Tool (Wire)" );
			language.Add( "tool.wire_user.desc", "Spawns a constant user prop for use with the wire system." );
			language.Add( "tool.wire_user.range", "Max Range:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/user_add.png" );
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
			["range"] = "200",
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_user"] = new[] { "Range#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "range" ),
			};
		}

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/buoyancy.lua, whole, in the order of the Lua file.

public static class WireStoolBuoyancy
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics/Force" );
		var TOOL = WireToolSetup.open( "buoyancy", "Buoyancy", "gmod_wire_buoyancy", null, "Buoyancys" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_buoyancy.name", "Buoyancy Tool (Wire)" );
			language.Add( "tool.wire_buoyancy.desc", "Spawns a Buoyancy Controller for use with the wire system." );
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_buoyancy"] = new[] { "Percent#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "percent" ),
				self.GetClientInfo( "model" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["percent"] = "1",
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
		};

		WireToolSetup.SetupLinking();

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/lever.lua, whole, in the order of the Lua file.

public static class WireStoolLever
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output" );
		var TOOL = WireToolSetup.open( "lever", "Lever", "gmod_wire_lever", null, "Levers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_lever.name", "Lever Tool (Wire)" );
			language.Add( "tool.wire_lever.desc", "Spawns a Lever for use with the wire system." );
			language.Add( "tool.wire_lever.minvalue", "Min Value:" );
			language.Add( "tool.wire_lever.maxvalue", "Max Value:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_lever"] = new[] { "Min#n", "Max#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "min" ),
				self.GetClientNumber( "max" ),
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.GetModelFn = self => "models/props_wasteland/tram_leverbase01.mdl";

		TOOL.ClientConVarTbl = new()
		{
			["min"] = "0",
			["max"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

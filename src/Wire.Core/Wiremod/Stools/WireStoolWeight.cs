using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/weight.lua, whole, in the order of the Lua file.

public static class WireStoolWeight
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics", "Detection" );
		var TOOL = WireToolSetup.open( "weight", "Weight (Adjustable)", "gmod_wire_weight", null, "Adjustable Weights" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_weight.name", "Weight Tool (Wire)" );
			language.Add( "tool.wire_weight.desc", "Spawns a weight." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ), ( "reload", 0, "Copy model" ) };

			WireToolSetup.setToolMenuIcon( "icon16/anchor.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			TOOL.GetConVarsFn = self => new object?[]
			{
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_interiors/pot01a.mdl",
		};
		TOOL.ReloadSetsModelField = true;

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

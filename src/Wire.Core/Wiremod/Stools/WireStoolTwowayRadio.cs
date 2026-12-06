using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/twoway_radio.lua, whole, in the order of the Lua file.

public static class WireStoolTwowayRadio
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Input, Output/Data Transfer" );
		var TOOL = WireToolSetup.open( "twoway_radio", "Two-way Radio", "gmod_wire_twoway_radio", null, "Two-way Radios" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_twoway_radio.name", "Two-Way Radio Tool (Wire)" );
			language.Add( "Tool.wire_twoway_radio.desc", "Spawns a two-way radio for use with the wire system." );

			WireToolSetup.setToolMenuIcon( "icon16/transmit.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl["model"] = "models/props_lab/binderblue.mdl";

		WireToolSetup.SetupLinking( true, "two-way radio" );

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/pod.lua, whole, in the order of the Lua file.

public static class WireStoolPod
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Vehicle Control" );
		var TOOL = WireToolSetup.open( "pod", "Pod Controller", "gmod_wire_pod", null, "Pod Controllers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_pod.name", "Pod Controller Tool (Wire)" );
			language.Add( "tool.wire_pod.desc", "Spawn/link a Wire Pod controller." );

			WireToolSetup.setToolMenuIcon( "icon16/car.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.NoLeftOnClassField = true;
		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
		};

		WireToolSetup.SetupLinking( true, "pod" );

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/gpulib_switcher.lua, whole, in the order of the Lua file.

public static class WireStoolGpulibSwitcher
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals" );
		var TOOL = WireToolSetup.open( "gpulib_switcher", "GPULib Switcher", "gmod_wire_gpulib_controller", null, "GPULib Switchers" );

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_siren.mdl";

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_gpulib_switcher.name", "GPULib Screen Switcher" );
			language.Add( "Tool.wire_gpulib_switcher.desc", "Spawn/link a GPULib Screen Switcher." );

			// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

			WireToolSetup.setToolMenuIcon( "icon16/wand.png" );
		}

		WireToolSetup.SetupLinking( true, "screen" );

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.NoLeftOnClassField = true;

		return WireToolSetup.close();
	}
}

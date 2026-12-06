using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/las_receiver.lua, whole, in the order of the Lua file.

public static class WireStoolLasReceiver
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection" );
		var TOOL = WireToolSetup.open( "las_receiver", "Laser Pointer Receiver", "gmod_wire_las_receiver", null, "Laser Pointer Receivers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_las_receiver.name", "Laser Receiver Tool (Wire)" );
			language.Add( "Tool.wire_las_receiver.desc", "Spawns a constant laser receiver prop for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/webcam.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_range.mdl",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

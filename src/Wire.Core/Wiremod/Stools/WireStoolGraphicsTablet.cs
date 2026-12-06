using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/graphics_tablet.lua, whole, in the order of the Lua file.

public static class WireStoolGraphicsTablet
{
	public static WireToolObj Load()
	{
		// Wire graphics tablet  by greenarrow
		// http://gmodreviews.googlepages.com/
		// http://forums.facepunchstudios.com/greenarrow
		// There may be a few bits of code from the wire panel here and there as i used it as a starting point.
		// Credit to whoever created the first wire screen, from which all others seem to use the lagacy clientside drawing code (this one included)

		WireToolSetup.setCategory( "Input, Output/Mouse Interaction" );
		var TOOL = WireToolSetup.open( "graphics_tablet", "Graphics Tablet", "gmod_wire_graphics_tablet", null, "Graphics Tablet" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_graphics_tablet.name", "Graphics Tablet Tool (Wire)" );
			language.Add( "Tool.wire_graphics_tablet.desc", "Spawns a graphics tablet, which outputs cursor coordinates" );
			language.Add( "Tool_wire_graphics_tablet_mode", "Output mode: -1 to 1 (ticked), 0 to 1 (unticked)" );
			language.Add( "Tool_wire_graphics_tablet_draw_background", "Draw background" );
			language.Add( "Tool_wire_graphics_tablet_createflat", "Create flat to surface" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/television.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			// function TOOL:GetDataTables()
			TOOL.GetDataTablesFn = self => new Dictionary<string, object>
			{
				["DrawBackground"] = self.GetClientNumber( "draw_background" ) != 0,
				["CursorMode"] = self.GetClientNumber( "outmode" ) != 0,
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/kobilica/wiremonitorbig.mdl",
			["outmode"] = "0",
			["createflat"] = "1",
			["draw_background"] = "1",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

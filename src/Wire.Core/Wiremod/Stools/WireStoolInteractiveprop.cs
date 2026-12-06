using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/interactiveprop.lua, whole, in the order of the Lua file.

public static class WireStoolInteractiveprop
{
	public static WireToolObj Load()
	{
		// Author: mitterdoo (with help from Divran)

		WireToolSetup.setCategory( "Input, Output" );
		var TOOL = WireToolSetup.open( "interactiveprop", "Interactive Prop", "gmod_wire_interactiveprop", null, "Interactive Props" );
		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_interactiveprop.name", "Wire Interactive Prop" );
			language.Add( "tool.wire_interactiveprop.desc", "Opens a UI panel which controls outputs for use with wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/plugin.png" );
		}



		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_lab/receiver01a.mdl",
		};

		if ( !WireToolSetup.IsClient )
		{
			// function TOOL:GetDataTables()
			TOOL.GetDataTablesFn = self => new Dictionary<string, object>();
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );


		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

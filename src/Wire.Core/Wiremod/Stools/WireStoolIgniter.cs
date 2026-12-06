using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/igniter.lua, whole, in the order of the Lua file.

public static class WireStoolIgniter
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics" );
		var TOOL = WireToolSetup.open( "igniter", "Igniter", "gmod_wire_igniter", null, "Igniters" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_igniter.name", "Igniter Tool (Wire)" );
			language.Add( "tool.wire_igniter.desc", "Spawns a constant igniter prop for use with the wire system." );
			language.Add( "WireIgniterTool_trgply", "Allow Player Igniting" );
			language.Add( "WireIgniterTool_Range", "Max Range:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/fire.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			// GAP: the stool file loads once without a world; the convar belongs to a world, the device reads it with the same default (game.GetCvarNumber)
			if ( GmodWorld.CurrentOrNull != null ) CreateConVar( "sbox_wire_igniters_maxlen", "30" ); // CreateConVar('sbox_wire_igniters_maxlen', 30)
			if ( GmodWorld.CurrentOrNull != null ) CreateConVar( "sbox_wire_igniters_allowtrgply", "1" ); // CreateConVar('sbox_wire_igniters_allowtrgply',1)

			WireToolArgs.Names["gmod_wire_igniter"] = new[] { "TargetPlayers#n", "Range#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "trgply" )!=0,
				self.GetClientNumber( "range" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["trgply"] = "0",
			["range"] = "2048",
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

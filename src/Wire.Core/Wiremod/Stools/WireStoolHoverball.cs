using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/hoverball.lua, whole, in the order of the Lua file.

public static class WireStoolHoverball
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics/Force" );
		var TOOL = WireToolSetup.open( "hoverball", "Hoverball", "gmod_wire_hoverball", null, "Hoverballs" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_hoverball.name", "Wired Hoverball Tool" );
			language.Add( "tool.wire_hoverball.desc", "Spawns a hoverball for use with the wire system." );
			language.Add( "tool.wire_hoverball.starton", "Create with hover mode on" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 30 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/dav0r/hoverball.mdl",
			["speed"] = "1",
			["resistance"] = "0",
			["strength"] = "1",
			["starton"] = "1",
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_hoverball"] = new[] { "speed#n", "resistance#n", "strength#n", "starton#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "speed" ),
				math.Clamp(self.GetClientNumber( "resistance" ), 0, 20),
				math.Clamp(self.GetClientNumber( "strength" ), 0.1, 20),
				self.GetClientNumber( "starton" ) == 1,
			};
		}

		// function TOOL:GetAngle(trace)
		TOOL.GetAngleFn = ( self, trace ) => new Ang( 0, 0, 0 );

		// function TOOL:GetGhostMin( min, trace )
		TOOL.GetGhostMinFn = ( self, min, trace ) =>
		{
			if ( trace.Entity is { } e && e.IsWorld() ) return -8;
			return 0;
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

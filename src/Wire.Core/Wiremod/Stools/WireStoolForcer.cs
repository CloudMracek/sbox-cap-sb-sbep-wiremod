using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/forcer.lua, whole, in the order of the Lua file.

public static class WireStoolForcer
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics/Force" );
		var TOOL = WireToolSetup.open( "forcer", "Forcer", "gmod_wire_forcer", null, "Forcers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_forcer.name", "Forcer Tool (Wire)" );
			language.Add( "tool.wire_forcer.desc", "Spawns a forcer prop for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl = new()
		{
			["multiplier"] = "1",
			["length"] = "100",
			["beam"] = "1",
			["reaction"] = "0",
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_forcer"] = new[] { "Force#n", "Length#n", "ShowBeam#n", "Reaction#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "multiplier" ),
				self.GetClientNumber( "length" ),
				self.GetClientNumber( "beam" )==1,
				self.GetClientNumber( "reaction" )==1,
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		// function TOOL:GetGhostMin( min, trace )
		TOOL.GetGhostMinFn = ( self, min, trace ) =>
		{
			if ( self.GetModel() == "models/jaanus/wiretool/wiretool_grabber_forcer.mdl" )
				return min.Z + 20;
			else
				return min.Z;
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

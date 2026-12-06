using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/grabber.lua, whole, in the order of the Lua file.

public static class WireStoolGrabber
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics/Constraints" );
		var TOOL = WireToolSetup.open( "grabber", "Grabber", "gmod_wire_grabber", null, "Grabbers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_grabber.name", "Grabber Tool (Wire)" );
			language.Add( "tool.wire_grabber.desc", "Spawns a constant grabber prop for use with the wire system." );
			language.Add( "tool.wire_grabber.right_0", "Link grabber to a prop that'll also be welded for stability" );
			language.Add( "WireGrabberTool_Range", "Max Range:" );
			language.Add( "WireGrabberTool_Gravity", "Disable Gravity" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_grabber"] = new[] { "Range#n", "Gravity#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "Range" ),
				self.GetClientNumber( "Gravity" )!=0,
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_range.mdl",
			["Range"] = "100",
			["Gravity"] = "1",
		};

		WireToolSetup.SetupLinking( true, "prop" );

		// function TOOL:GetGhostMin( min )
		TOOL.GetGhostMinFn = ( self, min, trace ) =>
		{
			if ( self.GetModel() == "models/jaanus/wiretool/wiretool_grabber_forcer.mdl" )
				return min.Z + 20;
			return min.Z;
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/damage_detector.lua, whole, in the order of the Lua file.

public static class WireStoolDamageDetector
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection" );
		var TOOL = WireToolSetup.open( "damage_detector", "Damage Detector", "gmod_wire_damage_detector", null, "Damage Detectors" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_damage_detector.name", "Damage Detector Tool (Wire)" );
			language.Add( "Tool.wire_damage_detector.desc", "Spawns a damage detector for use with the wire system" );
			language.Add( "Tool.wire_damage_detector.includeconstrained", "Include Constrained Props" );

			WireToolSetup.setToolMenuIcon( "icon16/heart_delete.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
			["includeconstrained"] = "0",
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_damage_detector"] = new[] { "includeconstrained#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "includeconstrained" ),
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		WireToolSetup.SetupLinking();

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

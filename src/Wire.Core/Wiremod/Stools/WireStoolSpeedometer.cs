using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/speedometer.lua, whole, in the order of the Lua file.

public static class WireStoolSpeedometer
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection" );
		var TOOL = WireToolSetup.open( "speedometer", "Speedometer", "gmod_wire_speedometer", null, "Speedometers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_speedometer.name", "Speedometer Tool (Wire)" );
			language.Add( "tool.wire_speedometer.desc", "Spawns a speedometer for use with the wire system." );
			language.Add( "Tool_wire_speedometer_xyz_mode", "Split Outputs to X,Y,Z" );
			language.Add( "Tool_wire_speedometer_angvel", "Add Angular Velocity Outputs" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/webcam.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_speedometer"] = new[] { "z_only#n", "AngVel#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				tobool(self.GetClientNumber( "xyz_mode" )),
				tobool(self.GetClientNumber( "angvel" )),
			};
		}

		TOOL.ModelField = "models/jaanus/wiretool/wiretool_speed.mdl";
		TOOL.ClientConVarTbl = new()
		{
			["xyz_mode"] = "0",
			["angvel"] = "0",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

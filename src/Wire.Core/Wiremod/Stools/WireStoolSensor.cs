using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/sensor.lua, whole, in the order of the Lua file.

public static class WireStoolSensor
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection/Beacon" );
		var TOOL = WireToolSetup.open( "sensor", "Beacon Sensor", "gmod_wire_sensor", null, "Beacon Sensors" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_sensor.name", "Beacon Sensor Tool (Wire)" );
			language.Add( "Tool.wire_sensor.desc", "Returns distance and/or bearing to a beacon" );
			language.Add( "WireSensorTool_outdist", "Output distance" );
			language.Add( "WireSensorTool_outbrng", "Output bearing" );
			language.Add( "WireSensorTool_xyz_mode", "Output local position, relative to beacon" );
			language.Add( "WireSensorTool_gpscord", "Output world position ('split XYZ')" );
			language.Add( "WireSensorTool_direction_vector", "Output direction Vector" );
			language.Add( "WireSensorTool_direction_normalized", "Normalize direction Vector" );
			language.Add( "WireSensorTool_target_velocity", "Output target's velocity" );
			language.Add( "WireSensorTool_velocity_normalized", "Normalize velocity" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_sensor"] = new[] { "xyz_mode#n", "outdist#n", "outbrng#n", "gpscord#n", "direction_vector#n", "direction_normalized#n", "target_velocity#n", "velocity_normalized#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "xyz_mode" ) != 0,
				self.GetClientNumber( "outdist" ) != 0,
				self.GetClientNumber( "outbrng" ) != 0,
				self.GetClientNumber( "gpscord" ) != 0,
				self.GetClientNumber( "direction_vector" ) != 0,
				self.GetClientNumber( "direction_normalized" ) != 0,
				self.GetClientNumber( "target_velocity" ) != 0,
				self.GetClientNumber( "velocity_normalized" ) != 0,
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl["xyz_mode"] = "0";
		TOOL.ClientConVarTbl["outdist"] = "1";
		TOOL.ClientConVarTbl["outbrng"] = "0";
		TOOL.ClientConVarTbl["gpscord"] = "0";
		TOOL.ClientConVarTbl["direction_vector"] = "0";
		TOOL.ClientConVarTbl["direction_normalized"] = "0";
		TOOL.ClientConVarTbl["target_velocity"] = "0";
		TOOL.ClientConVarTbl["velocity_normalized"] = "0";

		TOOL.ModelField = "models/props_lab/huladoll.mdl";

		WireToolSetup.SetupLinking( true, "beacon" );

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

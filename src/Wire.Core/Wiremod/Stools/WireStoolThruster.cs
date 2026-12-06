using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/thruster.lua, whole, in the order of the Lua file.

public static class WireStoolThruster
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics/Force" );
		var TOOL = WireToolSetup.open( "thruster", "Thruster", "gmod_wire_thruster", null, "Thrusters" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_thruster.name", "Thruster Tool (Wire)" );
			language.Add( "tool.wire_thruster.desc", "Spawns a thruster for use with the wire system." );
			language.Add( "WireThrusterTool_Model", "Model:" );
			language.Add( "WireThrusterTool_force", "Force multiplier:" );
			language.Add( "WireThrusterTool_force_min", "Input threshold:" );
			language.Add( "WireThrusterTool_force_min.help", "If the input force is below this amount, the thruster will not fire." );
			language.Add( "WireThrusterTool_force_max", "Force maximum:" );
			language.Add( "WireThrusterTool_bidir", "Bi-directional" );
			language.Add( "WireThrusterTool_soundname", "Select sound" );
			language.Add( "WireThrusterTool_owater", "Works out of water" );
			language.Add( "WireThrusterTool_uwater", "Works under water" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		TOOL.ClientConVarTbl = new()
		{
			["force"] = "1500",
			["force_min"] = "0",
			["force_max"] = "10000",
			["model"] = "models/props_c17/lampShade001a.mdl",
			["bidir"] = "1",
			["soundname"] = "",
			["oweffect"] = "fire",
			["uweffect"] = "same",
			["owater"] = "1",
			["uwater"] = "1",
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_thruster"] = new[] { "force#n", "force_min#n", "force_max#n", "oweffect", "uweffect", "owater#n", "uwater#n", "bidir#n", "soundname" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "force" ),
				self.GetClientNumber( "force_min" ),
				self.GetClientNumber( "force_max" ),
				self.GetClientInfo( "oweffect" ),
				self.GetClientInfo( "uweffect" ),
				self.GetClientNumber( "owater" ) != 0,
				self.GetClientNumber( "uwater" ) != 0,
				self.GetClientNumber( "bidir" ) != 0,
				self.GetClientInfo( "soundname" ),
			};
		}

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		// Allow some custom models for thrusters
		list.Set( "ThrusterModels", "models/props_junk/garbage_metalcan001a.mdl", new Dictionary<string, object?>() );
		list.Set( "ThrusterModels", "models/jaanus/thruster_flat.mdl", new Dictionary<string, object?>() );
		list.Set( "ThrusterModels", "models/fasteroid/computerfan.mdl", new Dictionary<string, object?>() );
		list.Set( "ThrusterModels", "models/jaanus/wiretool/wiretool_speed.mdl", new Dictionary<string, object?>() );

		return WireToolSetup.close();
	}
}

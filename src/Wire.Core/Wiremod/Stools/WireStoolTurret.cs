using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/turret.lua, whole, in the order of the Lua file.

public static class WireStoolTurret
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Other" );
		var TOOL = WireToolSetup.open( "turret", "Turret", "gmod_wire_turret", null, "Turrets" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_turret.name", "Turret" );
			language.Add( "tool.wire_turret.desc", "Spawns a turret for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/gun.png" );
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.GhostAngleField = new Ang( -90, 0, 0 );
		TOOL.GetGhostMinFn = ( self, min, trace ) => -2; // TOOL.GetGhostMin = function() return -2 end

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_turret"] = new[] { "delay#n", "damage#n", "force#n", "sound", "numbullets#n", "spread#n", "tracer", "tracernum#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "delay" ),
				self.GetClientNumber( "damage" ),
				self.GetClientNumber( "force" ),
				self.GetClientInfo( "sound" ),
				self.GetClientNumber( "numbullets" ),
				self.GetClientNumber( "spread" ),
				self.GetClientInfo( "tracer" ),
				self.GetClientNumber( "tracernum" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["delay"] = "0.05",
			["force"] = "1",
			["sound"] = "",
			["damage"] = "10",
			["spread"] = "0",
			["numbullets"] = "1",
			["automatic"] = "1",
			["tracer"] = "Tracer",
			["tracernum"] = "1",
			["model"] = "models/weapons/w_smg1.mdl",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

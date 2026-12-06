using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/target_finder.lua, whole, in the order of the Lua file.

public static class WireStoolTargetFinder
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection/Beacon" );
		var TOOL = WireToolSetup.open( "target_finder", "Target Finder", "gmod_wire_target_finder", null, "Target Finders" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_target_finder.name", "Target Finder Beacon Tool (Wire)" );
			language.Add( "Tool.wire_target_finder.desc", "Spawns a target finder beacon for use with the wire system." );

			language.Add( "WireTargetFinderTool_minrange", "Minimum Range:" );
			language.Add( "WireTargetFinderTool_maxrange", "Maximum Range:" );
			language.Add( "WireTargetFinderTool_maxtargets", "Maximum number of targets to track:" );
			language.Add( "WireTargetFinderTool_MaxBogeys", "Max number of bogeys (closest):" );
			language.Add( "WireTargetFinderTool_MaxBogeys_desc", "Set to 0 for all within range, this needs to be atleast as many as Max Targets." );
			language.Add( "WireTargetFinderTool_players", "Target players" );
			language.Add( "WireTargetFinderTool_notowner", "Do not target owner" );
			language.Add( "WireTargetFinderTool_notownersstuff", "Do not target owner's stuff" );
			language.Add( "WireTargetFinderTool_npcs", "Target NPCs" );
			language.Add( "WireTargetFinderTool_npcname", "NPC(s) Filter:" );
			language.Add( "WireTargetFinderTool_beacons", "Target Locators" );
			language.Add( "WireTargetFinderTool_hoverballs", "Target Hoverballs" );
			language.Add( "WireTargetFinderTool_thrusters", "Target Thrusters" );
			language.Add( "WireTargetFinderTool_props", "Target Props" );
			language.Add( "WireTargetFinderTool_propmodel", "Prop Model(s) Filter:" );
			language.Add( "WireTargetFinderTool_vehicles", "Target Vehicles" );
			language.Add( "WireTargetFinderTool_rpgs", "Target RPGs" );
			language.Add( "WireTargetFinderTool_PaintTarget", "Paint Target" );
			language.Add( "WireTargetFinderTool_PaintTarget_desc", "Paints currently selected target(s)." );
			language.Add( "WireTargetFinderTool_casesen", "Case Sensitive" );
			language.Add( "WireTargetFinderTool_playername", "Name(s) Filter:" );
			language.Add( "WireTargetFinderTool_entity", "Entity Name(s):" );
			language.Add( "WireTargetFinderTool_steamname", "SteamID(s) Filter:" );
			language.Add( "WireTargetFinderTool_colorcheck", "Color Filter" );
			language.Add( "WireTargetFinderTool_colortarget", "Color Target/Skip" );
			language.Add( "WireTargetFinderTool_pcolR", "Red:" );
			language.Add( "WireTargetFinderTool_pcolG", "Green:" );
			language.Add( "WireTargetFinderTool_pcolB", "Blue:" );
			language.Add( "WireTargetFinderTool_pcolA", "Alpha:" );
			language.Add( "WireTargetFinderTool_checkbuddylist", "Check Propprotection Buddy List (EXPERIMENTAL!)" );
			language.Add( "WireTargetFinderTool_onbuddylist", "Target Only Buddys (EXPERIMENTAL!)" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			// GAP: the stool file loads once without a world; the convar belongs to a world (the device reads it with the same default)
			if ( GmodWorld.CurrentOrNull != null ) CreateConVar( "wire_target_finders_maxtargets", "10" ); // CreateConVar("wire_target_finders_maxtargets",10)
			if ( GmodWorld.CurrentOrNull != null ) CreateConVar( "wire_target_finders_maxbogeys", "30" ); // CreateConVar("wire_target_finders_maxbogeys",30)
			WireToolArgs.Names["gmod_wire_target_finder"] = new[] { "range#n", "players#n", "npcs#n", "npcname", "beacons#n", "hoverballs#n", "thrusters#n", "props#n", "propmodel", "vehicles#n", "playername", "casesen#n", "rpgs#n", "painttarget#n", "minrange#n", "maxtargets#n", "maxbogeys#n", "notargetowner#n", "entity", "notownersstuff#n", "steamname", "colorcheck#n", "colortarget#n", "pcolR#n", "pcolG#n", "pcolB#n", "pcolA#n", "checkbuddylist#n", "onbuddylist#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "maxrange" ),
				self.GetClientNumber( "players" ) != 0,
				self.GetClientNumber( "npcs" ) != 0,
				self.GetClientInfo( "npcname" ),
				self.GetClientNumber( "beacons" ) != 0,
				self.GetClientNumber( "hoverballs" ) != 0,
				self.GetClientNumber( "thrusters" ) != 0,
				self.GetClientNumber( "props" ) != 0,
				self.GetClientInfo( "propmodel" ),
				self.GetClientNumber( "vehicles" ) != 0,
				self.GetClientInfo( "playername" ),
				self.GetClientNumber( "casesen" ) != 0,
				self.GetClientNumber( "rpgs" ) != 0,
				self.GetClientNumber( "painttarget" ) != 0,
				self.GetClientNumber( "minrange" ),
				self.GetClientNumber( "maxtargets" ),
				self.GetClientNumber( "maxbogeys" ),
				self.GetClientNumber( "notargetowner" ) != 0,
				self.GetClientInfo( "entityfil" ),
				self.GetClientNumber( "notownersstuff" ) != 0,
				self.GetClientInfo( "steamname" ),
				self.GetClientNumber( "colorcheck" ) != 0,
				self.GetClientNumber( "colortarget" ) != 0,
				self.GetClientNumber( "pcolR" ),
				self.GetClientNumber( "pcolG" ),
				self.GetClientNumber( "pcolB" ),
				self.GetClientNumber( "pcolA" ),
				self.GetClientNumber( "checkbuddylist" ) != 0,
				self.GetClientNumber( "onbuddylist" ) != 0,
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/beer/wiremod/targetfinder.mdl",
			["modelsize"] = "",
			["minrange"] = "1",
			["maxrange"] = "1000",
			["players"] = "0",
			["npcs"] = "1",
			["npcname"] = "",
			["beacons"] = "0",
			["hoverballs"] = "0",
			["thrusters"] = "0",
			["props"] = "0",
			["propmodel"] = "",
			["vehicles"] = "0",
			["playername"] = "",
			["steamname"] = "",
			["colorcheck"] = "0",
			["colortarget"] = "0",
			["pcolR"] = "255",
			["pcolG"] = "255",
			["pcolB"] = "255",
			["pcolA"] = "255",
			["casesen"] = "0",
			["rpgs"] = "0",
			["painttarget"] = "1",
			["maxtargets"] = "1",
			["maxbogeys"] = "1",
			["notargetowner"] = "0",
			["notownersstuff"] = "0",
			["entityfil"] = "",
			["checkbuddylist"] = "0",
			["onbuddylist"] = "0",
		};

		// function TOOL:Reload(trace)
		TOOL.ReloadFn = ( self, trace ) =>
		{
			if ( trace.Entity is { IsValid: true } e )
			{
				self.Env.SetConVar( "wire_target_finder_entityfil", e.ClassName ); // WireLib.SetConvar(self:GetOwner(), ..., trace.Entity:GetClass())
			}
			else
			{
				self.Env.SetConVar( "wire_target_finder_entityfil", "" );
			}
			return true;
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

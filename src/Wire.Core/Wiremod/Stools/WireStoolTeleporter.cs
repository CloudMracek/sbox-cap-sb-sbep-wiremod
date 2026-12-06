using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/teleporter.lua, whole, in the order of the Lua file.

public static class WireStoolTeleporter
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics" );
		var TOOL = WireToolSetup.open( "teleporter", "Teleporter", "gmod_wire_teleporter", null, "Teleporters" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_teleporter.name", "Teleporter Tool" );
			language.Add( "Tool.wire_teleporter.desc", "Spawns a Wire Teleporter" );
			language.Add( "Tool.wire_teleporter.effects", "Toggle effects" );
			language.Add( "Tool.wire_teleporter.sounds", "Toggle sounds (Also has an input)" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ), ( "reload", 0, "Copy model" ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 3 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_c17/utilityconducter001.mdl",
			["sounds"] = "1",
			["effects"] = "1",
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_teleporter"] = new[] { "UseSounds#n", "UseEffects#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "sounds" ) != 0,
				self.GetClientNumber( "effects" ) != 0,
			};
		}
		else
		{
			// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)
		}

		// function TOOL:Reload( trace )
		TOOL.ReloadFn = ( self, trace ) =>
		{
			if ( trace.Entity is not { IsValid: true } ) return false; // if not IsValid(trace.Entity) then return end
			if ( WireToolSetup.IsClient )
			{
				RunConsoleCommand( "wire_teleporter_model", trace.Entity.GetModel() );
			}
			else
			{
				self.GetOwner().ChatPrint( "Teleporter model set to: " + trace.Entity.GetModel() );
			}
			return true;
		};

		return WireToolSetup.close();
	}
}

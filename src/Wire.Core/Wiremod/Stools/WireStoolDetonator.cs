using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/detonator.lua, whole, in the order of the Lua file.

public static class WireStoolDetonator
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics" );
		var TOOL = WireToolSetup.open( "detonator", "Detonator", "gmod_wire_detonator", null, "Detonators" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_detonator.name", "Detonator Tool (Wire)" );
			language.Add( "tool.wire_detonator.desc", "Spawns a Detonator for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/bomb.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_detonator"] = new[] { "damage#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "damage" ),
			};

			// function TOOL:MakeEnt(ply, model, Ang, trace)
			TOOL.MakeEntFn = ( self, model, Ang, trace ) =>
			{
				var ent = self.BaseMakeEnt( model, Ang, trace ); // WireToolObj.MakeEnt(self, ply, model, Ang, trace )
				if ( ent != null && self.Env.LookupDevice( ent ) is WireDetonator d ) d.Target = trace.Entity; // ent.target = trace.Entity
				return ent;
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["damage"] = "1",
			["model"] = "models/props_combine/breenclock.mdl",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

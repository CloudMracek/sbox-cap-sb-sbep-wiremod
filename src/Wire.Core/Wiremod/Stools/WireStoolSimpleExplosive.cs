using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/simple_explosive.lua, whole, in the order of the Lua file.

public static class WireStoolSimpleExplosive
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics" );
		var TOOL = WireToolSetup.open( "simple_explosive", "Explosives (Simple)", "gmod_wire_simple_explosive", null, "Simple Explosives" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_simple_explosive.name", "Simple Wired Explosives Tool" );
			language.Add( "tool.wire_simple_explosive.desc", "Creates a simple explosives for wire system." );
			language.Add( "Tool.simple_explosive.model", "Model:" );
			language.Add( "Tool.simple_explosive.trigger", "Trigger value:" );
			language.Add( "Tool.simple_explosive.damage", "Damage:" );
			language.Add( "Tool.simple_explosive.removeafter", "Remove on explosion" );
			language.Add( "Tool.simple_explosive.radius", "Blast radius:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ), ( "reload", 0, "Copy model" ) };

			WireToolSetup.setToolMenuIcon( "icon16/bomb.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_simple_explosive"] = new[] { "key#n", "damage#n", "removeafter#n", "radius#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "trigger" ),
				self.GetClientNumber( "damage" ),
				self.GetClientNumber( "removeafter" )==1,
				self.GetClientNumber( "radius" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_c17/oildrum001_explosive.mdl",
			["modelman"] = "",
			["trigger"] = "1",
			["damage"] = "200",
			["radius"] = "300",
			["removeafter"] = "0",
		};
		TOOL.ReloadSetsModelField = true;

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

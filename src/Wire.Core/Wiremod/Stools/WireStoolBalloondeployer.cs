using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/balloondeployer.lua, whole, in the order of the Lua file.

public static class WireStoolBalloondeployer
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics" );
		var TOOL = WireToolSetup.open( "balloondeployer", "Balloon Deployer", "gmod_wire_balloondeployer", null, "Balloon Deployers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_balloondeployer.name", "Balloon Deployer Tool (Wire)" );
			language.Add( "tool.wire_balloondeployer.desc", "Spawns a balloon deployer for use with the wire system." );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 5 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_balloondeployer"] = new[] { "Force#n", "Length#n", "Weld#n", "Popable#n", "BallonType#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "force" ),
				self.GetClientNumber( "length" ),
				self.GetClientBool( "weld" ),
				self.GetClientBool( "popable" ),
				self.GetClientNumber( "ballontype" ),
				self.GetClientInfo( "model" ),
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["force"] = "500",
			["length"] = "64",
			["weld"] = "0",
			["popable"] = "1",
			["ballontype"] = "1",
			["model"] = "models/props_junk/propanecanister001a.mdl",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

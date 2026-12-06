using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/data_transferer.lua, whole, in the order of the Lua file.

public static class WireStoolDataTransferer
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Memory" );
		var TOOL = WireToolSetup.open( "data_transferer", "Transferer", "gmod_wire_data_transferer", null, "Transferers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_data_transferer.name", "Data Transferer Tool (Wire)" );
			language.Add( "Tool.wire_data_transferer.desc", "Spawns a data transferer." );
			language.Add( "WireDataTransfererTool_data_transferer", "Data Transferer:" );
			language.Add( "WireDataTransfererTool_Range", "Max Range:" );
			language.Add( "WireDataTransfererTool_DefaultZero", "Default To Zero" );
			language.Add( "WireDataTransfererTool_IgnoreZero", "Ignore Zero" );
			language.Add( "WireDataTransfererTool_Model", "Choose a Model:" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_data_transferer"] = new[] { "Range#n", "DefaultZero#n", "IgnoreZero#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "Range" ),
				self.GetClientNumber( "DefaultZero" ) != 0,
				self.GetClientNumber( "IgnoreZero" ) != 0,
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl = new()
		{
			["Model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
			["Range"] = "25000",
			["DefaultZero"] = "0",
			["IgnoreZero"] = "0",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/ranger.lua, whole, in the order of the Lua file.

public static class WireStoolRanger
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection" );
		var TOOL = WireToolSetup.open( "ranger", "Ranger", "gmod_wire_ranger", null, "Rangers" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_ranger.name", "Ranger Tool (Wire)" );
			language.Add( "Tool.wire_ranger.desc", "Spawns a ranger for use with the wire system." );
			language.Add( "Tool.wire_ranger.range", "Range:" );
			language.Add( "Tool.wire_ranger.default_zero", "Default to zero" );
			language.Add( "Tool.wire_ranger.show_beam", "Show Beam" );
			language.Add( "Tool.wire_ranger.ignore_world", "Ignore world" );
			language.Add( "Tool.wire_ranger.trace_water", "Hit water" );
			language.Add( "Tool.wire_ranger.out_dist", "Output Distance" );
			language.Add( "Tool.wire_ranger.out_pos", "Output Position" );
			language.Add( "Tool.wire_ranger.out_vel", "Output Velocity" );
			language.Add( "Tool.wire_ranger.out_ang", "Output Angle" );
			language.Add( "Tool.wire_ranger.out_col", "Output Color" );
			language.Add( "Tool.wire_ranger.out_val", "Output Value" );
			language.Add( "Tool.wire_ranger.out_sid", "Output SteamID(number)" );
			language.Add( "Tool.wire_ranger.out_uid", "Output UniqueID" );
			language.Add( "Tool.wire_ranger.out_eid", "Output Entity+EntID" );
			language.Add( "Tool.wire_ranger.out_hnrm", "Output HitNormal" );
			language.Add( "Tool.wire_ranger.hires", "High Resolution" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/webcam.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 10 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_ranger"] = new[] { "range#n", "default_zero#n", "show_beam#n", "ignore_world#n", "trace_water#n", "out_dist#n", "out_pos#n", "out_vel#n", "out_ang#n", "out_col#n", "out_val#n", "out_sid#n", "out_uid#n", "out_eid#n", "out_hnrm#n", "hires#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "range" ),
				self.GetClientNumber( "default_zero" )!=0,
				self.GetClientNumber( "show_beam" )!=0,
				self.GetClientNumber( "ignore_world" )!=0,
				self.GetClientNumber( "trace_water" )!=0,
				self.GetClientNumber( "out_dist" )!=0,
				self.GetClientNumber( "out_pos" )!=0,
				self.GetClientNumber( "out_vel" )!=0,
				self.GetClientNumber( "out_ang" )!=0,
				self.GetClientNumber( "out_col" )!=0,
				self.GetClientNumber( "out_val" )!=0,
				self.GetClientNumber( "out_sid" )!=0,
				self.GetClientNumber( "out_uid" )!=0,
				self.GetClientNumber( "out_eid" )!=0,
				self.GetClientNumber( "out_hnrm" )!=0,
				self.GetClientNumber( "hires" )!=0,
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_range.mdl",
			["range"] = "1500",
			["default_zero"] = "1",
			["show_beam"] = "1",
			["ignore_world"] = "0",
			["trace_water"] = "0",
			["out_dist"] = "1",
			["out_pos"] = "0",
			["out_vel"] = "0",
			["out_ang"] = "0",
			["out_col"] = "0",
			["out_val"] = "0",
			["out_sid"] = "0",
			["out_uid"] = "0",
			["out_eid"] = "0",
			["out_hnrm"] = "0",
			["hires"] = "0",
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

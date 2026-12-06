using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/hologrid.lua, whole, in the order of the Lua file.

public static class WireStoolHologrid
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Holographic" );
		var TOOL = WireToolSetup.open( "hologrid", "HoloGrid", "gmod_wire_hologrid", null, "HoloGrids" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_hologrid.name", "Holographic Grid Tool (Wire)" );
			language.Add( "tool.wire_hologrid.desc", "The grid to aid in holographic projections" );
			language.Add( "Tool_wire_hologrid_usegps", "Use GPS coordinates" );

			TOOL.Information = new() { ( "left_0", 0, "Create grid" ), ( "right_0", 0, "Link HoloGrid with HoloEmitter or reference entity" ), ( "reload_0", 0, "Unlink HoloEmitter or HoloGrid" ), ( "right_1", 1, "Select the HoloGrid to link to" ) };

			WireToolSetup.setToolMenuIcon( "icon16/wand.png" );
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_hologrid"] = new[] { "usegps#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "usegps" )!=0,
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
			["usegps"] = "0",
		};

		IGameEntity? Target = null; // self.Target
		// function TOOL:RightClick( trace )
		TOOL.RightClickFn = ( self, trace ) =>
		{
			if ( WireToolSetup.IsClient ) return true;

			var ent = trace.Entity;
			if ( self.GetStage() == 0 )
			{
				if ( ent != null && ent.ClassName == "gmod_wire_holoemitter" )
				{
					Target = ent;
					self.SetStage( 1 );
				}
				else
				{
					self.GetOwner().ChatPrint( "That's not a holoemitter." );
					return false;
				}
			}
			else
			{
				var dev = self.Env.LookupDevice( Target! ) as WireHoloEmitter; // self.Target:UnLink() / :Link(ent) on the typed device
				if ( ent == null || ReferenceEquals( Target, ent ) || (Target != null && Target.EntIndex == ent.EntIndex) || ent.IsWorld() )
				{
					self.GetOwner().ChatPrint( "Holoemitter unlinked." );
					dev?.UnLink();
					self.SetStage( 0 );
					return true;
				}
				dev?.Link( ent );
				self.SetStage( 0 );
				self.GetOwner().ChatPrint( "Holoemitter linked to entity (" + ent + ")" );
			}

			return true;
		};

		// function TOOL.Reload(trace): defined with a dot, so its first line `self.Linked = nil` indexes the global self (nil) and raises a Lua error:
		// the reload never gets further than that and does nothing.
		TOOL.ReloadFn = ( self, trace ) => false;

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

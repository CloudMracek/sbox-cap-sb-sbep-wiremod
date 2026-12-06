using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/waypoint.lua, whole, in the order of the Lua file.

public static class WireStoolWaypoint
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Detection/Beacon" );
		var TOOL = WireToolSetup.open( "waypoint", "Waypoint", "gmod_wire_waypoint", null, "Waypoints" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_waypoint.name", "Waypoint Beacon Tool (Wire)" );
			language.Add( "Tool.wire_waypoint.desc", "Spawns a waypoint beacon for use with the wire system." );
			language.Add( "WireWaypointTool_range", "Range:" );
			language.Add( "WireWaypointTool_alink", "Auto-link previous" );
			TOOL.Information = new() { ( "left_0", 0, "Create/Update " + TOOL.Name ), ( "right_0", 0, "Link to next waypoint" ), ( "reload_0", 0, "Remove link to next waypoint" ), ( "left_1", 1, "Select waypoint to go to after this one" ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 30 );

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/props_lab/powerbox02d.mdl",
			["range"] = "150",
			["alink"] = "0",
			["createflat"] = "1",
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_waypoint"] = new[] { "range#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "range" ),
			};
		}

		GmodWireWaypoint? SrcWaypoint = null; // self.SrcWaypoint
		IGameEntity? OldWaypoint = null; // self.OldWaypoint
		// The translated waypoint standing on the engine entity (GAP: the typed device layer)
		GmodWireWaypoint? Wp( WireToolObj self, IGameEntity? e ) => e != null && self.Env.LookupDevice( e ) is WireEntDevice { Scripted: GmodWireWaypoint w } ? w : null;
		bool IsWaypoint( IGameEntity? e ) => e is { IsValid: true } && e.ClassName == "gmod_wire_waypoint";

		// function TOOL:LeftClick(trace)
		TOOL.LeftClickFn = ( self, trace ) =>
		{
			// if (not trace.HitPos) then return false end
			if ( trace.Entity is { } pe && pe.IsPlayer() ) return false;
			if ( WireToolSetup.IsClient ) return true;
			if ( !self.Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;

			if ( self.GetStage() == 1 )
			{
				self.SetStage( 0 );

				if ( IsWaypoint( trace.Entity ) && SrcWaypoint is { } src && src.IsValid() )
				{
					src.SetNextWaypoint( Wp( self, trace.Entity ) );
					SrcWaypoint = null;

					return true;
				}

				SrcWaypoint = null;

				return false; // return (nil)
			}

			var ent = self.CallBaseLeftClick_Make( trace ); // self:LeftClick_Make( trace, ply )
			if ( ent.IsTrue ) return true; // isbool(ent) then return ent
			if ( ent.Entity == null ) return false;
			var ret = self.CallBaseLeftClick_PostMake( ent, trace );

			// Auto-link (itsbth)
			if ( OldWaypoint is { IsValid: true } && self.GetClientNumber( "alink" ) == 1 )
			{
				Wp( self, OldWaypoint )?.SetNextWaypoint( Wp( self, ent.Entity ) );
			}
			OldWaypoint = ent.Entity;

			return ret;
		};

		// function TOOL:RightClick(trace)
		TOOL.RightClickFn = ( self, trace ) =>
		{
			if ( self.GetStage() == 0 && IsWaypoint( trace.Entity ) )
			{
				SrcWaypoint = Wp( self, trace.Entity );
				self.SetStage( 1 );

				return true;
			}

			return TOOL.LeftClickFn!( self, trace ); // self:LeftClick(trace)
		};

		// function TOOL:Reload(trace)
		TOOL.ReloadFn = ( self, trace ) =>
		{
			if ( self.GetStage() != 0 ) return false;

			if ( IsWaypoint( trace.Entity ) )
			{
				if ( !WireToolSetup.IsClient )
				{
					Wp( self, trace.Entity )?.SetNextWaypoint( null ); // trace.Entity:SetNextWaypoint(NULL)
				}

				return true;
			}
			return false; // (no return value)
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

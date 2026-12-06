using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/cd_ray.lua, whole, in the order of the Lua file.

public static class WireStoolCdRay
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Memory" );
		var TOOL = WireToolSetup.open( "cd_ray", "CD Ray", "gmod_wire_cd_ray", null, "CD Rays" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_cd_ray.name", "CD Ray Tool (Wire)" );
			language.Add( "Tool.wire_cd_ray.desc", "Spawns a CD Ray." );
			language.Add( "WireCDRayTool_cd_ray", "CD Ray:" );
			language.Add( "sboxlimit_wire_cd_rays", "You've hit CD Rays limit!" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ), ( "right", 0, "Create CD lock (to keep CD in same spot)" ) };
		}

		WireToolSetup.BaseLang();

		if ( !WireToolSetup.IsClient )
		{
			// GAP: the stool file loads once without a world; the convar belongs to a world (CheckLimit reads it with the same default)
			if ( GmodWorld.CurrentOrNull != null ) CreateConVar( "sbox_maxwire_cd_rays", "20" ); // CreateConVar('sbox_maxwire_cd_rays', 20)
			if ( GmodWorld.CurrentOrNull != null ) CreateConVar( "sbox_maxwire_cd_locks", "20" ); // CreateConVar('sbox_maxwire_cd_locks', 20)
		}

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_beamcaster.mdl";
		TOOL.ClientConVarTbl["lockmodel"] = "models/venompapa/wirecdlock.mdl";
		TOOL.ClientConVarTbl["Range"] = "64";
		TOOL.ClientConVarTbl["DefaultZero"] = "0";

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_cd_ray"] = new[] { "Range#n", "DefaultZero#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "Range" ),
				self.GetClientNumber( "DefaultZero" ) != 0,
			};

			// Uses default WireToolObj:MakeEnt's WireLib.MakeWireEnt function
		}


		// function TOOL:RightClick(trace)
		TOOL.RightClickFn = ( self, trace ) =>
		{
			// if (not trace.HitPos) then return false end
			if ( trace.Entity is { } pe && pe.IsPlayer() ) return false;
			if ( WireToolSetup.IsClient ) return true;

			var env = self.Env;
			var ply = self.GetOwner();

			if ( trace.Entity is { IsValid: true } te && te.ClassName == "gmod_wire_cd_lock" )
			{
				return true;
			}

			if ( !env.CheckLimit( "wire_cd_locks" ) ) return false; // self:GetSWEP():CheckLimit( "wire_cd_locks" )

			var Ang = SourceMath.VectorAngles( trace.HitNormal ); // trace.HitNormal:Angle()
			Ang = Ang with { P = Ang.P + 90 };

			var range = self.GetClientNumber( "Range" );
			var defZero = self.GetClientNumber( "DefaultZero" ) != 0;
			var model = self.GetClientInfo( "lockmodel" );

			if ( !env.IsValidModel( model ) ) return false; // not util.IsValidModel( model ) or not util.IsValidProp( model ) then return end

			var wire_cd_lock = env.MakeWireEnt( "gmod_wire_cd_lock", trace.HitPos, Ang, model, new Dictionary<string, object>() );
			if ( wire_cd_lock == null ) return false;

			var min = env.ObbMins( wire_cd_lock );
			env.SetPos( wire_cd_lock, trace.HitPos - trace.HitNormal * min.Z );

			var @const = env.Weld( wire_cd_lock, trace.Entity, (int)trace.PhysicsBone, false ); // WireLib.Weld(wire_cd_lock, trace.Entity, trace.PhysicsBone, true): the Lua true is DOR; Env.Weld takes AllowWorldWeld, which is nil here

			var undo = new List<object> { wire_cd_lock }; // undo.Create("Wire Data CD Locky") / AddEntity / SetPlayer
			if ( @const != null ) undo.Add( @const );
			env.Undo( "Wire Data CD Locky", undo );

			env.AddCleanup( "wire_cd_locks", wire_cd_lock );
			if ( @const != null ) env.AddCleanupConstraint( "wire_cd_locks", @const );

			return true;
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}

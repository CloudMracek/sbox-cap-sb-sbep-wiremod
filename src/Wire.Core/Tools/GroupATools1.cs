using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>Shared helpers of the group A tool files.</summary>
static class GroupAHelp
{
	/// <summary>math.Clamp(v, lo, hi).</summary>
	public static double Clamp( double v, double lo, double hi ) => Math.Min( Math.Max( v, lo ), hi );
}







/// <summary>wire_cd_disk (lua/wire/stools/cd_disk.lua)</summary>
public sealed class CdDiskTool : WireTool
{
	public override string ToolName => "cd_disk";
	public override string DisplayName => "CD Disk";
	public override string WireClass => "gmod_wire_cd_disk";
	public override string PluralName => "CD Disks";
	public override string Category => "Memory";
	public override string? RightHelp => "Change model";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/venompapa/wirecd_medium.mdl", ["skin"] = "0", ["precision"] = "4", ["iradius"] = "10",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Precision"] = Num( "precision" ), ["IRadius"] = Num( "iradius" ), ["Skin"] = Num( "skin" ),
	};

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { IsValid: true } e && e.ClassName == "prop_physics" )
		{
			Env.SetConVar( "wire_cd_disk_model", e.GetModel() );
			Env.SetConVar( "wire_cd_disk_skin", Lua.Num( e.GetSkin() ) );
		}
		return true;
	}
}

/// <summary>wire_cd_ray (lua/wire/stools/cd_ray.lua): the right click makes a gmod_wire_cd_lock.</summary>
public sealed class CdRayTool : WireTool
{
	public override string ToolName => "cd_ray";
	public override string DisplayName => "CD Ray";
	public override string WireClass => "gmod_wire_cd_ray";
	public override string PluralName => "CD Rays";
	public override string Category => "Memory";
	// no SetupMax: MaxLimitName is the tool's default (Mode .. "s"), the convars are created by the file
	public override string MaxLimitName => Mode + "s";
	public override string? RightHelp => "Create CD lock (to keep CD in same spot)";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_beamcaster.mdl", ["lockmodel"] = "models/venompapa/wirecdlock.mdl", ["Range"] = "64", ["DefaultZero"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Range"] = Num( "Range" ), ["DefaultZero"] = Num( "DefaultZero" ) != 0,
	};

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { } p && p.IsPlayer() ) return false;
		if ( trace.Entity is { IsValid: true } e && e.ClassName == "gmod_wire_cd_lock" ) return true;
		if ( !Env.CheckLimit( "wire_cd_locks" ) ) return false;
		var ang = SourceMath.VectorAngles( trace.HitNormal );
		ang = ang with { P = ang.P + 90 };
		var model = Info( "lockmodel" );
		if ( !Env.IsValidModel( model ) ) return false;
		var lockEnt = Env.MakeWireEnt( "gmod_wire_cd_lock", trace.HitPos, ang, model, NoSettings );
		if ( lockEnt == null ) return false;
		Env.SetPos( lockEnt, trace.HitPos - trace.HitNormal * Env.ObbMins( lockEnt ).Z );
		var weld = Env.Weld( lockEnt, trace.Entity, (int)trace.PhysicsBone, false );
		var undo = new List<object> { lockEnt };
		if ( weld != null ) undo.Add( weld );
		Env.Undo( "Wire Data CD Locky", undo );
		Env.AddCleanup( "wire_cd_locks", lockEnt );
		return true;
	}
}





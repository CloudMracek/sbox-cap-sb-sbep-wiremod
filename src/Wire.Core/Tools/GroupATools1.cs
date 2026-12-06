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






using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/startup_tool.lua</summary>
public sealed class StartupTool : RdLinkTool
{
	public override string ToolName => "startup_tool";

	public StartupTool()
	{
		// include("caf/core/shared/tool_manifest.lua"): ToolManifest (Space/Caf/ToolManifest.cs) is loaded by ToolsGroupSpace
		// TOOL = ToolObj:Create()
		Category_ = "CAF";
		// TOOL.Mode = "startup_tool" (ToolName)
		Name = "CAF Tools Startup";
		Command = null;
		ConfigName = null;
		AddToMenu = false;
		SetTab();
	}

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		if ( CLIENT ) return true;

		//for something else

		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		if ( CLIENT ) return true;

		//for something else

		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		if ( CLIENT ) return true;

		//for something else

		return true;
	}
}

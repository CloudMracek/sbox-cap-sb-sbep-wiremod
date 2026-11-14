using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/rd3_resdebug.lua</summary>
public sealed class RdResDebugTool : RdLinkTool
{
	public override string ToolName => "rd3_resdebug";

	public RdResDebugTool()
	{
		Category_ = "Resource Distribution"; // TOOL.Category
		// TOOL.Mode = "rd3_resdebug" (ToolName)
		Name = "Res. Debuger";
		Command = null;
		ConfigName = null;
		SetTab(); // if (CLIENT and GetConVarNumber("CAF_UseTab") == 1) then TOOL.Tab = "Custom Addon Framework" end

		if ( CLIENT )
		{
			LanguageAdd( "tool.rd3_resdebug.name", "RD Resource Debuger" );
			LanguageAdd( "tool.rd3_resdebug.desc", "Spams the ent's resource table to the console, Left Click = serverside, Right click = Clientside" );
			LanguageAdd( "tool.rd3_resdebug.0", "Click an RD3 Ent" );
		}
	}

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		if ( CLIENT ) return true; // GAP: CLIENT is false in the shim, the tool object runs on the server
		RDAddon.PrintDebug( E( trace.Entity ) ); // CAF.GetAddon("Resource Distribution").PrintDebug(trace.Entity)
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		if ( SERVER ) return true; // (SERVER or not IsFirstTimePredicted()): the clientside print runs in the client
		RDAddon.PrintDebug( E( trace.Entity ) );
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

using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>lua/caf/core/client/cl_tab.lua: Custom Addon Framework Tab Module and Tool Helper.</summary>
public static class ClTab
{
	//
	//	Custom Addon Framework Tab Module and Tool Helper
	//

	/// <summary>The include of caf/core/client/cl_tab.lua.</summary>
	public static void Include( CAF2 caf )
	{
		// include("caf/core/shared/caf_tools.lua"): the static class CafTools (Space/Caf), there is nothing to load.

		usetab = CreateClientConVar( "CAF_UseTab", "1", true, false );

		hook.Add( "AddToolMenuTabs", "CAFTab", a => { CAFTab(); return null; } );

		// function CAF_BuildCPanel(cp, toolname, listname, custom): a global of the Lua, caf_tools.lua's TOOL.BuildCPanel calls it
		CafTools.CAF_BuildCPanel = CAF_BuildCPanel;
	}

	static ConVar usetab = null!; // local usetab = CreateClientConVar("CAF_UseTab", "1", true, false)

	static void CAFTab()
	{
		if ( usetab.GetBool() )
		{
			spawnmenu.AddToolTab( "Custom Addon Framework", "CAF" );
		}
	}

	public static void CAF_BuildCPanel( ToolPanel cp, string toolname, string listname, object? custom )
	{
		cp.AddControl( "CheckBox", new() { ["Label"] = "Don't Weld", ["Command"] = toolname + "_DontWeld" } );
		cp.AddControl( "CheckBox", new() { ["Label"] = "Allow welding to world", ["Command"] = toolname + "_AllowWorldWeld" } );
		cp.AddControl( "CheckBox", new() { ["Label"] = "Make Frozen", ["Command"] = toolname + "_Frozen" } );
		var ListControl = vgui.Create( "CAFControl" );
		cp.AddPanel( ListControl );
		((CAFControl)ListControl).SetList( toolname, listname );
	}
}

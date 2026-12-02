using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Tools;

namespace Wire.Menu;

/// <summary>
/// The Spacebuild tool tabs of the Q menu, where the stools put themselves with TOOL.Tab:
/// "Spacebuild" (the SBEP stools: TOOL.Tab = "Spacebuild") and "Custom Addon Framework" (caf/core/client/cl_tab.lua
/// spawnmenu.AddToolTab( "Custom Addon Framework", "CAF" ); the CAF, RD and LS stools set TOOL.Tab to it when the client convar
/// CAF_UseTab is 1, its default). The categories are TOOL.Category.
/// GAP: TOOL.BuildCPanel is not drawn here; the controls are the stool's TOOL.ClientConVar, as for the stools of the CAP tab.
/// </summary>
public static class SpaceMenu
{
	public const string SpacebuildTab = "Spacebuild";
	public const string CafTab = "Custom Addon Framework";

	/// <summary>TOOL.Tab of a stool, null for a stool of another addon.</summary>
	public static string? TabOf( WireTool t ) => t switch
	{
		SbepTool s => s.Tab,
		// if (CLIENT and GetConVarNumber("CAF_UseTab") == 1) then TOOL.Tab = "Custom Addon Framework" end: SetTab runs where the tool is made,
		// which need not be the client; CAF_UseTab defaults to 1 (cl_tab.lua), so the tab is the CAF tab.
		RdLinkTool r => r.Tab ?? CafTab,
		CafToolObj => CafTab,
		_ => null,
	};

	static readonly Dictionary<string, List<ToolMenuEntry>> tabs = new();
	public static IReadOnlyList<ToolMenuEntry> Entries( string tab )
	{
		if ( !tabs.TryGetValue( tab, out var list ) ) tabs[tab] = list = Build( tab );
		return list;
	}

	static List<ToolMenuEntry> Build( string tab )
	{
		var list = new List<ToolMenuEntry>();
		foreach ( var n in ToolRegistry.Names )
		{
			if ( ToolRegistry.Create( n ) is not { } t || TabOf( t ) != tab ) continue;
			var vars = t.ClientConVar.Where( kv => kv.Key != "model" ).ToArray();
			var controls = new List<ToolControl>();
			foreach ( var (k, v) in vars )
			{
				if ( v == "0" || v == "1" && k.StartsWith( "auto", StringComparison.Ordinal ) ) controls.Add( new ToolControl { Kind = ControlKind.Check, Label = CapMenu.Pretty( k ), ConVar = k } );
				else controls.Add( new ToolControl { Kind = ControlKind.Text, Label = CapMenu.Pretty( k ), ConVar = k } );
			}
			var name = string.IsNullOrEmpty( t.DisplayName ) ? n : t.DisplayName.TrimStart( '#' );
			list.Add( new ToolMenuEntry
			{
				Mode = "sb_tool_" + n, Short = n, Name = name, Title = name,
				Category = string.IsNullOrEmpty( t.Category ) ? "Other" : t.Category, Description = t.LeftHelp ?? "",
				Defaults = vars.Select( kv => (kv.Key, kv.Value) ).Append( ("model", t.ClientConVar.GetValueOrDefault( "model", "" )) ).ToArray(),
				Controls = controls.ToArray(),
			} );
		}
		return list;
	}
}

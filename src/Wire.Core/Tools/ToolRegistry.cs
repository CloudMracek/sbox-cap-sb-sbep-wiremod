using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Tools;

/// <summary>Every Wiremod stool by name (wire_xxx without the prefix); the engine layer builds a fresh tool per toolgun.</summary>
public static class ToolRegistry
{
	static readonly SortedDictionary<string, Func<WireTool>> factories = new( StringComparer.Ordinal );

	static ToolRegistry()
	{
		foreach ( var group in new[] { ToolsGroupA.All, ToolsGroupB.All, ToolsGroupC.All, ToolsGroupD.All, ToolsGroupE.All, ToolsGroupSpace.All } )
			foreach ( var f in group ) factories[f().ToolName] = f;
		// the stool files translated whole (Wiremod/Stools): they replace the typed class of the same name
		foreach ( var load in Wire.WireStools.All ) factories[load().ToolName] = load;
	}

	public static IReadOnlyList<string> Names => factories.Keys.ToList();
	public static bool Has( string toolName ) => factories.ContainsKey( toolName );
	/// <summary>A new tool object (own stage and state) for the name; null for an unknown tool.</summary>
	public static WireTool? Create( string toolName ) => factories.TryGetValue( toolName, out var f ) ? f() : null;
}

using System;
using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>
/// properties.* of GMod (the right-click menu of the context menu). GAP: the shim keeps the registered tables (Add stores them under the name);
/// the engine layer draws the context menu from <see cref="List"/>.
/// </summary>
public static class properties
{
	/// <summary>The properties by name (properties.List).</summary>
	public static readonly Dictionary<string, Dictionary<string, object?>> List = new();

	/// <summary>properties.Add(name, tbl): MenuLabel, Order, Filter(self, ent), Action(self, ent) ...</summary>
	public static void Add( string name, Dictionary<string, object?> tbl ) { List[name] = tbl; }
}

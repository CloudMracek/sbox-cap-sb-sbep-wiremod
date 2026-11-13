using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Menu;

/// <summary>One gate of the gate tool's list (a GateActions entry).</summary>
public sealed record GateItem( string Key, string Name, string? Description, string Group );

/// <summary>A folder of the gate tree: a gate group (GateActions[..].group) with its allowed gates.</summary>
public sealed record GateGroup( string Name, GateItem[] Gates );

/// <summary>
/// The gate selection of lua/wire/stools/gates.lua BuildCPanel: a tree of groups (sorted by name, banned gates left out, empty groups
/// hidden) with the gates of each group sorted by name, and the search box (names containing the text, closest by Levenshtein first).
/// </summary>
public static class GateMenu
{
	public static List<GateGroup> Groups()
	{
		return GateActions.All
			.Where( kv => !kv.Value.IsBanned )
			.GroupBy( kv => kv.Value.Group )
			.OrderBy( g => g.Key, StringComparer.Ordinal )
			.Select( g => new GateGroup( g.Key, g.Select( kv => Item( kv.Key, kv.Value ) ).OrderBy( i => i.Name, StringComparer.Ordinal ).ThenBy( i => i.Key, StringComparer.Ordinal ).ToArray() ) )
			.ToList();
	}

	static GateItem Item( string key, GateAction a ) => new( key, a.Name, string.IsNullOrEmpty( a.Description ) ? null : a.Description, a.Group );

	/// <summary>The Search function of the Lua panel (it does not skip banned gates either).</summary>
	public static List<GateItem> Search( string text )
	{
		text = text.ToLowerInvariant();
		return GateActions.All
			.Where( kv => kv.Value.Name.ToLowerInvariant().Contains( text, StringComparison.Ordinal ) )
			.Select( kv => (Item: Item( kv.Key, kv.Value ), Dist: Levenshtein( text, kv.Value.Name.ToLowerInvariant() )) )
			.OrderBy( x => x.Dist ).ThenBy( x => x.Item.Name, StringComparer.Ordinal ).ThenBy( x => x.Item.Key, StringComparer.Ordinal )
			.Select( x => x.Item ).ToList();
	}

	/// <summary>The gate with this action key, for showing the selected gate's name and description.</summary>
	public static GateItem? Find( string key ) => GateActions.Get( key ) is { } a ? Item( key, a ) : null;

	public static int Levenshtein( string a, string b )
	{
		var prev = new int[b.Length + 1];
		var cur = new int[b.Length + 1];
		for ( int j = 0; j <= b.Length; j++ ) prev[j] = j;
		for ( int i = 1; i <= a.Length; i++ )
		{
			cur[0] = i;
			for ( int j = 1; j <= b.Length; j++ )
				cur[j] = Math.Min( Math.Min( cur[j - 1] + 1, prev[j] + 1 ), prev[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1) );
			(prev, cur) = (cur, prev);
		}
		return prev[b.Length];
	}
}

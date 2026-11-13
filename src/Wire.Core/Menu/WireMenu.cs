using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Menu;

/// <summary>A node of the Wire tab's tree: a category (with sub categories and tools) as wiremenus.lua / customspawnmenu.lua build it.</summary>
public sealed class MenuCategory
{
	public string Title { get; init; } = "";
	/// <summary>The full path, "Visuals/Screens".</summary>
	public string Path { get; init; } = "";
	public List<MenuCategory> Children { get; } = new();
	public List<ToolMenuEntry> Tools { get; } = new();
	public int ToolCount => Tools.Count + Children.Sum( c => c.ToolCount );
}

/// <summary>
/// The Wire tab of the Q menu: the category order of lua/wire/client/wiremenus.lua, the tree of customspawnmenu.lua (sub categories
/// "A/B", tools sorted by name, extra categories as copies, Favourites on top, Options last) and the settings the toolgun mode gets.
/// </summary>
public static class WireMenu
{
	/// <summary>wiremenus.lua: the categories in the order the tab shows them.</summary>
	public static readonly string[] CategoryOrder =
	{
		"Favourites", "Chips, Gates", "Visuals", "Detection", "Input, Output", "Vehicle Control", "Physics", "Other", "Memory", "Advanced", "Tools", "Options",
	};

	public const string WeldWorldConVar = "wire_tool_weldworld";
	public const string NoCollideConVar = "wire_tool_nocollide";

	/// <summary>tool_loader.lua CreateCPanel_WireOptions and customspawnmenu.lua CreateCPanel: the entries of the Options category.</summary>
	public static readonly ToolMenuEntry[] OptionEntries =
	{
		new ToolMenuEntry
		{
			Mode = "", Short = "", Name = "Tool Options", Title = "Tool Options", Category = "Options",
			Defaults = new[] { (WeldWorldConVar, "0"), (NoCollideConVar, "1") },
			Controls = new[]
			{
				new ToolControl { Kind = ControlKind.Help, Label = "Hold Alt while spawning Wire entities\nto disable Weld and Nocollide All" },
				new ToolControl { Kind = ControlKind.Check, Label = "Allow Weld to World", ConVar = WeldWorldConVar },
				new ToolControl { Kind = ControlKind.Check, Label = "Nocollide All", ConVar = NoCollideConVar },
			},
		},
		new ToolMenuEntry
		{
			Mode = "", Short = "", Name = "Custom Tool Menu Options", Title = "Custom Tool Menu Options", Category = "Options",
			Defaults = new[] { (HideDuplicatesConVar, "0"), (CustomIconsConVar, "1"), (AutoCollapseConVar, "0") },
			Controls = new[]
			{
				new ToolControl { Kind = ControlKind.Check, Label = "Hide tool duplicates", ConVar = HideDuplicatesConVar },
				new ToolControl { Kind = ControlKind.Help, Label = "It makes sense to have certain tools in multiple categories at once. However, if you don't want this, you can disable it here. The tools will then only appear in their primary category." },
				new ToolControl { Kind = ControlKind.Check, Label = "Use custom icons", ConVar = CustomIconsConVar },
				new ToolControl { Kind = ControlKind.Check, Label = "Autocollapse", ConVar = AutoCollapseConVar },
			},
		},
	};

	public const string HideDuplicatesConVar = "wire_tool_menu_hide_duplicates";
	public const string CustomIconsConVar = "wire_tool_menu_custom_icons";
	public const string AutoCollapseConVar = "wire_tool_menu_autocollapse";

	/// <summary>All tools of the tab plus the Options entries.</summary>
	public static IEnumerable<ToolMenuEntry> AllEntries => ToolMenuData.Tools.Concat( OptionEntries );

	/// <summary>Whether an entry is a settings page (Options) instead of a stool.</summary>
	public static bool IsOptions( ToolMenuEntry e ) => e.Short.Length == 0;

	public static int RootRank( string root )
	{
		int i = Array.IndexOf( CategoryOrder, root );
		return i >= 0 ? i : CategoryOrder.Length - 1; // unknown categories sort before Options
	}

	/// <summary>
	/// The tree: root categories in <see cref="CategoryOrder"/> (Favourites only when something is in it, the others when they hold tools),
	/// sub categories first (alphabetical), then the tools by name. <paramref name="favourites"/> holds tool modes ("wire_button").
	/// </summary>
	public static List<MenuCategory> Build( IEnumerable<ToolMenuEntry> entries, ISet<string>? favourites = null, bool hideDuplicates = false, string? filter = null )
	{
		var roots = new Dictionary<string, MenuCategory>( StringComparer.OrdinalIgnoreCase );
		bool filtering = !string.IsNullOrWhiteSpace( filter );

		void Add( ToolMenuEntry e, string path )
		{
			var parts = path.Split( '/' );
			MenuCategory? node = null;
			string acc = "";
			foreach ( var p in parts )
			{
				acc = acc.Length == 0 ? p : acc + "/" + p;
				var list = node == null ? null : node.Children;
				MenuCategory? found = node == null ? (roots.TryGetValue( p, out var r ) ? r : null) : list!.FirstOrDefault( c => c.Title.Equals( p, StringComparison.OrdinalIgnoreCase ) );
				if ( found == null )
				{
					found = new MenuCategory { Title = p, Path = acc };
					if ( node == null ) roots[p] = found; else list!.Add( found );
				}
				node = found;
			}
			node!.Tools.Add( e );
		}

		foreach ( var e in entries )
		{
			if ( filtering && e.Name.IndexOf( filter!.Trim(), StringComparison.CurrentCultureIgnoreCase ) < 0 ) continue;
			Add( e, e.Category );
			if ( !hideDuplicates ) foreach ( var extra in e.MultiCategories ) Add( e, extra );
			if ( favourites != null && e.Mode.Length > 0 && favourites.Contains( e.Mode ) ) Add( e, "Favourites" );
		}

		foreach ( var root in roots.Values ) Sort( root );
		return roots.Values.OrderBy( r => RootRank( r.Title ) ).ThenBy( r => r.Title, StringComparer.OrdinalIgnoreCase ).ToList();
	}

	static void Sort( MenuCategory c )
	{
		c.Children.Sort( ( a, b ) => string.Compare( a.Title, b.Title, StringComparison.OrdinalIgnoreCase ) );
		c.Tools.Sort( ( a, b ) => string.Compare( a.Name, b.Name, StringComparison.OrdinalIgnoreCase ) );
		foreach ( var ch in c.Children ) Sort( ch );
	}

	/// <summary>The default value of a convar of the entry ("" when unknown).</summary>
	public static string DefaultOf( ToolMenuEntry e, string conVar )
	{
		foreach ( var (n, v) in e.Defaults ) if ( n.Equals( conVar, StringComparison.OrdinalIgnoreCase ) ) return v;
		return "";
	}

	/// <summary>The convars (short names) the entry's controls and defaults know.</summary>
	public static IEnumerable<string> ConVarsOf( ToolMenuEntry e )
	{
		var seen = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
		foreach ( var (n, _) in e.Defaults ) if ( seen.Add( n ) ) yield return n;
		foreach ( var c in e.Controls )
		{
			foreach ( var n in new[] { c.ConVar, c.ConVar2, c.ConVarG, c.ConVarB, c.ConVarA } )
				if ( n.Length > 0 && c.Kind != ControlKind.Button && c.Kind != ControlKind.Preset && seen.Add( n ) ) yield return n;
			foreach ( var o in c.Options ) foreach ( var (n, _) in o.Values ) if ( n.Length > 0 && seen.Add( n ) ) yield return n;
		}
	}

	/// <summary>The toolgun mode's "Settings" for the stool: "name=value" lines of every convar that differs from the default.</summary>
	public static string SettingsString( ToolMenuEntry e, IReadOnlyDictionary<string, string> values )
	{
		var lines = new List<string>();
		foreach ( var n in ConVarsOf( e ) )
			if ( values.TryGetValue( n, out var v ) && !string.Equals( v, DefaultOf( e, n ), StringComparison.Ordinal ) && !v.Contains( '\n' ) ) lines.Add( n + "=" + v );
		// the Tool Options (weld to world, nocollide) apply to every stool
		foreach ( var g in new[] { WeldWorldConVar, NoCollideConVar } )
			if ( !IsOptions( e ) && values.TryGetValue( g, out var gv ) && gv != DefaultOf( OptionEntries[0], g ) ) lines.Add( g + "=" + gv );
		return string.Join( "\n", lines );
	}

	/// <summary>The value that the combo option set shows as selected: the first option whose convars all match.</summary>
	public static int SelectedOption( ToolControl c, Func<string, string> value )
	{
		for ( int i = 0; i < c.Options.Length; i++ )
			if ( c.Options[i].Values.Length > 0 && c.Options[i].Values.All( kv => string.Equals( value( kv.ConVar ), kv.Value, StringComparison.OrdinalIgnoreCase ) ) ) return i;
		return -1;
	}

	/// <summary>A number the way the slider shows it (<paramref name="decimals"/> places).</summary>
	public static string FormatNumber( double v, int decimals )
		=> Math.Round( v, Math.Max( 0, decimals ) ).ToString( decimals <= 0 ? "0" : "0." + new string( '#', decimals ), System.Globalization.CultureInfo.InvariantCulture );
}

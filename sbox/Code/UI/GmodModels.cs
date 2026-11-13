using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Menu;

namespace Wire.Sbox;

/// <summary>One converted Source 1 model of the GMod models tab.</summary>
public sealed record GmodModel( string Addon, string Original, string Sbox, string Folder, string Name );

/// <summary>The converted models (AssetManifest) grouped by the addon they came from and their folder under models/.</summary>
public static class GmodModels
{
	static readonly Dictionary<string, string> addonNames = new( StringComparer.OrdinalIgnoreCase )
	{
		["sprops"] = "SProps", ["sbep"] = "SBEP", ["cap"] = "Stargate CAP", ["wiremod"] = "Wiremod", ["sb3"] = "Spacebuild 3", ["scifi"] = "Sci-Fi", ["sgve"] = "Stargate Vehicles",
	};

	public static string AddonTitle( string addon ) => addonNames.TryGetValue( addon, out var n ) ? n : addon;

	static List<GmodModel> all;

	public static IReadOnlyList<GmodModel> All => all ??= Build();

	static List<GmodModel> Build()
	{
		var list = new List<GmodModel>( AssetManifest.Models.Count );
		foreach ( var (orig, sbox) in AssetManifest.Models )
		{
			var rel = orig.StartsWith( "models/", StringComparison.OrdinalIgnoreCase ) ? orig.Substring( 7 ) : orig;
			int i = rel.LastIndexOf( '/' );
			var folder = i >= 0 ? rel.Substring( 0, i ) : "";
			var addon = AssetManifest.Addons.TryGetValue( orig, out var a ) && a.Length > 0 ? a : "other";
			list.Add( new GmodModel( addon, orig, sbox, folder, ModelMap.DisplayName( orig ) ) );
		}
		return list.OrderBy( m => m.Folder, StringComparer.OrdinalIgnoreCase ).ThenBy( m => m.Name, StringComparer.OrdinalIgnoreCase ).ToList();
	}

	/// <summary>The models of an addon ("" = all) under a folder ("" = everything, subfolders included) that match the search words.</summary>
	public static List<GmodModel> Find( string addon, string folder, string search )
	{
		IEnumerable<GmodModel> q = All;
		if ( !string.IsNullOrEmpty( addon ) ) q = q.Where( m => m.Addon == addon );
		if ( !string.IsNullOrEmpty( folder ) )
			q = q.Where( m => m.Folder.Equals( folder, StringComparison.OrdinalIgnoreCase ) || m.Folder.StartsWith( folder + "/", StringComparison.OrdinalIgnoreCase ) );
		if ( !string.IsNullOrWhiteSpace( search ) )
		{
			var words = search.Split( ' ', StringSplitOptions.RemoveEmptyEntries );
			q = q.Where( m => words.All( w => m.Original.Contains( w, StringComparison.OrdinalIgnoreCase ) ) );
		}
		return q.ToList();
	}
}

/// <summary>
/// The "GMod Models" tab of the spawn menu: a tree of the converted GMod / addon models by addon and folder next to a
/// searchable grid of thumbnails. A click spawns the prop through the same path as the Props tab ("prop:" idents).
/// </summary>
[Title( "GMod Models" ), Order( 3000 ), Icon( "🗂️" )]
public class GmodModelsTab : BaseSpawnMenu
{
	protected override void Rebuild()
	{
		AddOption( "🔎", "All models", () => new GmodModelList() );

		var byAddon = GmodModels.All.GroupBy( m => m.Addon ).OrderByDescending( g => g.Count() ).ToList();
		foreach ( var g in byAddon )
		{
			var addon = g.Key;
			var top = AddOption( "🧩", $"{GmodModels.AddonTitle( addon )} ({g.Count()})", () => new GmodModelList { Addon = addon } );
			top.Tokenize = false;
			top.Key = "addon/" + addon;
			top.LoadChildren = () => FolderOptions( addon, "", g.Select( m => m.Folder ).Distinct().ToList() );
		}
	}

	/// <summary>The sub folders of a folder, built when it is opened (there are thousands of folders).</summary>
	static IEnumerable<SpawnMenuOption> FolderOptions( string addon, string parent, List<string> folders )
	{
		var prefix = parent.Length == 0 ? "" : parent + "/";
		var names = folders
			.Where( f => f.StartsWith( prefix, StringComparison.OrdinalIgnoreCase ) && f.Length > prefix.Length )
			.Select( f => { var rest = f.Substring( prefix.Length ); int i = rest.IndexOf( '/' ); return i < 0 ? rest : rest.Substring( 0, i ); } )
			.Distinct( StringComparer.OrdinalIgnoreCase ).OrderBy( n => n, StringComparer.OrdinalIgnoreCase );
		foreach ( var n in names )
		{
			var path = prefix + n;
			var option = new SpawnMenuOption
			{
				Icon = "📁", Name = n, Tokenize = false, Key = $"addon/{addon}/{path}",
				PanelCreator = () => new GmodModelList { Addon = addon, Folder = path },
			};
			if ( folders.Any( f => f.StartsWith( path + "/", StringComparison.OrdinalIgnoreCase ) ) )
				option.LoadChildren = () => FolderOptions( addon, path, folders );
			yield return option;
		}
	}
}

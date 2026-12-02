using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Menu;

/// <summary>An S&amp;box model standing in for a Source 1 model, with the uniform scale to spawn it at.</summary>
public readonly record struct SboxModel( string Path, float Scale );

/// <summary>
/// The model picker's data. The original Wiremod / GMod models are Source 1 .mdl files that S&amp;box cannot load (Model.Load returns
/// null for every one of them), so a pick keeps the original path as the tool's "model" value and this maps it to the nearest model
/// S&amp;box does ship (the dev box / sphere / plane) by what the name says it is, with a size from the name.
/// </summary>
public static class ModelMap
{
	public const string Box = "models/dev/box.vmdl";
	public const string Sphere = "models/dev/sphere.vmdl";
	public const string Plane = "models/dev/plane.vmdl";

	static readonly string[] roundWords = { "ball", "sphere", "wheel", "lamp", "light", "bulb", "globe", "orb", "dish", "can", "barrel", "drum", "pottery", "speaker", "siren", "bell", "clock" };
	static readonly string[] flatWords = { "plate", "panel", "pcb", "screen", "monitor", "tv_", "billboard", "tablet", "keyboard", "keypad", "pixel" };
	static readonly string[] bigWords = { "billboard", "huge", "large", "8x8", "4x4", "monitorbig", "plasma", "workspace", "servers" };
	static readonly string[] smallWords = { "mini", "small", "nano", "button", "switch", "lever", "led", "segment", "chip", "gate" };

	public static SboxModel Resolve( string original )
	{
		var converted = AssetManifest.Resolve( original );
		if ( converted != null ) return new SboxModel( converted, 1f );
		return Shape( original );
	}

	/// <summary>The dev shape that stands in for a model no addon provides (also the fallback when a converted model fails to load).</summary>
	public static SboxModel Shape( string original )
	{
		var n = original.ToLowerInvariant();
		var file = n.Substring( n.LastIndexOf( '/' ) + 1 );
		float scale = 0.2f;
		if ( bigWords.Any( file.Contains ) ) scale = 0.5f;
		else if ( smallWords.Any( file.Contains ) ) scale = 0.12f;
		if ( roundWords.Any( file.Contains ) ) return new SboxModel( Sphere, scale );
		if ( flatWords.Any( file.Contains ) ) return new SboxModel( Plane, scale * 2 );
		return new SboxModel( Box, scale );
	}

	/// <summary>What a tile of the picker shows: the file name without the extension.</summary>
	public static string DisplayName( string path )
	{
		var i = path.LastIndexOf( '/' );
		var name = i >= 0 ? path.Substring( i + 1 ) : path;
		return name.EndsWith( ".mdl", StringComparison.OrdinalIgnoreCase ) ? name.Substring( 0, name.Length - 4 ) : name;
	}
}

/// <summary>One tab of the model select: its label and models.</summary>
public sealed record ModelTab( string Label, string[] Models );

public static partial class ModelLists
{
	/// <summary>The tabs of the tool's model select as the Lua panel builds it (DWireModelSelect / DWireModelSelectMulti);
	/// the models are sorted by path as SortByMember does. Empty when the panel shows none (a single model, or none).</summary>
	public static List<ModelTab> TabsFor( ToolMenuEntry entry )
	{
		var tabs = new List<ModelTab>();
		if ( ByTool.TryGetValue( entry.Mode, out var lists ) )
		{
			foreach ( var (tab, name) in lists )
			{
				// list.Get(name) of the translated files (sh_modelplug.lua, cl_modelplug.lua), else the generated copy of a stool not translated yet
				var models = Lists.TryGetValue( name, out var generated ) ? generated : Wire.Gmod.list.Get( name ).Keys.ToArray();
				if ( models.Length > 0 )
					tabs.Add( new ModelTab( tab, models.OrderBy( m => m, StringComparer.Ordinal ).ToArray() ) );
			}
		}
		if ( tabs.Count == 0 )
		{
			var fallback = entry.Controls.Where( c => c.Kind == ControlKind.Model ).SelectMany( c => c.Models ).Distinct().ToArray();
			if ( fallback.Length > 1 ) tabs.Add( new ModelTab( "", fallback ) );
		}
		return tabs;
	}
}

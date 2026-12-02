using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Tools;

namespace Wire.Menu;

/// <summary>
/// The CAP tab of the Q menu: the Carter Addon Pack's own spawn list. "Entities" holds every CAP class (the original's entity list,
/// spawned through the cap_creator stool as the CAP spawn menu does), "Stools" the stools of the stool menu
/// (stargate_dhd, stargate_iris, ramps, ...) with their convars.
/// </summary>
public static class CapMenu
{
	public const string CreatorStool = "cap_creator";

	static List<ToolMenuEntry>? entries;
	public static IReadOnlyList<ToolMenuEntry> Entries => entries ??= Build();

	/// <summary>The entity class a CAP tab entry spawns (null for a stool entry).</summary>
	public static string? ClassOf( ToolMenuEntry e ) => e.Short == CreatorStool && e.Mode.StartsWith( "cap_ent_", StringComparison.Ordinal ) ? e.Mode.Substring( 8 ) : null;

	static string GroupOf( CapKind k ) => k switch
	{
		CapKind.Gate or CapKind.Dhd or CapKind.Iris => "Stargate",
		CapKind.Rings or CapKind.RingPanel => "Rings",
		CapKind.AtlTransporter or CapKind.Jammer => "Transporters",
		CapKind.Shield => "Shields",
		CapKind.Energy => "Energy",
		CapKind.Turret or CapKind.Bomb => "Weapons",
		CapKind.Vehicle => "Vehicles",
		CapKind.Door or CapKind.Ramp => "Doors and Ramps",
		_ => "Other",
	};

	static List<ToolMenuEntry> Build()
	{
		var list = new List<ToolMenuEntry>();
		foreach ( var e in CapCatalog.Entries )
		{
			// ENT.Spawnable = false: a class with no model of its own (brazier, ramp, ramp_2, sgu_ramp, cap_console ...) is made by its stool / by script, which
			// SetModel()s it. Standing it from the menu gave the white box.
			if ( e.Model.Length == 0 ) continue;
			list.Add( new ToolMenuEntry
			{
				Mode = "cap_ent_" + e.Class, Short = CreatorStool, Name = e.PrintName, Title = e.PrintName,
				Category = "Entities/" + GroupOf( e.Kind ), Icon = "",
				Description = e.Class,
				Defaults = new[] { ("type", "0"), ("name", "0") },
			} );
		}
		foreach ( var n in ToolRegistry.Names )
		{
			if ( ToolRegistry.Create( n ) is not CapTool t || n == CreatorStool ) continue;
			var vars = t.ClientConVar.Where( kv => kv.Key != "model" ).ToArray();
			var controls = new List<ToolControl>();
			foreach ( var (k, v) in vars )
			{
				if ( k == "autoweld" || v == "0" || v == "1" && k.StartsWith( "auto", StringComparison.Ordinal ) ) controls.Add( new ToolControl { Kind = ControlKind.Check, Label = Pretty( k ), ConVar = k } );
				else controls.Add( new ToolControl { Kind = ControlKind.Text, Label = Pretty( k ), ConVar = k } );
			}
			list.Add( new ToolMenuEntry
			{
				Mode = "cap_tool_" + n, Short = n, Name = t.DisplayName, Title = t.DisplayName,
				Category = "Stools/" + t.CapCategory, Description = "Click the surface to place it; autoweld welds it to what you aim at.",
				Defaults = vars.Select( kv => (kv.Key, kv.Value) ).Append( ("model", t.ClientConVar.GetValueOrDefault( "model", "" )) ).ToArray(),
				Controls = controls.ToArray(),
			} );
		}
		return list;
	}

	internal static string Pretty( string k ) => string.Join( " ", k.Split( '_' ).Select( w => w.Length > 0 ? char.ToUpperInvariant( w[0] ) + w.Substring( 1 ) : w ) );
}

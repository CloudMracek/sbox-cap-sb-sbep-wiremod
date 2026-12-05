using System;
using System.Collections.Generic;

namespace Wire.Tools;

/// <summary>
/// The tool selection of the sandbox gamemode's gmod_tool weapon (gamemodes/sandbox/entities/weapons/gmod_tool), the part the Wire stool
/// mode needs: one client convar names the selected tool, the spawnmenu writes it when a tool is clicked, the weapon reads it every Think.
/// <list type="bullet">
/// <item>cl_init.lua: <c>CreateClientConVar( "gmod_toolmode", "rope", true, true )</c> and the tool's own client convars
/// (mode_property), written by the tool's control panel.</item>
/// <item>init.lua CC_GMOD_Tool: <c>ply:RunConsoleCommand( "gmod_toolmode", targetMode )</c>, then <c>ply:SelectWeapon( "gmod_tool" )</c>.</item>
/// <item>shared.lua SWEP:Think: <c>local curmode = owner:GetInfo( "gmod_toolmode" ); self.Mode = curmode</c>.</item>
/// </list>
/// GAP: S&amp;box has no client convars; this object is the local client's convar table. The tool's convars travel as the
/// "name=value" lines the Wire stool mode sends with every click (WireMenu.SettingsString), kept per mode like mode_property convars.
/// </summary>
public sealed class GmodTool
{
	/// <summary>The local client's convars (one client per S&amp;box process).</summary>
	public static GmodTool Local { get; } = new();

	readonly Dictionary<string, string> settings = new( StringComparer.Ordinal );

	/// <summary>gmod_toolmode: the stool name, null until a tool is clicked (the mode keeps the stool it had).</summary>
	public string? ToolMode { get; private set; }

	/// <summary>Bumped on every change, so a panel can tell that a value moved under it.</summary>
	public int Version { get; private set; }

	/// <summary>CC_GMOD_Tool: <c>ply:RunConsoleCommand( "gmod_toolmode", targetMode )</c>. The caller selects the weapon (SelectWeapon).</summary>
	public void CC_GMOD_Tool( string? targetMode )
	{
		if ( targetMode == null ) return;
		if ( ToolMode == targetMode ) return;
		ToolMode = targetMode;
		Version++;
	}

	/// <summary>The tool's client convars (mode_property), as the settings lines of that mode.</summary>
	public void SetSettings( string mode, string lines )
	{
		if ( settings.TryGetValue( mode, out var old ) && old == lines ) return;
		settings[mode] = lines;
		Version++;
	}

	/// <summary>owner:GetInfo( mode .. "_" .. property ) for every property: the settings lines of the mode, null when none were written.</summary>
	public string? GetSettings( string mode ) => settings.TryGetValue( mode, out var s ) ? s : null;

	/// <summary>
	/// SWEP:Think: <c>local curmode = owner:GetInfo( "gmod_toolmode" ); self.Mode = curmode</c>, read every frame, so whatever the mode's
	/// own state says (a cookie loaded on enable, a stale value from before a hotload) the convar wins. Returns true when the mode changed
	/// (<c>lastmode ~= curmode</c>: the old tool holsters, the new one deploys).
	/// </summary>
	public bool Think( ref string mode, ref string modeSettings )
	{
		if ( ToolMode == null ) return false;
		var changed = mode != ToolMode;
		mode = ToolMode;
		var s = GetSettings( ToolMode ) ?? "";
		if ( modeSettings != s ) modeSettings = s;
		return changed;
	}
}

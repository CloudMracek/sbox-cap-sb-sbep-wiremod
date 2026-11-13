using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sandbox;
using Wire.Tools;

namespace Wire.Sbox;

/// <summary>
/// wire_debugger on S&amp;box objects: left click adds the wire entity under the crosshair to the HUD list, right click removes it,
/// reload clears the list; while held it lists the aimed entity's ports around the crosshair (showports). The list is local to the
/// player (Components[ply] in Lua); the host syncs the values of the listed entities as text (<see cref="WireEntity.Debugged"/>).
/// Used by the stand-alone <see cref="WireDebuggerTool"/> and by the Wire stool mode for "wire_debugger".
/// </summary>
public sealed class WireDebuggerDriver
{
	readonly ToolMode tool;
	readonly Func<string> settings;

	public WireDebuggerDriver( ToolMode tool, Func<string> settings ) { this.tool = tool; this.settings = settings; }

	public const string LeftHelp = "Add component to HUD", RightHelp = "Remove component from HUD", ReloadHelp = "Clear HUD";

	static readonly List<WireEntity> Components = new();
	static double activeStamp;
	static bool vertical = true;

	bool Setting( string name, bool def )
	{
		foreach ( var line in (settings() ?? "").Split( '\n', StringSplitOptions.RemoveEmptyEntries ) )
		{
			int eq = line.IndexOf( '=' );
			if ( eq > 0 && line[..eq].Trim() == name ) return line[(eq + 1)..].Trim() is var v && v != "0" && v != "false";
		}
		return def;
	}

	static WireEntity Aimed( ToolMode.SelectionPoint sel ) => sel.IsValid() ? sel.GameObject?.GetComponentInParent<WireEntity>() : null;

	/// <summary>Per frame while the tool is held: the HUD of the aimed entity's ports (DrawHUD).</summary>
	public bool Update()
	{
		activeStamp = Time.Now;
		vertical = Setting( "orientvertical", true );
		WireToolHud.Ensure( tool.Scene );
		var ent = Aimed( tool.TraceSelect() );
		if ( Setting( "showports", true ) && ent != null ) WireToolHud.ShowDebuggerPorts( ent.InputList, ent.OutputList );
		return ent != null;
	}

	public void OnPrimary()
	{
		var ent = Aimed( tool.TraceSelect() );
		if ( ent == null || Components.Contains( ent ) ) return;
		Components.Add( ent );
		ent.SetDebugged( true );
		WireToolHud.Ensure( tool.Scene );
	}

	public void OnSecondary()
	{
		var ent = Aimed( tool.TraceSelect() );
		if ( ent == null || !Components.Remove( ent ) ) return;
		ent.SetDebugged( false );
	}

	public void OnReload()
	{
		foreach ( var e in Components ) if ( e.IsValid() ) e.SetDebugged( false );
		Components.Clear();
	}

	/// <summary>DebuggerDrawHUD (a HUDPaint hook: drawn whatever the player holds): the box listing the debugged components, moved down while a wire tool is held.</summary>
	public static WireDebuggerHud.Layout CurrentLayout( out bool toolgun )
	{
		toolgun = Time.Now - activeStamp < 0.25;
		Components.RemoveAll( c => !c.IsValid() );
		if ( Components.Count == 0 ) return null;
		var texts = Components.Select( c => vertical ? c.DebugVertical : c.DebugHorizontal ).Where( t => !string.IsNullOrEmpty( t ) );
		return WireDebuggerHud.Build( texts, vertical, s => s.Length * 6.3 );
	}
}

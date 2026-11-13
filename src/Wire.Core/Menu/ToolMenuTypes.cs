using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Menu;

/// <summary>The kinds of control a Wiremod TOOL.BuildCPanel builds.</summary>
public enum ControlKind { Preset, Model, Check, Slider, Combo, Text, Help, Numpad, Color, Button }

/// <summary>One option of a ComboBox / ListBox: its text and the convars (short names) it sets.</summary>
public sealed record ComboOption( string Text, (string ConVar, string Value)[] Values );

/// <summary>One control of a stool's control panel. ConVars are the short names (without "wire_button_").</summary>
public sealed class ToolControl
{
	public ControlKind Kind { get; init; }
	public string Label { get; init; } = "";
	public string ConVar { get; init; } = "";
	public double Min { get; init; }
	public double Max { get; init; }
	public int Decimals { get; init; }
	public string Label2 { get; init; } = "";
	public string ConVar2 { get; init; } = "";
	public string ConVarG { get; init; } = "";
	public string ConVarB { get; init; } = "";
	public string ConVarA { get; init; } = "";
	public string[] Models { get; init; } = Array.Empty<string>();
	public ComboOption[] Options { get; init; } = Array.Empty<ComboOption>();
}

/// <summary>One tool of the Wire tab: TOOL.Mode / Name / Category (and extra categories) with its control panel.</summary>
public sealed class ToolMenuEntry
{
	public string Mode { get; init; } = "";
	/// <summary>The stool name without "wire_" (what the toolgun mode hosts).</summary>
	public string Short { get; init; } = "";
	/// <summary>TOOL.Name, the entry in the tool list.</summary>
	public string Name { get; init; } = "";
	/// <summary>The panel title ("Button Tool (Wire)").</summary>
	public string Title { get; init; } = "";
	public string Category { get; init; } = "";
	public string[] MultiCategories { get; init; } = Array.Empty<string>();
	public string Icon { get; init; } = "";
	public string Description { get; init; } = "";
	public (string Name, string Value)[] Defaults { get; init; } = Array.Empty<(string, string)>();
	public ToolControl[] Controls { get; init; } = Array.Empty<ToolControl>();
}

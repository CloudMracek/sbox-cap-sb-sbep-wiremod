using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// Client side of the GMod API the SBEP stool files use in TOOL.BuildCPanel (DCheckBoxLabel, DCollapsibleCategory, DGrid, SpawnIcon).
// GAP: S&box has no Derma; the panel tree keeps every call under the Lua name and the engine layer (Razor) draws it.

public static partial class GmodConst
{
	/// <summary>Enums/DOCK: NODOCK, FILL, LEFT, RIGHT, TOP, BOTTOM (Panel:Dock(TOP)).</summary>
	public const int NODOCK = 0, LEFT = 2, RIGHT = 3, TOP = 4, BOTTOM = 5;
}

public partial class Panel
{
	/// <summary>Panel:SetName(name).</summary>
	public string Name = "";
	public void SetName( string name ) => Name = name;
	/// <summary>Panel:DockMargin(left, top, right, bottom).</summary>
	public double MarginLeft, MarginTop, MarginRight, MarginBottom;
	public void DockMargin( double left, double top, double right, double bottom ) { MarginLeft = left; MarginTop = top; MarginRight = right; MarginBottom = bottom; }
	/// <summary>DGrid:SetColWide(w) / SetRowHeight(h).</summary>
	public double ColWide, RowHeight;
	public void SetColWide( double w ) => ColWide = w;
	public void SetRowHeight( double h ) => RowHeight = h;
	/// <summary>DCollapsibleCategory:SetExpanded(b): the Lua passes 0 or 1 (a number is true in Lua, so 0 means expanded too).</summary>
	public bool Expanded = true;
	public void SetExpanded( double b ) => Expanded = true;
	public void SetExpanded( bool b ) => Expanded = b;
	/// <summary>SpawnIcon:SetModel(path).</summary>
	public string IconModel = "";
	/// <summary>SpawnIcon:SetModel(path) / DModelPanel:SetModel(path): the DModelPanel makes its clientside model (Panel.Entity).</summary>
	public void SetModel( string path ) { IconModel = path; Entity = Gmod.ClientsideModel( path, 0 ); }
	/// <summary>DModelPanel.Entity</summary>
	public ClientModel? Entity;
	/// <summary>DModelPanel:SetCamPos(v) / SetLookAt(v)</summary>
	public Vec3 CamPos, LookAt;
	public void SetCamPos( Vec3 v ) => CamPos = v;
	public void SetLookAt( Vec3 v ) => LookAt = v;
	/// <summary>DListView.OnClickLine = function( parent, line, isselected ): called by the engine layer when a line is clicked.</summary>
	public Action<Panel, PanelLine, bool>? OnClickLine;
	/// <summary>DListView:ClearSelection()</summary>
	public void ClearSelection() { foreach ( var l in Lines ) l.Selected = false; }
}

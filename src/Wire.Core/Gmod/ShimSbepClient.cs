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
	/// <summary>Panel:DockPadding(left, top, right, bottom).</summary>
	public double PaddingLeft, PaddingTop, PaddingRight, PaddingBottom;
	public void DockPadding( double left, double top, double right, double bottom ) { PaddingLeft = left; PaddingTop = top; PaddingRight = right; PaddingBottom = bottom; }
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

public partial class Entity
{
	/// <summary>Entity:AlignAngles(from, to): the physics object's alignment (without one the target angles).</summary>
	public Ang AlignAngles( Ang from, Ang to ) => Backing?.GetPhysicsObject()?.AlignAngles( from, to ) ?? to;
	/// <summary>Player:EyePos().</summary>
	public Vec3 EyePos() => GetShootPos();
}

public static class Vec3Rotate
{
	/// <summary>Vector:Rotate(ang): the Lua call turns the vector in place; the C# value is returned and assigned back.</summary>
	public static Vec3 Rotate( this Vec3 v, Ang a ) => SourceMath.Rotate( v, a );
}

/// <summary>input.IsShiftDown(): GAP, the engine layer knows the keyboard of the local player.</summary>
public static class input
{
	public static Func<bool>? ShiftDown;
	public static bool IsShiftDown() => ShiftDown?.Invoke() ?? false;
}

public static partial class render
{
	/// <summary>render.DrawQuadEasy(pos, normal, width, height, color, rotation): GAP, the engine layer draws the quad of the current material.</summary>
	public static void DrawQuadEasy( Vec3 pos, Vec3 normal, double width, double height, WireColor color, double rotation )
		=> ClientDraw.Log( $"render.DrawQuadEasy({pos},{normal},{width},{height},{rotation})" );
}

public static partial class cam
{
	/// <summary>cam.Start3D(pos, ang) / cam.End3D(): GAP, the engine layer owns the camera.</summary>
	public static void Start3D( Vec3 pos, Ang ang ) => ClientDraw.Log( $"cam.Start3D({pos},{ang})" );
	public static void End3D() => ClientDraw.Log( "cam.End3D()" );
}

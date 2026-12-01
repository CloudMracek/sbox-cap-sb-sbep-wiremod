using System.Linq;
using System;

namespace Wire.Gmod;

// Shim additions of the sbep_lift_designer stool: the net reads of the client, IsEntity, the DFrame / DImageButton members.

public static partial class net
{
	/// <summary>net.ReadFloat() (the Lua also calls it as net:ReadFloat(), which passes net as an argument the function ignores).</summary>
	public static double ReadFloat() => Next() is double d ? d : 0;
	/// <summary>
	/// net.BytesWritten(): the size of the message being written, nil when none is. GAP: the shim keeps the values, not their bytes, so the
	/// count of values written stands for the size.
	/// </summary>
	public static double? BytesWritten() => written == null ? null : written.Count;
}

public static partial class Gmod
{
	/// <summary>IsEntity(v): true for an entity (and a player, which is one).</summary>
	public static bool IsEntity( object? v ) => v is Entity;
}

public partial class Panel
{
	/// <summary>DListView:GetLine(id): self.Lines[id], the line of that ID (the sorting reorders the drawn lines, not the IDs); nil without one.</summary>
	public PanelLine GetLine( int i ) => Lines.FirstOrDefault( l => l.ID == i )!;
	/// <summary>DFrame:SetBackgroundBlur(b): GAP, the blur of the scene behind the frame belongs to the engine layer, which reads it.</summary>
	public bool BackgroundBlur;
	public void SetBackgroundBlur( bool b ) => BackgroundBlur = b;
	/// <summary>panel.OnMousePressed = function() ... end / panel.OnMouseReleased = function() ... end: the replacements a script puts on a panel.</summary>
	public Action? OnMousePressedFn, OnMouseReleasedFn;
	/// <summary>PANEL:OnMouseReleased(mcode): the engine layer calls it when the mouse button goes up over the panel.</summary>
	public virtual void OnMouseReleased( int mcode ) => OnMouseReleasedFn?.Invoke();
}

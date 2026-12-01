using System;
using System.Diagnostics;

namespace Wire.Gmod;

// The C++ side of a GMod vgui Panel / Label the Lua controls call (SetCursor, MouseCapture, SetFGColor, SetContentAlignment ...). GAP: S&box has
// no vgui; the state is kept here and the engine layer (the Derma host) reads it: the cursor shape, the captured panel, the label text it draws.

public partial class Panel
{
	/// <summary>Panel:SetCursor(name): "arrow", "hand", "sizeall", "sizenwse" ...; the engine layer shows it while the cursor is over the panel.</summary>
	public string Cursor = "arrow";
	public void SetCursor( string name ) => Cursor = name;
	/// <summary>Panel:MouseCapture(b): the panel gets the mouse events until it lets go (vgui.MouseCapturePanel).</summary>
	public void MouseCapture( bool b )
	{
		if ( b ) vgui.MouseCapturePanel = this;
		else if ( vgui.MouseCapturePanel == this ) vgui.MouseCapturePanel = null;
	}
	/// <summary>Panel:SetFocusTopLevel(b).</summary>
	public bool FocusTopLevel;
	public void SetFocusTopLevel( bool b ) => FocusTopLevel = b;
	/// <summary>Panel:SetPaintBackgroundEnabled(b) / SetPaintBorderEnabled(b): the engine's own background and border (Derma turns them off).</summary>
	public bool PaintBackgroundEnabled = true, PaintBorderEnabled = true;
	public void SetPaintBackgroundEnabled( bool b ) => PaintBackgroundEnabled = b;
	public void SetPaintBorderEnabled( bool b ) => PaintBorderEnabled = b;
	/// <summary>Panel:SetKeyboardInputEnabled(b) (the spelling of the newer controls).</summary>
	public void SetKeyboardInputEnabled( bool b ) => KeyboardInput = b;

	// ---- Label (the engine text of a DLabel) ----
	/// <summary>Label:SetFontInternal(font) / SetFGColor(r, g, b, a): the font and the colour the engine draws the text with.</summary>
	public string FontInternal = "";
	public WireColor? FGColor;
	public void SetFontInternal( string font ) => FontInternal = font;
	public void SetFGColor( double r, double g, double b, double a ) => FGColor = new WireColor( r, g, b, a );
	/// <summary>Label:SetContentAlignment(numpad direction) / GetContentAlignment(); SetTextInset(x, y).</summary>
	public int ContentAlignment = 4;
	public double TextInsetX, TextInsetY;
	public void SetContentAlignment( int a ) => ContentAlignment = a;
	public int GetContentAlignment() => ContentAlignment;
	public void SetTextInset( double x, double y ) { TextInsetX = x; TextInsetY = y; }
	/// <summary>Label:GetContentSize(): the size of the text plus the inset (GAP: the shim's text metrics).</summary>
	public (double W, double H) GetContentSize()
	{
		var old = surface.CurrentFont;
		surface.CurrentFont = FontInternal;
		var (w, h) = surface.GetTextSize( Text );
		surface.CurrentFont = old;
		return (w + TextInsetX, h + TextInsetY);
	}
	/// <summary>Panel:SizeToContentsY(addVal) of a label: the height of its content.</summary>
	public void SizeToContentsY( double addVal = 0 ) => H = GetContentSize().H + addVal;

	/// <summary>Panel:OnCursorEntered() / OnCursorExited(): the engine layer calls them when <see cref="Hovered"/> changes.</summary>
	public virtual void OnCursorEntered() { }
	public virtual void OnCursorExited() { }

	/// <summary>The engine Label paints its text after PANEL:Paint when Paint did not return true: a "LabelText" paint call (Text, Font, Color = the FG colour, A = the inset, B.X = the alignment).</summary>
	internal void PaintLabelText()
	{
		if ( Text == "" || FGColor is not { } fg ) return;
		vgui.PaintCalls?.Add( new RenderCall( "LabelText", null, null, new Vec3( TextInsetX, TextInsetY, 0 ), new Vec3( ContentAlignment, 0, 0 ), W, H, 0, 0, fg, null, Text, FontInternal ) );
	}
}

public static partial class vgui
{
	/// <summary>The panel that captured the mouse (Panel:MouseCapture(true)).</summary>
	[ThreadStatic] public static Panel? MouseCapturePanel;
	/// <summary>vgui.FocusedHasParent(parent): the keyboard focus is a child of the panel.</summary>
	public static bool FocusedHasParent( Panel parent )
	{
		for ( var p = KeyboardFocus?.Parent; p != null; p = p.Parent ) if ( p == parent ) return true;
		return false;
	}
}

public static partial class gui
{
	/// <summary>gui.MouseX() / gui.MouseY(): the cursor on the screen.</summary>
	public static double MouseX() => Mouse.X;
	public static double MouseY() => Mouse.Y;
}

public static partial class Gmod
{
	static readonly Stopwatch sysClock = Stopwatch.StartNew();
	/// <summary>SysTime(): seconds of real time.</summary>
	public static double SysTime() => sysClock.Elapsed.TotalSeconds;

	/// <summary>Derma_DrawBackgroundBlur(panel, starttime) (derma_utils.lua): GAP, the blur of the screen behind; recorded as a "BackgroundBlur" paint call for the engine layer (TexStart = the start time).</summary>
	public static void Derma_DrawBackgroundBlur( Panel panel, double starttime )
		=> vgui.PaintCalls?.Add( new RenderCall( "BackgroundBlur", null, null, new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 0 ), 0, 0, starttime, 0, new WireColor( 255, 255, 255, 255 ), null ) );
}

/// <summary>dragndrop (includes/extensions/client/panel/dragdrop.lua): GAP, the drag and drop of panels is not ported; nothing is ever dragged.</summary>
public static class dragndrop
{
	public static Panel? m_DraggingMain;
	public static bool IsDragging() => false;
}

public partial class Panel
{
	/// <summary>Panel:DragMousePress(mcode) / DragMouseRelease(mcode) (dragdrop.lua): GAP, no drag and drop; the release never was a drag.</summary>
	public void DragMousePress( int mcode ) { }
	public bool DragMouseRelease( int mcode ) => false;
	/// <summary>Panel:IsSelectable() / GetSelectionCanvas() / StartBoxSelection() (selections.lua): GAP, no box selection; no panel is selectable.</summary>
	public bool IsSelectable() => false;
	public Panel? GetSelectionCanvas() => null;
	public void StartBoxSelection() { }
	public void UnselectAll() { }
	/// <summary>Panel:IsSelectionCanvas() / EndBoxSelection() (selections.lua): GAP, no box selection; nothing ended.</summary>
	public bool IsSelectionCanvas() => false;
	public bool EndBoxSelection() => false;
	/// <summary>Panel:IsDraggable() (dragdrop.lua): GAP, no drag and drop (Droppable is never set).</summary>
	public bool IsDraggable() => false;
}

using System;
using System.Collections.Generic;
using System.Linq;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// The C++ vgui of GMod (Source's vgui2 input and panel code) the Lua controls run on: GAP, S&box has no vgui. Each frame the engine layer feeds the
// cursor and the mouse / keyboard events in and draws vgui.Paint of the panels in DrawOrder(); everything vgui itself decides is here:
// the Think of every visible panel, the dock layout and PerformLayout of invalid or resized panels, the panel under the cursor (IsWithinTraverse:
// the children first, a panel with mouse input disabled lets the click through to its parent), Hovered and OnCursorEntered / OnCursorExited,
// mouse capture, the keyboard focus a press gives, a pressed popup coming to the front, and the typing of the focused text entry.
// ======================================================================================================================================

public static class VguiEngine
{
	[ThreadStatic] static Panel? hovered, pressedLegacy;

	/// <summary>The panel the cursor is over (vgui.GetHoveredPanel()).</summary>
	public static Panel? Hovered => hovered;

	/// <summary>
	/// The top level panels bottom to top: the roots that are not popups, then the popups (a popup with a parent too, see Panel.MakePopup) in the order
	/// they came to the front, then the ones drawn on top (SetDrawOnTop).
	/// </summary>
	public static Panel[] DrawOrder()
	{
		var roots = vgui.LiveRoots();
		return roots.Where( p => !p.DrawOnTop && !p.Popup ).Concat( roots.Where( p => !p.DrawOnTop && p.Popup ) ).Concat( roots.Where( p => p.DrawOnTop ) ).ToArray();
	}

	/// <summary>A popup with mouse input is visible: the cursor shows (gui.EnableScreenClicker of MakePopup).</summary>
	public static bool WantsCursor() => vgui.LiveRoots().Any( p => p.Popup && p.MouseInput && p.IsVisible() );

	/// <summary>A popup with keyboard input is visible: the keys go to the panels, not the game.</summary>
	public static bool WantsKeyboard() => vgui.LiveRoots().Any( p => p.Popup && p.KeyboardInput && p.IsVisible() );

	/// <summary>
	/// One vgui frame: the cursor (a move is OnCursorMoved of the captured or hovered panel), Think of every visible panel, then the layout pass, then
	/// the panel under the cursor.
	/// </summary>
	public static void Frame( double mouseX, double mouseY )
	{
		var moved = gui.Mouse != (mouseX, mouseY);
		gui.Mouse = (mouseX, mouseY);
		if ( moved ) CursorMoved();
		foreach ( var root in DrawOrder() ) ThinkTree( root );
		foreach ( var root in DrawOrder() ) LayoutTree( root );
		UpdateHover();
	}

	/// <summary>The cursor moved: PANEL:OnCursorMoved(x, y) of the panel the mouse events go to, in its own coordinates.</summary>
	static void CursorMoved()
	{
		if ( MouseTarget() is not { } target ) return;
		var (x, y) = target.CursorPos();
		target.OnCursorMoved( x, y );
	}

	/// <summary>Each frame: self:AnimationThink() (animation.lua) when animations are on, then the Think.</summary>
	static void ThinkTree( Panel p )
	{
		if ( !p.IsVisible() ) return;
		p.AnimationThink?.Invoke( p );
		if ( p.IsRemoved ) return; // SetTerm ran out
		p.RunThink();
		foreach ( var c in p.Children.ToArray() ) if ( !c.Popup ) ThinkTree( c ); // a popup child is a top level panel of its own
	}

	static void LayoutTree( Panel p )
	{
		if ( !p.IsVisible() ) return;
		if ( p.LayoutInvalid || p.layoutW != p.W || p.layoutH != p.H )
		{
			p.layoutW = p.W; p.layoutH = p.H;
			Dock( p );
			p.RunLayout();
		}
		foreach ( var c in p.Children.ToArray() ) if ( !c.Popup ) LayoutTree( c );
	}

	/// <summary>
	/// The dock layout of the children (Panel:Dock, DockMargin, DockPadding) before the panel's PerformLayout: in child order TOP, BOTTOM, LEFT and RIGHT
	/// take their side of what is left inside the padding, then FILL children get the rest.
	/// </summary>
	public static void Dock( Panel p )
	{
		double x = p.PaddingLeft, y = p.PaddingTop, w = p.W - p.PaddingLeft - p.PaddingRight, h = p.H - p.PaddingTop - p.PaddingBottom;
		foreach ( var c in p.Children )
		{
			if ( !c.IsVisible() ) continue;
			double ml = c.MarginLeft, mt = c.MarginTop, mr = c.MarginRight, mb = c.MarginBottom;
			switch ( c.DockMode )
			{
				case TOP:
					c.SetPos( x + ml, y + mt ); c.SetSize( w - ml - mr, c.H );
					y += c.H + mt + mb; h -= c.H + mt + mb;
					break;
				case BOTTOM:
					c.SetPos( x + ml, y + h - c.H - mb ); c.SetSize( w - ml - mr, c.H );
					h -= c.H + mt + mb;
					break;
				case LEFT:
					c.SetPos( x + ml, y + mt ); c.SetSize( c.W, h - mt - mb );
					x += c.W + ml + mr; w -= c.W + ml + mr;
					break;
				case RIGHT:
					c.SetPos( x + w - c.W - mr, y + mt ); c.SetSize( c.W, h - mt - mb );
					w -= c.W + ml + mr;
					break;
			}
		}
		foreach ( var c in p.Children )
		{
			if ( !c.IsVisible() || c.DockMode != FILL ) continue;
			c.SetPos( x + c.MarginLeft, y + c.MarginTop );
			c.SetSize( w - c.MarginLeft - c.MarginRight, h - c.MarginTop - c.MarginBottom );
		}
	}

	/// <summary>The panel at the screen point: the topmost root, the children before the parent (last child on top), a panel without mouse input passes it on.</summary>
	public static Panel? HitTest( double x, double y )
	{
		foreach ( var root in DrawOrder().Reverse() )
			if ( IsWithinTraverse( root, x - root.X, y - root.Y ) is { } hit ) return hit;
		return null;
	}

	static Panel? IsWithinTraverse( Panel p, double x, double y )
	{
		if ( !p.IsVisible() ) return null;
		if ( x < 0 || y < 0 || x >= p.W || y >= p.H ) return null;
		for ( var i = p.Children.Count - 1; i >= 0; i-- )
		{
			var c = p.Children[i];
			if ( c.Popup ) continue;
			if ( IsWithinTraverse( c, x - c.X, y - c.Y ) is { } hit ) return hit;
		}
		return p.MouseInput ? p : null;
	}

	static bool IsChildOf( Panel? p, Panel parent )
	{
		for ( ; p != null; p = p.Parent ) if ( p == parent ) return true;
		return false;
	}

	static Panel Root( Panel p )
	{
		while ( p.Parent != null && !p.Popup ) p = p.Parent;
		return p;
	}

	/// <summary>The hovered panel: the one under the cursor; while a panel holds the mouse capture only it (or a child of it) can be hovered.</summary>
	static void UpdateHover()
	{
		var target = HitTest( gui.Mouse.X, gui.Mouse.Y );
		if ( vgui.MouseCapturePanel is { } cap && target != null && !IsChildOf( target, cap ) ) target = null;
		if ( target == hovered ) return;
		var old = hovered;
		hovered = target;
		if ( old != null ) { old.Hovered = false; old.OnCursorExited(); }
		if ( target != null ) { target.Hovered = true; target.OnCursorEntered(); }
	}

	/// <summary>The panel the mouse events go to: the capture, else the hovered one.</summary>
	static Panel? MouseTarget() => vgui.MouseCapturePanel is { IsRemoved: false } cap ? cap : hovered;

	/// <summary>A mouse button went down (mcode: MOUSE_LEFT / MOUSE_RIGHT / MOUSE_MIDDLE).</summary>
	public static void MousePressed( int mcode )
	{
		UpdateHover();
		var target = MouseTarget();
		if ( target == null ) return;
		// a pressed popup comes to the front
		var root = Root( target );
		if ( root.Popup ) lock ( vgui.Roots ) { vgui.Roots.Remove( root ); vgui.Roots.Add( root ); }
		// the keyboard focus goes to the first panel up the tree that takes keyboard input
		for ( var p = target; p != null; p = p.Parent )
			if ( p.KeyboardInput || IsTextEntry( p ) ) { p.RequestFocus(); break; }
		pressedLegacy = target;
		target.UserPressed( mcode );
	}

	/// <summary>A mouse button went up.</summary>
	public static void MouseReleased( int mcode )
	{
		UpdateHover();
		var target = MouseTarget();
		var pressed = pressedLegacy;
		pressedLegacy = null;
		if ( target == null ) return;
		target.CallOnMouseReleased( mcode );
		// GAP: a panel with a DoClick that is not a ported DButton (the controls not ported yet); its click is the press and release on the same panel
		if ( target is not DLabel && mcode == MOUSE_LEFT && pressed == target && target == hovered && target.DoClick != null ) target.UserClicked();
	}

	/// <summary>The mouse wheel turned (delta: +1 a notch up, -1 down): PANEL:OnMouseWheeled of the panel under the cursor, then of its parents until one returns true.</summary>
	public static void MouseWheeled( double delta )
	{
		UpdateHover();
		for ( var p = MouseTarget(); p != null; p = p.Parent )
			if ( p.OnMouseWheeled( delta ) ) return;
	}

	static bool IsTextEntry( Panel p ) => p is DTextEntry;

	/// <summary>The focused text entry that takes keys (TextEntry with keyboard input; SetEditable(false) turns it off).</summary>
	static DTextEntry? FocusedEntry() => vgui.KeyboardFocus is DTextEntry f && !f.IsRemoved && f.KeyboardInput ? f : null;

	/// <summary>The C++ TextEntry changed the text: the text and caret are set, then self:OnTextChanged().</summary>
	static void Changed( DTextEntry f, string text, int caret )
	{
		f.Text = text; f.CaretPos = caret;
		f.CallOnTextChanged();
	}

	/// <summary>A character typed: the focused text entry asks self:AllowInput(char) (true blocks it), then inserts it at the caret.</summary>
	public static void KeyTyped( char c )
	{
		if ( FocusedEntry() is not { } f || char.IsControl( c ) ) return;
		if ( !f.AllowNonAscii && c > 127 ) return;
		if ( f.AllowInput( c.ToString() ) == true ) return;
		var caret = Math.Clamp( f.CaretPos, 0, f.Text.Length );
		Changed( f, f.Text.Insert( caret, c.ToString() ), caret + 1 );
	}

	/// <summary>The KEY_* code of an S&amp;box key name (the keys a text entry hears).</summary>
	static int KeyCode( string key ) => key switch
	{
		"enter" or "return" => KEY_ENTER, "backspace" => KEY_BACKSPACE, "tab" => KEY_TAB, "escape" => KEY_ESCAPE, "delete" => KEY_DELETE,
		"home" => KEY_HOME, "end" => KEY_END, "up" => KEY_UP, "down" => KEY_DOWN, "left" => KEY_LEFT, "right" => KEY_RIGHT, "space" => KEY_SPACE,
		_ => 0,
	};

	/// <summary>A key pressed (the S&amp;box key name): self:OnKeyCodeTyped(code) of the focused text entry (true: handled), then its editing keys.</summary>
	public static void KeyPressed( string key )
	{
		if ( FocusedEntry() is not { } f ) return;
		var code = KeyCode( key );
		if ( code != 0 && f.CallOnKeyCodeTyped( code ) == true ) return;
		if ( f.IsRemoved || vgui.KeyboardFocus != f ) return; // Enter moved the focus on (FocusNext)
		var t = f.Text;
		var caret = Math.Clamp( f.CaretPos, 0, t.Length );
		switch ( key )
		{
			case "backspace": if ( caret > 0 ) Changed( f, t.Remove( caret - 1, 1 ), caret - 1 ); break;
			case "delete": if ( caret < t.Length ) Changed( f, t.Remove( caret, 1 ), caret ); break;
			case "left": f.CaretPos = Math.Max( 0, caret - 1 ); break;
			case "right": f.CaretPos = Math.Min( t.Length, caret + 1 ); break;
			case "home": f.CaretPos = 0; break;
			case "end": f.CaretPos = t.Length; break;
		}
	}

	/// <summary>The cursor shape to show: Panel:SetCursor of the captured or hovered panel ("arrow" when none).</summary>
	public static string Cursor() => MouseTarget()?.Cursor ?? "arrow";
}

public partial class Panel
{
	/// <summary>The size of the last layout pass (a resized panel lays out again).</summary>
	internal double layoutW = -1, layoutH = -1;
	public bool IsRemoved => Removed;
}

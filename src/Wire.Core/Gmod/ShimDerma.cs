using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// The Derma of GMod (lua/vgui/*.lua of the game and the engine Panel) as far as the stargate menus (lua/stargate/vgui/stargatemenus.lua,
// lua/vgui/dmultichoice.lua) use it. GAP: S&box has no Derma. The panel tree keeps the state each call sets; the engine layer draws the
// tree of every root panel (vgui.Roots), sends the clicks, the typing and the frame dragging back through the Derma calls below, and paints
// what a PANEL:Paint draws (draw.RoundedBox, recorded in vgui.PaintCalls while the engine layer runs it).

public partial class Panel
{
	/// <summary>The Derma base of a vgui.Register'ed table ("DFrame", "Panel", "DPanel" ...): how the engine layer draws it.</summary>
	public string Base = "Panel";

	// ---- Panel:SetCookieName / SetCookie / GetCookie ----
	public string CookieName = "";
	/// <summary>Panel:SetCookieName(cookiename) (includes/extensions/client/panel.lua): the name, then LoadCookies and InvalidateLayout when the panel has a LoadCookies.</summary>
	public virtual void SetCookieName( string name )
	{
		CookieName = name;

		// -- If we have a loadcookies function, call it.
		if ( HasLoadCookies )
		{
			LoadCookies();
			InvalidateLayout();
		}
	}
	/// <summary>PANEL:LoadCookies() of a control (none on the base Panel).</summary>
	public virtual void LoadCookies() { }
	/// <summary>self.LoadCookies ~= nil: true on a control that defines PANEL:LoadCookies (it overrides this with the method).</summary>
	protected virtual bool HasLoadCookies => false;
	/// <summary>Panel:GetCookie(name, default): cookie.GetString(cookiename.."."..name, default). The stored string, the default when there is none.</summary>
	public object? GetCookie( string name, object? def )
	{
		if ( CookieName == "" ) return def;
		return cookie.GetString( CookieName + "." + name ) ?? def;
	}
	/// <summary>Panel:GetCookie(name, default) where the Lua uses the value as a number (SetSize, SetPos coerce the cookie string).</summary>
	public double GetCookie( string name, double def ) => Gmod.tonumber( GetCookie( name, (object?)null ) as string ?? "" ) ?? def;

	// ---- DFrame ----
	public double MinW, MinH;
	public bool Sizable, KeyboardInput;
	/// <summary>DFrame:SetMinimumSize(w, h).</summary>
	public void SetMinimumSize( double w, double h ) { MinW = w; MinH = h; }
	/// <summary>DFrame:SetSizable(b).</summary>
	public void SetSizable( bool b ) => Sizable = b;
	/// <summary>Panel:SetKeyBoardInputEnabled(b).</summary>
	public void SetKeyBoardInputEnabled( bool b ) => KeyboardInput = b;
	/// <summary>Panel:GetPos().</summary>
	public (double X, double Y) GetPos() => GetPosFn != null ? GetPosFn( this ) : (X, Y);
	/// <summary>Panel:LocalToScreen(x, y): the offsets of the parents added.</summary>
	public (double X, double Y) LocalToScreen( double x, double y )
	{
		for ( var p = this; p != null; p = p.Parent ) { x += p.X; y += p.Y; }
		return (x, y);
	}

	/// <summary>
	/// PANEL:OnClose() of a DFrame (DFrame:Close calls it after SetVisible(false) and the Remove of a delete-on-close frame). The value is the
	/// "return" of the Lua function: null is nil.
	/// </summary>
	public virtual object? OnClose() => null;
	/// <summary>PANEL:OnOpen() of the stargate menus (the SetVisible hook calls it).</summary>
	public virtual object? OnOpen() => null;

	/// <summary>DFrame:Close(): self:SetVisible(false); if self:GetDeleteOnClose() then self:Remove() end; self:OnClose().</summary>
	public void CloseFrame()
	{
		SetVisible( false );
		if ( DeleteOnClose ) Remove();
		OnClose();
	}

	// ---- methods a script replaces on the instance (self.SetVisible = function(self, b) ... end) ----
	/// <summary>self.SetVisible = function(self, b): when set, Panel:SetVisible calls it.</summary>
	public Func<Panel, bool, object?>? SetVisibleFn;
	/// <summary>The engine Panel:SetVisible (what self._SetVisible holds after the script replaced it).</summary>
	public void RawSetVisible( bool b ) => Visible = b;
	/// <summary>self.PerformLayout = function(self, w, h).</summary>
	public Action<Panel, double, double>? PerformLayoutFn;
	/// <summary>The layout pass the engine layer runs when the size changed or the layout is invalid: the replaced function or PANEL:PerformLayout.</summary>
	public void RunLayout()
	{
		LayoutInvalid = false;
		if ( PerformLayoutFn != null ) PerformLayoutFn( this, W, H );
		else PerformLayout();
	}
	/// <summary>The think the engine layer runs each frame: self.Think when a script set it, PANEL:Think otherwise.</summary>
	public void RunThink()
	{
		if ( Think != null ) Think( this );
		else OnThink();
	}

	// ---- DCheckBox / DCheckBoxLabel ----
	/// <summary>DCheckBoxLabel.Button (the DCheckBox) and DCheckBoxLabel.Label (the DLabel).</summary>
	public Panel? Button, Label;
	/// <summary>DCheckBox:ConVarChanged(value): the Lua replaces it to hear the box change.</summary>
	public Action<Panel>? ConVarChanged;

	// ---- DTextEntry / DButton / DImage ----
	public bool DrawBackground = true, DrawBorder = true, LoseFocusOnClickAway = true;
	/// <summary>DButton:SetDrawBackground(b) / SetDrawBorder(b).</summary>
	public void SetDrawBackground( bool b ) => DrawBackground = b;
	public void SetDrawBorder( bool b ) => DrawBorder = b;
	/// <summary>Panel:KillFocus() / RequestFocus() / FocusNext(): the keyboard focus (vgui.GetKeyboardFocus).</summary>
	public void RequestFocus() => vgui.KeyboardFocus = this;
	/// <summary>Panel:KillFocus(): the focus leaves the panel; on an EditablePanel (a popup) it leaves whatever inside it holds it.</summary>
	public void KillFocus() { if ( vgui.KeyboardFocus == this || IsOurChild( vgui.KeyboardFocus ) ) vgui.KeyboardFocus = null; }
	/// <summary>Panel:IsOurChild(panel): the panel is somewhere below this one.</summary>
	public bool IsOurChild( Panel? child )
	{
		for ( var p = child?.Parent; p != null; p = p.Parent ) if ( p == this ) return true;
		return false;
	}
	/// <summary>Panel:IsModal(): DoModal was called on it. GAP: DoModal is not ported; no panel is modal.</summary>
	public bool IsModal() => false;
	/// <summary>
	/// Panel:GetClassName(): the C++ class of the panel ("Panel", "Label", "TextEntry", "EditablePanel"; a Lua table based on EditablePanel is
	/// "LuaEditablePanel"). The ported controls with another engine base override it.
	/// </summary>
	public virtual string GetClassName() => Base == "EditablePanel" ? "LuaEditablePanel" : Class == "EditablePanel" ? "EditablePanel" : "Panel";
	/// <summary>PANEL:OnRemove(): the panel is being removed.</summary>
	public virtual void OnRemove() { }
	public void FocusNext() { if ( vgui.KeyboardFocus == this ) vgui.KeyboardFocus = null; }
	/// <summary>Panel:ConVarChanged(value) of a DTextEntry (DMultiChoice:ChooseOption): writes the convar of SetConVar.</summary>
	public void TextConVarChanged( string value )
	{
		if ( ConVarName != "" ) Gmod.RunConsoleCommand( ConVarName, value );
	}


	/// <summary>The engine layer: a mouse press on the panel (the PANEL:OnMousePressed, then DoClick of a DButton on release).</summary>
	public void UserPressed( int mcode )
	{
		vgui.RunMousePressed( this, mcode );
		CallOnMousePressed( mcode );
	}
	/// <summary>self:OnMousePressed(mcode): the instance's replacement when a script set one (<see cref="OnMousePressedHook"/>, <see cref="OnMousePressedFn"/>), PANEL:OnMousePressed otherwise.</summary>
	public void CallOnMousePressed( int mcode )
	{
		if ( OnMousePressedHook != null ) { OnMousePressedHook( this, mcode ); return; }
		if ( OnMousePressedFn != null ) { OnMousePressedFn(); return; }
		OnMousePressed( mcode );
	}
	/// <summary>self:OnMouseReleased(mcode): the instance's replacement when a script set one, PANEL:OnMouseReleased otherwise.</summary>
	public void CallOnMouseReleased( int mcode )
	{
		if ( OnMouseReleasedFn != null ) { OnMouseReleasedFn(); return; }
		OnMouseReleased( mcode );
	}
	/// <summary>self.OnMousePressed = function(button, mcode): the Lua replaces the method on the instance.</summary>
	public Action<Panel, int>? OnMousePressedHook;
	/// <summary>The engine layer: a click (press and release) on a panel with a DoClick that is not a ported DButton (VguiEngine's legacy GAP).</summary>
	public void UserClicked()
	{
		DoClick?.Invoke( this );
	}
}

/// <summary>The Derma menu of DermaMenu() (DMenu): AddOption(name, fn), Open(x, y), the options the engine layer shows and clicks.</summary>
public class DMenu : Panel
{
	public readonly List<(string Text, Action Fn)> Options = new();
	public double MinimumWidth;
	public DMenu() { Class = "DMenu"; }
	/// <summary>DMenu:AddOption(name, fn).</summary>
	public Panel AddOption( string text, Action fn ) { Options.Add( (text, fn) ); var p = new Panel { Class = "DMenuOption", Text = text }; p.SetParent( this ); return p; }
	/// <summary>DMenu:SetMinimumWidth(w).</summary>
	public void SetMinimumWidth( double w ) => MinimumWidth = w;
	/// <summary>DMenu:Open(x, y, skipanimation, ownerpanel): a root at the screen position.</summary>
	public void Open( double x, double y, bool skipAnimation, Panel? owner ) { X = x; Y = y; Visible = true; vgui.AddRoot( this ); }
	/// <summary>DMenu:ChildCount() / GetChild(num) (1 based, the canvas children) / ClearHighlights() / HighlightItem(item) / SetMaxHeight(h).</summary>
	public int ChildCount() => Children.Count;
	public Panel? GetChild( double num ) => num >= 1 && num <= Children.Count && num == Math.Floor( num ) ? Children[(int)num - 1] : null;
	public Panel? Highlighted;
	public void ClearHighlights() => Highlighted = null;
	public void HighlightItem( Panel item ) => Highlighted = item;
	public double MaxHeight;
	public void SetMaxHeight( double h ) => MaxHeight = h;
	/// <summary>The engine layer: the user picked option <paramref name="i"/> (0 based); DMenuOption:DoClick runs the function, then the menu closes.</summary>
	public void UserChose( int i )
	{
		if ( i < 0 || i >= Options.Count ) return;
		var fn = Options[i].Fn;
		Remove();
		fn();
	}
}

public static partial class vgui
{
	[ThreadStatic] static Panel? keyboardFocus;
	/// <summary>vgui.GetKeyboardFocus(). A text entry that loses it hears TextEntry::OnKillFocus (its Lua OnLoseFocus).</summary>
	public static Panel? KeyboardFocus
	{
		get => keyboardFocus;
		set
		{
			var old = keyboardFocus;
			keyboardFocus = value;
			if ( old != value && old is DTextEntry te && !te.IsRemoved ) te.CallOnLoseFocus();
		}
	}
	public static Panel? GetKeyboardFocus() => KeyboardFocus;

	/// <summary>The panels without a parent the engine layer draws (vgui.Create(cls) with no parent, DermaMenu, MakePopup), in creation order.</summary>
	/// <summary>The root panels of this machine (the client world runs on its thread, as the engine layer's frame does).</summary>
	[ThreadStatic] static List<Panel>? roots;
	public static List<Panel> Roots => roots ??= new();
	internal static void AddRoot( Panel p ) { lock ( Roots ) if ( !Roots.Contains( p ) ) Roots.Add( p ); }
	/// <summary>A root panel got a parent: it is no longer a child of the world panel.</summary>
	internal static void RemoveRoot( Panel p ) { lock ( Roots ) Roots.Remove( p ); }
	/// <summary>The roots that are alive (removed ones are dropped).</summary>
	public static Panel[] LiveRoots() { lock ( Roots ) { Roots.RemoveAll( p => p.Removed ); return Roots.ToArray(); } }

	/// <summary>hook.Run("VGUIMousePressed", panel, mcode) before the panel's OnMousePressed.</summary>
	internal static void RunMousePressed( Panel p, int mcode ) => hook.Call( "VGUIMousePressed", p, mcode );

	/// <summary>The draw calls a PANEL:Paint made (draw.RoundedBox ...) while the engine layer paints that panel; null outside a paint.</summary>
	[ThreadStatic] public static List<RenderCall>? PaintCalls;
	/// <summary>The engine layer paints a panel: PANEL:Paint(w, h) (or the replaced self.Paint), the draw calls it made come back. True when Paint returned true (no skin paint).</summary>
	public static (List<RenderCall> Calls, bool Handled) Paint( Panel p )
	{
		var calls = new List<RenderCall>();
		var old = PaintCalls;
		PaintCalls = calls;
		bool handled = false;
		try
		{
			if ( p.PaintFunc != null ) p.PaintFunc( p, p.W, p.H );
			else if ( p.Paint != null ) p.Paint();
			else handled = p.PaintPanel( p.W, p.H );
			// the engine Label under a DLabel draws its text after PANEL:Paint whatever Paint returned
			if ( p is DLabel ) p.PaintLabelText();
		}
		finally { PaintCalls = old; }
		return (calls, handled);
	}
}

public partial class Panel
{
	/// <summary>PANEL:Paint(w, h) with the Lua's return value (true: the skin does not paint). The default calls <see cref="DoPaint"/>.</summary>
	public virtual bool PaintPanel( double w, double h ) { DoPaint( w, h ); return false; }
}

public static partial class Gmod
{
	/// <summary>DermaMenu(): a DMenu root.</summary>
	public static DMenu DermaMenu() => new();
	/// <summary>DermaMenu(keepOpen, parent). GAP: the stand-in DMenu is a root whatever the parent; dmenu.lua is not ported yet.</summary>
	public static DMenu DermaMenu( bool keepOpen, Panel? parent ) => new();
}

// ---- DListView / DListView_Column / DListView_Line / DLabel bits of the stargate address list ----
public partial class Panel
{
	/// <summary>DListView_Column:GetColumnID() / m_bDesc (GetDescending / SetDescending).</summary>
	public int ColumnID;
	public bool Descending;
	public int GetColumnID() => ColumnID;
	public bool GetDescending() => Descending;
	public void SetDescending( bool b ) => Descending = b;
	/// <summary>DListView:GetLines(): self.Lines (indexed by the line ID).</summary>
	public List<PanelLine> GetLines() => Lines;
	/// <summary>DListView:GetSelectedLine(): the ID of the first selected line (pairs over self.Lines, ID order); nil without one.</summary>
	public int? GetSelectedLine() => Lines.Where( l => l.Selected ).Select( l => (int?)l.ID ).OrderBy( i => i ).FirstOrDefault();
	/// <summary>DListView:SetDataHeight(h): the height of a line.</summary>
	public double DataHeight = 17;
	public void SetDataHeight( double h ) => DataHeight = h;
	/// <summary>DListView:DataLayout(): the lines are laid out to the columns. The engine layer lays them out when it draws (GAP).</summary>
	public void DataLayout() { }
	/// <summary>DListView:DoDoubleClick(lineID, line): for override.</summary>
	public Action<Panel, int, PanelLine>? DoDoubleClick;
	/// <summary>
	/// Engine entry: a left click on a line. DListView_Line:OnMousePressed calls ListView:OnClickLine(line, true): the selection is cleared,
	/// the line selected and OnRowSelected(line:GetID(), line) called. A script's OnClickLine replaces that.
	/// </summary>
	public void UserClickLine( PanelLine line )
	{
		if ( OnClickLine != null ) { OnClickLine( this, line, true ); return; }
		ClearSelection();
		line.SetSelected( true );
		OnRowSelected?.Invoke( this, line.GetID(), line );
	}
	/// <summary>Engine entry: a double click on a line. DListView_Line:DoDoubleClick(): ListView:DoDoubleClick(self:GetID(), self).</summary>
	public void UserDoubleClickLine( PanelLine line ) => DoDoubleClick?.Invoke( this, line.GetID(), line );
	/// <summary>DLabel:SetFont(name) / GetFont().</summary>
	public string Font = "";
	public virtual void SetFont( string f ) => Font = f;
	/// <summary>DLabel:SizeToContentsX(): the width of the text in its font (surface.GetTextSize, GAP: the shim's text metrics).</summary>
	public void SizeToContentsX()
	{
		var old = surface.CurrentFont;
		surface.CurrentFont = Font;
		W = surface.GetTextSize( Text ).W;
		surface.CurrentFont = old;
	}
	/// <summary>DCheckBox:SetChecked(b): only the state (no OnChange, no ConVarChanged).</summary>
	public virtual void SetChecked( bool b ) => Checked = b;
}

public static partial class vgui
{
	/// <summary>vgui.Register(name, PANEL, base): the table is a Panel subclass; the base is the Derma control it derives from.</summary>
	public static void Register( string name, Func<Panel> factory, string @base ) => Register( name, () => { var p = factory(); p.Base = @base; return p; } );
}

public static partial class system
{
	/// <summary>system.IsWindows(): GAP, the font metrics the Lua picks by platform; S&box clients run on Windows.</summary>
	public static bool IsWindows() => true;
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Client side of the GMod API the cl_init.lua files of shield_core use (Derma panels, surface, draw, render, hooks).
// GAP: S&box has no Derma and no immediate mode surface library. The panel tree keeps every call (position, size, text, values,
// callbacks) under the Lua name so the translated cl_init builds the same panel; the engine layer (a Razor panel) reads the tree and
// draws it, and the draw calls reach the DrawCalls log the engine layer replays. Nothing here pretends to draw.

/// <summary>A Derma panel (vgui.Create(...)): the properties the shield core menu sets, as plain state.</summary>
public partial class Panel
{
	public string Class = "";
	public Panel? Parent;
	public readonly List<Panel> Children = new();
	/// <summary>The bounds; a new panel is 64x24 at 0, 0 (vgui_controls Panel::Panel calls Init(0, 0, 64, 24), Source SDK 2013 src/vgui2/vgui_controls/Panel.cpp).</summary>
	public double X, Y, W = 64, H = 24;
	public string Text = "", Title = "", ToolTip = "";
	public double Min, Max, Value;
	public int Decimals;
	public bool Visible = true, Draggable = true, CloseButton = true, Popup, Checked;
	/// <summary>Panel:SetMouseInputEnabled(b): a vgui panel takes the mouse unless it is turned off (a Label turns it off).</summary>
	public bool MouseInput = true;
	public WireColor Color;
	public string Label1 = "";
	/// <summary>Panel.NumPad1 of a CtrlNumPad.</summary>
	public Panel? NumPad1;
	public readonly List<(string Name, Panel Sheet, string Icon, string Tip)> Sheets = new();
	public string TgaPath = "";
	public bool Removed;

	public Action? Paint;
	public Action<Panel>? Think, DoClick;
	public Action<Panel, double>? OnValueChanged;
	public Action<Panel, int, string>? OnSelect;
	public Action<Panel>? PaintOver;

	/// <summary>Panel:SetPos(x, y): self.SetPos when a script replaced it (LerpPositions), the engine's otherwise.</summary>
	public void SetPos( double x, double y ) { if ( SetPosFn != null ) SetPosFn( this, x, y ); else { X = x; Y = y; } }
	/// <summary>self.SetPos = function(self, x, y) / self.GetPos = function(self): the replacements on the instance (LerpPositions).</summary>
	public Action<Panel, double, double>? SetPosFn;
	public Func<Panel, (double X, double Y)>? GetPosFn;
	public void SetSize( double w, double h ) { W = w; H = h; }
	public double GetWide() => W;
	public double GetTall() => H;
	public virtual void SetTitle( string t ) => Title = t;
	/// <summary>Panel:SetVisible(b): the function a script put in its place (self.SetVisible = ...) when there is one.</summary>
	public void SetVisible( bool b ) { if ( SetVisibleFn != null ) SetVisibleFn( this, b ); else Visible = b; }
	public void SetDraggable( bool b ) => Draggable = b;
	public virtual void ShowCloseButton( bool b ) => CloseButton = b;
	/// <summary>
	/// Panel:MakePopup(): a popup; SetMouseInputEnabled(true) and SetKeyboardInputEnabled(true), it comes to the front and asks for the focus. A popup is
	/// its own top level panel even with a parent (DMenu:Open of a sub menu parented to its DMenuOption): it is a root entry, its X / Y are screen
	/// coordinates. Inferred from DMenu:Open (it sets screen coordinates unless the parent is modal), not from the engine source. The focus request is
	/// settled when the focus is next read (vgui2 works the key focus out once a frame): DMenu:Open turns the keyboard input off again right after, and
	/// the text entry that had the focus never loses it (the autocomplete menu of DTextEntry).
	/// </summary>
	public void MakePopup()
	{
		Popup = true; MouseInput = true; KeyboardInput = true;
		lock ( vgui.Roots ) { vgui.Roots.Remove( this ); vgui.Roots.Add( this ); }
		vgui.RequestPopupFocus( this );
	}
	public void SetMouseInputEnabled( bool b ) => MouseInput = b;
	/// <summary>
	/// Panel:SetParent(parent): the panel leaves its old parent (or the roots) and goes last under the new one; the parent hears PANEL:OnChildAdded(child).
	/// Inferred, not measured: GMod does not call OnChildAdded for the children a panel makes in its own Init (DScrollPanel:Init makes its canvas and
	/// VBar under itself, and its OnChildAdded would move them into the canvas that does not exist yet), so it is called once the parent's Init is done.
	/// </summary>
	public void SetParent( Panel p )
	{
		if ( Parent == p ) return; // vgui2 VPanel::SetParent: the same parent changes nothing (inferred)
		if ( Parent != null ) Parent.Children.Remove( this );
		else vgui.RemoveRoot( this );
		Parent = p;
		p.Children.Add( this );
		if ( !Popup )
		{
			// most of the time KBInput == parents kbinput (vgui_controls Panel::SetParent, Source SDK 2013: a child that is not a popup takes the
			// keyboard and mouse input state of its new parent; GMod's vgui derives from it, not confirmed in GMod itself)
			if ( p.KeyboardInput != KeyboardInput ) SetKeyboardInputEnabled( p.KeyboardInput );
			if ( p.MouseInput != MouseInput ) SetMouseInputEnabled( p.MouseInput );
		}
		if ( p.initDone ) p.OnChildAdded( this );
	}
	public virtual void SetText( string t ) => Text = t;
	public void SetMin( double v ) => Min = v;
	public void SetMax( double v ) => Max = v;
	public void SetValue( double v ) { Value = v; Checked = v != 0; OnValueChanged?.Invoke( this, v ); }
	public virtual void SetValue( bool b ) { Checked = b; Value = b ? 1 : 0; }
	public void SetValue( string s ) { Value = Gmod.tonumber( s ) ?? 0; Text = s; }
	public double GetValue() => Value;
	public void SetDecimals( int d ) => Decimals = d;
	public void SetToolTip( string t ) => ToolTip = t;
	public virtual bool GetChecked() => Checked;
	public virtual void SizeToContents() { }
	public virtual void SetColor( WireColor c ) => Color = c;
	public WireColor GetColor() => Color;
	/// <summary>DColorMixer:ConVarThink().</summary>
	public void ConVarThink() { }
	public void LoadTGAImage( string path, string gamePath ) => TgaPath = path;
	public void SetLabel1( string t ) => Label1 = t;
	/// <summary>DColorMixer:SetPalette(b) / SetAlphaBar(b): whether the palette / the alpha bar are shown (GAP: DColorMixer is the plain shim Panel; the flags are kept).</summary>
	public bool Palette = true, AlphaBar = true;
	public void SetPalette( bool b ) => Palette = b;
	public void SetAlphaBar( bool b ) => AlphaBar = b;
	public virtual PropertySheetItem? AddSheet( string name, Panel sheet, string? icon, bool a, bool b, string? tip ) { Sheets.Add( (name, sheet, icon ?? "", tip ?? "") ); sheet.Parent = this; return null; }
	/// <summary>Panel:ScreenToLocal(x, y): the screen point relative to the panel (the offsets of the panel and its parents taken off).</summary>
	public (double X, double Y) ScreenToLocal( double x, double y )
	{
		var (sx, sy) = LocalToScreen( 0, 0 );
		return (x - sx, y - sy);
	}
	public void Remove()
	{
		if ( Removed ) return;
		CallOnRemove( this );
		Parent?.Children.Remove( this );
	}
	/// <summary>The panel and the panels under it are deleted: PANEL:OnRemove of each.</summary>
	static void CallOnRemove( Panel p )
	{
		p.Removed = true; // the children go with the panel (IsValid is false for them too)
		p.OnRemove();
		foreach ( var c in p.Children.ToArray() ) CallOnRemove( c );
	}
}

/// <summary>vgui.Create / vgui.Register.</summary>
public static partial class vgui
{
	static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Action<Panel>> registered = new();
	/// <summary>vgui.Register(name, table): the table's Init is the action; the panel it is run on is the "self" of the table.</summary>
	public static void Register( string name, Action<Panel> init ) => registered[name] = init;
	static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Func<Panel>> controls = new();
	/// <summary>derma.DefineControl(name, description, PANEL, base) / vgui.Register(name, PANEL, base): the table is a Panel subclass (Init, PerformLayout, Think, Paint, OnMousePressed are its virtuals).</summary>
	public static void Register( string name, Func<Panel> factory ) => controls[name] = factory;
	/// <summary>The GMod vgui controls ported as classes (garrysmod/lua/vgui/*.lua); the rest are the plain shim Panel.</summary>
	static Panel Builtin( string cls ) => cls switch
	{
		"DCheckBoxLabel" => new DCheckBoxLabel(),
		"DCheckBox" => new DCheckBox(),
		"DLabel" => new DLabel(),
		"DButton" => new DButton(),
		"DImage" => new DImage(),
		"DImageButton" => new DImageButton(),
		"DPanel" => new DPanel(),
		"DScrollBarGrip" => new DScrollBarGrip(),
		"DVScrollBar" => new DVScrollBar(),
		"DScrollPanel" => new DScrollPanel(),
		"DMenu" => new DMenu(),
		"DComboBox" => new DComboBox(),
		"DListView" => new DListView(),
		"DListView_Line" or "DListViewLine" => new DListView_Line(),
		"DListViewLabel" => new DListViewLabel(),
		"DListViewHeaderLabel" => new DListViewHeaderLabel(),
		"DListView_DraggerBar" => new DListView_DraggerBar(),
		"DListView_Column" => new DListView_Column(),
		"DListView_ColumnPlain" => new DListView_ColumnPlain(),
		"DMenuOption" => new DMenuOption(),
		"DMenuOptionCVar" => new DMenuOptionCVar(),
		"DTextEntry" => new DTextEntry(),
		"DNumberWang" => new DNumberWang(),
		"DSlider" => new DSlider(),
		"DFrame" => new DFrame(),
		"DTab" => new DTab(),
		"DPropertySheet" => new DPropertySheet(),
		"DHorizontalScroller" => new DHorizontalScroller(),
		"DDragBase" => new DDragBase(),
		"DExpandButton" => new DExpandButton(),
		"DProperty_Generic" => new DProperty_Generic(),
		"DProperty_Boolean" => new DProperty_Boolean(),
		"DProperties_Row" => new DPropertiesRow(),
		"DProperties_Category" => new DPropertiesCategory(),
		"DProperties" => new DProperties(),
		_ => new Panel(),
	};
	public static Panel Create( string cls, Panel? parent = null )
	{
		var p = controls.TryGetValue( cls, out var make ) ? make() : Builtin( cls );
		p.Class = cls;
		if ( parent != null ) p.SetParent( parent );
		else AddRoot( p ); // the panel is a child of the GMod world panel: the engine layer draws it
		p.Init();
		if ( cls == "CtrlNumPad" ) p.NumPad1 = new Panel { Class = "DBinder", Parent = p };
		if ( registered.TryGetValue( cls, out var init ) ) init( p );
		p.initDone = true;
		return p;
	}
}

/// <summary>A Material (Material("pp/blurscreen")) with the parameters the Lua sets.</summary>
public sealed partial class MaterialRef
{
	public string Name = "";
	/// <summary>CreateMaterial(name, shader, params).</summary>
	public string Shader = "";
	public Dictionary<string, object?> Params = new();
	public readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> Floats = new();
	public void SetFloat( string k, double v ) => Floats[k] = v;
}

/// <summary>The immediate mode drawing calls (surface.*, draw.*, render.*) of a client script: GAP, recorded for the engine layer.</summary>
public static class ClientDraw
{
	/// <summary>The calls of this thread (tests run in parallel; the engine draws on one thread).</summary>
	public static List<string> Calls => calls ??= new();
	[ThreadStatic] static List<string>? calls;
	public static void Log( string call ) { Calls.Add( call ); if ( Calls.Count > 4096 ) Calls.RemoveRange( 0, 2048 ); }
}

public static partial class surface
{
	public static int GetTextureID( string path ) => path.GetHashCode();
	public static void SetTexture( int id ) => ClientDraw.Log( $"surface.SetTexture({id})" );
	public static void SetMaterial( MaterialRef m ) { drawMaterial = m; ClientDraw.Log( $"surface.SetMaterial({m.Name})" ); }
	public static void SetDrawColor( WireColor c ) { drawColor = c; ClientDraw.Log( $"surface.SetDrawColor({c.R},{c.G},{c.B},{c.A})" ); }
	public static void SetDrawColor( double r, double g, double b, double a ) => SetDrawColor( new WireColor( r, g, b, a ) );
	/// <summary>surface.SetDrawColor(r, g, b): the alpha is 255.</summary>
	public static void SetDrawColor( double r, double g, double b ) => SetDrawColor( r, g, b, 255 );
	/// <summary>surface.DrawTexturedRect / DrawRect / DrawOutlinedRect: recorded; inside a PANEL:Paint the engine layer draws them (vgui.PaintCalls).</summary>
	public static void DrawTexturedRect( double x, double y, double w, double h ) { ClientDraw.Log( $"surface.DrawTexturedRect({x},{y},{w},{h})" ); PaintCall( "TexturedRectUV", x, y, w, h, 0, 0, 1, 1, drawMaterial ); }
	public static void DrawRect( double x, double y, double w, double h ) { ClientDraw.Log( $"surface.DrawRect({x},{y},{w},{h})" ); PaintCall( "DrawRect", x, y, w, h ); }
	public static void DrawOutlinedRect( double x, double y, double w, double h ) { ClientDraw.Log( $"surface.DrawOutlinedRect({x},{y},{w},{h})" ); PaintCall( "DrawOutlinedRect", x, y, w, h ); }
	public static void SetFont( string f ) => CurrentFont = f;
	public static void SetTextColor( double r, double g, double b, double a ) => ClientDraw.Log( $"surface.SetTextColor({r},{g},{b},{a})" );
	public static void PlaySound( string path ) => GmodWorld.Current.RaiseSoundAt( path, Vec3.Zero, 75, 100 );
}

public static partial class draw
{
	public static void DrawText( string text, string font, double x, double y, WireColor c, int align ) => ClientDraw.Log( $"draw.DrawText({text},{font},{x},{y})" );
	/// <summary>draw.SimpleText(text, font, x, y, color, xalign, yalign): recorded (A = x y, W H = the aligns) for the engine layer; inside cam.Start3D2D it is drawn on that plane.</summary>
	public static void SimpleText( string text, string font, double x, double y, WireColor c, int ax = 0, int ay = 0 )
	{
		ClientDraw.Log( $"draw.SimpleText({text},{font},{x},{y})" );
		var call = new RenderCall( "SimpleText", null, null, new Vec3( x, y, 0 ), Vec3.Zero, ax, ay, 0, 0, c, null, text, font );
		// inside a PANEL:Paint the text is drawn on the panel
		if ( vgui.PaintCalls != null ) vgui.PaintCalls.Add( call );
		else GmodWorld.CurrentOrNull?.RaiseRender( call );
	}
	/// <summary>draw.WordBox(bordersize, x, y, text, font, boxcolor, textcolor): GAP, recorded for the engine layer like the other draw calls. Returns the width of the box
	/// (the Lua returns w, h: surface.SetFont(font); w,h = surface.GetTextSize(text); ... return w+bordersize*2, h+bordersize*2).</summary>
	public static double WordBox( double bordersize, double x, double y, string text, string font, WireColor boxcolor, WireColor textcolor )
	{
		ClientDraw.Log( $"draw.WordBox({bordersize},{x},{y},{text},{font})" );
		surface.SetFont( font );
		return surface.GetTextSize( text ).W + bordersize * 2;
	}
	/// <summary>draw.RoundedBox(r, x, y, w, h, color): recorded; inside a PANEL:Paint the engine layer draws it on the panel (vgui.PaintCalls: A = x y, W H, B.X = the radius).</summary>
	public static void RoundedBox( double r, double x, double y, double w, double h, WireColor c )
	{
		ClientDraw.Log( $"draw.RoundedBox({r},{x},{y},{w},{h})" );
		vgui.PaintCalls?.Add( new RenderCall( "RoundedBox", null, null, new Vec3( x, y, 0 ), new Vec3( r, 0, 0 ), w, h, 0, 0, c, null ) );
	}
}

/// <summary>gui.MousePos(): the cursor of the open menus; (0, 0) when no panel has the mouse. The engine layer sets it.</summary>
public static partial class gui
{
	[ThreadStatic] public static (double X, double Y) Mouse;
	public static (double X, double Y) MousePos() => Mouse;
	/// <summary>gui.SetMousePos(x, y): moves the cursor. GAP: the engine layer moves the real cursor when it sees the request.</summary>
	[ThreadStatic] public static (double X, double Y)? MoveRequest;
	public static void SetMousePos( double x, double y ) { Mouse = (x, y); MoveRequest = (x, y); }
	/// <summary>gui.ScreenToVector(x, y): GAP, the engine layer owns the camera; it answers the direction under the cursor, the aim of the local player without one.</summary>
	public static Func<double, double, Vec3>? ScreenToVectorProvider;
	public static Vec3 ScreenToVector( double x, double y ) => ScreenToVectorProvider?.Invoke( x, y ) ?? Gmod.LocalPlayer().GetAimVector();
}

public static partial class render
{
	public static void UpdateScreenEffectTexture() { }
}

public static partial class Gmod
{
	/// <summary>Material(path).</summary>
	public static MaterialRef Material( string path ) => new() { Name = path };
	/// <summary>ScrW() / ScrH(): GAP, the engine layer sets the screen size.</summary>
	public static double ScreenW = 1920, ScreenH = 1080;
	public static double ScrW() => ScreenW;
	public static double ScrH() => ScreenH;
	/// <summary>LocalPlayer().</summary>
	public static Entity LocalPlayer()
	{
		var w = GmodWorld.Current;
		return w.LocalPlayerProvider?.Invoke() ?? w.Wrap( w.Game.GetAllPlayers().First() );
	}
	/// <summary>EyePos() of the local player.</summary>
	public static Vec3 EyePos() => LocalPlayer().GetShootPos();
	public static double Distance( this Vec3 a, Vec3 b ) => (a - b).Length;
}

public sealed partial class GmodWorld
{
	/// <summary>LocalPlayer(): the engine layer answers on the client.</summary>
	public Func<Entity>? LocalPlayerProvider;
	/// <summary>usermessage.Hook(name, fn(um)): the engine layer calls it with the values of the umsg.</summary>
	public readonly Dictionary<string, Action<UserMessage>> UserMessageHooks = new();
	public void RunUserMessage( string name, params object[] values )
	{
		Enter();
		if ( UserMessageHooks.TryGetValue( name, out var fn ) ) fn( new UserMessage( values ) );
	}
}

/// <summary>The bf_read of a usermessage: ReadEntity, ReadBool ... in the order the umsg wrote them.</summary>
public sealed class UserMessage
{
	readonly object[] values;
	int pos;
	public UserMessage( object[] v ) { values = v; }
	object? Next() => pos < values.Length ? values[pos++] : null;
	public Entity? ReadEntity() => Next() as Entity;
	public bool ReadBool() => Next() is true;
	public double ReadFloat() => Next() is double d ? d : 0;
	public int ReadLong() => Next() is int i ? i : 0;
	/// <summary>bf_read:ReadShort().</summary>
	public int ReadShort() => Next() is int i ? i : 0;
	public string ReadString() => Next() as string ?? "";
	/// <summary>bf_read:ReadVector().</summary>
	public Vec3 ReadVector() => Next() is Vec3 v ? v : Vec3.Zero;
}

public static class usermessage
{
	public static void Hook( string name, Action<UserMessage> fn ) => GmodWorld.Current.UserMessageHooks[name] = fn;
}

public static partial class hook
{
	/// <summary>hook.Remove(name, id).</summary>
	public static void Remove( string name, string id )
	{
		if ( GmodWorld.Current.Hooks.TryGetValue( name, out var l ) ) l.RemoveAll( h => h.Id == id );
	}
}

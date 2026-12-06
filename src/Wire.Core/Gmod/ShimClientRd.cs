using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Client calls of lua/caf/addons/client/resourcedistribution.lua and the cl_init.lua files of the Spacebuild entities that the earlier
// client shims (ShimClientKit.cs, ShimShieldCoreClient.cs, ShimRender.cs) did not have yet.
// GAP: S&box has no world tips and no Derma; the call keeps its Lua name and arguments, the engine layer replays it.

/// <summary>A call of AddWorldTip(entindex, text, dieTime, pos, ent) for the engine layer to show.</summary>
public sealed record WorldTip( double EntIndex, string Text, double DieTime, Vec3 Pos, Entity? Ent );

public sealed partial class GmodWorld
{
	/// <summary>The world tips AddWorldTip asked for (the newest last, the engine layer drains it).</summary>
	public readonly List<WorldTip> WorldTips = new();
}

public static partial class Gmod
{
	/// <summary>
	/// CreateClientConVar(name, default, save, userinfo): the ConVar. An existing one is returned as it is (GMod does not change the value
	/// of a convar that already exists); the value a client's GetInfo answers is remembered like the older overload does.
	/// </summary>
	public static ConVar CreateClientConVar( string name, string def, bool save, bool userinfo )
	{
		var w = GmodWorld.Current;
		if ( !w.ConVars.TryGetValue( name, out var c ) ) w.ConVars[name] = c = new ConVar( def );
		w.ClientConVarDefaults[name] = def;
		return c;
	}

	/// <summary>
	/// AddWorldTip(entindex, text, dieTime, pos, ent) (deprecated hook of the sandbox gamemode: draws the world tip of the "hover" overlay).
	/// GAP: no world tip in S&amp;box, recorded in <see cref="GmodWorld.WorldTips"/> for the engine layer.
	/// </summary>
	public static void AddWorldTip( double entindex, string text, double dieTime, Vec3 pos, Entity? ent )
	{
		var w = GmodWorld.Current;
		w.WorldTips.Add( new WorldTip( entindex, text, dieTime, pos, ent ) );
		if ( w.WorldTips.Count > 1024 ) w.WorldTips.RemoveRange( 0, 512 );
		ClientDraw.Log( $"AddWorldTip({entindex},{text.Replace( "\n", "\\n" )},{dieTime})" );
	}

	/// <summary>string.format("%g", v): six significant digits (glibc), "inf", "-inf", "nan" like <see cref="Lua.Num"/>.</summary>
	public static string StringFormatG( double v )
	{
		if ( double.IsNaN( v ) ) return double.IsNegative( v ) ? "-nan" : "nan";
		if ( v == 0 ) return double.IsNegative( v ) ? "-0" : "0";
		if ( double.IsInfinity( v ) ) return v > 0 ? "inf" : "-inf";
		return (v < 0 ? "-" : "") + CPrintf.G( Math.Abs( v ), 6 );
	}

	/// <summary>string.Explode(separator, str): split at every plain occurrence of the separator (an empty separator splits into characters).</summary>
	public static string[] StringExplode( string separator, string str ) =>
		separator == "" ? str.Select( c => c.ToString() ).ToArray() : str.Split( separator );
}

public static partial class GmodConst
{
	/// <summary>RENDERMODE_TRANSCOLOR and SIM_NOTHING of GMod (PhysicsSimulate returns SIM_NOTHING for no force; the C# override returns nothing).</summary>
	public const int RENDERMODE_TRANSCOLOR = 1, SIM_NOTHING = 0;
	/// <summary>FILL (Enums/DOCK): Panel:Dock(FILL).</summary>
	public const int FILL = 1;
	/// <summary>MOUSE_LEFT (Enums/MOUSE): the code PANEL:OnMousePressed(mcode) gets.</summary>
	public const int MOUSE_LEFT = 107;
	/// <summary>MOUSE_RIGHT .. MOUSE_WHEEL_DOWN (Enums/MOUSE).</summary>
	public const int MOUSE_RIGHT = 108, MOUSE_MIDDLE = 109, MOUSE_4 = 110, MOUSE_5 = 111, MOUSE_WHEEL_UP = 112, MOUSE_WHEEL_DOWN = 113;
}

public partial class Panel
{
	/// <summary>The items of a DPanelList (Panel:AddItem), in order.</summary>
	public readonly List<Panel> Items = new();
	public bool Horizontal = true, VerticalScrollbar;
	public double? Padding;
	public double Spacing;
	/// <summary>Panel:GetPadding() (the m_iPadding accessor): null until a SetPadding.</summary>
	public double? GetPadding() => Padding;
	public void EnableHorizontal( bool b ) => Horizontal = b;
	public void EnableVerticalScrollbar( bool b ) => VerticalScrollbar = b;
	public void SetPadding( double p ) => Padding = p;
	/// <summary>Panel:SetAlpha(a) / SetZPos(z).</summary>
	public double Alpha = 255, ZPos;
	public void SetAlpha( double a ) => Alpha = a;
	public void SetZPos( double z ) => ZPos = z;
	/// <summary>Panel:CenterHorizontal() / CenterVertical() / AlignLeft(m) / AlignRight(m): relative to the parent.</summary>
	public void CenterHorizontal() => X = ( ( Parent?.W ?? Gmod.ScreenW ) - W ) / 2; // no parent: the GMod world panel (the screen)
	public void CenterVertical() => Y = ( ( Parent?.H ?? Gmod.ScreenH ) - H ) / 2;
	public void AlignLeft( double m ) => X = m;
	public void AlignRight( double m = 0 ) { if ( Parent != null ) X = Parent.W - W - m; }
	/// <summary>Panel:GetSize().</summary>
	public (double W, double H) GetSize() => (W, H);
	/// <summary>Panel:IsValid().</summary>
	public bool IsValid() => !Removed;
	/// <summary>DSysButton:SetType(type) / DButton:IsDown(): GAP, no mouse state.</summary>
	public string SysType = "";
	public void SetType( string t ) => SysType = t;
	public bool IsDown() => false;
	public void SetTooltip( string? t ) => ToolTip = t ?? "";
	/// <summary>DTab:Setup(label, propertysheet, panel, material) / GetPanel().</summary>
	public Panel? TabPanel;
	public void Setup( string label, Panel sheet, Panel panel, string? material ) { Text = label; TabPanel = panel; Image = material ?? ""; }
	public Panel? GetPanel() => TabPanel;
	public void SetSpacing( double s ) => Spacing = s;
	public virtual void AddItem( Panel p ) { Items.Add( p ); p.SetParent( this ); }

	/// <summary>Panel:SetConVar(name) of a slider / checkbox: the convar the control writes.</summary>
	public string ConVarName = "";
	public virtual void SetConVar( string name ) => ConVarName = name;

	public int DockMode;
	public double PadLeft, PadTop, PadRight, PadBottom;
	public void Dock( int mode ) => DockMode = mode;
	/// <summary>Panel:StretchToParent(left, top, right, bottom): GAP, the size is the parent's minus the margins (what the engine layer would compute).</summary>
	public void StretchToParent( double left, double top, double right, double bottom )
	{
		PadLeft = left; PadTop = top; PadRight = right; PadBottom = bottom;
		if ( Parent == null ) return;
		X = left; Y = top; W = Parent.W - left - right; H = Parent.H - top - bottom;
	}
	/// <summary>Panel:StretchToParent(left, top, right, bottom) with nil edges: a nil edge stays where it is (inferred from the GMod wiki: "only stretch in directions that aren't nil").</summary>
	public void StretchToParent( double? left, double? top, double? right, double? bottom )
	{
		if ( Parent == null ) return;
		double x0 = left ?? X, y0 = top ?? Y;
		double x1 = right is { } r ? Parent.W - r : X + W, y1 = bottom is { } b ? Parent.H - b : Y + H;
		X = x0; Y = y0; W = x1 - x0; H = y1 - y0;
	}
	public bool ParentInvalid;
	public void InvalidateParent( bool layoutNow = false ) { ParentInvalid = true; if ( layoutNow ) Parent?.PerformLayout(); }
	public bool LayoutInvalid;
	public void InvalidateLayout( bool layoutNow = false ) { LayoutInvalid = true; if ( layoutNow ) RunLayout(); }
	public void SetWide( double w ) => W = w;
	public void SetTall( double h ) => H = h;
	/// <summary>Panel:SetHeight(h): an alias of SetTall.</summary>
	public void SetHeight( double h ) => SetTall( h );
	public Panel? GetParent() => Parent;

	/// <summary>DTree:AddNode(name) / DTree_Node:AddNode(name): a node the script puts a DoClick / DoRightClick on.</summary>
	public Panel AddNode( string name )
	{
		var n = new Panel { Class = "DTree_Node", Text = name };
		n.SetParent( this );
		return n;
	}
	public Action<Panel>? DoRightClick;
	public string Url = "", Html = "";
	/// <summary>self.HTML = HTML: the field a script keeps on a panel (the home button of the info page).</summary>
	public Panel? HTML;
	/// <summary>DImageButton:SetMaterial(path): the image of the button (DImageButton:SetImage in the engine's panel).</summary>
	public string? ButtonMaterial;
	public void SetMaterial( string path ) => ButtonMaterial = path;
	/// <summary>HTML:OpenURL(url): GAP, no browser panel; the url is recorded.</summary>
	public void OpenURL( string url ) => Url = url;
	/// <summary>HTML:SetHTML(html).</summary>
	public void SetHTML( string html ) => Html = html;
	public PropertySheetItem? AddSheet( string name, Panel sheet, string? icon, bool a, bool b ) => AddSheet( name, sheet, icon, a, b, "" );

	/// <summary>
	/// Panel:SetCookie(name, value): without a cookie name nothing is stored; otherwise cookie.Set(cookiename.."."..name, value), and a nil value
	/// deletes it (cookie.Delete). The value is stored as its Lua tostring.
	/// </summary>
	public void SetCookie( string name, object? value )
	{
		if ( CookieName == "" ) return;
		if ( value == null ) cookie.Delete( CookieName + "." + name );
		else cookie.Set( CookieName + "." + name, value is double d ? Lua.Num( d ) : value is bool b ? ( b ? "true" : "false" ) : value.ToString() ?? "" );
	}
	/// <summary>Panel:GetCookieNumber(name, default): cookie.GetNumber(cookiename.."."..name, default); the default without a cookie name.</summary>
	public double GetCookieNumber( string name, double def ) => CookieName == "" ? def : Gmod.tonumber( cookie.GetString( CookieName + "." + name ) ?? "" ) ?? def;
	/// <summary>DButton:ApplySchemeSettings(): GAP, the skin colors the text.</summary>
	public virtual void ApplySchemeSettings() { }

	// PANEL:Init / PerformLayout / Think / Paint / OnMousePressed of a vgui.Register'ed table.
	public virtual void Init() { }
	public virtual void PerformLayout() { }
	/// <summary>PANEL:Think().</summary>
	public virtual void OnThink() { }
	/// <summary>PANEL:Paint(w, h).</summary>
	public virtual void DoPaint( double w, double h ) { }
	/// <summary>PANEL:OnMousePressed(mcode).</summary>
	public virtual void OnMousePressed( int mcode ) { }
	/// <summary>panel.Paint = function(pnl, w, h): the Paint of a script that takes the arguments.</summary>
	public Action<Panel, double, double>? PaintFunc;
	/// <summary>DTextEntry:AllowInput(b) / DTree:SetShowIcons(b) / DButton:SetDisabled(b): the flags the panel keeps.</summary>
	public bool InputAllowed = true, ShowIcons = true, Disabled;
	public void AllowInput( bool b ) => InputAllowed = b;
	public void SetShowIcons( bool b ) => ShowIcons = b;
	public virtual void SetDisabled( bool b ) => Disabled = b;
	/// <summary>Panel:SetLabel(text) of a DCollapsibleCategory is <see cref="SetLabel1"/>; the Derma spelling of the others.</summary>
	public void SetLabel( string t ) => Label1 = t;
}

/// <summary>A Derma_Anim(name, panel, fn) animation: GAP, no animation clock; Start / Run keep the Derma contract (Started, Finished, the delta).</summary>
public sealed class DermaAnim
{
	public Panel Panel; public Action<DermaAnim, double, Dictionary<string, object?>>? Fn;
	public bool Started, Finished, Running;
	public double Length, StartTime;
	public Dictionary<string, object?> Data = new();
	public DermaAnim( Panel p, Action<DermaAnim, double, Dictionary<string, object?>>? fn ) { Panel = p; Fn = fn; }
	public void Start( double length, Dictionary<string, object?> data )
	{
		Running = true; Started = true; Finished = false; Length = length; Data = data; StartTime = Gmod.CurTime();
	}
	public void Run()
	{
		if ( !Running ) return;
		var delta = Length <= 0 ? 1 : Math.Min( 1, (Gmod.CurTime() - StartTime) / Length );
		Fn?.Invoke( this, delta, Data );
		Started = false;
		if ( delta >= 1 ) { Finished = true; Running = false; Fn?.Invoke( this, 1, Data ); Finished = false; }
	}
}

public static partial class Gmod
{
	/// <summary>Derma_Anim(name, panel, func).</summary>
	public static DermaAnim Derma_Anim( string name, Panel panel, Action<DermaAnim, double, Dictionary<string, object?>>? fn ) => new( panel, fn );
	/// <summary>VGUIFrameTime().</summary>
	public static double VGUIFrameTime() => CurTime();
	/// <summary>Lerp(delta, from, to) (includes/util.lua): past 1 it is to, below 0 from.</summary>
	public static double Lerp( double delta, double from, double to )
	{
		if ( delta > 1 ) return to;
		if ( delta < 0 ) return from;
		return from + ( to - from ) * delta;
	}
}

/// <summary>derma.* (garrysmod/lua/derma/derma.lua).</summary>
public static partial class derma
{
	/// <summary>derma.DefineControl(name, description, PANEL, base).</summary>
	public static void DefineControl( string name, string description, Func<Panel> panel, string @base ) => vgui.Register( name, panel );
	/// <summary>derma.SkinHook(strType, strName, panel, w, h): Skin[strType .. strName](Skin, panel, w, h) of the panel's skin.</summary>
	/// <summary>derma.SkinHook(type, name, panel) with no size: w and h are nil (the Layout hooks; the default skin has none).</summary>
	public static void SkinHook( string type, string name, Panel panel ) => SkinHook( type, name, panel, 0, 0 );
	public static void SkinHook( string type, string name, Panel panel, double w, double h )
	{
		ClientDraw.Log( $"derma.SkinHook({type},{name},{panel.Class},{w},{h})" );

		var Skin = panel.GetSkin();
		if ( Skin == null ) return;

		var func = Skin.Function( type + name );
		if ( func == null ) return;

		func( panel, w, h );
	}
}

/// <summary>spawnmenu.AddToolMenuOption(tab, category, class, name, command, config, cpanelfunction, table): the entries of the tool menu.</summary>
public static partial class spawnmenu
{
	public static readonly List<(string Tab, string Category, string Class, string Name, string Command, string Config, Action<Panel> CPanel)> ToolMenuOptions = new();
	/// <summary>The tabs of the tool menu: spawnmenu.AddToolTab(name, label, icon).</summary>
	public static readonly List<(string Name, string Label, string? Icon)> ToolTabs = new();
	public static void AddToolTab( string name, string label, string? icon = null ) => ToolTabs.Add( (name, label, icon) );
	public static void AddToolMenuOption( string tab, string category, string cls, string name, string command, string config, Action<Panel> cpanel, Dictionary<string, object?>? table = null )
		=> ToolMenuOptions.Add( (tab, category, cls, name, command, config, cpanel) );
	/// <summary>The entries whose cpanelfunction fills the recorded DForm of the tool menu (<see cref="Wire.Tools.ToolPanel"/>): the settings panels of CAP.</summary>
	public static readonly List<(string Tab, string Category, string Class, string Name, string Command, string Config, Action<Wire.Tools.ToolPanel> CPanel)> ToolPanelOptions = new();
	public static void AddToolMenuOption( string tab, string category, string cls, string name, string command, string config, Action<Wire.Tools.ToolPanel> cpanel, Dictionary<string, object?>? table = null )
		=> ToolPanelOptions.Add( (tab, category, cls, name, command, config, cpanel) );
}

public partial class Panel
{
	/// <summary>The controls a ControlPanel (the tool menu) holds: AddControl(type, data) in order.</summary>
	public readonly List<(string Type, Dictionary<string, object?> Data)> Controls = new();
	public void ClearControls() => Controls.Clear();
	public void AddControl( string type, Dictionary<string, object?> data ) => Controls.Add( (type, data) );
}

public static partial class Gmod
{
	/// <summary>SetClipboardText(text): GAP, the engine layer puts it on the clipboard; the last text is kept.</summary>
	public static string? ClipboardText;
	public static void SetClipboardText( string text ) => ClipboardText = text;

	/// <summary>
	/// Wire_Render(ent) (wiremod lua/wire/client/cl_wirelib.lua): draws the wires of an entity. GAP: the client half of wirelib is not ported, the
	/// global is nil, so the `if (Wire_Render) then Wire_Render(self) end` of the cl_init.lua files does not run. The engine layer sets it.
	/// </summary>
	public static Action<Entity>? Wire_Render;
	/// <summary>Wire_UpdateRenderBounds(ent) (cl_wirelib.lua): ent:SetRenderBounds(Wire_GetWireRenderBounds(ent)). GAP: nil like <see cref="Wire_Render"/>.</summary>
	public static Action<Entity>? Wire_UpdateRenderBounds;
}

/// <summary>The result of Vector:ToScreen(): x, y and visible.</summary>
public readonly record struct ScreenPos( double x, double y, bool visible );

public static partial class Gmod
{
	/// <summary>EyeAngles() of the local player (the client global).</summary>
	public static Ang EyeAngles() => LocalPlayer().EyeAngles();
	/// <summary>EyeVector() (client global): the view direction of the local player, EyeAngles():Forward().</summary>
	public static Vec3 EyeVector() => EyeAngles().Forward();

	/// <summary>Vector:ToScreen(). GAP: the engine layer owns the camera; <see cref="ToScreenProvider"/> answers, without one the point is off screen.</summary>
	public static Func<Vec3, ScreenPos>? ToScreenProvider;
	public static ScreenPos ToScreen( this Vec3 v ) => ToScreenProvider?.Invoke( v ) ?? new ScreenPos( 0, 0, false );

	/// <summary>
	/// DrawColorModify(tab): the colour modify screen-space effect. GAP: no post process stack in the shim, recorded for the engine layer.
	/// </summary>
	public static void DrawColorModify( Dictionary<string, double> tab ) => ClientDraw.Log( $"DrawColorModify({tab.Count})" );

	/// <summary>DrawMotionBlur(addalpha, drawalpha, delay): GAP, see DrawColorModify.</summary>
	public static void DrawMotionBlur( double addalpha, double drawalpha, double delay ) => ClientDraw.Log( $"DrawMotionBlur({addalpha},{drawalpha},{delay})" );

	/// <summary>DrawBloom(darken, multiply, sizex, sizey, passes, color, colr, colg, colb): GAP, see DrawColorModify.</summary>
	public static void DrawBloom( double darken, double multiply, double sizex, double sizey, double passes, double color, double colr, double colg, double colb )
		=> ClientDraw.Log( $"DrawBloom({darken},{multiply},{sizex},{sizey},{passes},{color},{colr},{colg},{colb})" );

	/// <summary>DrawSunbeams(darken, multiply, sunsize, sunx, suny): GAP, see DrawColorModify.</summary>
	public static void DrawSunbeams( double darken, double multiply, double sunsize, double sunx, double suny )
		=> ClientDraw.Log( $"DrawSunbeams({darken},{multiply},{sunsize},{sunx},{suny})" );
}

public static partial class render
{
	/// <summary>render.SupportsPixelShaders_2_0(). GAP: the engine layer answers (S&amp;box always has pixel shaders).</summary>
	public static bool SupportsPixelShaders_2_0() => true;
}

public static partial class render
{
	/// <summary>render.GetDXLevel(): GAP, S&amp;box has no DirectX level; the engine layer answers (95 is DX9).</summary>
	public static int GetDXLevel() => 95;
	/// <summary>render.UpdateRefractTexture(): GAP, recorded for the engine layer (the refraction texture of the frame).</summary>
	public static void UpdateRefractTexture() => ClientDraw.Log( "render.UpdateRefractTexture()" );
}

public sealed partial class MaterialRef
{
	/// <summary>IMaterial:SetInt(key, value).</summary>
	public readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> Ints = new(); // the materials are statics shared by the worlds of parallel threads
	public void SetInt( string k, int v ) => Ints[k] = v;
}

public static partial class Gmod
{
	/// <summary>Angle:Forward().</summary>
	public static Vec3 Forward( this Ang a ) => SourceMath.AngleVectors( a ).Forward;
	/// <summary>Angle:Right().</summary>
	public static Vec3 Right( this Ang a ) => SourceMath.AngleVectors( a ).Right;
	/// <summary>Angle:Up().</summary>
	public static Vec3 Up( this Ang a ) => SourceMath.AngleVectors( a ).Up;
	/// <summary>Angle:RotateAroundAxis(axis, degrees): the Lua rotates the angle in place; the value is returned, callers assign it back.</summary>
	public static Ang RotateAroundAxis( this Ang a, Vec3 axis, double degrees ) => SourceMath.RotateAroundAxis( a, axis, degrees );
}

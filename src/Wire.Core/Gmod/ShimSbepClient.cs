using System.Linq;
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
public static partial class input
{
	/// <summary>input.LookupKeyBinding(button): the console command bound to the key, nil without one. GAP: the engine layer knows the bindings of the local player.</summary>
	public static string? LookupKeyBinding( int button ) => GmodWorld.Current.KeyBindingProvider?.Invoke( button );
	public static Func<bool>? ShiftDown;
	public static bool IsShiftDown() => ShiftDown?.Invoke() ?? false;
	/// <summary>input.IsControlDown(): GAP like <see cref="IsShiftDown"/>.</summary>
	public static Func<bool>? ControlDown;
	public static bool IsControlDown() => ControlDown?.Invoke() ?? false;
}

public static partial class render
{
	/// <summary>render.DrawQuadEasy(pos, normal, width, height, color, rotation): GAP, the engine layer draws the quad of the current material.</summary>
	public static void DrawQuadEasy( Vec3 pos, Vec3 normal, double width, double height ) => DrawQuadEasy( pos, normal, width, height, Gmod.color_white, 0 );
	/// <summary>
	/// render.DrawQuadEasy(pos, normal, width, height, color, rotation): recorded for the engine layer, which draws the quad of the current material.
	/// TexStart holds the rotation, TexEnd the $frame the Lua set on the material with IMaterial:SetInt at the time of the call (-1 for none), since
	/// the material is shared and the next call may set another frame.
	/// </summary>
	public static void DrawQuadEasy( Vec3 pos, Vec3 normal, double width, double height, WireColor color, double rotation )
	{
		var w = GmodWorld.Current;
		var m = w.CurrentMaterial;
		var frame = m != null && m.Ints.TryGetValue( "$frame", out var f ) ? f : -1;
		w.RaiseRender( new RenderCall( "DrawQuadEasy", m, w.CurrentOverride, pos, normal, width, height, rotation, frame, color, null ) );
		ClientDraw.Log( $"render.DrawQuadEasy({pos},{normal},{width},{height},{rotation})" );
	}
}

public static partial class cam
{
	/// <summary>cam.Start3D(pos, ang) / cam.End3D(): GAP, the engine layer owns the camera.</summary>
	public static void Start3D( Vec3 pos, Ang ang ) => ClientDraw.Log( $"cam.Start3D({pos},{ang})" );
	public static void End3D() => ClientDraw.Log( "cam.End3D()" );
}

public static partial class spawnmenu
{
	/// <summary>The content types: spawnmenu.AddContentType(name, func(container, obj)) of GMod; "model" is the one the sandbox gamemode registers.</summary>
	static readonly Dictionary<string, Func<Panel?, Dictionary<string, object?>, Panel?>> contentTypes = new()
	{
		// the "model" content type of sandbox: a SpawnIcon of the model (GAP: the engine layer's spawnmenu draws the icon)
		["model"] = ( container, data ) =>
		{
			var icon = new Panel { Class = "SpawnIcon" };
			if ( container != null ) icon.SetParent( container );
			icon.IconModel = (string?)data["model"] ?? "";
			return icon;
		},
	};

	/// <summary>spawnmenu.AddContentType(name, func): the function that makes the icon of an object of that type.</summary>
	public static void AddContentType( string name, Func<Panel?, Dictionary<string, object?>, Panel?> func ) => contentTypes[name] = func;

	/// <summary>spawnmenu.GetContentType(name): the function that puts a content icon into a container, nil for a name that is not a content type.</summary>
	public static Func<Panel?, Dictionary<string, object?>, Panel?>? GetContentType( string name ) => contentTypes.TryGetValue( name, out var f ) ? f : null;

	/// <summary>spawnmenu.CreateContentIcon(type, parent, data): the icon of GetContentType(type), nil without one.</summary>
	public static Panel? CreateContentIcon( string type, Panel? parent, Dictionary<string, object?> data ) => GetContentType( type )?.Invoke( parent, data );

	/// <summary>spawnmenu.AddCreationTab(name, func, material, order): the tabs of the creation menu; the panel is made when the tab is opened.</summary>
	public static readonly List<(string Name, Func<Panel> Func, string Material, int Order)> CreationTabs = new();
	public static void AddCreationTab( string name, Func<Panel> func, string material, int order ) => CreationTabs.Add( (name, func, material, order) );

	/// <summary>spawnmenu.AddToolCategory(tab, relativePath, text): the categories of the tool menu.</summary>
	public static readonly List<(string Tab, string RelativePath, string Text)> ToolCategories = new();
	public static void AddToolCategory( string tab, string relativePath, string text ) => ToolCategories.Add( (tab, relativePath, text) );
}

public partial class Panel
{
	/// <summary>Panel:Clear(deleteChildren): the children go (as <see cref="Clear()"/>).</summary>
	public void Clear( bool deleteChildren ) => Clear();
	/// <summary>The panel a ContentPanel shows (SpawnmenuContentPanel:SwitchPanel(panel)).</summary>
	public Panel? CurrentPanel;
	/// <summary>SpawnmenuContentPanel:SwitchPanel(panel): the shown panel is hidden, the new one is shown.</summary>
	public void SwitchPanel( Panel panel )
	{
		CurrentPanel?.SetVisible( false );
		CurrentPanel = panel;
		panel.SetVisible( true );
	}
	/// <summary>DTree_Node:AddNode(name, icon).</summary>
	public Panel AddNode( string name, string icon ) { var n = AddNode( name ); n.Image = icon; return n; }
}

// ---- the spawnmenu panels lua/stargate/client/menu.lua makes ----

/// <summary>
/// ContentIcon (garrysmod/lua/vgui/contenticon.lua): the icon of the spawn menu. The three functions menu.lua puts on each icon
/// (icon.SetAdminOnly = function(self,admin), icon.DoMiddleClick, icon.OpenMenu = function(icon)) are delegate members, set by the file.
/// </summary>
public sealed class ContentIcon : Panel
{
	public string ContentType = "", SpawnName = "", Name = "", Material = "", NPCWeapon = "";
	/// <summary>self.imgAdmin of SetAdminOnly.</summary>
	public Panel? imgAdmin;
	/// <summary>icon.SetAdminOnly = function(self, admin) ... end: the shield image of an admin only icon.</summary>
	public Action<ContentIcon, bool> SetAdminOnly = ( self, admin ) => { };
	/// <summary>icon.DoMiddleClick = function() ... end.</summary>
	public Action? DoMiddleClick;
	/// <summary>icon.OpenMenu = function( icon ) ... end.</summary>
	public Action<ContentIcon>? OpenMenu;
	public void SetContentType( string t ) => ContentType = t;
	public void SetSpawnName( string s ) => SpawnName = s;
	public void SetName( string n ) => Name = n;
	public void SetMaterial( string m ) => Material = m;
	public void SetNPCWeapon( string w ) => NPCWeapon = w;
	public ContentIcon() { Class = "ContentIcon"; }
}

public partial class Panel
{
	/// <summary>ContentContainer:SetTriggerSpawnlistChange(b).</summary>
	public bool TriggerSpawnlistChange = true;
	public void SetTriggerSpawnlistChange( bool b ) => TriggerSpawnlistChange = b;
	/// <summary>node.DoPopulate = function(self) ... end and self.PropPanel of a DTree node.</summary>
	public Action<Panel>? DoPopulate;
	public Panel? PropPanel;
	/// <summary>ContentContainer:Add(panel) / DTree:Add: the panel becomes a child.</summary>
	public void Add( Panel panel ) => panel.SetParent( this );
	/// <summary>DTree:Root(): the root node, here the tree itself (the nodes are its children).</summary>
	public Panel Root() => this;
	/// <summary>DTree_Node:GetChildNode(i): the i-th (0 based) child node, nil without one.</summary>
	public Panel? GetChildNode( int i ) { var nodes = Children.Where( c => c.Class == "DTree_Node" ).ToList(); return i >= 0 && i < nodes.Count ? nodes[i] : null; }
	/// <summary>DTree_Node:InternalDoClick(): the node's DoClick runs.</summary>
	public void InternalDoClick() => DoClick?.Invoke( this );
	/// <summary>SpawnmenuContentPanel:CallPopulateHook(name): hook.Run(name, self.ContentNavBar.Tree...), here the content panel, the tree and its root node.</summary>
	public void CallPopulateHook( string name ) { var tree = new Panel { Class = "DTree" }; tree.SetParent( this ); hook.Call( name, this, tree, tree ); }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Client calls of weapon_gdo (the SWEP Construction Kit by Clavus, the render target screen, the Derma menus of the GDO and iris_computer).
// GAP: S&box has no Derma, no render targets, no bone matrices on clientside models, no cam library. Every call keeps its Lua name and
// arguments and is recorded (state on the object, <see cref="ClientDraw.Log"/> for draw calls); the engine layer replays them.

public partial class Panel
{
	public string Image = "";
	public bool AllowNonAscii, MultiSelect = true;
	public int CaretPos;
	public int SortColumn;
	public readonly List<string> Columns = new();
	public readonly List<PanelLine> Lines = new();
	/// <summary>DNumSlider.TextArea.</summary>
	public Panel? TextArea;
	public WireColor TextColor;
	public Action<Panel>? OnTextChanged;
	public Action<Panel, int, PanelLine>? OnRowSelected;

	/// <summary>Panel:GetValue() of a text entry (C# cannot overload on the return type of <see cref="GetValue()"/>).</summary>
	public string GetValueString() => Text;
	public virtual void Center() { X = (Gmod.ScreenW - W) / 2; Y = (Gmod.ScreenH - H) / 2; }
	public virtual void Close() => Remove();
	public virtual void SetImage( string? path ) => Image = path ?? "";
	public void SetAllowNonAsciiCharacters( bool b ) => AllowNonAscii = b;
	public int GetCaretPos() => CaretPos;
	public void SetCaretPos( int p ) => CaretPos = p;
	public virtual void SetTextColor( WireColor c ) => TextColor = c;
	public Panel AddColumn( string name )
	{
		Columns.Add( name );
		var c = new Panel { Class = "DListView_Column", Text = name, Parent = this };
		ColumnPanels.Add( c );
		c.ColumnID = ColumnPanels.Count;
		// DListView_Column:DoClick(): self:GetParent():SortByColumn(self:GetColumnID(), self:GetDescending()); self:SetDescending(!self:GetDescending())
		c.DoClick = col => { col.Parent!.SortByColumn( col.ColumnID, col.Descending ); col.Descending = !col.Descending; };
		return c;
	}
	public PanelLine AddLine( params object?[] cols ) { var l = new PanelLine( cols.Select( c => c is double d ? Lua.Num( d ) : c?.ToString() ?? "" ).ToArray() ); Lines.Add( l ); l.ID = Lines.Count; return l; }
	/// <summary>Panel:Clear(): the lines of a list view, the items and the children of the others (DTree, DPanel).</summary>
	public virtual void Clear()
	{
		Lines.Clear(); Items.Clear();
		if ( Class != "DListView" ) foreach ( var c in Children.ToArray() ) c.Remove();
	}
	public void SortByColumn( int column, bool desc = false )
	{
		if ( SortByColumnOverride != null ) { SortByColumnOverride(); return; } // mylist.SortByColumn = function() end
		SortColumn = column;
		var idx = Math.Max( 0, column - 1 );
		var sorted = (desc ? Lines.OrderByDescending( l => l.GetColumnText( column ), StringComparer.Ordinal ) : Lines.OrderBy( l => l.GetColumnText( column ), StringComparer.Ordinal )).ToList();
		Lines.Clear(); Lines.AddRange( sorted );
	}
	public void SetMultiSelect( bool b ) => MultiSelect = b;
	/// <summary>DFrame:SetDeleteOnClose(b): the default argument is true as in GMod.</summary>
	/// <summary>The Lua fields a script puts on a panel (button.turnOff = on).</summary>
	public readonly Dictionary<string, object?> Fields = new();
	public object? this[string key] { get => Fields.TryGetValue( key, out var v ) ? v : null; set => Fields[key] = value; }
	public bool DeleteOnClose = true;
	public void SetDeleteOnClose( bool b = true ) => DeleteOnClose = b;
	/// <summary>Panel:IsVisible().</summary>
	public bool IsVisible() => Visible && !Removed;
	/// <summary>DFrame:IsActive(): GAP, the engine layer knows the focus; a popup that is not removed is the active one.</summary>
	public virtual bool IsActive() => Popup && !Removed;
}

/// <summary>The cells of a DListView line, indexed from 1 as the Lua table is.</summary>
public sealed class PanelCells
{
	readonly List<Panel> cells;
	public PanelCells( List<Panel> c ) { cells = c; }
	public Panel this[int i] => cells[i - 1];
	/// <summary>#Line.Columns.</summary>
	public int Count => cells.Count;
	internal void Add( Panel p ) => cells.Add( p );
}

/// <summary>A row of a DListView.</summary>
public sealed partial class PanelLine
{
	/// <summary>Line.Data (1 based in the Lua): the text of each cell (DListView_Line:SetColumnText keeps it next to the label).</summary>
	readonly List<string> cols;
	/// <summary>Line.Columns[i] (1 based): the label of each cell.</summary>
	public readonly PanelCells Columns;
	public PanelLine( string[] c ) { cols = c.ToList(); Columns = new PanelCells( c.Select( t => new Panel { Class = "DListViewLabel", Text = t } ).ToList() ); }
	/// <summary>DListView_Line:SetColumnText(i, text): a label is made for a new column; self.Data[i] = text.</summary>
	public void SetColumnText( int i, string text )
	{
		while ( cols.Count < i ) { cols.Add( "" ); Columns.Add( new Panel { Class = "DListViewLabel" } ); }
		Columns[i].SetText( text );
		cols[i - 1] = text;
	}
	/// <summary>DListView_Line:SetValue(i, text) is SetColumnText; GetValue(i) is self.Data[i] (nil past the cells).</summary>
	public void SetValue( int i, string text ) => SetColumnText( i, text );
	public string? GetValue( int i ) => i >= 1 && i <= cols.Count ? cols[i - 1] : null;
	/// <summary>Line:GetColumnText(i): 1 based.</summary>
	/// <summary>Line:GetID() (1 based, the order of AddLine) / Line:SetSelected(b) / Line.m_bSelected.</summary>
	public int ID;
	public bool Selected;
	public int GetID() => ID;
	public void SetSelected( bool b ) => Selected = b;
	public bool IsSelected() => Selected;
	public string GetColumnText( int i ) => i >= 1 && i <= cols.Count ? cols[i - 1] : "";
	/// <summary>The Lua fields a script puts on a line (node.res = v).</summary>
	public readonly Dictionary<string, object?> Fields = new();
	public object? this[string key] { get => Fields.TryGetValue( key, out var v ) ? v : null; set => Fields[key] = value; }
}

/// <summary>Matrix() with the Scale call the SWEP Construction Kit uses.</summary>
public sealed class Matrix
{
	public Vec3 ScaleVector = new( 1, 1, 1 );
	public void Scale( Vec3 v ) => ScaleVector = new Vec3( ScaleVector.X * v.X, ScaleVector.Y * v.Y, ScaleVector.Z * v.Z );
}

public sealed partial class MaterialRef
{
	/// <summary>IMaterial:SetTexture(name, texture) with a render target.</summary>
	public RenderTarget? Texture;
	public void SetTexture( string name, RenderTarget rt ) { Texture = rt; Params[name] = rt.Name; }
}

/// <summary>A clientside model (ClientsideModel(...)) or the view model: the state the Lua sets, for the engine layer to draw.</summary>
public sealed class ClientModel
{
	public string Model = "";
	public Vec3 Pos; public Ang Angles;
	public Entity? Parent;
	public bool NoDraw;
	public string Material = "";
	public int Skin;
	public readonly Dictionary<int, int> Bodygroups = new();
	public Vec3? RenderMultiply;
	public WireColor Color = new( 255, 255, 255, 255 );
	public bool Valid = true;
	/// <summary>GetBoneCount()/GetBoneName/GetBoneParent: what the engine layer's model has; none by default.</summary>
	public List<(string Name, int Parent)> Bones = new();
	public Func<int, (Vec3 Pos, Ang Ang)?>? BoneMatrix;
	readonly Dictionary<int, Vec3> boneScale = new(), bonePos = new();
	readonly Dictionary<int, Ang> boneAng = new();

	public bool IsValid() => Valid;
	public void SetPos( Vec3 p ) => Pos = p;
	public void SetAngles( Ang a ) => Angles = a;
	public void SetParent( Entity e ) => Parent = e;
	public void SetNoDraw( bool b ) => NoDraw = b;
	public void SetColor( WireColor c ) => Color = c;
	public void SetMaterial( string m ) => Material = m;
	public string GetMaterial() => Material;
	public void SetSkin( int s ) => Skin = s;
	public int GetSkin() => Skin;
	public void SetBodygroup( int k, int v ) => Bodygroups[k] = v;
	public int GetBodygroup( int k ) => Bodygroups.TryGetValue( k, out var v ) ? v : 0;
	/// <summary>Entity:EnableMatrix("RenderMultiply", matrix) with matrix:Scale(size).</summary>
	public void EnableMatrix( string name, Matrix matrix ) => RenderMultiply = matrix.ScaleVector;
	public void DrawModel() => ClientDraw.Log( $"model:DrawModel({Model})" );
	public int GetBoneCount() => Bones.Count;
	public string GetBoneName( int i ) => i >= 0 && i < Bones.Count ? Bones[i].Name : "";
	public int GetBoneParent( int i ) => i >= 0 && i < Bones.Count ? Bones[i].Parent : -1;
	/// <summary>Entity:LookupBone(name): the index, null (false) when the model has no such bone.</summary>
	public int? LookupBone( string name ) { var i = Bones.FindIndex( b => b.Name == name ); return i >= 0 ? i : null; }
	/// <summary>Entity:GetBoneMatrix(bone): translation and angles, null when the engine layer has none.</summary>
	public (Vec3 Pos, Ang Ang)? GetBoneMatrix( int bone ) => BoneMatrix?.Invoke( bone );
	public void ManipulateBoneScale( int i, Vec3 s ) => boneScale[i] = s;
	public void ManipulateBoneAngles( int i, Ang a ) => boneAng[i] = a;
	public void ManipulateBonePosition( int i, Vec3 p ) => bonePos[i] = p;
	public Vec3 GetManipulateBoneScale( int i ) => boneScale.TryGetValue( i, out var v ) ? v : new Vec3( 1, 1, 1 );
	public Ang GetManipulateBoneAngles( int i ) => boneAng.TryGetValue( i, out var v ) ? v : new Ang( 0, 0, 0 );
	public Vec3 GetManipulateBonePosition( int i ) => bonePos.TryGetValue( i, out var v ) ? v : Vec3.Zero;
}

/// <summary>A render target (GetRenderTarget(name, w, h)).</summary>
public sealed class RenderTarget { public string Name = ""; public int W, H; /// rt:GetName()
	 public string GetName() => Name; }

public sealed partial class GmodWorld
{
	internal RenderTarget? CurrentRenderTarget;
}

public partial class Entity
{
	// Bone API of the view model entity (the SWEP Construction Kit). GAP: the engine layer fills ModelBones / BoneMatrixProvider from the model.
	public List<(string Name, int Parent)> ModelBones = new();
	public Func<int, (Vec3 Pos, Ang Ang)?>? BoneMatrixProvider;
	readonly Dictionary<int, Vec3> boneScale = new(), bonePos = new();
	readonly Dictionary<int, Ang> boneAng = new();
	public int GetBoneCount() => ModelBones.Count;
	public string GetBoneName( int i ) => i >= 0 && i < ModelBones.Count ? ModelBones[i].Name : "";
	public int GetBoneParent( int i ) => i >= 0 && i < ModelBones.Count ? ModelBones[i].Parent : -1;
	/// <summary>Entity:LookupBone(name): the index, null (false) when the model has no such bone.</summary>
	public int? LookupBone( string name ) { var i = ModelBones.FindIndex( b => b.Name == name ); return i >= 0 ? i : null; }
	public (Vec3 Pos, Ang Ang)? GetBoneMatrix( int bone ) => BoneMatrixProvider?.Invoke( bone );
	public void ManipulateBoneScale( int i, Vec3 s ) => boneScale[i] = s;
	public void ManipulateBoneAngles( int i, Ang a ) => boneAng[i] = a;
	public void ManipulateBonePosition( int i, Vec3 p ) => bonePos[i] = p;
	public Vec3 GetManipulateBoneScale( int i ) => boneScale.TryGetValue( i, out var v ) ? v : new Vec3( 1, 1, 1 );
	public Ang GetManipulateBoneAngles( int i ) => boneAng.TryGetValue( i, out var v ) ? v : new Ang( 0, 0, 0 );
	public Vec3 GetManipulateBonePosition( int i ) => bonePos.TryGetValue( i, out var v ) ? v : Vec3.Zero;
}

public static partial class Gmod
{
	/// <summary>Matrix().</summary>
	public static Matrix Matrix() => new();
	public const int RENDER_GROUP_VIEW_MODEL_OPAQUE = 5;
	/// <summary>ClientsideModel(model, group): GAP, the engine layer owns the entity; null (NULL) when it makes none.</summary>
	public static ClientModel? ClientsideModel( string model, int group ) => new ClientModel { Model = model };
	/// <summary>GetRenderTarget(name, w, h).</summary>
	public static RenderTarget GetRenderTarget( string name, int w, int h ) => new() { Name = name, W = w, H = h };
	/// <summary>GetConVarString(name).</summary>
	public static string GetConVarString( string name ) => GmodWorld.Current.ClientConVarDefaults.TryGetValue( name, out var v ) ? v : "";
}

public static partial class render
{
	public static RenderTarget? GetRenderTarget() => GmodWorld.Current.CurrentRenderTarget;
	public static void SetRenderTarget( RenderTarget? rt ) { GmodWorld.Current.CurrentRenderTarget = rt; ClientDraw.Log( $"render.SetRenderTarget({rt?.Name})" ); }
	static readonly Stack<RenderTarget?> targets = new();
	/// <summary>render.PushRenderTarget(rt): the current target is kept and rt becomes the current one.</summary>
	public static void PushRenderTarget( RenderTarget? rt ) { targets.Push( GmodWorld.Current.CurrentRenderTarget ); SetRenderTarget( rt ); }
	/// <summary>render.PopRenderTarget(): the target before the push is current again.</summary>
	public static void PopRenderTarget() { SetRenderTarget( targets.Count > 0 ? targets.Pop() : null ); }
	public static void SetViewPort( double x, double y, double w, double h ) => ClientDraw.Log( $"render.SetViewPort({x},{y},{w},{h})" );
	public static void Clear( double r, double g, double b, double a ) => ClientDraw.Log( $"render.Clear({r},{g},{b},{a})" );
	public static void SetColorModulation( double r, double g, double b ) => ClientDraw.Log( $"render.SetColorModulation({r},{g},{b})" );
	public static void SetBlend( double a ) => ClientDraw.Log( $"render.SetBlend({a})" );
	public static void SuppressEngineLighting( bool b ) => ClientDraw.Log( $"render.SuppressEngineLighting({b})" );
}

public static partial class cam
{
	public static void Start2D() => ClientDraw.Log( "cam.Start2D()" );
	public static void End2D() => ClientDraw.Log( "cam.End2D()" );
	/// <summary>cam.Start3D2D(pos, ang, scale): recorded (A = pos, B = the angle as p y r, W = scale); the engine layer draws the 2D calls up to End3D2D on that plane.</summary>
	public static void Start3D2D( Vec3 pos, Ang ang, double scale )
	{
		ClientDraw.Log( $"cam.Start3D2D({pos},{ang},{scale})" );
		GmodWorld.CurrentOrNull?.RaiseRender( new RenderCall( "Start3D2D", null, null, pos, new Vec3( ang.P, ang.Y, ang.R ), scale, 0, 0, 0, new WireColor( 255, 255, 255, 255 ), null ) );
	}
	public static void End3D2D()
	{
		ClientDraw.Log( "cam.End3D2D()" );
		GmodWorld.CurrentOrNull?.RaiseRender( new RenderCall( "End3D2D", null, null, Vec3.Zero, Vec3.Zero, 0, 0, 0, 0, new WireColor( 255, 255, 255, 255 ), null ) );
	}
}

public static partial class surface
{
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Dictionary<string, object?>> Fonts = new();
	public static string CurrentFont = "";
	public static (double X, double Y) TextPos;
	public static void CreateFont( string name, Dictionary<string, object?> font ) => Fonts[name] = font;
	/// <summary>surface.GetTextSize(text): GAP, the engine layer measures; the font's "size" is the height and about half of it the advance of a glyph.</summary>
	public static (double W, double H) GetTextSize( string text )
	{
		var size = Fonts.TryGetValue( CurrentFont, out var f ) && f.TryGetValue( "size", out var s ) && s is double d ? d : 16;
		return (text.Length * size * 0.5, size);
	}
	public static void SetTextPos( double x, double y ) => TextPos = (x, y);
	public static void DrawText( string text ) => ClientDraw.Log( $"surface.DrawText({text},{TextPos.X},{TextPos.Y})" );
	public static void SetTexture( MaterialRef m ) => ClientDraw.Log( $"surface.SetTexture({m.Name})" );
}

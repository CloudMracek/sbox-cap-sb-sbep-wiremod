using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What the sgc_monitor files (entities/sgc_monitor/shared.lua, init.lua, cl_init.lua, screens/*.lua) call that no other port needed:
// the NW2 variable API with Entity:SetNWVarProxy, surface/render/cam calls of the 2D screen, the Matrix translation, and the helper
// functions cl_init.lua / screens/gate_data.lua add to the draw library. GAP: S&box has no Source 2D renderer; every draw call keeps its
// Lua name and arguments and is recorded (ClientDraw.Log / RenderCall); the engine layer replays them.

public partial class Entity
{
	readonly Dictionary<string, object?> nw2 = new();
	readonly Dictionary<string, List<Action<Entity, string, object?, object?>>> nwProxies = new();
	/// <summary>Entity:SetNWVarProxy(name, fn(ent, name, old, new)): fn runs when the networked variable changes.</summary>
	public void SetNWVarProxy( string name, Action<Entity, string, object?, object?> fn )
	{
		nwProxies[name] = new() { fn };
	}
	/// <summary>The NW2 variables a client mirror is given; the proxies run on a change as the client does when the update arrives.</summary>
	public void SetNW2Raw( string k, object? v ) => SetNW2( k, v );
	void SetNW2( string k, object? v )
	{
		nw2.TryGetValue( k, out var old );
		nw2[k] = v;
		if ( !Equals( old, v ) && nwProxies.TryGetValue( k, out var list ) )
			foreach ( var fn in list.ToArray() ) fn( this, k, old, v );
	}
	T GetNW2<T>( string k, T def ) => nw2.TryGetValue( k, out var v ) && v is T t ? t : def;
	public IReadOnlyDictionary<string, object?> NW2Vars => nw2;
	public void SetNW2Bool( string k, bool v ) => SetNW2( k, v );
	public void SetNW2Int( string k, int v ) => SetNW2( k, v );
	public void SetNW2Float( string k, double v ) => SetNW2( k, v );
	public void SetNW2Entity( string k, Entity? v ) => SetNW2( k, v );
	public bool GetNW2Bool( string k, bool def = false ) => GetNW2( k, def );
	public int GetNW2Int( string k, int def = 0 ) => GetNW2( k, def );
	public double GetNW2Float( string k, double def = 0 ) => GetNW2( k, def );
	public Entity? GetNW2Entity( string k ) => GetNW2<Entity?>( k, null );
	public Entity? GetNW2Entity( string k, Entity? def ) => GetNW2<Entity?>( k, def );
	// Entity:SetNW2String / GetNW2String: the string pair; the default of GetNW2String may be a number in the Lua (ent:GetNW2String("SDCode",0)).
	public void SetNW2String( string k, string v ) => SetNW2( k, v );
	public string GetNW2String( string k, string def = "" ) => GetNW2( k, def );
	/// <summary>Entity:EmitSound(path, level, pitch, volume): GAP, the volume is not carried by the sound event of the shim.</summary>
	public void EmitSound( string path, double level, double pitch, double volume ) => EmitSound( path, level, pitch );
	/// <summary>Entity:TestPVS(ent): GAP, the engine layer answers (what the server's PVS has for that player); in the headless world the entity is visible.</summary>
	public bool TestPVS( Entity other ) => World.TestPVSProvider?.Invoke( this, other ) ?? true;
	/// <summary>Entity:AddOriginToPVS(pos).</summary>
	public void AddOriginToPVS( Vec3 pos ) => World.PvsOrigins.Add( pos );
}

public sealed partial class GmodWorld
{
	public Func<Entity, Entity, bool>? TestPVSProvider;
	public readonly List<Vec3> PvsOrigins = new();
	/// <summary>The scissor rect and stencil state of the 2D drawing, as set by render.SetScissorRect and the Stencil calls.</summary>
	public (double X1, double Y1, double X2, double Y2, bool Enable) ScissorRect;
	public bool StencilEnabled;
}

public sealed partial class Matrix
{
	/// <summary>The translation of the matrix (VMatrix:GetTranslation()).</summary>
	public Vec3 Translation = Vec3.Zero;
	/// <summary>VMatrix:Translate(vec): the translation of the matrix; the engine layer applies it with the scale on cam.PushModelMatrix.</summary>
	public void Translate( Vec3 v ) => Translation = new Vec3( Translation.X + v.X, Translation.Y + v.Y, Translation.Z + v.Z );
	public Vec3 GetTranslation() => Translation;
}

public static partial class surface
{
	/// <summary>surface.DrawTexturedRectRotated(x, y, w, h, rot): the rectangle is centred on x, y.</summary>
	public static void DrawTexturedRectRotated( double x, double y, double w, double h, double rot )
	{
		ClientDraw.Log( $"surface.DrawTexturedRectRotated({x},{y},{w},{h},{rot})" );
		GmodWorld.CurrentOrNull?.RaiseRender( new RenderCall( "DrawTexturedRectRotated", null, null, new Vec3( x, y, 0 ), new Vec3( rot, 0, 0 ), w, h, 0, 0, new WireColor( 255, 255, 255, 255 ), null ) );
	}
	public static void SetAlphaMultiplier( double a ) => ClientDraw.Log( $"surface.SetAlphaMultiplier({a})" );
}

/// <summary>The table render.RenderView takes.</summary>
public sealed class RenderViewTable
{
	public Vec3 origin; public Ang angles;
	public double x, y, w, h, fov;
	public bool drawviewmodel;
}

public static partial class render
{
	/// <summary>render.RenderView(view): recorded (A = origin, B = angles p y r, W/H = size, TexStart = x, TexEnd = y); the engine layer renders the view into the rect.</summary>
	public static void RenderView( RenderViewTable v )
	{
		ClientDraw.Log( $"render.RenderView({v.origin},{v.angles},{v.x},{v.y},{v.w},{v.h},{v.fov})" );
		GmodWorld.CurrentOrNull?.RaiseRender( new RenderCall( "RenderView", null, null, v.origin, new Vec3( v.angles.P, v.angles.Y, v.angles.R ), v.w, v.h, v.x, v.y, new WireColor( 255, 255, 255, 255 ), null ) );
	}
	public static void SetScissorRect( double x1, double y1, double x2, double y2, bool enable )
	{
		GmodWorld.Current.ScissorRect = (x1, y1, x2, y2, enable);
		ClientDraw.Log( $"render.SetScissorRect({x1},{y1},{x2},{y2},{enable})" );
	}
	/// <summary>render.PushRenderTarget(rt, x, y, w, h): the viewport is recorded, the target is pushed as with one argument. GAP: the viewport is not applied.</summary>
	public static void PushRenderTarget( RenderTarget? rt, double x, double y, double w, double h )
	{
		ClientDraw.Log( $"render.PushRenderTarget({x},{y},{w},{h})" );
		PushRenderTarget( rt );
	}
	public static void ClearStencil() => ClientDraw.Log( "render.ClearStencil()" );
	public static void SetStencilEnable( bool b ) { GmodWorld.Current.StencilEnabled = b; ClientDraw.Log( $"render.SetStencilEnable({b})" ); }
	public static void SetStencilWriteMask( int v ) => ClientDraw.Log( $"render.SetStencilWriteMask({v})" );
	public static void SetStencilTestMask( int v ) => ClientDraw.Log( $"render.SetStencilTestMask({v})" );
	public static void SetStencilReferenceValue( int v ) => ClientDraw.Log( $"render.SetStencilReferenceValue({v})" );
	public static void SetStencilCompareFunction( int v ) => ClientDraw.Log( $"render.SetStencilCompareFunction({v})" );
	public static void SetStencilPassOperation( int v ) => ClientDraw.Log( $"render.SetStencilPassOperation({v})" );
	public static void SetStencilFailOperation( int v ) => ClientDraw.Log( $"render.SetStencilFailOperation({v})" );
	public static void SetStencilZFailOperation( int v ) => ClientDraw.Log( $"render.SetStencilZFailOperation({v})" );
	public const int STENCILOPERATION_KEEP = 1, STENCILOPERATION_ZERO = 2, STENCILOPERATION_REPLACE = 3, STENCILOPERATION_INCRSAT = 4,
		STENCILOPERATION_DECRSAT = 5, STENCILOPERATION_INVERT = 6, STENCILOPERATION_INCR = 7, STENCILOPERATION_DECR = 8;
	public const int STENCILCOMPARISONFUNCTION_NEVER = 1, STENCILCOMPARISONFUNCTION_LESS = 2, STENCILCOMPARISONFUNCTION_EQUAL = 3,
		STENCILCOMPARISONFUNCTION_LESSEQUAL = 4, STENCILCOMPARISONFUNCTION_GREATER = 5, STENCILCOMPARISONFUNCTION_NOTEQUAL = 6,
		STENCILCOMPARISONFUNCTION_GREATEREQUAL = 7, STENCILCOMPARISONFUNCTION_ALWAYS = 8;
}

public static partial class cam
{
	public static readonly Stack<Matrix> ModelMatrices = new();
	/// <summary>cam.PushModelMatrix(matrix): recorded; the engine layer applies the translation and scale to the 2D calls up to PopModelMatrix.</summary>
	public static void PushModelMatrix( Matrix m )
	{
		ModelMatrices.Push( m );
		ClientDraw.Log( $"cam.PushModelMatrix({m.GetTranslation()},{m.ScaleVector})" );
		GmodWorld.CurrentOrNull?.RaiseRender( new RenderCall( "PushModelMatrix", null, null, m.GetTranslation(), m.ScaleVector, 0, 0, 0, 0, new WireColor( 255, 255, 255, 255 ), null ) );
	}
	public static void PopModelMatrix()
	{
		if ( ModelMatrices.Count > 0 ) ModelMatrices.Pop();
		ClientDraw.Log( "cam.PopModelMatrix()" );
		GmodWorld.CurrentOrNull?.RaiseRender( new RenderCall( "PopModelMatrix", null, null, Vec3.Zero, Vec3.Zero, 0, 0, 0, 0, new WireColor( 255, 255, 255, 255 ), null ) );
	}
}

/// <summary>The functions cl_init.lua and screens/gate_data.lua add to the draw library (the shim's draw class is not partial).</summary>
public static class SgcDraw
{
	/// <summary>draw.OutlinedBox(x, y, w, h, thickness): cl_init.lua "hi garrysmod.com, i am so lazy".</summary>
	public static void OutlinedBox( double x, double y, double w, double h, double thickness )
	{
		for ( var i = 0; i <= thickness - 1; i++ )
			surface.DrawOutlinedRect( x + i, y + i, w - i * 2, h - i * 2 );
	}
	/// <summary>draw.DrawTLine(x1, y1, x2, y2, sz): screens/gate_data.lua; a vertical or horizontal line is a rect, any other a rotated textured rect.</summary>
	public static void DrawTLine( double x1, double y1, double x2, double y2, double? sz = null )
	{
		if ( x1 == x2 )
		{
			// vertical line
			var wid = ( sz ?? 1 ) / 2;
			surface.DrawRect( x1 - wid, y1, wid * 2, y2 - y1 );
		}
		else if ( y1 == y2 )
		{
			// horizontal line
			var wid = ( sz ?? 1 ) / 2;
			surface.DrawRect( x1, y1 - wid, x2 - x1, wid * 2 );
		}
		else
		{
			// other lines
			var x3 = ( x1 + x2 ) / 2;
			var y3 = ( y1 + y2 ) / 2;
			var wx = Math.Sqrt( Math.Pow( x2 - x1, 2 ) + Math.Pow( y2 - y1, 2 ) );
			var angle = Math.Atan2( y1 - y2, x2 - x1 ) * 180 / Math.PI;
			surface.SetTexture( 0 );
			surface.DrawTexturedRectRotated( x3, y3, wx, sz ?? 1, angle );
		}
	}
}

/// <summary>os.date(format) of Lua: the strftime conversions the addon uses (%d %m %y %Y %H %M %S %%); a leading ! is UTC. The clock is <see cref="WireWorld.Clock"/>.</summary>
public static class os
{
	public static string date( string format )
	{
		var t = GmodWorld.Current.Wire.Clock();
		var utc = format.StartsWith( "!" );
		if ( utc ) format = format.Substring( 1 );
		var d = utc ? t.UtcDateTime : t.LocalDateTime;
		var sb = new System.Text.StringBuilder();
		for ( var i = 0; i < format.Length; i++ )
		{
			if ( format[i] != '%' || i + 1 >= format.Length ) { sb.Append( format[i] ); continue; }
			var c = format[++i];
			sb.Append( c switch
			{
				'd' => d.ToString( "dd" ), 'm' => d.ToString( "MM" ), 'y' => d.ToString( "yy" ), 'Y' => d.ToString( "yyyy" ),
				'H' => d.ToString( "HH" ), 'M' => d.ToString( "mm" ), 'S' => d.ToString( "ss" ), '%' => "%", _ => "%" + c
			} );
		}
		return sb.ToString();
	}
}

public static partial class GmodConst
{
	/// <summary>TEXT_ALIGN_TOP / TEXT_ALIGN_BOTTOM of GMod (the vertical ones; LEFT, CENTER and RIGHT are in the shim already).</summary>
	public const int TEXT_ALIGN_TOP = 3, TEXT_ALIGN_BOTTOM = 4;
}

public static partial class GmodConst
{
	/// <summary>color_black.</summary>
	public static readonly WireColor color_black = new( 0, 0, 0, 255 );
	/// <summary>The stencil constants of GMod (STENCIL_* compare functions and operations).</summary>
	public const int STENCIL_KEEP = 1, STENCIL_ZERO = 2, STENCIL_REPLACE = 3, STENCIL_INCRSAT = 4, STENCIL_DECRSAT = 5, STENCIL_INVERT = 6, STENCIL_INCR = 7, STENCIL_DECR = 8;
	public const int STENCIL_NEVER = 1, STENCIL_LESS = 2, STENCIL_EQUAL = 3, STENCIL_LESSEQUAL = 4, STENCIL_GREATER = 5, STENCIL_NOTEQUAL = 6, STENCIL_GREATEREQUAL = 7, STENCIL_ALWAYS = 8;
}

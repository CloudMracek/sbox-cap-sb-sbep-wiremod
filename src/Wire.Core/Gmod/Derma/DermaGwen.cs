using System;
using System.Collections.Generic;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/derma/derma_gwen.lua (GMod): the GWEN skin texture pieces the Derma skin draws with
// ======================================================================================================================================

/// <summary>A piece of the GWEN skin texture: GWEN.CreateTexture*(...) returns function(x, y, w, h, col).</summary>
public delegate void GwenTexture( double x, double y, double w, double h, WireColor? col = null );

public static class GWEN
{
	public static GwenTexture CreateTextureBorder( double _xo, double _yo, double _wo, double _ho, double l, double t, double r, double b, MaterialRef? material_override = null )
	{
		var mat = SKIN.GwenTexture ?? material_override;
		if ( material_override != null && !material_override.IsError() ) mat = material_override;

		return ( x, y, w, h, col ) =>
		{
			var tex = mat!.GetTexture( "$basetexture" );
			double texW = tex.Width(), texH = tex.Height();

			var _x = _xo / texW;
			var _y = _yo / texH;
			var _w = _wo / texW;
			var _h = _ho / texH;

			surface.SetMaterial( mat );
			if ( col is { } c )
			{
				surface.SetDrawColor( c.R, c.G, c.B, c.A );
			}
			else
			{
				surface.SetDrawColor( 255, 255, 255, 255 );
			}

			double halfW = w / 2, halfH = h / 2;
			var left = Math.Min( l, Math.Ceiling( halfW ) );
			var right = Math.Min( r, Math.Floor( halfW ) );
			var top = Math.Min( t, Math.Ceiling( halfH ) );
			var bottom = Math.Min( b, Math.Floor( halfH ) );

			var _l = left / texW;
			var _t = top / texH;
			var _r = right / texW;
			var _b = bottom / texH;

			// -- top
			surface.DrawTexturedRectUV( x, y, left, top, _x, _y, _x + _l, _y + _t );
			surface.DrawTexturedRectUV( x + left, y, w - left - right, top, _x + _l, _y, _x + _w - _r, _y + _t );
			surface.DrawTexturedRectUV( x + w - right, y, right, top, _x + _w - _r, _y, _x + _w, _y + _t );

			// -- middle
			surface.DrawTexturedRectUV( x, y + top, left, h - top - bottom, _x, _y + _t, _x + _l, _y + _h - _b );
			surface.DrawTexturedRectUV( x + left, y + top, w - left - right, h - top - bottom, _x + _l, _y + _t, _x + _w - _r, _y + _h - _b );
			surface.DrawTexturedRectUV( x + w - right, y + top, right, h - top - bottom, _x + _w - _r, _y + _t, _x + _w, _y + _h - _b );

			// -- bottom
			surface.DrawTexturedRectUV( x, y + h - bottom, left, bottom, _x, _y + _h - _b, _x + _l, _y + _h );
			surface.DrawTexturedRectUV( x + left, y + h - bottom, w - left - right, bottom, _x + _l, _y + _h - _b, _x + _w - _r, _y + _h );
			surface.DrawTexturedRectUV( x + w - right, y + h - bottom, right, bottom, _x + _w - _r, _y + _h - _b, _x + _w, _y + _h );
		};
	}

	public static GwenTexture CreateTextureNormal( double _xo, double _yo, double _wo, double _ho, MaterialRef? material_override = null )
	{
		var mat = SKIN.GwenTexture ?? material_override;
		if ( material_override != null && !material_override.IsError() ) mat = material_override;

		return ( x, y, w, h, col ) =>
		{
			var tex = mat!.GetTexture( "$basetexture" );
			double texW = tex.Width(), texH = tex.Height();

			var _x = _xo / texW;
			var _y = _yo / texH;
			var _w = _wo / texW;
			var _h = _ho / texH;

			surface.SetMaterial( mat );

			if ( col is { } c )
			{
				surface.SetDrawColor( c.R, c.G, c.B, c.A );
			}
			else
			{
				surface.SetDrawColor( 255, 255, 255, 255 );
			}

			surface.DrawTexturedRectUV( x, y, w, h, _x, _y, _x + _w, _y + _h );
		};
	}

	public static GwenTexture CreateTextureCentered( double _xo, double _yo, double _wo, double _ho, MaterialRef? material_override = null )
	{
		var mat = SKIN.GwenTexture ?? material_override;
		if ( material_override != null && !material_override.IsError() ) mat = material_override;

		return ( x, y, w, h, col ) =>
		{
			var tex = mat!.GetTexture( "$basetexture" );
			double texW = tex.Width(), texH = tex.Height();

			var _x = _xo / texW;
			var _y = _yo / texH;
			var _w = _wo / texW;
			var _h = _ho / texH;

			x = x + ( w - _wo ) * 0.5;
			y = y + ( h - _ho ) * 0.5;
			w = _wo;
			h = _ho;

			surface.SetMaterial( mat );

			if ( col is { } c )
			{
				surface.SetDrawColor( c.R, c.G, c.B, c.A );
			}
			else
			{
				surface.SetDrawColor( 255, 255, 255, 255 );
			}

			surface.DrawTexturedRectUV( x, y, w, h, _x, _y, _x + _w, _y + _h );
		};
	}

	public static WireColor TextureColor( int x, int y, MaterialRef? material_override = null )
	{
		var mat = SKIN.GwenTexture ?? material_override;
		if ( material_override != null && !material_override.IsError() ) mat = material_override;
		return mat!.GetColor( x, y );
	}

	// --
	// -- Loads a .gwen file (created by GWEN Designer)
	// -- TODO: Cache - but check for file changes?
	// --
	// meta:LoadGWENFile / LoadGWENString / ApplyGWEN and the GWEN_Set* setters: GAP, not translated yet; no ported addon loads a .gwen file.
}

/// <summary>The SKIN global while a skin file runs (skins/default.lua sets SKIN = {} and SKIN.GwenTexture before its GWEN.Create* calls).</summary>
public static partial class SKIN
{
	[ThreadStatic] public static MaterialRef? GwenTexture;
}

/// <summary>ITexture (IMaterial:GetTexture(name)): the size of the texture.</summary>
public sealed class TextureRef
{
	public int W, H;
	public int Width() => W;
	public int Height() => H;
}

public sealed partial class MaterialRef
{
	/// <summary>
	/// GAP: S&amp;box has no IMaterial. The engine layer opens the image of a material (materials/&lt;name&gt;) and answers its size and pixels.
	/// Null: the material is missing (the error material).
	/// </summary>
	public static Func<string, (int W, int H, Func<int, int, WireColor> Pixel)?>? ImageProvider;
	(int W, int H, Func<int, int, WireColor> Pixel)? image;
	bool imageRead;
	(int W, int H, Func<int, int, WireColor> Pixel)? Image()
	{
		if ( !imageRead ) { image = ImageProvider?.Invoke( Name ); imageRead = true; }
		return image;
	}
	/// <summary>IMaterial:IsError().</summary>
	public bool IsError() => Image() == null;
	/// <summary>IMaterial:GetTexture("$basetexture"): the image of the material (the 4x4 error texture when missing).</summary>
	public TextureRef GetTexture( string name ) => Image() is { } i ? new TextureRef { W = i.W, H = i.H } : new TextureRef { W = 4, H = 4 };
	/// <summary>IMaterial:GetColor(x, y): the pixel of the base texture (black when missing).</summary>
	public WireColor GetColor( int x, int y ) => Image() is { } i && x >= 0 && y >= 0 && x < i.W && y < i.H ? i.Pixel( x, y ) : new WireColor( 0, 0, 0, 255 );
}

public static partial class surface
{
	/// <summary>The draw state of surface.SetMaterial / SetDrawColor (the calls below take it).</summary>
	[ThreadStatic] static MaterialRef? drawMaterial;
	[ThreadStatic] static WireColor drawColor;

	static void PaintCall( string name, double x, double y, double w, double h, double u0 = 0, double v0 = 0, double u1 = 0, double v1 = 0, MaterialRef? mat = null )
		=> vgui.PaintCalls?.Add( new RenderCall( name, mat, null, new Vec3( x, y, 0 ), new Vec3( u0, v0, 0 ), w, h, u1, v1, drawColor, null ) );

	/// <summary>surface.DrawTexturedRectUV(x, y, w, h, u0, v0, u1, v1): inside a PANEL:Paint the engine layer draws it (A = x y, B = u0 v0, TexStart TexEnd = u1 v1).</summary>
	public static void DrawTexturedRectUV( double x, double y, double w, double h, double u0, double v0, double u1, double v1 )
	{
		ClientDraw.Log( $"surface.DrawTexturedRectUV({x},{y},{w},{h},{u0},{v0},{u1},{v1})" );
		PaintCall( "TexturedRectUV", x, y, w, h, u0, v0, u1, v1, drawMaterial );
	}
}

public static partial class Gmod
{
	[ThreadStatic] static bool clippingDisabled;
	/// <summary>DisableClipping(disable): the old state. GAP: the engine layer does not clip a panel's paint to its bounds.</summary>
	public static bool DisableClipping( bool disable ) { var was = clippingDisabled; clippingDisabled = disable; return was; }
}

public sealed partial class MaterialRef
{
	/// <summary>IMaterial:GetName() / GetShader() / GetString(key) / Width() / Height().</summary>
	public string GetName() => Name;
	public string GetShader() => Shader;
	public string? GetString( string key ) => Params.TryGetValue( key, out var v ) ? v?.ToString() : null;
	public int Width() => GetTexture( "$basetexture" ).Width();
	public int Height() => GetTexture( "$basetexture" ).Height();
}

using System.Collections.Generic;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dimage.lua (GMod)
// ======================================================================================================================================

/// <summary>DImage: derma.DefineControl("DImage", "A simple image", PANEL, "DPanel").</summary>
public class DImage : Panel
{
	// AccessorFunc( PANEL, "m_Material", "Material" )
	// AccessorFunc( PANEL, "m_Color", "ImageColor" )
	// AccessorFunc( PANEL, "m_bKeepAspect", "KeepAspect" )
	// AccessorFunc( PANEL, "m_strMatName", "MatName" )
	// AccessorFunc( PANEL, "m_strMatNameFailsafe", "FailsafeMatName" )
	public MaterialRef? m_Material;
	public WireColor m_Color;
	public bool m_bKeepAspect;
	public string? m_strMatName, m_strMatNameFailsafe;
	public MaterialRef? GetMaterial() => m_Material;
	public void SetImageColor( WireColor c ) => m_Color = c;
	public WireColor GetImageColor() => m_Color;
	public void SetKeepAspect( bool b ) => m_bKeepAspect = b;
	public bool GetKeepAspect() => m_bKeepAspect;
	public void SetMatName( string? n ) => m_strMatName = n;
	public string? GetMatName() => m_strMatName;
	public void SetFailsafeMatName( string? n ) => m_strMatNameFailsafe = n;
	public string? GetFailsafeMatName() => m_strMatNameFailsafe;

	/// <summary>self.ImageName (Panel.Image keeps the same string for the older shim readers).</summary>
	public string ImageName = "";

	public override void Init()
	{
		SetImageColor( color_white );
		SetMouseInputEnabled( false );
		SetKeyboardInputEnabled( false );

		SetKeepAspect( false );

		ImageName = "";

		ActualWidth = 10;
		ActualHeight = 10;
	}

	public void SetOnViewMaterial( string MatName, string? MatNameBackup )
	{
		SetMatName( MatName );
		SetFailsafeMatName( MatNameBackup );
		ImageName = MatName;
	}

	public bool Unloaded()
	{
		return m_strMatName != null;
	}

	public void LoadMaterial()
	{
		if ( !Unloaded() ) return;

		DoLoadMaterial();

		SetMatName( null );
	}

	public void DoLoadMaterial()
	{
		var mat = Material( GetMatName()! );
		SetMaterial( mat );

		if ( m_Material!.IsError() && GetFailsafeMatName() != null )
		{
			SetMaterial( Material( GetFailsafeMatName()! ) );
		}

		FixVertexLitMaterial();

		// --
		// -- This isn't ideal, but it will probably help you out of a jam
		// -- in cases where you position the image according to the texture
		// -- size and you want to load on view - instead of on load.
		// --
		InvalidateParent();
	}

	// -- Everybody makes mistakes,
	// -- that's why they put erasers on pencils.
	// if ( isstring( Mat ) ) then self:SetImage( Mat ) return end
	public void SetMaterial( string Mat ) => SetImage( Mat );

	public void SetMaterial( MaterialRef? Mat )
	{
		m_Material = Mat;

		if ( m_Material == null ) return;

		var Texture = m_Material.GetTexture( "$basetexture" );
		if ( Texture != null )
		{
			ActualWidth = Texture.Width();
			ActualHeight = Texture.Height();
		}
		else
		{
			ActualWidth = m_Material.Width();
			ActualHeight = m_Material.Height();
		}
	}

	public override void SetImage( string? strImage ) => SetImage( strImage!, null );

	public void SetImage( string strImage, string? strBackup )
	{
		if ( strBackup != null && !gmfile.Exists( "materials/" + strImage + ".vmt", "GAME" ) && !gmfile.Exists( "materials/" + strImage, "GAME" ) )
		{
			strImage = strBackup;
		}

		ImageName = strImage;
		Image = strImage;

		var Mat = Material( strImage );
		SetMaterial( Mat );
		FixVertexLitMaterial();
	}

	public string GetImage()
	{
		return ImageName;
	}

	public void FixVertexLitMaterial()
	{
		// --
		// -- If it's a vertexlitgeneric material we need to change it to be
		// -- UnlitGeneric so it doesn't go dark when we enter a dark room
		// -- and flicker all about
		// --

		var Mat = GetMaterial()!;
		var strImage = Mat.GetName();

		if ( Mat.GetShader().Contains( "VertexLitGeneric" ) || Mat.GetShader().Contains( "Cable" ) )
		{
			var t = Mat.GetString( "$basetexture" );

			if ( t != null )
			{
				var @params = new Dictionary<string, object?>();
				@params["$basetexture"] = t;
				@params["$vertexcolor"] = 1;
				@params["$vertexalpha"] = 1;

				Mat = CreateMaterial( strImage + "_DImage", "UnlitGeneric", @params );
			}
		}

		SetMaterial( Mat );
	}

	public override void SizeToContents()
	{
		SetSize( ActualWidth, ActualHeight );
	}

	public override bool PaintPanel( double w, double h )
	{
		// -- HACK: Gotta keep these "or"s for legacy addon code
		PaintAt( 0, 0, w, h );
		return false;
	}

	public bool PaintAt( double x, double y, double dw, double dh )
	{
		LoadMaterial();

		if ( m_Material == null ) return true;

		surface.SetMaterial( m_Material );
		surface.SetDrawColor( m_Color.R, m_Color.G, m_Color.B, m_Color.A );

		if ( GetKeepAspect() )
		{
			double w = ActualWidth;
			double h = ActualHeight;

			// -- Image is bigger than panel, shrink to suitable size
			if ( w > dw && h > dh )
			{
				if ( w > dw )
				{
					var diff = dw / w;
					w = w * diff;
					h = h * diff;
				}

				if ( h > dh )
				{
					var diff = dh / h;
					w = w * diff;
					h = h * diff;
				}
			}

			if ( w < dw )
			{
				var diff = dw / w;
				w = w * diff;
				h = h * diff;
			}

			if ( h < dh )
			{
				var diff = dh / h;
				w = w * diff;
				h = h * diff;
			}

			var OffX = ( dw - w ) * 0.5;
			var OffY = ( dh - h ) * 0.5;

			surface.DrawTexturedRect( OffX + x, OffY + y, w, h );
		}
		else
		{
			surface.DrawTexturedRect( x, y, dw, dh );
		}

		return true;
	}

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): the Derma example browser, not ported.
}

public partial class Panel
{
	/// <summary>DImage self.ActualWidth / ActualHeight (DButton:PerformLayoutImage reads them off its m_Image).</summary>
	public double ActualWidth = 10, ActualHeight = 10;
}

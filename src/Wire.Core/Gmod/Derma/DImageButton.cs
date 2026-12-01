using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dimagebutton.lua (GMod)
// ======================================================================================================================================

/// <summary>DImageButton: derma.DefineControl("DImageButton", "A button which uses an image instead of text", PANEL, "DButton").</summary>
public class DImageButton : DButton
{
	// AccessorFunc( PANEL, "m_bStretchToFit", "StretchToFit" )
	// AccessorFunc( PANEL, "m_bDepressImage", "DepressImage" )
	public bool m_bStretchToFit, m_bDepressImage;
	public void SetStretchToFit( bool b ) => m_bStretchToFit = b;
	public bool GetStretchToFit() => m_bStretchToFit;
	public void SetDepressImage( bool b ) => m_bDepressImage = b;
	public bool GetDepressImage() => m_bDepressImage;

	/// <summary>self.m_bImageDepressed (nil is false).</summary>
	public bool m_bImageDepressed;
	/// <summary>self.ImageColor.</summary>
	public WireColor ImageColor;

	DImage Img => (DImage)m_Image!;

	public override void Init()
	{
		base.Init(); // the DButton base

		SetPaintBackground( false );
		SetDrawBorder( false );
		SetStretchToFit( true );
		SetDepressImage( true );

		SetCursor( "hand" );
		m_Image = vgui.Create( "DImage", this );

		SetText( "" );

		SetColor( color_white );
	}

	// --
	// -- SetImageVisible
	// -- Hide the button's image
	// --
	public void SetImageVisible( bool bBool )
	{
		m_Image!.SetVisible( bBool );
	}

	public override void SetImage( string? strImage ) => SetImage( strImage, null );
	public void SetImage( string? strImage, string? strBackup )
	{
		Img.SetImage( strImage!, strBackup );
	}
	// PANEL.SetIcon = PANEL.SetImage -- DButton.SetIcon calls the virtual SetImage

	public override void SetColor( WireColor col )
	{
		Img.SetImageColor( col );
		ImageColor = col;
	}

	public string GetImage()
	{
		return Img.GetImage();
	}

	public void SetKeepAspect( bool bKeep )
	{
		Img.SetKeepAspect( bKeep );
	}

	// -- SetMaterial should replace SetImage for cached materials
	public override void SetMaterial( MaterialRef? Mat )
	{
		Img.SetMaterial( Mat );
	}

	public override void SizeToContents()
	{
		m_Image!.SizeToContents();
		SetSize( m_Image.GetWide(), m_Image.GetTall() );
	}

	public void DepressImage()
	{
		if ( !m_bDepressImage ) return;

		m_bImageDepressed = true;

		if ( m_bStretchToFit )
		{
			m_Image!.SetPos( 2, 2 );
			m_Image.SetSize( GetWide() - 4, GetTall() - 4 );
		}
		else
		{
			m_Image!.SizeToContents();
			m_Image.SetSize( m_Image.GetWide() * 0.8, m_Image.GetTall() * 0.8 );
			m_Image.Center();
		}
	}

	public override void OnMousePressed( int mousecode )
	{
		base.OnMousePressed( mousecode ); // DButton.OnMousePressed( self, mousecode )

		DepressImage();
	}

	public override void OnMouseReleased( int mousecode )
	{
		base.OnMouseReleased( mousecode ); // DButton.OnMouseReleased( self, mousecode )

		m_bImageDepressed = false;
		InvalidateLayout();
	}

	public override void PerformLayout()
	{
		if ( m_bDepressImage && m_bImageDepressed )
		{
			DepressImage();
		}
		else if ( m_bStretchToFit )
		{
			m_Image!.SetPos( 0, 0 );
			m_Image.SetSize( GetWide(), GetTall() );
		}
		else
		{
			m_Image!.SizeToContents();
			m_Image.Center();
		}
	}

	public override void SetDisabled( bool bDisabled )
	{
		// vgui.Create runs the base's Init before this table is merged in: DLabel's Init (SetEnabled) reaches DLabel's SetDisabled, not this one
		if ( m_Image == null ) { base.SetDisabled( bDisabled ); return; }

		base.SetDisabled( bDisabled ); // DButton.SetDisabled( self, bDisabled )

		if ( bDisabled )
		{
			m_Image!.SetAlpha( ImageColor.A * 0.4 );
		}
		else
		{
			m_Image!.SetAlpha( ImageColor.A );
		}
	}

	public void SetOnViewMaterial( string MatName, string? Backup )
	{
		Img.SetOnViewMaterial( MatName, Backup );
	}

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): the Derma example browser, not ported.
}

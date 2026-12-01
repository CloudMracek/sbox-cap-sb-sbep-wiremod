using System;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dbutton.lua (GMod)
// ======================================================================================================================================

/// <summary>DButton: derma.DefineControl("DButton", "A standard Button", PANEL, "DLabel").</summary>
public class DButton : DLabel
{
	// AccessorFunc( PANEL, "m_bBorder", "DrawBorder", FORCE_BOOL ) -- Panel.DrawBorder

	/// <summary>self.m_Image: the DImage of SetImage / SetMaterial.</summary>
	public Panel? m_Image;

	public override void Init()
	{
		base.Init(); // the DLabel base

		SetContentAlignment( 5 );

		// --
		// -- These are Lua side commands
		// -- Defined above using AccessorFunc
		// --
		SetDrawBorder( true );
		SetPaintBackground( true );

		SetTall( 22 );
		SetMouseInputEnabled( true );
		SetKeyboardInputEnabled( true );

		SetCursor( "hand" );
		SetFont( "DermaDefault" );
	}

	public new bool IsDown()
	{
		return Depressed;
	}

	public override void SetImage( string? img )
	{
		if ( img == null )
		{
			if ( m_Image != null && m_Image.IsValid() )
			{
				m_Image.Remove();
			}

			return;
		}

		if ( m_Image == null || !m_Image.IsValid() )
		{
			m_Image = vgui.Create( "DImage", this );
		}

		m_Image.SetImage( img );
		m_Image.SizeToContents();
		InvalidateLayout();
	}
	// PANEL.SetIcon = PANEL.SetImage
	public void SetIcon( string? img ) => SetImage( img );

	public virtual void SetMaterial( MaterialRef? mat )
	{
		if ( mat == null )
		{
			if ( m_Image != null && m_Image.IsValid() )
			{
				m_Image.Remove();
			}

			return;
		}

		if ( m_Image == null || !m_Image.IsValid() )
		{
			m_Image = vgui.Create( "DImage", this );
		}

		( (DImage)m_Image ).SetMaterial( mat );
		m_Image.SizeToContents();
		InvalidateLayout();
	}

	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "Button", this, w, h );

		// --
		// -- Draw the button text
		// --
		return false;
	}

	public override void UpdateColours( SkinDefault skin )
	{
		if ( !IsEnabled() ) { SetTextStyleColor( skin.Colours.Button.Disabled ); return; }
		if ( IsDown() || m_bSelected ) { SetTextStyleColor( skin.Colours.Button.Down ); return; }
		if ( Hovered ) { SetTextStyleColor( skin.Colours.Button.Hover ); return; }

		SetTextStyleColor( skin.Colours.Button.Normal );
	}

	public void PerformLayoutImage()
	{
		// --
		// -- If we have an image we have to place the image on the left
		// -- and make the text align to the left, then set the inset
		// -- so the text will be to the right of the icon.
		// --
		if ( m_Image != null && m_Image.IsValid() )
		{
			var targetSize = Math.Min( GetWide() - 4, GetTall() - 4 );

			double imgW = m_Image.ActualWidth, imgH = m_Image.ActualHeight;
			var zoom = Math.Min( Math.Min( targetSize / imgW, targetSize / imgH ), 1 );
			var newSizeX = Math.Ceiling( imgW * zoom );
			var newSizeY = Math.Ceiling( imgH * zoom );

			m_Image.SetWide( newSizeX );
			m_Image.SetTall( newSizeY );

			if ( GetWide() < GetTall() )
			{
				m_Image.SetPos( 4, ( GetTall() - m_Image.GetTall() ) * 0.5 );
			}
			else
			{
				m_Image.SetPos( 2 + ( targetSize - m_Image.GetWide() ) * 0.5, ( GetTall() - m_Image.GetTall() ) * 0.5 );
			}

			// -- For center alignments, reduce the inset of the image, so the text appears more centered visually
			var alignment = GetContentAlignment();
			if ( alignment == 8 || alignment == 5 || alignment == 2 )
			{
				SetTextInset( m_Image.GetWide() + 4, 0 );
			}
			else
			{
				SetTextInset( m_Image.GetWide() + 8, 0 );
			}
		}
	}

	public override void PerformLayout()
	{
		PerformLayoutImage();

		base.PerformLayout(); // DLabel.PerformLayout( self, w, h )
	}

	public void SetConsoleCommand( string strName, params string[] args )
	{
		// select( "#", ... ) > 0 and the plain form send the same command line
		DoClick = slf => RunConsoleCommand( strName, args );
	}

	public override void SizeToContents()
	{
		PerformLayoutImage(); // -- Set the text inset first.
		var (w, h) = GetContentSize();

		SetSize( w + 8, h + 4 );
	}

	public void SizeToContentsX( double addVal )
	{
		PerformLayoutImage(); // -- Set the text inset first.
		var (w, _) = GetContentSize();

		SetWide( w + 8 + addVal );
	}

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): the Derma example browser, not ported.

	/// <summary>PANEL:SetActionFunction(func) of the "Button" copy (Backwards Compatibility).</summary>
	public void SetActionFunction( Action<Panel, string, double, double> func )
	{
		DoClick = slf => func( slf, "Command", 0, 0 );
	}
}

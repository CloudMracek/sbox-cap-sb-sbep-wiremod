using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>
/// lua/vgui/dcaf_collapsablecategory.lua, first control: DCAFCategoryHeader (base DButton). The file's `PANEL` tables are Panel subclasses,
/// registered with derma.DefineControl at the load of the file (<see cref="VguiControls.Register"/>).
/// </summary>
public sealed class DCAFCategoryHeader : Panel
{
	public Panel Name_ = null!; // self.Name (a Panel has its own name)
	public Panel Version = null!;
	public Panel Status = null!;
	public Panel Button = null!;
	public MaterialRef? Material_; // self.Material

	//Derma_Hook( PANEL, "Paint", "Paint", "CategoryHeader" )
	//Derma_Hook( PANEL, "ApplySchemeSettings", "Scheme", "CategoryHeader" )
	//Derma_Hook( PANEL, "PerformLayout", "Layout", "CategoryHeader" )

	/*---------------------------------------------------------
		Init
	---------------------------------------------------------*/
	public override void Init()
	{
		Name_ = vgui.Create( "DLabel", this );
		Name_.SetPos( 72, 25 );

		Version = vgui.Create( "DLabel", this );
		Version.SetPos( 72, 42 );

		Status = vgui.Create( "DLabel", this );
		Status.SetPos( 72, 59 );

		Button = vgui.Create( "DButton", this );
		Button.SetPos( 72, 76 );

		SetText( "Show More" );
	}

	public override void PerformLayout()
	{
		var (w, h) = (GetWide(), GetTall());
		Name_.SetSize( w - 60, 15 );
		Status.SetSize( w - 60, 15 );
		Version.SetSize( w - 60, 15 );
		Button.SetSize( w - 120, 15 );
		SetTall( 92 );
	}

	//PANEL.ExtraButtonAction = nil;
	//function PANEL:SetExtraButtonAction(actionFunction)
	//	self.ExtraButtonAction = actionFunction;
	//end

	public void Setup( string name, CafAddon addon )
	{
		var status = false;
		var statustext = "Disabled";
		Status.SetTextColor( Color( 255, 0, 0, 200 ) );
		Button.SetText( "Enable" );
		Button.DoClick = self =>
		{
			RunConsoleCommand( "CAF_Addon_Construct", name );
			//if self.ExtraButtonAction then
			//	pcall(self.ExtraButtonAction);
			//end
		};

		var customstatus = "";
		var version = 0.0; // "0"
		var stringversion = "UnSpecified";

		// if addon.GetVersion then
		(version, stringversion) = addon.GetVersion();

		// if addon.GetStatus then
		status = addon.GetStatus();
		if ( status )
		{
			statustext = "Enabled";
			Status.SetTextColor( Color( 0, 255, 0, 200 ) );
			Button.SetText( "Disable" );
			Button.DoClick = self =>
			{
				RunConsoleCommand( "CAF_Addon_Destruct", name );
				//if self.ExtraButtonAction then
				//	pcall(self.ExtraButtonAction);
				//end
			};
		}

		// if addon.GetCustomStatus then
		customstatus = addon.GetCustomStatus();

		Name_.SetText( name );
		var statusstring = statustext;
		if ( customstatus != null && customstatus != "" )
		{
			statusstring = statusstring + " (" + customstatus + ")";
		}
		Status.SetText( statusstring );
		Version.SetText( "Version:" + Lua.Num( version ) + " (" + stringversion + ")" );

		if ( !LocalPlayer().IsAdmin() || (addon.CanChangeStatus() == false) )
		{
			Button.SetVisible( false );
		}
		var image = "icon16/application.png";
		image = addon.GetDisplayImage() ?? image;
		if ( image != null )
		{
			Material_ = Material( image );
		}
	}

	public override void DoPaint( double w, double h )
	{
		if ( Material_ == null ) return;
		surface.SetDrawColor( 255, 255, 255, 255 );
		surface.SetMaterial( Material_ );
		surface.DrawTexturedRect( 4, 24, 56, 56 );
	}

	/*---------------------------------------------------------
		OnMousePressed
	---------------------------------------------------------*/
	public override void OnMousePressed( int mcode )
	{
		if ( mcode == GmodConst.MOUSE_LEFT )
		{
			((DCAFCollapsibleCategory)GetParent()!).Toggle();
			return;
		}

		GetParent()!.CallOnMousePressed( mcode );
	}
}

/// <summary>lua/vgui/dcaf_collapsablecategory.lua, second control: DCAFCollapsibleCategory (base Panel).</summary>
public sealed class DCAFCollapsibleCategory : Panel
{
	// AccessorFunc(PANEL, "m_bSizeExpanded", "Expanded", FORCE_BOOL)
	bool m_bSizeExpanded;
	public bool GetExpanded() => m_bSizeExpanded;
	public void SetExpanded( bool b ) => m_bSizeExpanded = b;
	// AccessorFunc(PANEL, "m_iContentHeight", "StartHeight")
	double? m_iContentHeight;
	public double? GetStartHeight() => m_iContentHeight;
	public void SetStartHeight( double? v ) => m_iContentHeight = v;
	// AccessorFunc(PANEL, "m_fAnimTime", "AnimTime")
	double? m_fAnimTime;
	public double? GetAnimTime() => m_fAnimTime;
	public void SetAnimTime( double? v ) => m_fAnimTime = v;
	// AccessorFunc(PANEL, "m_bDrawBackground", "DrawBackground", FORCE_BOOL)
	bool m_bDrawBackground;
	public bool GetDrawBackground() => m_bDrawBackground;
	public void SetDrawBackground( bool b ) => m_bDrawBackground = b;
	// AccessorFunc(PANEL, "m_iPadding", "Padding"): Panel.Padding / GetPadding / SetPadding

	public DCAFCategoryHeader Header = null!;
	public Panel? Contents;
	DermaAnim animSlide = null!;

	public void Setup( string name, CafAddon addon )
	{
		Header.Setup( name, addon );
	}

	/*---------------------------------------------------------
		Init
	---------------------------------------------------------*/
	public override void Init()
	{
		Header = (DCAFCategoryHeader)vgui.Create( "DCAFCategoryHeader", this );

		SetExpanded( true );
		SetMouseInputEnabled( true );

		SetAnimTime( 0.2 );
		animSlide = Derma_Anim( "Anim", this, AnimSlide );

		SetDrawBackground( true );
	}

	/*---------------------------------------------------------
	   Name: Think
	---------------------------------------------------------*/
	public override void OnThink()
	{
		animSlide.Run();
	}

	//function PANEL:SetExtraButtonAction(actionFunction)
	//	self.Header = actionFunction;
	//end

	/*---------------------------------------------------------
		Paint
	---------------------------------------------------------*/
	public override void DoPaint( double w, double h )
	{
		derma.SkinHook( "Paint", "CollapsibleCategory", this, w, h );
		// return false
	}

	/*---------------------------------------------------------
	   Name: SetContents
	---------------------------------------------------------*/
	public void SetContents( Panel pContents )
	{
		Contents = pContents;
		Contents.SetParent( this );
		InvalidateLayout();
	}

	/*---------------------------------------------------------
	   Name: Toggle
	---------------------------------------------------------*/
	public void Toggle()
	{
		SetExpanded( !GetExpanded() );

		animSlide.Start( GetAnimTime() ?? 0, new() { ["From"] = GetTall() } );

		InvalidateLayout( true );
		GetParent()!.InvalidateLayout();
		GetParent()!.GetParent()!.InvalidateLayout();

		var cookie = "1";
		if ( !GetExpanded() ) cookie = "0";
		SetCookie( "Open", cookie );
	}

	/*---------------------------------------------------------
	   Name: PerformLayout
	---------------------------------------------------------*/
	public override void PerformLayout()
	{
		var Padding_ = GetPadding() ?? 0;

		Header.SetPos( 0, 0 );
		Header.SetWide( GetWide() );

		if ( Contents != null )
		{
			if ( GetExpanded() )
			{
				Contents.SetPos( Padding_, Header.GetTall() + Padding_ );
				Contents.SetWide( GetWide() - Padding_ * 2 );

				Contents.InvalidateLayout( true );

				Contents.SetVisible( true );
				SetTall( Contents.GetTall() + Header.GetTall() + Padding_ * 2 );
			}
			else
			{
				Contents.SetVisible( false );
				SetTall( Header.GetTall() );
			}
		}

		// Make sure the color of header text is set
		Header.ApplySchemeSettings();

		animSlide.Run();
	}

	/*---------------------------------------------------------
		OnMousePressed
	---------------------------------------------------------*/
	public override void OnMousePressed( int mcode )
	{
		// if (not self:GetParent().OnMousePressed) then return end;  (every Panel has one)
		GetParent()!.CallOnMousePressed( mcode );
	}

	/*---------------------------------------------------------
	   Name: AnimSlide
	---------------------------------------------------------*/
	void AnimSlide( DermaAnim anim, double delta, Dictionary<string, object?> data )
	{
		if ( anim.Started )
		{
			data["To"] = GetTall();
		}

		if ( anim.Finished )
		{
			InvalidateLayout();
			return;
		}

		if ( Contents != null ) Contents.SetVisible( true );

		SetTall( Lerp( delta, (double)data["From"]!, (double)data["To"]! ) );

		GetParent()!.InvalidateLayout();
		GetParent()!.GetParent()!.InvalidateLayout();
	}

	/*---------------------------------------------------------
		LoadCookies
	---------------------------------------------------------*/
	protected override bool HasLoadCookies => true;
	public override void LoadCookies()
	{
		var Open = GetCookieNumber( "Open", 1 ) == 1;

		SetExpanded( Open );
		InvalidateLayout( true );
		GetParent()!.InvalidateLayout();
		GetParent()!.GetParent()!.InvalidateLayout();
	}

	/*---------------------------------------------------------
	   Name: GenerateExample
	---------------------------------------------------------*/
	public void GenerateExample( string ClassName, Panel PropertySheet, double Width, double Height )
	{
		var ctrl = vgui.Create( ClassName );
		ctrl.SetLabel( "Category List Test Category" );
		ctrl.SetSize( 300, 300 );
		ctrl.SetPadding( 10 );

		// The contents can be any panel, even a DPanelList
		var Contents_ = vgui.Create( "DButton" );
		Contents_.SetText( "This is the content of the control" );
		((DCAFCollapsibleCategory)ctrl).SetContents( Contents_ );

		ctrl.InvalidateLayout( true );

		PropertySheet.AddSheet( ClassName, ctrl, "", true, true );
	}
}

/// <summary>The derma.DefineControl / vgui.Register calls of the vgui files of the Spacebuild addon, run once when the shim is set up.</summary>
public static class VguiControls
{
	static bool done;
	public static void Register()
	{
		if ( done ) return;
		done = true;
		derma.DefineControl( "DCAFCategoryHeader", "CAF Category Header", () => new DCAFCategoryHeader(), "DButton" );
		derma.DefineControl( "DCAFCollapsibleCategory", "CAF Collapsable Category Panel", () => new DCAFCollapsibleCategory(), "Panel" );
		vgui.Register( "CAFControl", () => new CAFControl() );
		vgui.Register( "CAFButton", () => new CAFButton() );
		derma.DefineControl( "DVerticalPropertySheet", "", () => new DVerticalPropertySheet(), "Panel" );
		derma.DefineControl( "DVerticalScroller", "", () => new DVerticalScroller(), "Panel" );
	}
}

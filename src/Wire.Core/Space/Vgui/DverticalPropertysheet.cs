using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>A `Sheet` table of DVerticalPropertySheet:AddSheet.</summary>
public sealed class VerticalSheet { public Panel Tab = null!; public Panel Panel = null!; }

/// <summary>lua/vgui/dverticalpropertysheet.lua: DPropertySheet with the tabs on the left.</summary>
public sealed class DVerticalPropertySheet : Panel
{
	//Derma_Hook(PANEL, "Paint", "Paint", "PropertySheet")

	// AccessorFunc(PANEL, "m_bBackground", "DrawBackground")
	bool? m_bBackground;
	public bool? GetDrawBackground() => m_bBackground;
	public void SetDrawBackground( bool? v ) => m_bBackground = v;
	// AccessorFunc(PANEL, "m_pActiveTab", "ActiveTab")
	Panel? m_pActiveTab;
	public Panel? GetActiveTab() => m_pActiveTab;
	// AccessorFunc(PANEL, "m_iPadding", "Padding"): Panel.Padding
	// AccessorFunc(PANEL, "m_fFadeTime", "FadeTime")
	double? m_fFadeTime;
	public double? GetFadeTime() => m_fFadeTime;
	public void SetFadeTime( double? v ) => m_fFadeTime = v;
	// AccessorFunc(PANEL, "m_bShowIcons", "ShowIcons")
	bool? m_bShowIcons;
	public void SetShowIcons( bool? v ) => m_bShowIcons = v;

	public Panel leftPanel = null!, rightPanel = null!;
	public DVerticalScroller tabScroller = null!;
	DermaAnim animFade = null!;
	public new List<VerticalSheet> Items = new(); // self.Items (the DPanelList one of the base is not used here)

	/*---------------------------------------------------------
	   Name: Init
	---------------------------------------------------------*/
	public override void Init()
	{
		SetShowIcons( true );
		leftPanel = vgui.Create( "DPanel", this );
		leftPanel.SetPos( 0, 10 );

		rightPanel = vgui.Create( "DPanel", this );
		rightPanel.SetPos( 101, 10 );

		tabScroller = (DVerticalScroller)vgui.Create( "DVerticalScroller", leftPanel );
		tabScroller.SetOverlap( 2 );

		SetFadeTime( 0.1 );
		SetPadding( 5 );

		animFade = Derma_Anim( "Fade", this, CrossFade );

		Items = new();
	}

	/*---------------------------------------------------------
	   Name: AddSheet
	---------------------------------------------------------*/
	public new void AddSheet( string label, Panel panel, string material, bool NoStretchX, bool NoStretchY, string? Tooltip = null )
	{
		if ( !panel.IsValid() ) return;

		var Sheet = new VerticalSheet();

		Sheet.Tab = vgui.Create( "DTab", leftPanel );
		Sheet.Tab.SetTooltip( Tooltip );
		Sheet.Tab.Setup( label, this, panel, material );

		Sheet.Panel = panel;
		Sheet.Panel["NoStretchX"] = NoStretchX;
		Sheet.Panel["NoStretchY"] = NoStretchY;

		panel.SetParent( rightPanel );

		Items.Add( Sheet );

		if ( GetActiveTab() == null )
		{
			SetActiveTab( Sheet.Tab );
		}

		tabScroller.AddPanel( Sheet.Tab );
	}

	/*---------------------------------------------------------
	   Name: SetActiveTab
	---------------------------------------------------------*/
	public void SetActiveTab( Panel active )
	{
		if ( m_pActiveTab == active ) return;

		if ( m_pActiveTab != null )
		{
			animFade.Start( GetFadeTime() ?? 0, new() { ["OldTab"] = m_pActiveTab, ["NewTab"] = active } );
		}

		m_pActiveTab = active;
		InvalidateLayout();
	}

	/*---------------------------------------------------------
	   Name: Think
	---------------------------------------------------------*/
	public override void OnThink()
	{
		animFade.Run();
	}

	/*---------------------------------------------------------
	   Name: CrossFade
	---------------------------------------------------------*/
	void CrossFade( DermaAnim anim, double delta, Dictionary<string, object?> data )
	{
		var old = ((Panel)data["OldTab"]!).GetPanel()!;
		var @new = ((Panel)data["NewTab"]!).GetPanel()!;

		if ( anim.Finished )
		{
			old.SetVisible( false );
			@new.SetAlpha( 255 );

			old.SetZPos( 0 );
			@new.SetZPos( 0 );

			return;
		}

		if ( anim.Started )
		{
			old.SetZPos( 0 );
			@new.SetZPos( 1 );

			old.SetAlpha( 255 );
			@new.SetAlpha( 0 );
		}

		old.SetVisible( true );
		@new.SetVisible( true );

		@new.SetAlpha( 255 * delta );
	}

	/*---------------------------------------------------------
	   Name: PerformLayout
	---------------------------------------------------------*/
	public override void PerformLayout()
	{
		var ActiveTab = GetActiveTab();
		var Padding_ = GetPadding() ?? 0;

		leftPanel.InvalidateLayout( true );
		rightPanel.InvalidateLayout( true );

		if ( ActiveTab == null ) return;

		// Update size now, so the height is definitiely right.
		ActiveTab.InvalidateLayout( true );

		tabScroller.StretchToParent( 4, 4, 4, 4 );
		tabScroller.SetWide( 100 );
		tabScroller.InvalidateLayout( true );

		var k = 0;
		foreach ( var v in Items )
		{
			k++;
			v.Tab.GetPanel()!.SetVisible( false );
			v.Tab.SetZPos( 100 - k );
			v.Tab.SetWide( 100 );
			v.Tab.ApplySchemeSettings();
		}

		leftPanel.SetTall( GetTall() );
		rightPanel.SetTall( GetTall() );
		tabScroller.SetTall( GetTall() - 10 );
		leftPanel.SetWide( 100 );
		rightPanel.SetWide( GetWide() - 101 );

		if ( ActiveTab != null )
		{
			var ActivePanel = ActiveTab.GetPanel()!;

			ActivePanel.SetVisible( true );
			ActivePanel.SetPos( Padding_, Padding_ * 2 );
			if ( !(ActivePanel["NoStretchX"] is true) )
			{
				ActivePanel.SetWide( rightPanel.GetWide() - Padding_ * 2 );
			}
			else
			{
				ActivePanel.CenterHorizontal();
			}

			if ( !(ActivePanel["NoStretchY"] is true) )
			{
				ActivePanel.SetTall( rightPanel.GetTall() - Padding_ * 2 );
			}
			else
			{
				ActivePanel.CenterVertical();
			}

			ActivePanel.InvalidateLayout();

			ActiveTab.SetZPos( 100 );
		}

		// Give the animation a chance
		animFade.Run();
	}

	/*---------------------------------------------------------
	   Name: SizeToContentWidth
	---------------------------------------------------------*/
	public void SizeToContentWidth()
	{
		double wide = 0;

		foreach ( var v in Items )
		{
			if ( v.Panel != null )
			{
				v.Panel.InvalidateLayout( true );
				wide = Math.Max( wide, v.Panel.GetTall() + (GetPadding() ?? 0) * 2 ); //math.max( wide, v.Panel:GetWide()  + self.m_iPadding * 2 )
			}
		}

		SetTall( wide ); //self:SetWide( wide )
	}
}

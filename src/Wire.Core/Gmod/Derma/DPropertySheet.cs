using System;
using System.Collections.Generic;
using System.Linq;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dpropertysheet.lua (GMod): DTab and DPropertySheet
// ======================================================================================================================================

/// <summary>A `Sheet` table of DPropertySheet:AddSheet: Sheet.Name, Sheet.Tab, Sheet.Panel.</summary>
public sealed class PropertySheetItem
{
	public string Name = "";
	public DTab Tab = null!;
	public Panel Panel = null!;
}

public partial class Panel
{
	/// <summary>Panel.NoStretchX / NoStretchY: the fields DPropertySheet:AddSheet puts on the sheet's panel.</summary>
	public bool NoStretchX, NoStretchY;
	/// <summary>Panel:Add(classname): a new panel of the class as a child of this one (the panel itself is Add( panel ) in the Lua of other controls).</summary>
	public Panel Add( string classname ) => vgui.Create( classname, this );
}

/// <summary>DTab: derma.DefineControl("DTab", "A Tab for use on the PropertySheet", PANEL, "DButton").</summary>
public class DTab : DButton
{
	// AccessorFunc( PANEL, "m_pPropertySheet", "PropertySheet" )
	// AccessorFunc( PANEL, "m_pPanel", "Panel" )
	public DPropertySheet? m_pPropertySheet;
	public Panel? m_pPanel;
	public DPropertySheet? GetPropertySheet() => m_pPropertySheet;
	public void SetPropertySheet( DPropertySheet? v ) => m_pPropertySheet = v;
	public new Panel? GetPanel() => m_pPanel;
	public void SetPanel( Panel? v ) => m_pPanel = v;

	/// <summary>self.Image: the DImage of Setup.</summary>
	public new DImage? Image;

	// Derma_Hook( PANEL, "Paint", "Paint", "Tab" )
	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "Tab", this, w, h );
		return false;
	}

	public override void Init()
	{
		base.Init(); // the DButton base

		SetMouseInputEnabled( true );
		SetContentAlignment( 7 );
		SetTextInset( 0, 4 );
	}

	public void Setup( string label, DPropertySheet pPropertySheet, Panel pPanel, string? strMaterial )
	{
		SetText( label );
		SetPropertySheet( pPropertySheet );
		SetPanel( pPanel );

		if ( strMaterial != null )
		{
			Image = (DImage)vgui.Create( "DImage", this );
			Image.SetImage( strMaterial );
			Image.SizeToContents();
			InvalidateLayout();
		}
	}

	public override bool IsActive()
	{
		return GetPropertySheet()!.GetActiveTab() == this;
	}

	public override void PanelDoClick()
	{
		GetPropertySheet()!.SetActiveTab( this );
	}

	public override void PerformLayout()
	{
		ApplySchemeSettings();

		if ( Image == null ) return;

		Image.SetPos( 7, 3 );

		if ( !IsActive() )
		{
			Image.SetImageColor( new WireColor( 255, 255, 255, 155 ) );
		}
		else
		{
			Image.SetImageColor( color_white );
		}
	}

	public override void UpdateColours( SkinDefault skin )
	{
		// vgui.Create runs the Init of the base classes (DLabel:Init -> SetFont -> ApplySchemeSettings) before the table of DTab is merged into the
		// panel, so there the DButton functions run; C# dispatches virtually, so the base version is called until this Init has run
		if ( !initDone ) { base.UpdateColours( skin ); return; }

		if ( IsActive() )
		{
			if ( !IsEnabled() ) { SetTextStyleColor( skin.Colours.Tab.Active.Disabled ); return; }
			if ( IsDown() ) { SetTextStyleColor( skin.Colours.Tab.Active.Down ); return; }
			if ( Hovered ) { SetTextStyleColor( skin.Colours.Tab.Active.Hover ); return; }

			SetTextStyleColor( skin.Colours.Tab.Active.Normal ); return;
		}

		if ( !IsEnabled() ) { SetTextStyleColor( skin.Colours.Tab.Inactive.Disabled ); return; }
		if ( IsDown() ) { SetTextStyleColor( skin.Colours.Tab.Inactive.Down ); return; }
		if ( Hovered ) { SetTextStyleColor( skin.Colours.Tab.Inactive.Hover ); return; }

		SetTextStyleColor( skin.Colours.Tab.Inactive.Normal );
	}

	public double GetTabHeight()
	{
		if ( IsActive() )
			return 28;
		else
			return 20;
	}

	public override void ApplySchemeSettings()
	{
		if ( !initDone ) { base.ApplySchemeSettings(); return; } // see UpdateColours

		double ExtraInset = 10;

		if ( Image != null )
		{
			ExtraInset = ExtraInset + Image.GetWide();
		}

		SetTextInset( ExtraInset, 4 );
		var (w, h) = GetContentSize();
		h = GetTabHeight();

		SetSize( w + 10, h );

		base.ApplySchemeSettings(); // DLabel.ApplySchemeSettings( self )
	}

	// --
	// -- DragHoverClick
	// --
	public void DragHoverClick( double HoverTime )
	{
		CallDoClick();
	}

	// function PANEL:GenerateExample(): -- Do nothing!

	public override void PanelDoRightClick()
	{
		if ( !IsValid( GetPropertySheet() ) ) return;

		var tabs = DermaMenu();
		foreach ( var v in GetPropertySheet()!.Items )
		{
			if ( v == null || !IsValid( v.Tab ) || !v.Tab.IsVisible() ) continue;
			var option = tabs.AddOption( v.Tab.GetText(), ( _ ) =>
			{
				if ( v == null || !IsValid( v.Tab ) || !IsValid( GetPropertySheet() ) || !IsValid( GetPropertySheet()!.tabScroller ) ) return;
				v.Tab.CallDoClick();
				GetPropertySheet()!.tabScroller.ScrollToChild( v.Tab );
			} );
			if ( IsValid( v.Tab.Image ) ) option.SetIcon( v.Tab.Image!.GetImage() );
		}
		tabs.Open();
	}
}

/// <summary>DPropertySheet: derma.DefineControl("DPropertySheet", "", PANEL, "Panel").</summary>
public class DPropertySheet : Panel
{
	// Derma_Hook( PANEL, "Paint", "Paint", "PropertySheet" )
	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "PropertySheet", this, w, h );
		return false;
	}

	// AccessorFunc( PANEL, "m_pActiveTab", "ActiveTab" ) -- Panel.m_pActiveTab
	// AccessorFunc( PANEL, "m_iPadding", "Padding" ) -- Panel.Padding
	// AccessorFunc( PANEL, "m_fFadeTime", "FadeTime" )
	public double m_fFadeTime;
	public double GetFadeTime() => m_fFadeTime;
	public void SetFadeTime( double v ) => m_fFadeTime = v;
	// AccessorFunc( PANEL, "m_bShowIcons", "ShowIcons" ) -- Panel.ShowIcons

	public new double GetPadding() => Padding ?? 0;

	public DHorizontalScroller tabScroller = null!;
	public DermaAnim animFade = null!;
	public new List<PropertySheetItem> Items = new(); // self.Items (the DPanelList one of the base is not used here)
	public DImageButton? CloseButton;

	public override void Init()
	{
		SetShowIcons( true );

		tabScroller = (DHorizontalScroller)vgui.Create( "DHorizontalScroller", this );
		tabScroller.SetOverlap( 5 );
		tabScroller.Dock( TOP );
		tabScroller.DockMargin( 3, 0, 3, 0 );

		SetFadeTime( 0.1 );
		SetPadding( 8 );

		animFade = Derma_Anim( "Fade", this, CrossFade );

		Items = new();
	}

	public override PropertySheetItem? AddSheet( string label, Panel panel, string? material, bool NoStretchX, bool NoStretchY, string? Tooltip )
	{
		if ( !IsValid( panel ) )
		{
			ErrorNoHalt( "DPropertySheet:AddSheet tried to add invalid panel!" );
			// debug.Trace(): GAP, the Lua stack trace of the console
			return null;
		}

		var Sheet = new PropertySheetItem();

		Sheet.Name = label;

		Sheet.Tab = (DTab)vgui.Create( "DTab", this );
		Sheet.Tab.SetTooltip( Tooltip );
		Sheet.Tab.Setup( label, this, panel, material );

		Sheet.Panel = panel;
		Sheet.Panel.NoStretchX = NoStretchX;
		Sheet.Panel.NoStretchY = NoStretchY;
		Sheet.Panel.SetPos( GetPadding(), 20 + GetPadding() );
		Sheet.Panel.SetVisible( false );

		panel.SetParent( this );

		Items.Add( Sheet );

		if ( GetActiveTab() == null )
		{
			SetActiveTab( Sheet.Tab );
			Sheet.Panel.SetVisible( true );
		}

		tabScroller.AddPanel( Sheet.Tab );

		return Sheet;
	}

	/// <summary>self.SetActiveTab = function(self, active): the replacement a script puts on the instance (cap_settings.lua wraps it and calls <see cref="PanelSetActiveTab"/> as __SetActiveTab).</summary>
	public Action<DPropertySheet, Panel?>? SetActiveTabFn;

	public void SetActiveTab( Panel? active )
	{
		if ( SetActiveTabFn != null ) { SetActiveTabFn( this, active ); return; }
		PanelSetActiveTab( active );
	}

	/// <summary>PANEL:SetActiveTab(active) of dpropertysheet.lua.</summary>
	public void PanelSetActiveTab( Panel? active )
	{
		if ( !IsValid( active ) || m_pActiveTab == active ) return;

		if ( IsValid( m_pActiveTab ) )
		{
			// -- Only run this callback when we actually switch a tab, not when a tab is initially set active
			OnActiveTabChanged( m_pActiveTab, active );

			if ( GetFadeTime() > 0 )
			{
				animFade.Start( GetFadeTime(), new() { ["OldTab"] = m_pActiveTab, ["NewTab"] = active } );
			}
			else
			{
				( (DTab)m_pActiveTab! ).GetPanel()!.SetVisible( false );
			}
		}

		m_pActiveTab = active;
		InvalidateLayout();
	}

	public virtual void OnActiveTabChanged( Panel? old, Panel? @new )
	{
		// -- For override
	}

	public override void OnThink()
	{
		animFade.Run();
	}

	public List<PropertySheetItem> GetItems()
	{
		return Items;
	}

	public void CrossFade( DermaAnim anim, double delta, Dictionary<string, object?> data )
	{
		if ( data == null || !data.TryGetValue( "OldTab", out var o ) || !data.TryGetValue( "NewTab", out var n ) || o is not DTab oldTab || n is not DTab newTab || !IsValid( oldTab ) || !IsValid( newTab ) ) return;

		var old = oldTab.GetPanel();
		var @new = newTab.GetPanel();

		if ( !IsValid( old ) && !IsValid( @new ) ) return;

		if ( anim.Finished )
		{
			if ( IsValid( old ) )
			{
				old!.SetAlpha( 255 );
				old.SetZPos( 0 );
				old.SetVisible( false );
			}

			if ( IsValid( @new ) )
			{
				@new!.SetAlpha( 255 );
				@new.SetZPos( 0 );
				@new.SetVisible( true ); // -- In case new == old
			}

			return;
		}

		if ( anim.Started )
		{
			if ( IsValid( old ) )
			{
				old!.SetAlpha( 255 );
				old.SetZPos( 0 );
			}

			if ( IsValid( @new ) )
			{
				@new!.SetAlpha( 0 );
				@new.SetZPos( 1 );
			}
		}

		if ( IsValid( old ) )
		{
			old!.SetVisible( true );
			if ( !IsValid( @new ) ) old.SetAlpha( 255 * ( 1 - delta ) );
		}

		if ( IsValid( @new ) )
		{
			@new!.SetVisible( true );
			@new.SetAlpha( 255 * delta );
		}
	}

	public override void PerformLayout()
	{
		var ActiveTab = (DTab?)GetActiveTab();
		var Padding = GetPadding();

		if ( !IsValid( ActiveTab ) ) return;

		// -- Update size now, so the height is definitiely right.
		ActiveTab!.InvalidateLayout( true );

		// --self.tabScroller:StretchToParent( Padding, 0, Padding, nil )
		tabScroller.SetTall( ActiveTab.GetTall() );

		var ActivePanel = ActiveTab.GetPanel();

		foreach ( var v in Items )
		{
			if ( v.Tab.GetPanel() == ActivePanel )
			{
				if ( IsValid( v.Tab.GetPanel() ) ) v.Tab.GetPanel()!.SetVisible( true );
				v.Tab.SetZPos( 100 );
			}
			else
			{
				if ( IsValid( v.Tab.GetPanel() ) ) v.Tab.GetPanel()!.SetVisible( false );
				v.Tab.SetZPos( 1 );
			}

			v.Tab.ApplySchemeSettings();
		}

		if ( IsValid( ActivePanel ) )
		{
			if ( !ActivePanel!.NoStretchX )
				ActivePanel.SetWide( GetWide() - Padding * 2 );
			else
				ActivePanel.CenterHorizontal();

			if ( !ActivePanel.NoStretchY )
			{
				var (_, y) = ActivePanel.GetPos();
				ActivePanel.SetTall( GetTall() - y - Padding );
			}
			else
				ActivePanel.CenterVertical();

			ActivePanel.InvalidateLayout();
		}

		// -- Give the animation a chance
		animFade.Run();
	}

	public void SizeToContentWidth()
	{
		double wide = 0;

		foreach ( var v in Items )
		{
			if ( IsValid( v.Panel ) )
			{
				v.Panel.InvalidateLayout( true );
				wide = Math.Max( wide, v.Panel.GetWide() + GetPadding() * 2 );
			}
		}

		SetWide( wide );
	}

	public bool SwitchToName( string name )
	{
		foreach ( var v in Items )
		{
			if ( v.Name == name )
			{
				v.Tab.CallDoClick();
				return true;
			}
		}

		return false;
	}

	public void SetupCloseButton( Action? func )
	{
		CloseButton = (DImageButton)tabScroller.Add( "DImageButton" );
		CloseButton.SetImage( "icon16/circlecross.png" );
		CloseButton.SetColor( new WireColor( 10, 10, 10, 200 ) );
		CloseButton.DockMargin( 1, 1, 1, 9 );
		CloseButton.SetWide( 18 );
		CloseButton.Dock( RIGHT );
		CloseButton.DoClick = ( _ ) =>
		{
			func?.Invoke();
		};
	}

	public Panel? CloseTab( DTab tab, bool bRemovePanelToo = false )
	{
		Items.RemoveAll( v => v.Tab == tab ); // table.remove while pairs: every sheet of the tab

		tabScroller.Panels.RemoveAll( v => v == tab );

		tabScroller.InvalidateLayout( true );

		if ( tab == GetActiveTab() )
		{
			var targetTab = Items[Items.Count - 1].Tab; // self.Items[ #self.Items ].Tab: indexing nil raises when no sheet is left
			OnActiveTabChanged( m_pActiveTab, targetTab );
			m_pActiveTab = targetTab;
		}

		var pnl = tab.GetPanel();

		if ( bRemovePanelToo )
		{
			pnl!.Remove();
		}

		tab.Remove();

		InvalidateLayout( true );

		return pnl;
	}

	public override void Clear()
	{
		// -- Let whatever code know that the actie tab is gone
		OnActiveTabChanged( m_pActiveTab, null );
		m_pActiveTab = null;

		// -- Remove everything from the scroller
		tabScroller.Clear();

		// -- Remove all tabs and their panels
		foreach ( var tabInfo in Items )
		{
			tabInfo.Tab.Remove();
			if ( IsValid( tabInfo.Panel ) ) tabInfo.Panel.Remove();
		}
		Items = new();
	}
}

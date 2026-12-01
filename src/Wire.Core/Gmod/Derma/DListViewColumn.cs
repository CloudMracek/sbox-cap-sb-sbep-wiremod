using System;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dlistview_column.lua (GMod)
// ======================================================================================================================================

/// <summary>DListViewHeaderLabel: derma.DefineControl("DListViewHeaderLabel", "", PANEL, "DLabel").</summary>
public class DListViewHeaderLabel : DLabel
{
	// Derma_Hook( PANEL, "Paint", "Paint", "ListViewHeaderLabel" )
	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "ListViewHeaderLabel", this, w, h );
		return false;
	}
	// Derma_Hook( PANEL, "ApplySchemeSettings", "Scheme", "ListViewHeaderLabel" )
	public override void ApplySchemeSettings() => derma.SkinHook( "Scheme", "ListViewHeaderLabel", this, 0, 0 );
	// Derma_Hook( PANEL, "PerformLayout", "Layout", "ListViewHeaderLabel" )
	public override void PerformLayout() => derma.SkinHook( "Layout", "ListViewHeaderLabel", this, W, H );

	public override void Init()
	{
		base.Init(); // the DLabel base
	}

	// -- No example for this control. Why do we have this control?
	// function PANEL:GenerateExample( class, tabs, w, h )
}

// --[[---------------------------------------------------------
// 	DListView_DraggerBar
// -----------------------------------------------------------]]

/// <summary>DListView_DraggerBar: derma.DefineControl("DListView_DraggerBar", "", PANEL, "DButton").</summary>
public class DListView_DraggerBar : DButton
{
	public override void Init()
	{
		base.Init(); // the DButton base

		SetCursor( "sizewe" );
	}

	public override bool PaintPanel( double w, double h )
	{
		return true;
	}

	public override void OnCursorMoved( double cx, double cy )
	{
		if ( Depressed )
		{
			var (x, y) = GetParent()!.CursorPos();

			( (DListView_Column)GetParent()! ).ResizeColumn( x );
		}
	}

	// -- No example for this control
	// function PANEL:GenerateExample( class, tabs, w, h )
}

// --[[---------------------------------------------------------
// 	DListView_Column
// -----------------------------------------------------------]]

/// <summary>DListView_Column: derma.DefineControl("DListView_Column", "Sortable DListView Column", PANEL, "Panel").</summary>
public class DListView_Column : Panel
{
	// AccessorFunc( PANEL, "m_iMinWidth", "MinWidth" )
	// AccessorFunc( PANEL, "m_iMaxWidth", "MaxWidth" )
	public double m_iMinWidth, m_iMaxWidth;
	public void SetMinWidth( double w ) => m_iMinWidth = w;
	public double GetMinWidth() => m_iMinWidth;
	public void SetMaxWidth( double w ) => m_iMaxWidth = w;
	public double GetMaxWidth() => m_iMaxWidth;

	// AccessorFunc( PANEL, "m_iTextAlign", "TextAlign" )
	public int? m_iTextAlign;
	public void SetTextAlign( int a ) => m_iTextAlign = a;
	public int? GetTextAlign() => m_iTextAlign;

	// AccessorFunc( PANEL, "m_bFixedWidth", "FixedWidth" ) -- SetFixedWidth is defined below; GetFixedWidth reads the field nothing sets
	// AccessorFunc( PANEL, "m_bDesc", "Descending" )
	// AccessorFunc( PANEL, "m_iColumnID", "ColumnID" )
	public object? m_bFixedWidth;
	public object? GetFixedWidth() => m_bFixedWidth;
	public bool m_bDesc;
	public void SetDescending( bool b ) => m_bDesc = b;
	public bool GetDescending() => m_bDesc;
	public int m_iColumnID;
	public void SetColumnID( int id ) => m_iColumnID = id;
	public int GetColumnID() => m_iColumnID;

	// Derma_Hook( PANEL, "Paint", "Paint", "ListViewColumn" ) -- replaced by PANEL:Paint below
	// Derma_Hook( PANEL, "ApplySchemeSettings", "Scheme", "ListViewColumn" )
	public override void ApplySchemeSettings() => derma.SkinHook( "Scheme", "ListViewColumn", this, 0, 0 );
	// Derma_Hook( PANEL, "PerformLayout", "Layout", "ListViewColumn" ) -- replaced by PANEL:PerformLayout below

	public DButton Header = null!;
	public DListView_DraggerBar DraggerBar = null!;

	public override void Init()
	{
		Header = (DButton)vgui.Create( "DButton", this );
		Header.DoClick = _ => CallDoClick();
		Header.DoRightClick = _ => CallDoRightClick();

		DraggerBar = (DListView_DraggerBar)vgui.Create( "DListView_DraggerBar", this );

		SetMinWidth( 10 );
		SetMaxWidth( 19200 );
	}

	public void SetFixedWidth( double iSize )
	{
		SetMinWidth( iSize );
		SetMaxWidth( iSize );
		SetWide( iSize );
	}

	/// <summary>self:DoClick() / self:DoRightClick(): the script's replacement (<see cref="Panel.DoClick"/> / <see cref="Panel.DoRightClick"/>) when one is set.</summary>
	public void CallDoClick()
	{
		if ( DoClick != null ) { DoClick( this ); return; }
		PanelDoClick();
	}

	public void CallDoRightClick()
	{
		if ( DoRightClick != null ) { DoRightClick( this ); return; }
		PanelDoRightClick();
	}

	public virtual void PanelDoClick()
	{
		( (DListView)GetParent()! ).CallSortByColumn( GetColumnID(), GetDescending() );
		SetDescending( !GetDescending() );
	}

	public virtual void PanelDoRightClick()
	{
	}

	public void SetName( string strName )
	{
		Header.SetText( strName );
	}

	public override bool PaintPanel( double w, double h )
	{
		return true;
	}

	public override void PerformLayout()
	{
		if ( GetTextAlign() is { } align )
		{
			Header.SetContentAlignment( align );
		}

		Header.SetPos( 0, 0 );
		Header.SetSize( GetWide(), ( (DListView)GetParent()! ).GetHeaderHeight() );

		DraggerBar.SetWide( 4 );
		DraggerBar.StretchToParent( null, 0, null, 0 );
		DraggerBar.AlignRight();
	}

	public void ResizeColumn( double iSize )
	{
		( (DListView)GetParent()! ).OnRequestResize( this, iSize );
	}

	public double SetWidth( double iSize )
	{
		iSize = math.Clamp( iSize, GetMinWidth(), Math.Max( GetMaxWidth(), 0 ) );
		iSize = math.ceil( iSize );

		// -- If the column changes size we need to lay the data out too
		if ( iSize != math.ceil( GetWide() ) )
		{
			( (DListView)GetParent()! ).SetDirty( true );
		}

		SetWide( iSize );
		return iSize;
	}
}

// --[[---------------------------------------------------------
// 	DListView_ColumnPlain
// -----------------------------------------------------------]]

/// <summary>DListView_ColumnPlain: derma.DefineControl("DListView_ColumnPlain", "Non sortable DListView Column", PANEL, "DListView_Column").</summary>
public class DListView_ColumnPlain : DListView_Column
{
	public override void PanelDoClick()
	{
	}
}

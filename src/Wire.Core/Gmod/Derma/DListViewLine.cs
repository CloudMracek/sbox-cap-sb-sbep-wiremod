using System.Collections.Generic;
using System.Linq;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dlistview_line.lua (GMod)
// ======================================================================================================================================

/// <summary>DListViewLabel: derma.DefineControl("DListViewLabel", "", PANEL, "DLabel").</summary>
public class DListViewLabel : DLabel
{
	public override void Init()
	{
		base.Init(); // the DLabel base

		SetTextInset( 5, 0 );
	}

	public override void UpdateColours( SkinDefault skin )
	{
		if ( ( (DListView_Line)GetParent()! ).IsLineSelected() ) { SetTextStyleColor( skin.Colours.Label.Bright ); return; }

		SetTextStyleColor( skin.Colours.Label.Dark );
	}

	// function PANEL:GenerateExample(): -- Do nothing!
}

// --[[---------------------------------------------------------
// 	DListView_Line
// -----------------------------------------------------------]]

/// <summary>DListView_Line: derma.DefineControl("DListViewLine", ..., "Panel") -- Legacy, and derma.DefineControl("DListView_Line", "A line from the List View", PANEL, "Panel").</summary>
public class DListView_Line : Panel
{
	// Derma_Hook( PANEL, "Paint", "Paint", "ListViewLine" )
	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "ListViewLine", this, w, h );
		return false;
	}
	// Derma_Hook( PANEL, "ApplySchemeSettings", "Scheme", "ListViewLine" )
	public override void ApplySchemeSettings() => derma.SkinHook( "Scheme", "ListViewLine", this, 0, 0 );
	// Derma_Hook( PANEL, "PerformLayout", "Layout", "ListViewLine" )
	public override void PerformLayout() => derma.SkinHook( "Layout", "ListViewLine", this, W, H );

	// AccessorFunc( PANEL, "m_iID", "ID" )
	// AccessorFunc( PANEL, "m_pListView", "ListView" )
	// AccessorFunc( PANEL, "m_bAlt", "AltLine" )
	public int m_iID;
	public void SetID( int id ) => m_iID = id;
	public int GetID() => m_iID;
	public DListView? m_pListView;
	public void SetListView( DListView l ) => m_pListView = l;
	public DListView GetListView() => m_pListView!;
	public bool m_bAlt;
	public void SetAltLine( bool b ) => m_bAlt = b;
	public bool GetAltLine() => m_bAlt;

	/// <summary>self.Columns (keyed by the column number, 1 based) / self.Data (the sort values) / self.m_fClickTime (nil until the first click).</summary>
	public Dictionary<int, Panel> Columns = new();
	public new Dictionary<int, object?> Data = new();
	public double? m_fClickTime;

	public override void Init()
	{
		SetSelectable( true );
		SetMouseInputEnabled( true );

		Columns = new();
		Data = new();
	}

	public virtual void PanelOnSelect()
	{
		// -- For override
	}

	public virtual void OnRightClick()
	{
		// -- For override
	}

	public override void OnMousePressed( int mcode )
	{
		if ( mcode == MOUSE_RIGHT )
		{
			// -- This is probably the expected behaviour..
			if ( !IsLineSelected() )
			{
				GetListView().CallOnClickLine( this, true );
				PanelOnSelect();
			}

			GetListView().CallOnRowRightClick( GetID(), this );
			OnRightClick();

			return;
		}

		GetListView().CallOnClickLine( this, true );
		PanelOnSelect();
	}

	public override void OnCursorMoved( double x, double y )
	{
		if ( input.IsMouseDown( MOUSE_LEFT ) )
		{
			GetListView().CallOnClickLine( this );
		}
	}

	public override void SetSelected( bool b )
	{
		m_bSelected = b;

		// -- Update colors of the lines
		foreach ( var column in Columns.OrderBy( c => c.Key ).Select( c => c.Value ) ) // pairs( self.Columns )
		{
			column.ApplySchemeSettings();
		}
	}

	public bool IsLineSelected()
	{
		return m_bSelected;
	}

	/// <summary>PANEL:SetColumnText( i, strText ): a Panel becomes the cell; any other value is shown with tostring. Returns the label (nil for a panel).</summary>
	public Panel? SetColumnText( int i, object? strText )
	{
		if ( strText is Panel pnl ) // type( strText ) == "Panel"
		{
			if ( Columns.TryGetValue( i, out var old ) && IsValid( old ) ) old.Remove();

			pnl.SetParent( this );
			Columns[i] = pnl;
			Columns[i]["Value"] = strText;
			return null;
		}

		if ( !Columns.TryGetValue( i, out var cell ) || !IsValid( cell ) )
		{
			Columns[i] = vgui.Create( "DListViewLabel", this );
			Columns[i].SetMouseInputEnabled( false );

			// -- Disable autostretch behavior since we are not using it anyway, it gets expensive fast
			Columns[i].Think = null; // the instance's Think: DLabel's PANEL:Think still comes from the metatable, as in GMod
		}

		Columns[i].SetText( Lua.ToStr( strText ) );
		Columns[i]["Value"] = strText;
		return Columns[i];
	}
	// PANEL.SetValue = PANEL.SetColumnText
	public Panel? SetValue( int i, object? strText ) => SetColumnText( i, strText );

	/// <summary>PANEL:GetColumnText( i ): the value the cell was given ("" without a cell).</summary>
	public object? GetColumnText( int i )
	{
		if ( !Columns.TryGetValue( i, out var cell ) ) return "";

		return cell["Value"];
	}

	// PANEL.GetValue = PANEL.GetColumnText
	public object? GetValue( int i ) => GetColumnText( i );

	// --[[---------------------------------------------------------
	// 	Allows you to store data per column
	//
	// 	Used in the SortByColumn function for incase you want to
	// 	sort with something else than the text
	// -----------------------------------------------------------]]
	public void SetSortValue( int i, object? data )
	{
		Data[i] = data;
	}

	public object? GetSortValue( int i )
	{
		return Data.TryGetValue( i, out var d ) ? d : null;
	}

	public void DataLayout( DListView ListView )
	{
		ApplySchemeSettings();

		var height = GetTall();

		double x = 0;
		foreach ( var (k, Column) in Columns.OrderBy( c => c.Key ) ) // pairs( self.Columns )
		{
			var w = ListView.ColumnWidth( k );
			Column.SetPos( x, 0 );
			Column.SetSize( w, height );
			x = x + w;
		}
	}
}

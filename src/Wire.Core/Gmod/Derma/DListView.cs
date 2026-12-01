using System;
using System.Collections.Generic;
using System.Linq;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dlistview.lua (GMod)
// ======================================================================================================================================

/// <summary>DListView: derma.DefineControl("DListView", "Data View", PANEL, "DPanel").</summary>
public class DListView : DPanel
{
	// AccessorFunc( PANEL, "m_bDirty", "Dirty", FORCE_BOOL )
	// AccessorFunc( PANEL, "m_bSortable", "Sortable", FORCE_BOOL )
	public bool m_bDirty, m_bSortable;
	public void SetDirty( bool b ) => m_bDirty = b;
	public bool GetDirty() => m_bDirty;
	public void SetSortable( bool b ) => m_bSortable = b;
	public bool GetSortable() => m_bSortable;

	// AccessorFunc( PANEL, "m_iHeaderHeight", "HeaderHeight" )
	// AccessorFunc( PANEL, "m_iDataHeight", "DataHeight" )
	public double m_iHeaderHeight, m_iDataHeight;
	public void SetHeaderHeight( double h ) => m_iHeaderHeight = h;
	public new double GetHeaderHeight() => m_iHeaderHeight;
	public void SetDataHeight( double h ) => m_iDataHeight = h;
	public double GetDataHeight() => m_iDataHeight;

	// AccessorFunc( PANEL, "m_bMultiSelect", "MultiSelect" )
	// AccessorFunc( PANEL, "m_bHideHeaders", "HideHeaders" )
	public bool m_bMultiSelect, m_bHideHeaders;
	public void SetMultiSelect( bool b ) => m_bMultiSelect = b;
	public bool GetMultiSelect() => m_bMultiSelect;
	public void SetHideHeaders( bool b ) => m_bHideHeaders = b;
	public bool GetHideHeaders() => m_bHideHeaders;

	// Derma_Hook( PANEL, "Paint", "Paint", "ListView" )
	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "ListView", this, w, h );
		return false;
	}

	/// <summary>self.Columns (a sequence: Columns[0] is the Lua's Columns[1]).</summary>
	public List<DListView_Column> Columns = new();
	/// <summary>self.Lines (keyed by the line ID; RemoveLine leaves a hole) / self.Sorted (a sequence: Sorted[0] is the Lua's Sorted[1]).</summary>
	public Dictionary<int, DListView_Line> Lines = new();
	public List<DListView_Line> Sorted = new();
	public Panel pnlCanvas = null!;
	public DVScrollBar? VBar;

	/// <summary>The functions a script puts on the instance (self.OnRowSelected = function(ListView, LineID, Line) ...): they win over the class methods.</summary>
	public Action<DListView, int, DListView_Line>? OnRowSelected, OnRowRightClick, DoDoubleClick;
	/// <summary>self.OnClickLine = function(ListView, Line, bClear) (SBEP).</summary>
	public Action<DListView, DListView_Line, bool>? OnClickLine;
	/// <summary>mylist.SortByColumn = function() end (CAF): the script's replacement of the sorting.</summary>
	public Action<DListView, int, bool>? SortByColumnFn;

	public override void Init()
	{
		base.Init(); // the DPanel base

		SetSortable( true );
		SetMouseInputEnabled( true );
		SetMultiSelect( true );
		SetHideHeaders( false );

		SetPaintBackground( true );
		SetHeaderHeight( 16 );
		SetDataHeight( 17 );

		Columns = new();

		Lines = new();
		Sorted = new();

		SetDirty( true );

		pnlCanvas = vgui.Create( "Panel", this );

		VBar = (DVScrollBar)vgui.Create( "DVScrollBar", this );
		VBar.SetZPos( 20 );
	}

	public void DisableScrollbar()
	{
		if ( IsValid( VBar ) )
		{
			VBar!.Remove();
		}

		VBar = null;
	}

	public Dictionary<int, DListView_Line> GetLines()
	{
		return Lines;
	}

	public double GetInnerTall()
	{
		return GetCanvas().GetTall();
	}

	public Panel GetCanvas()
	{
		return pnlCanvas;
	}

	public DListView_Column? AddColumn( string strName, int? iPosition = null )
	{
		if ( iPosition != null )
		{
			if ( iPosition <= 0 )
			{
				ErrorNoHaltWithStack( "Attempted to insert column at invalid position ", iPosition );
				return null;
			}

			if ( iPosition <= Columns.Count && IsValid( Columns[iPosition.Value - 1] ) )
			{
				ErrorNoHaltWithStack( "Attempted to insert duplicate column." );
				return null;
			}
		}

		DListView_Column? pColumn = null;

		if ( m_bSortable )
		{
			pColumn = (DListView_Column)vgui.Create( "DListView_Column", this );
		}
		else
		{
			pColumn = (DListView_Column)vgui.Create( "DListView_ColumnPlain", this );
		}

		pColumn.SetName( strName );
		pColumn.SetZPos( 10 );

		if ( iPosition != null )
		{
			// table.insert( self.Columns, iPosition, pColumn ). GAP: past #self.Columns + 1 LuaJIT leaves a hole; a list cannot, the column goes last.
			Columns.Insert( Math.Min( iPosition.Value, Columns.Count + 1 ) - 1, pColumn );

			var i = 1;
			foreach ( var pnl in Columns ) // pairs( self.Columns )
			{
				pnl.SetColumnID( i );
				i = i + 1;
			}
		}
		else
		{
			Columns.Add( pColumn ); // local ID = table.insert( self.Columns, pColumn ) -- GMod's table.insert returns the index
			var ID = Columns.Count;
			pColumn.SetColumnID( ID );
		}

		InvalidateLayout();

		return pColumn;
	}

	public void RemoveLine( int LineID )
	{
		var Line = GetLine( LineID );
		var SelectedID = GetSortedID( LineID );

		Lines.Remove( LineID ); // self.Lines[ LineID ] = nil
		// table.remove( self.Sorted, SelectedID ): a nil position is the last (LuaJIT's table.remove)
		var pos = SelectedID ?? Sorted.Count;
		if ( pos >= 1 && pos <= Sorted.Count ) Sorted.RemoveAt( pos - 1 );

		SetDirty( true );
		InvalidateLayout();

		Line!.Remove(); // a Lua error for an ID without a line, as in GMod
	}

	public double ColumnWidth( int i )
	{
		var ctrl = i >= 1 && i <= Columns.Count ? Columns[i - 1] : null;
		if ( ctrl == null ) return 0;

		return ctrl.GetWide();
	}

	public void FixColumnsLayout()
	{
		var NumColumns = Columns.Count; // table.Count( self.Columns )
		if ( NumColumns == 0 ) return;

		double AllWidth = 0;
		foreach ( var Column in Columns )
		{
			AllWidth = AllWidth + math.ceil( Column.GetWide() );
		}

		var ChangeRequired = pnlCanvas.GetWide() - AllWidth;
		var ChangePerColumn = math.floor( ChangeRequired / NumColumns );
		var Remainder = ChangeRequired - ( ChangePerColumn * NumColumns );

		foreach ( var Column in Columns )
		{
			var TargetWidth = math.ceil( Column.GetWide() ) + ChangePerColumn;
			Remainder = Remainder + ( TargetWidth - Column.SetWidth( TargetWidth ) );
		}

		double TotalMaxWidth = 0;

		// -- If there's a remainder, try to palm it off on the other panels, equally
		while ( Remainder != 0 )
		{
			var PerPanel = math.floor( Remainder / NumColumns );

			foreach ( var Column in Columns )
			{
				Remainder = math.Approach( Remainder, 0, PerPanel );

				var TargetWidth = math.ceil( Column.GetWide() ) + PerPanel;
				Remainder = Remainder + ( TargetWidth - Column.SetWidth( TargetWidth ) );

				if ( Remainder == 0 ) break;

				TotalMaxWidth = TotalMaxWidth + math.ceil( Column.GetMaxWidth() );
			}

			// -- Total max width of all the columns is less than the width of the DListView, abort!
			if ( TotalMaxWidth < pnlCanvas.GetWide() ) break;

			Remainder = math.Approach( Remainder, 0, 1 );
		}

		// -- Set the positions of the resized columns
		double x = 0;
		foreach ( var Column in Columns )
		{
			Column.X = x; // Column.x = x
			x = x + math.ceil( Column.GetWide() );

			Column.SetTall( math.ceil( GetHeaderHeight() ) );
			Column.SetVisible( !GetHideHeaders() );
		}
	}

	public override void PerformLayout()
	{
		// -- Do Scrollbar
		var Wide = GetWide();
		double YPos = 0;

		if ( IsValid( VBar ) )
		{
			VBar!.SetPos( GetWide() - 16, 0 );
			VBar.SetSize( 16, GetTall() );
			VBar.SetUp( VBar.GetTall() - GetHeaderHeight(), pnlCanvas.GetTall() );
			YPos = VBar.GetOffset();

			if ( VBar.Enabled == true ) Wide = Wide - 16;
		}

		if ( m_bHideHeaders )
		{
			pnlCanvas.SetPos( 0, YPos );
		}
		else
		{
			pnlCanvas.SetPos( 0, YPos + GetHeaderHeight() );
		}

		pnlCanvas.SetSize( Wide, pnlCanvas.GetTall() );

		FixColumnsLayout();

		// --
		// -- If the data is dirty, re-layout
		// --
		if ( GetDirty() )
		{
			SetDirty( false );
			var y = DataLayout();
			pnlCanvas.SetTall( y );

			// -- Layout again, since stuff has changed..
			InvalidateLayout( true );
		}
	}

	public override void OnScrollbarAppear()
	{
		SetDirty( true );
		InvalidateLayout();
	}

	public void OnRequestResize( DListView_Column SizingColumn, double iSize )
	{
		// -- Find the column to the right of this one
		var Passed = false;
		DListView_Column? RightColumn = null;
		foreach ( var Column in Columns )
		{
			if ( Passed )
			{
				RightColumn = Column;
				break;
			}

			if ( SizingColumn == Column ) Passed = true;
		}

		// -- Alter the size of the column on the right too, slightly
		if ( RightColumn != null )
		{
			var SizeChange = SizingColumn.GetWide() - iSize;
			RightColumn.SetWide( RightColumn.GetWide() + SizeChange );
		}

		SizingColumn.SetWide( iSize );
		SetDirty( true );

		// -- Invalidating will munge all the columns about and make it right
		InvalidateLayout();
	}

	public double DataLayout()
	{
		double y = 0;
		var h = m_iDataHeight;

		var alt = false;
		foreach ( var Line in Sorted ) // ipairs( self.Sorted )
		{
			if ( !Line.IsVisible() ) continue;

			Line.SetPos( 1, y );
			Line.SetSize( GetWide() - 2, h );
			Line.DataLayout( this );

			Line.SetAltLine( alt );
			alt = !alt;

			y = y + Line.GetTall();
		}

		return y;
	}

	/// <summary>
	/// PANEL:AddLine( ... ): a nil argument leaves its column empty (pairs skips it). The ID is table.insert's index, #self.Lines + 1. GAP: after
	/// RemoveLine left a hole, LuaJIT's # is a border its array size picks; here it is the highest ID.
	/// </summary>
	public DListView_Line AddLine( params object?[] args )
	{
		SetDirty( true );
		InvalidateLayout();

		var Line = (DListView_Line)vgui.Create( "DListView_Line", pnlCanvas );
		var ID = ( Lines.Count == 0 ? 0 : Lines.Keys.Max() ) + 1; // local ID = table.insert( self.Lines, Line )
		Lines[ID] = Line;

		Line.SetListView( this );
		Line.SetID( ID );

		// -- This assures that there will be an entry for every column
		for ( var k = 1; k <= Columns.Count; k++ )
		{
			Line.SetColumnText( k, "" );
		}

		for ( var k = 1; k <= args.Length; k++ ) // pairs( {...} )
		{
			if ( args[k - 1] is not { } v ) continue;
			Line.SetColumnText( k, v );
		}

		// -- Make appear at the bottom of the sorted list
		Sorted.Add( Line ); // local SortID = table.insert( self.Sorted, Line )
		var SortID = Sorted.Count;

		if ( SortID % 2 == 1 )
		{
			Line.SetAltLine( true );
		}

		return Line;
	}

	public override bool OnMouseWheeled( double dlta )
	{
		if ( !IsValid( VBar ) ) return false;

		return VBar!.OnMouseWheeled( dlta );
	}

	public void ClearSelection()
	{
		foreach ( var Line in Lines.OrderBy( l => l.Key ).Select( l => l.Value ) ) // pairs( self.Lines )
		{
			Line.SetSelected( false );
		}
	}

	/// <summary>PANEL:GetSelectedLine(): k, Line of the first selected line (pairs: the ID order); nil without one.</summary>
	public (int K, DListView_Line Line)? GetSelectedLine()
	{
		foreach ( var (k, Line) in Lines.OrderBy( l => l.Key ) )
		{
			if ( Line.IsSelected() ) return (k, Line);
		}
		return null;
	}

	public DListView_Line? GetLine( int id )
	{
		return Lines.TryGetValue( id, out var l ) ? l : null;
	}

	/// <summary>PANEL:GetSortedID( line ): the 1 based position in self.Sorted of the line with that ID; nil without one.</summary>
	public int? GetSortedID( int? line )
	{
		for ( var k = 1; k <= Sorted.Count; k++ )
		{
			if ( Sorted[k - 1].GetID() == line ) return k;
		}
		return null;
	}

	/// <summary>self:OnClickLine( Line, bClear ): the script's replacement when one is set.</summary>
	public void CallOnClickLine( DListView_Line Line, bool bClear = false )
	{
		if ( OnClickLine != null ) { OnClickLine( this, Line, bClear ); return; }
		PanelOnClickLine( Line, bClear );
	}

	public virtual void PanelOnClickLine( DListView_Line Line, bool bClear )
	{
		var bMultiSelect = GetMultiSelect();
		if ( !bMultiSelect && !bClear ) return;

		// --
		// -- Control, multi select
		// --
		if ( bMultiSelect && input.IsKeyDown( KEY_LCONTROL ) )
		{
			bClear = false;
		}

		// --
		// -- Shift block select
		// --
		if ( bMultiSelect && input.IsKeyDown( KEY_LSHIFT ) )
		{
			var Selected = GetSortedID( GetSelectedLine()?.K );
			if ( Selected != null )
			{
				var LineID = GetSortedID( Line.GetID() )!.Value;

				var First = Math.Min( Selected.Value, LineID );
				var Last = Math.Max( Selected.Value, LineID );

				// -- Fire off OnRowSelected for each non selected row
				for ( var id = First; id <= Last; id++ )
				{
					var line = Sorted[id - 1];
					if ( !line.IsLineSelected() ) CallOnRowSelected( line.GetID(), line );
					line.SetSelected( true );
				}

				// -- Clear the selection and select only the required rows
				if ( bClear ) ClearSelection();

				for ( var id = First; id <= Last; id++ )
				{
					var line = Sorted[id - 1];
					line.SetSelected( true );
				}

				return;
			}
		}

		// --
		// -- Check for double click
		// --
		if ( Line.IsSelected() && Line.m_fClickTime != null && ( !bMultiSelect || bClear ) )
		{
			var fTimeDistance = SysTime() - Line.m_fClickTime.Value;

			if ( fTimeDistance < 0.3 )
			{
				CallDoDoubleClick( Line.GetID(), Line );
				return;
			}
		}

		// --
		// -- If it's a new mouse click, or this isn't
		// -- multiselect we clear the selection
		// --
		if ( !bMultiSelect || bClear )
		{
			ClearSelection();
		}

		if ( Line.IsSelected() ) return;

		Line.SetSelected( true );
		Line.m_fClickTime = SysTime();

		CallOnRowSelected( Line.GetID(), Line );
	}

	/// <summary>PANEL:SortByColumns( c1, d1, c2, d2, c3, d3, c4, d4 ): a column of 0 is the Lua's nil (no column).</summary>
	public void SortByColumns( int c1 = 0, bool d1 = false, int c2 = 0, bool d2 = false, int c3 = 0, bool d3 = false, int c4 = 0, bool d4 = false )
	{
		table.sort( Sorted, ( a, b ) =>
		{
			if ( !IsValid( a ) ) return true;
			if ( !IsValid( b ) ) return false;

			if ( c1 != 0 && !Lua.RawEq( a.GetColumnText( c1 ), b.GetColumnText( c1 ) ) )
			{
				if ( d1 ) ( a, b ) = ( b, a );
				return table.LessThan( a.GetColumnText( c1 ), b.GetColumnText( c1 ) ) < 0;
			}

			if ( c2 != 0 && !Lua.RawEq( a.GetColumnText( c2 ), b.GetColumnText( c2 ) ) )
			{
				if ( d2 ) ( a, b ) = ( b, a );
				return table.LessThan( a.GetColumnText( c2 ), b.GetColumnText( c2 ) ) < 0;
			}

			if ( c3 != 0 && !Lua.RawEq( a.GetColumnText( c3 ), b.GetColumnText( c3 ) ) )
			{
				if ( d3 ) ( a, b ) = ( b, a );
				return table.LessThan( a.GetColumnText( c3 ), b.GetColumnText( c3 ) ) < 0;
			}

			if ( c4 != 0 && !Lua.RawEq( a.GetColumnText( c4 ), b.GetColumnText( c4 ) ) )
			{
				if ( d4 ) ( a, b ) = ( b, a );
				return table.LessThan( a.GetColumnText( c4 ), b.GetColumnText( c4 ) ) < 0;
			}

			return true;
		} );

		SetDirty( true );
		InvalidateLayout();
	}

	/// <summary>self:SortByColumn( ColumnID, Desc ): the script's replacement when one is set.</summary>
	public void CallSortByColumn( int ColumnID, bool Desc = false )
	{
		if ( SortByColumnFn != null ) { SortByColumnFn( this, ColumnID, Desc ); return; }
		SortByColumn( ColumnID, Desc );
	}

	public void SortByColumn( int ColumnID, bool Desc = false )
	{
		table.sort( Sorted, ( a, b ) =>
		{
			if ( Desc )
			{
				( a, b ) = ( b, a );
			}

			var aval = a.GetSortValue( ColumnID ) is { } sa and not false ? sa : a.GetColumnText( ColumnID ); // a:GetSortValue( ColumnID ) || a:GetColumnText( ColumnID )
			var bval = b.GetSortValue( ColumnID ) is { } sb and not false ? sb : b.GetColumnText( ColumnID );

			// -- Maintain nicer sorting for numbers
			if ( isnumber( aval ) && isnumber( bval ) ) return Convert.ToDouble( aval ) < Convert.ToDouble( bval );

			return string.CompareOrdinal( Lua.ToStr( aval ), Lua.ToStr( bval ) ) < 0;
		} );

		SetDirty( true );
		InvalidateLayout();
	}

	public void SelectItem( DListView_Line? Item )
	{
		if ( Item == null ) return;

		Item.SetSelected( true );
		CallOnRowSelected( Item.GetID(), Item );
	}

	public void SelectFirstItem()
	{
		ClearSelection();
		SelectItem( Sorted.Count >= 1 ? Sorted[0] : null );
	}

	/// <summary>self:DoDoubleClick / OnRowSelected / OnRowRightClick( LineID, Line ): the script's replacement when one is set.</summary>
	public void CallDoDoubleClick( int LineID, DListView_Line Line )
	{
		if ( DoDoubleClick != null ) { DoDoubleClick( this, LineID, Line ); return; }
		PanelDoDoubleClick( LineID, Line );
	}

	public void CallOnRowSelected( int LineID, DListView_Line Line )
	{
		if ( OnRowSelected != null ) { OnRowSelected( this, LineID, Line ); return; }
		PanelOnRowSelected( LineID, Line );
	}

	public void CallOnRowRightClick( int LineID, DListView_Line Line )
	{
		if ( OnRowRightClick != null ) { OnRowRightClick( this, LineID, Line ); return; }
		PanelOnRowRightClick( LineID, Line );
	}

	public virtual void PanelDoDoubleClick( int LineID, DListView_Line Line )
	{
		// -- For Override
	}

	public virtual void PanelOnRowSelected( int LineID, DListView_Line Line )
	{
		// -- For Override
	}

	public virtual void PanelOnRowRightClick( int LineID, DListView_Line Line )
	{
		// -- For Override
	}

	public override void Clear()
	{
		foreach ( var v in Lines.OrderBy( l => l.Key ).Select( l => l.Value ) ) // pairs( self.Lines )
		{
			v.Remove();
		}

		Lines = new();
		Sorted = new();

		SetDirty( true );
	}

	public List<DListView_Line> GetSelected()
	{
		var ret = new List<DListView_Line>();

		foreach ( var v in Lines.OrderBy( l => l.Key ).Select( l => l.Value ) ) // pairs( self.Lines )
		{
			if ( v.IsLineSelected() )
			{
				ret.Add( v );
			}
		}

		return ret;
	}

	public override void SizeToContents()
	{
		SetHeight( pnlCanvas.GetTall() + GetHeaderHeight() );
	}

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): the Derma example browser, not ported.
}

using System;
using System.Collections.Generic;
using System.Linq;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/ddragbase.lua (GMod)
// GAP: S&box has no drag and drop (see dragndrop in PanelEngine.cs): Panel:Receiver, Panel:SetDropTarget, Panel:GetClosestChild, Panel:IsOurChild,
// Panel:MoveToBefore / MoveToAfter, Panel:Droppable and the DroppedOn / OnDrop of a dragged panel are engine functions; here Receiver does not
// register a receiver, so DropAction_Normal is never called by the engine layer.
// ======================================================================================================================================

public partial class Panel
{
	/// <summary>Panel:Receiver(name, func, menu): GAP, no drag and drop; no receiver is registered.</summary>
	public void Receiver( string name, Action<Panel, List<Panel>, bool, string?, double, double> func, Dictionary<string, string>? menu = null ) { }
	/// <summary>Panel:SetDropTarget(x, y, w, h): the highlight of the drop place (GAP, engine paint); recorded.</summary>
	public (double X, double Y, double W, double H)? DropTarget;
	public void SetDropTarget( double x, double y, double w, double h ) => DropTarget = (x, y, w, h);
	/// <summary>Panel:ClearDropTarget().</summary>
	public void ClearDropTarget() => DropTarget = null;
	/// <summary>Panel:GetClosestChild(x, y): GAP, engine function; the child whose rectangle is nearest to the point (inferred from the GMod wiki, not the engine source).</summary>
	public Panel? GetClosestChild( double x, double y )
	{
		Panel? best = null; double bd = double.MaxValue;
		foreach ( var c in Children )
		{
			if ( !c.IsVisible() ) continue;
			var dx = Math.Max( Math.Max( c.X - x, 0 ), x - ( c.X + c.W ) );
			var dy = Math.Max( Math.Max( c.Y - y, 0 ), y - ( c.Y + c.H ) );
			var d = dx * dx + dy * dy;
			if ( d < bd ) { bd = d; best = c; }
		}
		return best;
	}
	/// <summary>Panel:LocalCursorPos().</summary>
	public (double X, double Y) LocalCursorPos() => CursorPos();
}

/// <summary>DDragBase: derma.DefineControl("DDragBase", "", PANEL, "DPanel").</summary>
public class DDragBase : DPanel
{
	// AccessorFunc( PANEL, "m_DNDName", "DnD" )
	// AccessorFunc( PANEL, "m_bLiveDrag", "UseLiveDrag" )
	// AccessorFunc( PANEL, "m_bReadOnly", "ReadOnly" )
	public string? m_DNDName;
	public bool m_bLiveDrag, m_bReadOnly;
	public string? GetDnD() => m_DNDName;
	public void SetDnD( string? v ) => m_DNDName = v;
	public bool GetUseLiveDrag() => m_bLiveDrag;
	public void SetUseLiveDrag( bool v ) => m_bLiveDrag = v;
	public bool GetReadOnly() => m_bReadOnly;
	public void SetReadOnly( bool v ) => m_bReadOnly = v;

	public bool bDropLeft, bDropCenter, bDropRight, bDropTop, bDropBottom;

	/// <summary>self.OnModified = function() ... end: the replacement a script puts on the instance (DHorizontalScroller).</summary>
	public Action? OnModifiedFn;
	/// <summary>self.UpdateDropTarget = function(Canvas, drop, pnl): the replacement a script puts on the instance.</summary>
	public Action<DDragBase, int, Panel>? UpdateDropTargetFn;
	/// <summary>self.OnChildAdded = function(Canvas, child): the replacement a script puts on the instance.</summary>
	public Action<DDragBase, Panel>? OnChildAddedFn;

	public override void Init()
	{
		SetPaintBackgroundEnabled( false );
		SetPaintBorderEnabled( false );
		SetMouseInputEnabled( true );
		SetPaintBackground( false );
		SetReadOnly( false );

		SetDropPos( "5" );
	}

	// --
	// -- Determines where we can drop stuff - relative to the other children
	// -- Param is a string of numpad numbers, ie "852" is top middle bottom
	// --
	public void SetDropPos( string strPos )
	{
		bDropLeft = strPos.Contains( '4' );
		bDropCenter = strPos.Contains( '5' );
		bDropRight = strPos.Contains( '6' );
		bDropTop = strPos.Contains( '8' );
		bDropBottom = strPos.Contains( '2' );
	}

	public override void OnChildAdded( Panel child ) => OnChildAddedFn?.Invoke( this, child );

	public void MakeDroppable( string name, bool bAllowCopy = false )
	{
		SetDnD( name );

		if ( bAllowCopy )
			Receiver( name, ( p, d, b, c, x, y ) => DropAction_Copy( d, b, c, x, y ), new() { ["copy"] = "#spawnmenu.menu.copy_dnd", ["move"] = "#spawnmenu.menu.move" } );
		else
			Receiver( name, ( p, d, b, c, x, y ) => DropAction_Normal( d, b, c, x, y ) );
	}

	// -- Backwards compatibility
	public void DropAction_Copy( List<Panel> Drops, bool bDoDrop, string? Command, double x, double y )
	{
		DropAction_Normal( Drops, bDoDrop, Command, x, y );
	}

	public void DropAction_Simple( List<Panel> Drops, bool bDoDrop, string? Command, double x, double y )
	{
		SetDropTarget( 0, 0, GetWide(), 2 );

		if ( bDoDrop )
		{
			foreach ( var v0 in Drops )
			{
				var v = v0.OnDropFn != null ? v0.OnDropFn( v0, this ) : v0;
				v.SetParent( this );
			}

			OnModified();
		}
	}

	public void DropAction_Normal( List<Panel> Drops, bool bDoDrop, string? Command, double x, double y )
	{
		var closest = GetClosestChild( x, y );
		if ( !IsValid( closest ) )
		{
			DropAction_Simple( Drops, bDoDrop, Command, x, y );
			return;
		}

		// -- This panel is only meant to be copied from, not edited!
		if ( GetReadOnly() ) return;

		var h = closest!.GetTall();
		var w = closest.GetWide();

		var disty = y - ( closest.Y + h * 0.5 );
		var distx = x - ( closest.X + w * 0.5 );

		var drop = 0;
		if ( bDropCenter ) drop = 5;

		if ( disty < 0 && bDropTop && ( drop == 0 || Math.Abs( disty ) > h * 0.1 ) ) drop = 8;
		if ( disty >= 0 && bDropBottom && ( drop == 0 || Math.Abs( disty ) > h * 0.1 ) ) drop = 2;
		if ( distx < 0 && bDropLeft && ( drop == 0 || Math.Abs( distx ) > w * 0.1 ) ) drop = 4;
		if ( distx >= 0 && bDropRight && ( drop == 0 || Math.Abs( distx ) > w * 0.1 ) ) drop = 6;

		UpdateDropTarget( drop, closest );

		if ( Drops.Contains( closest ) ) return;

		if ( !bDoDrop && !GetUseLiveDrag() ) return;

		// -- This keeps the drop order the same,
		// -- whether we add it before an object or after
		if ( drop == 6 || drop == 2 )
		{
			Drops = Enumerable.Reverse( Drops ).ToList();
		}

		foreach ( var v0 in Drops )
		{
			var v = v0;
			// -- Don't drop one of our parents onto us
			// -- because we'll be sucked into a vortex
			if ( v.IsOurChild( this ) ) continue;

			// -- (the Copy of a panel is not ported: v.Copy is nil)

			v = v.OnDropFn != null ? v.OnDropFn( v, this ) : v;

			if ( drop == 5 )
			{
				closest.DroppedOn( v );
			}

			if ( drop == 8 || drop == 4 )
			{
				v.SetParent( this );
				v.MoveToBefore( closest );
			}

			if ( drop == 2 || drop == 6 )
			{
				v.SetParent( this );
				v.MoveToAfter( closest );
			}
		}

		OnModified();
	}

	public virtual void OnModified()
	{
		// -- For override
		OnModifiedFn?.Invoke();
	}

	public virtual void UpdateDropTarget( int drop, Panel pnl )
	{
		if ( UpdateDropTargetFn != null ) { UpdateDropTargetFn( this, drop, pnl ); return; }
		UpdateDropTargetBase( drop, pnl );
	}

	/// <summary>DDragBase.UpdateDropTarget( Canvas, drop, pnl ): the function of the control a replacement calls.</summary>
	public void UpdateDropTargetBase( int drop, Panel pnl )
	{
		if ( drop == 5 )
		{
			SetDropTarget( pnl.X, pnl.Y, pnl.GetWide(), pnl.GetTall() ); return;
		}

		if ( drop == 8 )
		{
			SetDropTarget( pnl.X, pnl.Y - 2, pnl.GetWide(), 4 ); return;
		}

		if ( drop == 2 )
		{
			SetDropTarget( pnl.X, pnl.Y + pnl.GetTall() - 2, pnl.GetWide(), 4 ); return;
		}

		if ( drop == 4 )
		{
			SetDropTarget( pnl.X - 2, pnl.Y - 2, 4, pnl.GetTall() ); return;
		}

		if ( drop == 6 )
		{
			SetDropTarget( pnl.X + pnl.GetWide() - 2, pnl.Y, 4, pnl.GetTall() ); return;
		}

		// -- Unhandled!
		// --self:ClearDropTarget()
	}
}

public partial class Panel
{
	/// <summary>panel.OnDrop = function(panel, target) ... end (dragdrop.lua): the panel that is dropped; GAP, set only by scripts (DHorizontalScroller).</summary>
	public Func<Panel, Panel, Panel>? OnDropFn;
	/// <summary>PANEL:DroppedOn(panel) (a drop on the panel itself, center): GAP, nothing happens in the engine.</summary>
	public virtual void DroppedOn( Panel pnl ) { }
	/// <summary>Panel:Droppable(name) (dragdrop.lua): GAP, no drag and drop.</summary>
	public void Droppable( string name ) { }
	/// <summary>Panel:MoveToBefore(panel) / MoveToAfter(panel): GAP, engine functions; the order of the children changes.</summary>
	public void MoveToBefore( Panel other ) { if ( !Children.Remove( this ) ) return; var i = Children.IndexOf( other ); Children.Insert( i < 0 ? Children.Count : i, this ); }
	public void MoveToAfter( Panel other ) { if ( !Children.Remove( this ) ) return; var i = Children.IndexOf( other ); Children.Insert( i < 0 ? Children.Count : i + 1, this ); }
}

using System;
using System.Collections.Generic;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dproperties.lua, prop_generic.lua, prop_boolean.lua, dexpandbutton.lua (GMod)
// ======================================================================================================================================

public static partial class util
{
	/// <summary>string.format( "%.Nf", d ): C printf, the sign added here (CPrintf.F takes the magnitude); inf and nan as the Lua prints them.</summary>
	static string Fixed( double d, int prec )
	{
		if ( double.IsNaN( d ) || double.IsInfinity( d ) ) return Gmod.StringFormatG( d );
		return ( double.IsNegative( d ) ? "-" : "" ) + CPrintf.F( Math.Abs( d ), prec );
	}

	/// <summary>util.NiceFloat(f): string.format( "%f", f ) without the trailing 0's and .'s.</summary>
	public static string NiceFloat( double f )
	{
		var str = Fixed( f, 6 );

		str = gmstring.TrimRight( str, "0" );
		str = gmstring.TrimRight( str, "." );

		return str;
	}

	/// <summary>util.TypeToString(v): a number is NiceFloat, a vector or angle "%.2f %.2f %.2f", anything else tostring.</summary>
	public static string TypeToString( object? v )
	{
		if ( v is Vec3 vec ) return Fixed( vec.X, 2 ) + " " + Fixed( vec.Y, 2 ) + " " + Fixed( vec.Z, 2 );
		if ( v is double or int ) return NiceFloat( Convert.ToDouble( v ) );
		return Wire.Gates.G.Tostr( v );
	}
}

public static partial class vgui
{
	/// <summary>vgui.GetControlTable(name) ~= nil: a control (registered or ported) of that name exists.</summary>
	public static bool GetControlTable( string name ) => controls.ContainsKey( name ) || Builtin( name ).GetType() != typeof( Panel );
}

/// <summary>DExpandButton: derma.DefineControl("DExpandButton", "", PANEL, "DButton").</summary>
public class DExpandButton : DButton
{
	// AccessorFunc( PANEL, "m_bExpanded", "Expanded", FORCE_BOOL ) -- Panel.Expanded (GetExpanded / SetExpanded)
	// Derma_Hook( PANEL, "Paint", "Paint", "ExpandButton" )
	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "ExpandButton", this, w, h );
		return false;
	}

	public override void Init()
	{
		base.Init(); // the DButton base

		SetSize( 15, 15 );
		SetText( "" );
	}

	// -- No example for this control: function PANEL:GenerateExample( class, tabs, w, h ) end
}

/// <summary>prop_generic.lua: DProperty_Generic, derma.DefineControl("DProperty_Generic", "", PANEL, "Panel").</summary>
public class DProperty_Generic : Panel
{
	// AccessorFunc( PANEL, "m_pRow", "Row" )
	public DPropertiesRow? m_pRow;
	public DPropertiesRow? GetRow() => m_pRow;
	public void SetRow( DPropertiesRow? row ) => m_pRow = row;

	// The functions Setup puts on the instance (self.IsEditing = function ... end); nil until a Setup defined them.
	public Func<bool>? IsEditingFn;
	public Func<bool>? IsEnabledFn;
	public Action<bool>? SetEnabledFn;
	public Action<object?>? SetValueFn;

	public bool IsEditing() => IsEditingFn!();
	public new bool IsEnabled() => IsEnabledFn != null ? IsEnabledFn() : base.IsEnabled();
	public override void SetEnabled( bool b ) { if ( SetEnabledFn != null ) SetEnabledFn( b ); else base.SetEnabled( b ); }
	public void SetValue( object? val ) => SetValueFn!( val );

	public override void Init()
	{
	}

	public override void OnThink()
	{
		// --
		// -- Periodically update the value
		// --
		if ( !IsEditing() && m_pRow!.DataUpdate != null )
		{
			m_pRow.DataUpdate( m_pRow );
		}
	}

	// --
	// -- Called by this control, or a derived control, to alert the row of the change
	// --
	public void ValueChanged( object? newval, bool bForce = false )
	{
		if ( ( IsEditing() || bForce ) && m_pRow!.DataChanged != null )
		{
			m_pRow.DataChanged( m_pRow, newval );
		}
	}

	public virtual void Setup( Dictionary<string, object?>? vars )
	{
		Clear();

		var text = (DTextEntry)Add( "DTextEntry" );
		if ( vars == null || !LuaTruthy( vars.GetValueOrDefault( "waitforenter" ) ) ) text.SetUpdateOnType( true );
		text.SetPaintBackground( false );
		text.Dock( FILL );

		// -- Return true if we're editing
		IsEditingFn = () => text.IsEditing();

		// -- Enabled/disabled support
		IsEnabledFn = () => text.IsEnabled();
		SetEnabledFn = ( b ) => text.SetEnabled( b );

		// -- Set the value
		SetValueFn = ( val ) => text.SetText( util.TypeToString( val ) );

		// -- Alert row that value changed
		text.OnValueChangeFn = ( slf, newval ) => ValueChanged( newval );
	}

	/// <summary>Lua truthiness: nil and false are false, everything else (0 and "" too) is true.</summary>
	internal static bool LuaTruthy( object? v ) => v != null && !( v is bool b && !b );
}

/// <summary>prop_boolean.lua: DProperty_Boolean, derma.DefineControl("DProperty_Boolean", "", PANEL, "DProperty_Generic").</summary>
public class DProperty_Boolean : DProperty_Generic
{
	public override void Setup( Dictionary<string, object?>? vars )
	{
		Clear();

		var ctrl = (DCheckBox)Add( "DCheckBox" );
		ctrl.SetPos( 0, 2 );

		// -- Return true if we're editing
		IsEditingFn = () => ctrl.IsEditing();

		// -- Enabled/disabled support
		IsEnabledFn = () => ctrl.IsEnabled();
		SetEnabledFn = ( b ) => ctrl.SetEnabled( b );

		// -- Set the value
		SetValueFn = ( val ) => ctrl.SetChecked( tobool( val ) );

		// -- Alert row that value changed
		ctrl.OnChange = ( slf, newval ) =>
		{
			object newv = newval ? 1.0 : 0.0;

			ValueChanged( newv );
		};
	}
}

/// <summary>The row of dproperties.lua (tblRow, vgui.RegisterTable'd, base "Panel"), contained in a category.</summary>
public class DPropertiesRow : Panel
{
	public DLabel Label = null!;
	public Panel Container = null!;
	public DProperty_Generic? Inner;
	public object? CacheValue;
	/// <summary>row.DataChanged = function( self, val ) / row.DataUpdate = function( self ): the replacements a script puts on the instance.</summary>
	public Action<DPropertiesRow, object?>? DataChanged;
	public Action<DPropertiesRow>? DataUpdate;
	/// <summary>row.KeyType: a field a script puts on the row.</summary>
	public object? KeyType;
	bool enabledReplaced;

	public override void Init()
	{
		Dock( TOP );

		Label = (DLabel)Add( "DLabel" );
		Label.Dock( LEFT );
		Label.DockMargin( 4, 2, 2, 2 );

		Container = Add( "Panel" );
		Container.Dock( FILL );
	}

	public override void PerformLayout()
	{
		SetTall( 20 );
		Label.SetWide( GetWide() * 0.45 );
	}

	public void Setup( string rowType, Dictionary<string, object?>? vars = null )
	{
		Container.Clear();

		var Name = "DProperty_" + rowType;

		// -- Nice shortcuts for Entity:NetworkVar()
		if ( !vgui.GetControlTable( Name ) )
		{
			if ( rowType == "Bool" ) rowType = "Boolean";
			if ( rowType == "Vector" ) rowType = "Generic";
			if ( rowType == "Angle" ) rowType = "Generic";
			if ( rowType == "String" ) rowType = "Generic";

			Name = "DProperty_" + rowType;
		}

		if ( vgui.GetControlTable( Name ) )
		{
			Inner = (DProperty_Generic)Container.Add( Name );
		}
		else
		{
			print( "DProperties: Failed to create panel (" + Name + ")" );
		}
		if ( !IsValid( Inner ) ) Inner = (DProperty_Generic)Container.Add( "DProperty_Generic" );

		Inner!.SetRow( this );
		Inner.Dock( FILL );
		Inner.Setup( vars );

		// -- First copy the value if it was somehow set before Setup() was
		Inner.SetEnabled( IsEnabled() );

		// -- Then override our methods so they affect Inner element instead
		enabledReplaced = true;

		// -- If the field is read only, disable it
		if ( vars != null && DProperty_Generic.LuaTruthy( vars.GetValueOrDefault( "readonly" ) ) )
		{
			SetEnabled( false );
		}
	}

	// self.IsEnabled = function( slf ) return slf.Inner:IsEnabled() end
	public new bool IsEnabled() => enabledReplaced ? Inner!.IsEnabled() : base.IsEnabled();
	// self.SetEnabled = function( slf, b ) slf.Inner:SetEnabled( b ) end
	public override void SetEnabled( bool b ) { if ( enabledReplaced ) Inner!.SetEnabled( b ); else base.SetEnabled( b ); }

	public void SetValue( object? val )
	{
		// --
		// -- Don't update the value if our cache'd value is the same.
		// --
		if ( DProperty_Generic.LuaTruthy( CacheValue ) && LuaEquals( CacheValue, val ) ) return;
		CacheValue = val;

		if ( IsValid( Inner ) )
		{
			Inner!.SetValue( val );
		}
	}

	static bool LuaEquals( object? a, object? b )
	{
		if ( a is double or int && b is double or int ) return Convert.ToDouble( a ) == Convert.ToDouble( b );
		return Equals( a, b );
	}

	public override bool PaintPanel( double w, double h )
	{
		if ( !IsValid( Inner ) ) return false;

		var Skin = GetSkin();
		var editing = Inner!.IsEditing();
		var disabled = !Inner.IsEnabled() || !IsEnabled();

		if ( disabled )
		{
			var skinColor = Skin.Colours.Properties.Column_Disabled;

			surface.SetDrawColor( skinColor.R, skinColor.G, skinColor.B, skinColor.A );
			surface.DrawRect( w * 0.45, 0, w, h );
		}
		else if ( editing )
		{
			var skinColor = Skin.Colours.Properties.Column_Disabled;

			surface.SetDrawColor( skinColor.R, skinColor.G, skinColor.B, skinColor.A );
			surface.DrawRect( 0, 0, w * 0.45, h );
		}

		surface.SetDrawColor( Skin.Colours.Properties.Border );
		surface.DrawRect( w - 1, 0, 1, h );
		surface.DrawRect( w * 0.45, 0, 1, h );
		surface.DrawRect( 0, h - 1, w, 1 );

		if ( disabled )
		{
			Label.SetTextColor( Skin.Colours.Properties.Label_Disabled );
		}
		else if ( editing )
		{
			Label.SetTextColor( Skin.Colours.Properties.Label_Selected );
		}
		else
		{
			Label.SetTextColor( Skin.Colours.Properties.Label_Normal );
		}
		return false;
	}
}

/// <summary>The category of dproperties.lua (tblCategory, vgui.RegisterTable'd, base "Panel"), contained in a DProperties.</summary>
public class DPropertiesCategory : Panel
{
	public Dictionary<string, DPropertiesRow> Rows = new();
	public Panel Header = null!;
	public DLabel Label = null!;
	public DExpandButton Expand = null!;
	public Panel Container = null!;

	public override void Init()
	{
		Dock( TOP );
		Rows = new();

		Header = Add( "Panel" );

		Label = (DLabel)Header.Add( "DLabel" );
		Label.Dock( FILL );
		Label.SetContentAlignment( 4 );

		Expand = (DExpandButton)Header.Add( "DExpandButton" );
		Expand.Dock( LEFT );
		Expand.SetSize( 16, 16 );
		Expand.DockMargin( 0, 4, 0, 4 );
		Expand.SetExpanded( true );
		Expand.DoClick = ( _ ) =>
		{
			Container.SetVisible( !Container.IsVisible() );
			Expand.SetExpanded( Container.IsVisible() );
			InvalidateLayout();
		};

		Header.Dock( TOP );

		Container = Add( "Panel" );
		Container.Dock( TOP );
		Container.DockMargin( 16, 0, 0, 0 );
		Container.PaintFunc = ( pnl, w, h ) =>
		{
			surface.SetDrawColor( 255, 255, 255 );
			surface.DrawRect( 0, 0, w, h );
		};
	}

	public override void PerformLayout()
	{
		Container.SizeToChildren( false, true );
		SizeToChildren( false, true );

		var Skin = GetSkin();
		Label.SetTextColor( Skin.Colours.Properties.Title );
		Label.DockMargin( 4, 0, 0, 0 );
	}

	public DPropertiesRow? GetRow( string name, bool bCreate = false )
	{
		if ( Rows.TryGetValue( name, out var r ) && IsValid( r ) ) return r;
		if ( !bCreate ) return null;

		var row = (DPropertiesRow)Container.Add( "DProperties_Row" );

		row.Label.SetText( name );

		Rows[name] = row;

		return row;
	}

	public override bool PaintPanel( double w, double h )
	{
		var skinColor = GetSkin().Colours.Properties.Border;
		surface.SetDrawColor( skinColor.R, skinColor.G, skinColor.B, skinColor.A );
		surface.DrawRect( 0, 0, w, h );
		return false;
	}
}

/// <summary>DProperties: derma.DefineControl("DProperties", "", PANEL, "Panel").</summary>
public class DProperties : Panel
{
	public Dictionary<string, DPropertiesCategory> Categories = new();
	public DScrollPanel? Canvas;

	public override void Init()
	{
		Categories = new();
	}

	// --
	// -- Size to children vertically
	// --
	public override void PerformLayout()
	{
		SizeToChildren( false, true );
	}

	public override void Clear()
	{
		GetCanvas().Clear();
	}

	public DScrollPanel GetCanvas()
	{
		if ( !IsValid( Canvas ) )
		{
			Canvas = (DScrollPanel)Add( "DScrollPanel" );
			Canvas.Dock( FILL );
		}

		return Canvas!;
	}

	// --
	// -- Get or create a category
	// --
	public DPropertiesCategory? GetCategory( string name, bool bCreate = false )
	{
		if ( Categories.TryGetValue( name, out var cat ) && IsValid( cat ) ) return cat;

		if ( !bCreate ) return null;

		cat = (DPropertiesCategory)GetCanvas().Add( "DProperties_Category" );
		cat.Label.SetText( name );
		Categories[name] = cat;
		return cat;
	}

	// --
	// -- Creates a row under the specified category.
	// -- You should then call :Setup on the row.
	// --
	public DPropertiesRow CreateRow( string category, string name )
	{
		var cat = GetCategory( category, true )!;
		return cat.GetRow( name, true )!;
	}
}

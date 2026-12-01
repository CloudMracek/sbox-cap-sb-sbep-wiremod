using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dcheckbox.lua (GMod)
// ======================================================================================================================================

/// <summary>DCheckBox: derma.DefineControl("DCheckBox", "Simple Checkbox", PANEL, "DButton").</summary>
public class DCheckBox : DButton
{
	// AccessorFunc( PANEL, "m_bChecked", "Checked", FORCE_BOOL ) -- Panel.Checked (SetChecked / GetChecked)

	/// <summary>self.m_bValue.</summary>
	public bool m_bValue;
	/// <summary>self.OnChange = function(self, val): the replacement a script puts on the instance (PANEL:OnChange is for override).</summary>
	public System.Action<Panel, bool>? OnChange;

	// Derma_Hook( PANEL, "Paint", "Paint", "CheckBox" )
	public override bool PaintPanel( double w, double h )
	{
		derma.SkinHook( "Paint", "CheckBox", this, w, h );
		return false;
	}
	// Derma_Hook( PANEL, "ApplySchemeSettings", "Scheme", "CheckBox" )
	public override void ApplySchemeSettings() => derma.SkinHook( "Scheme", "CheckBox", this, 0, 0 );
	// Derma_Hook( PANEL, "PerformLayout", "Layout", "CheckBox" )
	public override void PerformLayout() => derma.SkinHook( "Layout", "CheckBox", this, W, H );

	// Derma_Install_Convar_Functions( PANEL ) -- Panel.SetConVar / CallConVarChanged / ConVarStringThink (DermaInit.cs)

	public override void Init()
	{
		base.Init(); // the DButton base

		SetSize( 15, 15 );
		SetText( "" );
	}

	public bool IsEditing()
	{
		return Depressed;
	}

	/// <summary>PANEL:SetValue(val): any Lua value.</summary>
	public void SetValue( object? val )
	{
		if ( ( val is double d ? d : val is string s ? tonumber( s ) : null ) == 0 ) val = 0.0; // -- Tobool bugs out with "0.00"
		var b = tobool( val );

		SetChecked( b );
		m_bValue = b;

		CallOnChange( b );

		CallConVarChanged( b ? "1" : "0" );
		SetCookie( "checked", b ? "1" : "0" );
	}
	public override void SetValue( bool b ) => SetValue( (object)b );

	public override void PanelDoClick()
	{
		Toggle();
	}

	public new void Toggle()
	{
		SetValue( !GetChecked() );
	}

	/// <summary>self:OnChange(bVal): the instance's when set; PANEL:OnChange is for override.</summary>
	public void CallOnChange( bool bVal )
	{
		if ( OnChange != null ) { OnChange( this, bVal ); return; }
		OnChangeVirtual( bVal );
	}
	public virtual void OnChangeVirtual( bool bVal )
	{
		// -- For override
	}

	public override void OnThink()
	{
		ConVarStringThink( v => SetValue( v ) );
	}

	protected override bool HasLoadCookies => true;
	public override void LoadCookies()
	{
		SetValue( GetCookie( "checked", (object?)null ) );
	}

	// -- No example for this control
	// function PANEL:GenerateExample( class, tabs, w, h ) end
}

// --[[---------------------------------------------------------
// 	DCheckBoxLabel
// -----------------------------------------------------------]]

/// <summary>DCheckBoxLabel: derma.DefineControl("DCheckBoxLabel", "Simple Checkbox", PANEL, "DPanel").</summary>
public class DCheckBoxLabel : DPanel
{
	// AccessorFunc( PANEL, "m_iIndent", "Indent" )
	public double? m_iIndent;
	public void SetIndent( double i ) => m_iIndent = i;
	public double? GetIndent() => m_iIndent;

	/// <summary>self.OnChange = function(self, val): the replacement a script puts on the instance.</summary>
	public System.Action<Panel, bool>? OnChange;

	DCheckBox Box => (DCheckBox)Button!;
	DLabel Lbl => (DLabel)Label!;

	public override void Init()
	{
		base.Init(); // the DPanel base

		SetTall( 16 );

		Button = vgui.Create( "DCheckBox", this );
		Box.OnChange = ( _, val ) => CallOnChange( val );

		Label = vgui.Create( "DLabel", this );
		Label.SetMouseInputEnabled( true );
		Label.DoClick = _ => Toggle();
	}

	public void SetDark( bool b )
	{
		Lbl.SetDark( b );
	}

	public void SetBright( bool b )
	{
		Lbl.SetBright( b );
	}

	public override void SetConVar( string cvar )
	{
		Button!.SetConVar( cvar );
	}

	public override void SetValue( bool val ) => SetValue( (object)val );
	public void SetValue( object? val )
	{
		Box.SetValue( val );
	}

	public override void SetChecked( bool val )
	{
		Button!.SetChecked( val );
	}

	public override bool GetChecked()
	{
		return Button!.GetChecked();
	}

	public new void Toggle()
	{
		Box.Toggle();
	}

	public override void PerformLayout()
	{
		var x = m_iIndent ?? 0;

		Button!.SetSize( 15, 15 );
		Button.SetPos( x, math.floor( ( GetTall() - Button.GetTall() ) / 2 ) );

		Label!.SizeToContents();
		Label.SetPos( x + Button.GetWide() + 9, math.floor( ( GetTall() - Label.GetTall() ) / 2 ) );
	}

	public override void SetTextColor( WireColor color )
	{
		Label!.SetTextColor( color );
	}

	public override void SizeToContents()
	{
		InvalidateLayout( true ); // -- Update the size of the DLabel and the X offset
		SetWide( Label!.X + Label.GetWide() );
		SetTall( math.max( Button!.GetTall(), Label.GetTall() ) );
		InvalidateLayout(); // -- Update the positions of all children
	}

	public override void SetText( string text )
	{
		Label!.SetText( text );
		SizeToContents();
	}

	public override void SetFont( string font )
	{
		Label!.SetFont( font );
		SizeToContents();
	}

	public override string GetText()
	{
		return Label!.GetText();
	}

	// -- Just pass this to the checkbox itself.
	public override void SetCookieName( string str )
	{
		Button!.SetCookieName( str );
	}

	public override bool PaintPanel( double w, double h )
	{
		return false;
	}

	/// <summary>self:OnChange(bVal): the instance's when set; PANEL:OnChange is for override.</summary>
	public void CallOnChange( bool bVal )
	{
		if ( OnChange != null ) { OnChange( this, bVal ); return; }
		OnChangeVirtual( bVal );
	}
	public virtual void OnChangeVirtual( bool bVal )
	{
		// -- For override
	}

	// function PANEL:GenerateExample( ClassName, PropertySheet, Width, Height ): the Derma example browser, not ported.
}

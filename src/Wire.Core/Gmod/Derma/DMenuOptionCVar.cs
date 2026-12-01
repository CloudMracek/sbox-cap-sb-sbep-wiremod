using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/vgui/dmenuoptioncvar.lua (GMod)
// ======================================================================================================================================

/// <summary>DMenuOptionCVar: derma.DefineControl("DMenuOptionCVar", "", PANEL, "DMenuOption").</summary>
public class DMenuOptionCVar : DMenuOption
{
	// DEFINE_BASECLASS( "DMenuOption" )

	// AccessorFunc( PANEL, "m_strConVar", "ConVar" )
	// AccessorFunc( PANEL, "m_strValueOn", "ValueOn" )
	// AccessorFunc( PANEL, "m_strValueOff", "ValueOff" )
	public string? m_strConVar;
	public string m_strValueOn = "", m_strValueOff = "";
	public void SetConVar( string? s ) => m_strConVar = s;
	public string? GetConVar() => m_strConVar;
	public void SetValueOn( string s ) => m_strValueOn = s;
	public string GetValueOn() => m_strValueOn;
	public void SetValueOff( string s ) => m_strValueOff = s;
	public string GetValueOff() => m_strValueOff;
	/// <summary>self._NextThink.</summary>
	public double _NextThink;

	public override void Init()
	{
		base.Init(); // the DMenuOption base

		SetChecked( false );
		SetIsCheckable( true );

		SetValueOn( "1" );
		SetValueOff( "0" );
		_NextThink = 0;
	}

	public override void OnThink()
	{
		if ( m_strConVar == null ) return;
		if ( _NextThink > RealTime() ) return;

		var strValue = GetConVarString( m_strConVar );

		SetChecked( strValue == m_strValueOn );
	}

	public override void OnChecked( bool b )
	{
		if ( m_strConVar == null ) return;

		// -- Give time for the cvar to update
		_NextThink = RealTime() + 0.1;

		if ( b )
		{
			RunConsoleCommand( m_strConVar, m_strValueOn );
		}
		else
		{
			RunConsoleCommand( m_strConVar, m_strValueOff );
		}
	}
}

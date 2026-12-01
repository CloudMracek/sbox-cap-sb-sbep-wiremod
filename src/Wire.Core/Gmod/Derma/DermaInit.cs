using System;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/derma/init.lua (GMod): Derma_Install_Convar_Functions( PANEL )
// The rest of the file: derma.DefineControl / SkinHook (ShimClientRd.cs), Derma_Hook (the PaintPanel / ApplySchemeSettings / PerformLayout overrides
// of each control).
// ======================================================================================================================================

public partial class Panel
{
	/// <summary>self.m_strConVarValue: the convar value ConVarStringThink last saw.</summary>
	public string? m_strConVarValue;

	// function PANEL:SetConVar( strConVar ) self.m_strConVar = strConVar end -- Panel.SetConVar (ConVarName)

	/// <summary>self:ConVarChanged(strNewValue): the instance's replacement (<see cref="ConVarChanged"/>) when a script set one.</summary>
	public void CallConVarChanged( string strNewValue )
	{
		if ( ConVarChanged != null ) { ConVarChanged( this ); return; }

		if ( ConVarName == null || ConVarName.Length < 2 ) return;
		Gmod.RunConsoleCommand( ConVarName, strNewValue );
	}

	// -- Todo: Think only every 0.1 seconds?
	public void ConVarStringThink( Action<string> setValue )
	{
		if ( ConVarName == null || ConVarName.Length < 2 ) return;

		var strValue = Gmod.GetConVarString( ConVarName );
		if ( m_strConVarValue == strValue ) return;

		m_strConVarValue = strValue;
		setValue( m_strConVarValue );
	}
}

using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/derma/init.lua (GMod): the default fonts (DermaInitLua.CreateFonts) and Derma_Install_Convar_Functions( PANEL )
// The include()s of the file are the C# files of derma.lua, derma_menus.lua, derma_animation.lua, derma_utils.lua and derma_gwen.lua. The rest of the file: derma.DefineControl / SkinHook (ShimClientRd.cs), Derma_Hook (the PaintPanel / ApplySchemeSettings / PerformLayout overrides
// of each control).
// ======================================================================================================================================

/// <summary>The top of derma/init.lua: "The default font used by everything Derma". surface's static constructor runs it, before any addon's font.</summary>
public static class DermaInitLua
{
	public static void CreateFonts()
	{
		if ( system.IsLinux() )
		{
			surface.CreateFont( "DermaDefault", new Dictionary<string, object?> {
				["font"] = "DejaVu Sans",
				["size"] = 14.0,
				["weight"] = 500.0,
				["extended"] = true
			} );

			surface.CreateFont( "DermaDefaultBold", new Dictionary<string, object?> {
				["font"] = "DejaVu Sans",
				["size"] = 14.0,
				["weight"] = 800.0,
				["extended"] = true
			} );
		}
		else
		{
			surface.CreateFont( "DermaDefault", new Dictionary<string, object?> {
				["font"] = "Tahoma",
				["size"] = 13.0,
				["weight"] = 500.0,
				["extended"] = true
			} );

			surface.CreateFont( "DermaDefaultBold", new Dictionary<string, object?> {
				["font"] = "Tahoma",
				["size"] = 13.0,
				["weight"] = 800.0,
				["extended"] = true
			} );
		}

		surface.CreateFont( "DermaLarge", new Dictionary<string, object?> {
			["font"] = "Roboto",
			["size"] = 32.0,
			["weight"] = 500.0,
			["extended"] = true
		} );
	}
}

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

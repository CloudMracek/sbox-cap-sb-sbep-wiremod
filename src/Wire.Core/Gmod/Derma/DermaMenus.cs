using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/derma/derma_menus.lua (GMod)
// ======================================================================================================================================

public static partial class Gmod
{
	// local tblOpenMenus = {}
	[ThreadStatic] static List<DMenu>? tblOpenMenus;
	static List<DMenu> TblOpenMenus => tblOpenMenus ??= new();

	public static void RegisterDermaMenuForClose( DMenu dmenu )
	{
		TblOpenMenus.Add( dmenu ); // table.insert( tblOpenMenus, dmenu )
	}

	public static DMenu DermaMenu( bool parentmenu = false, Panel? parent = null )
	{
		if ( !parentmenu ) CloseDermaMenus();

		return (DMenu)vgui.Create( "DMenu", parent );
	}

	public static void CloseDermaMenus()
	{
		foreach ( var dmenu in TblOpenMenus.ToArray() ) // pairs( tblOpenMenus )
		{
			if ( IsValid( dmenu ) )
			{
				dmenu.SetVisible( false );
				if ( dmenu.GetDeleteSelf() )
				{
					dmenu.Remove();
				}
			}
		}

		tblOpenMenus = new();
		hook.Run( "CloseDermaMenus" );
	}

	// --
	// -- Here we detect when the mouse is pressed on another panel
	// -- This allows us to close the menus.
	// --
	static void DermaDetectMenuFocus( Panel? panel, int mousecode )
	{
		if ( IsValid( panel ) )
		{
			if ( panel!.m_bIsMenuComponent ) return;

			// -- Is the parent a menu?
			DermaDetectMenuFocus( panel.GetParent(), mousecode ); return;
		}

		CloseDermaMenus();
	}

	/// <summary>The file level of derma_menus.lua: hook.Add( "VGUIMousePressed", "DermaDetectMenuFocus", DermaDetectMenuFocus ).</summary>
	public static void RegisterDermaMenus()
	{
		hook.Add( "VGUIMousePressed", "DermaDetectMenuFocus", a => { DermaDetectMenuFocus( a[0] as Panel, a[1] is int m ? m : 0 ); return null; } );
	}
}

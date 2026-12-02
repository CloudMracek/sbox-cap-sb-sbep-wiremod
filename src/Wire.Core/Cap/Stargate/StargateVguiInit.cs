using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/stargate/vgui/init.lua
// ======================================================================================================================================
// NOT YET TRANSLATED from this file: SHelpButton, SHTMLHelp, SKeyboardKey (DProperty_CapNumber is in Cap/Vgui/DPropertyCapNumber.cs; the panels below the custom groups sync).

/*
	Stargate for GarrysMod10
	Copyright (C) 2007  aVoN

	This program is free software: you can redistribute it and/or modify
	it under the terms of the GNU General Public License as published by
	the Free Software Foundation, either version 3 of the License, or
	(at your option) any later version.

	This program is distributed in the hope that it will be useful,
	but WITHOUT ANY WARRANTY; without even the implied warranty of
	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
	GNU General Public License for more details.

	You should have received a copy of the GNU General Public License
	along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

/// <summary>The client globals and handlers of lua/stargate/vgui/init.lua.</summary>
public static class StargateVguiInit
{
	// -- Stargate Custom Groups sync with client @AlexALX
	/// <summary>SG_CUSTOM_GROUPS / SG_CUSTOM_TYPES: group -> {name} or {name, true} (the second value is "shared" of a type).</summary>
	public static Dictionary<string, object?[]>? SG_CUSTOM_GROUPS = new();
	public static Dictionary<string, object?[]>? SG_CUSTOM_TYPES = new();

	public static void Load()
	{
		net.Receive( "_SGCUSTOM_GROUPS", len =>
		{
			SG_CUSTOM_GROUPS = AsGroups( net.ReadTable() );
			SG_CUSTOM_TYPES = AsGroups( net.ReadTable() );
		} );
	}

	/// <summary>The table net.ReadTable gives, as group -> {values} (a table whose values are Lua arrays, 1 based).</summary>
	static Dictionary<string, object?[]>? AsGroups( object? t ) => t switch
	{
		null => null,
		Dictionary<string, object?[]> d => d,
		System.Collections.IDictionary d => d.Keys.Cast<object>().ToDictionary( k => k.ToString()!, k => d[k] switch
		{
			object?[] a => a,
			System.Collections.IDictionary v => v.Keys.Cast<object>().OrderBy( x => System.Convert.ToDouble( x ) ).Select( x => v[x] ).ToArray(),
			System.Collections.IEnumerable e and not string => e.Cast<object?>().ToArray(),
			var o => new[] { o },
		} ),
		_ => null,
	};
}

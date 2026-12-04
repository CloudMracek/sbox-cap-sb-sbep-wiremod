using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// The calls the translated lua/entities files of the CAP classes (Cap/Ents) make on top of the shim.

public static partial class Gmod
{
	/// <summary>tostring(v): numbers as "%.14g", true/false, "nil", an entity as "Entity [index][class]".</summary>
	public static string tostring( object? v ) => v switch
	{
		int i => Lua.Num( i ),
		long l => Lua.Num( l ),
		float f => Lua.Num( f ),
		_ => Lua.ToStr( v ),
	};
}

public partial class Entity
{
	/// <summary>Player:ExitVehicle(). GAP: the engine layer's seat; the player's vehicle is cleared.</summary>
	public void ExitVehicle() { Vehicle_ = null; }
	/// <summary>Player:GiveAmmo(amount, type, hidePopUp). GAP: S&amp;box has no ammo types, the engine entity of the player answers when there is one.</summary>
	public int GiveAmmo( int amount, string ammoType, bool hidePopUp = false ) => AsPlayer?.GiveAmmo( amount, ammoType, hidePopUp ) ?? 0;
}

public partial class Panel
{
	/// <summary>DNumberWang:SetFloatValue(v): the value as it is, without the rounding to the decimals.</summary>
	public void SetFloatValue( double v ) { Value = v; }
	/// <summary>DNumberWang:SetMinMax(min, max).</summary>
	public void SetMinMax( double min, double max ) { Min = min; Max = max; }
}

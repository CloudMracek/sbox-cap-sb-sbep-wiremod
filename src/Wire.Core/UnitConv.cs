using System.Collections.Generic;

namespace Wire;

/// <summary>
/// WireLib.UnitConv / WireLib.ConvertUnit (lua/wire/server/wirelib.lua). Each table maps a unit to how
/// many of it make one natural unit (inches, inches per second, kilograms). No unit name appears in
/// two tables, so lookup order does not matter.
/// </summary>
public static class UnitConv
{
	public static readonly IReadOnlyDictionary<string, double> Speed = new Dictionary<string, double>
	{
		["u/s"] = 1 / 0.75,
		["u/m"] = 60 * (1 / 0.75),
		["u/h"] = 3600 * (1 / 0.75),
		["mm/s"] = 25.4,
		["cm/s"] = 2.54,
		["dm/s"] = 0.254,
		["m/s"] = 0.0254,
		["km/s"] = 0.0000254,
		["in/s"] = 1,
		["ft/s"] = 1.0 / 12,
		["yd/s"] = 1.0 / 36,
		["mi/s"] = 1.0 / 63360,
		["nmi/s"] = 127.0 / 9260000,
		["mm/m"] = 60 * 25.4,
		["cm/m"] = 60 * 2.54,
		["dm/m"] = 60 * 0.254,
		["m/m"] = 60 * 0.0254,
		["km/m"] = 60 * 0.0000254,
		["in/m"] = 60,
		["ft/m"] = 60.0 / 12,
		["yd/m"] = 60.0 / 36,
		["mi/m"] = 60.0 / 63360,
		["nmi/m"] = 60.0 * 127 / 9260000,
		["mm/h"] = 3600 * 25.4,
		["cm/h"] = 3600 * 2.54,
		["dm/h"] = 3600 * 0.254,
		["m/h"] = 3600 * 0.0254,
		["km/h"] = 3600 * 0.0000254,
		["in/h"] = 3600,
		["ft/h"] = 3600.0 / 12,
		["yd/h"] = 3600.0 / 36,
		["mi/h"] = 3600.0 / 63360,
		["nmi/h"] = 3600.0 * 127 / 9260000,
		["mph"] = 3600.0 / 63360,
		["knots"] = 3600.0 * 127 / 9260000,
		["mach"] = 0.0254 / 295,
	};

	public static readonly IReadOnlyDictionary<string, double> Length = new Dictionary<string, double>
	{
		["u"] = 1 / 0.75,
		["mm"] = 25.4,
		["cm"] = 2.54,
		["dm"] = 0.254,
		["m"] = 0.0254,
		["km"] = 0.0000254,
		["in"] = 1,
		["ft"] = 1.0 / 12,
		["yd"] = 1.0 / 36,
		["mi"] = 1.0 / 63360,
		["nmi"] = 127.0 / 9260000,
	};

	public static readonly IReadOnlyDictionary<string, double> Weight = new Dictionary<string, double>
	{
		["g"] = 1000,
		["kg"] = 1,
		["t"] = 0.001,
		["oz"] = 1 / 0.028349523125,
		["lb"] = 1 / 0.45359237,
	};

	public static readonly IReadOnlyList<IReadOnlyDictionary<string, double>> Tables = new[] { Speed, Length, Weight };

	/// <summary>The factor for a unit from whichever table has it, or null.</summary>
	public static double? Factor( string unit )
	{
		foreach ( var t in Tables )
			if ( t.TryGetValue( unit, out var f ) ) return f;
		return null;
	}

	/// <summary>WireLib.ConvertUnit: tbl[to] / tbl[from] when both are in the same table, else null.</summary>
	public static double? ConvertUnit( string from, string to )
	{
		foreach ( var t in Tables )
			if ( t.TryGetValue( from, out var f ) && t.TryGetValue( to, out var x ) ) return x / f;
		return null;
	}
}

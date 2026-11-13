using System;
using System.Collections.Generic;

namespace Wire.Cap.Stargate;

public static partial class DhdLayouts
{
	/// <summary>Layout family of a DHD class (dhd_concept, dhd_city, everything else uses the dhd_base tables).</summary>
	public static DhdLayoutSet For( string className ) => className switch
	{
		"dhd_concept" => Concept,
		"dhd_city" => City,
		_ => Base,
	};

	/// <summary>ENT:GetCurrentButton: the button whose direction is within the pick angle of the local hit direction (DIAL first, 5 deg; city 5 deg for all; else 3.1 deg, nearest wins).</summary>
	public static string? Pick( DhdLayoutSet set, bool groupSystem, Vec3 localHit, bool city = false )
	{
		var tbl = groupSystem ? set.Group : set.Galaxy;
		var len = localHit.Length;
		if ( len < 1e-6 ) return null;
		var cv = new Vec3( localHit.X / len, localHit.Y / len, localHit.Z / len );
		if ( tbl.TryGetValue( "DIAL", out var dial ) && Angle( dial, cv ) < 5 ) return "DIAL";
		string? best = null; double lastd = 1337;
		foreach ( var (k, v) in tbl )
		{
			if ( k == "DIAL" ) continue;
			var da = Angle( v, cv );
			if ( da < (city ? 5 : 3.1) && da < lastd ) { lastd = da; best = k; }
		}
		return best;
	}

	/// <summary>Every button within maxAngle degrees of the hit direction (the cl_init glyph overlay: multi mode).</summary>
	public static List<(string Button, double Angle)> Near( DhdLayoutSet set, bool groupSystem, Vec3 localHit, double maxAngle )
	{
		var res = new List<(string, double)>();
		var tbl = groupSystem ? set.Group : set.Galaxy;
		var len = localHit.Length;
		if ( len < 1e-6 ) return res;
		var cv = new Vec3( localHit.X / len, localHit.Y / len, localHit.Z / len );
		foreach ( var (k, v) in tbl ) { var da = Angle( v, cv ); if ( da < maxAngle ) res.Add( (k, da) ); }
		return res;
	}

	static double Angle( Vec3 v, Vec3 unit )
	{
		var d = (v.X * unit.X + v.Y * unit.Y + v.Z * unit.Z) / v.Length;
		return Math.Acos( Math.Clamp( d, -1, 1 ) ) * 180 / Math.PI;
	}
}

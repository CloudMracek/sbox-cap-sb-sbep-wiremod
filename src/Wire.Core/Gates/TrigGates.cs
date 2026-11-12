using System;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>lua/wire/gates/trig.lua</summary>
static class TrigGates
{
	static GateAction Unary( string key, string name, Func<double, double> f, string pre, string post, string outSuffix = "" ) => new()
	{
		Key = key, Name = name,
		Inputs = new[] { "A" },
		Output = ( gate, a ) => f( N( a[0] ) ),
		Label = ( o, a ) => pre + S( a[0] ) + post + S( o ) + outSuffix,
	};

	public static void Register( GateGroup g )
	{
		g.Category( "Trig" );

		g.Add( new GateAction
		{
			Key = "quadratic", Name = "Quadratic Formula", Description = "Solves for X in the quadratic equation.",
			Inputs = new[] { "A", "B", "C" },
			Outputs = new[] { "Pos", "Neg" },
			OutputMulti = ( gate, a ) =>
			{
				double A = N( a[0] ), B = N( a[1] ), C = N( a[2] );
				double temp = Math.Sqrt( Math.Pow( B, 2 ) - 4 * A * C );
				return new object?[] { (-B + temp) / (2 * A), (-B - temp) / (2 * A) };
			},
			Label = ( o, a ) => Fmt( "AX^2 + BX + C\n(-%s +/- sqrt(%s^2 - 4*%s*%s)) / (2*%s) = %s,%s",
				a[1], a[1], a[0], a[2], a[0], O( o, "Pos" ), O( o, "Neg" ) ),
		} );

		g.Add( Unary( "sin", "Sin(Rad)", Math.Sin, "sin(", "rad) = " ) );
		g.Add( Unary( "cos", "Cos(Rad)", Math.Cos, "cos(", "rad) = " ) );
		g.Add( Unary( "tan", "Tan(Rad)", Math.Tan, "tan(", "rad) = " ) );
		g.Add( Unary( "asin", "Asin(Rad)", Math.Asin, "asin(", ") = ", "rad" ) );
		g.Add( Unary( "acos", "Acos(Rad)", Math.Acos, "acos(", ") = ", "rad" ) );
		g.Add( Unary( "atan", "Atan(Rad)", Math.Atan, "atan(", ") = ", "rad" ) );
		g.Add( Unary( "sin_d", "Sin(Deg)", x => Math.Sin( Rad( x ) ), "sin(", "deg) = " ) );
		g.Add( Unary( "cos_d", "Cos(Deg)", x => Math.Cos( Rad( x ) ), "cos(", "deg) = " ) );
		g.Add( Unary( "tan_d", "Tan(Deg)", x => Math.Tan( Rad( x ) ), "tan(", "deg) = " ) );
		g.Add( Unary( "asin_d", "Asin(Deg)", x => Deg( Math.Asin( x ) ), "asin(", ") = ", "deg" ) );
		g.Add( Unary( "acos_d", "Acos(Deg)", x => Deg( Math.Acos( x ) ), "acos(", ") = ", "deg" ) );
		g.Add( Unary( "atan_d", "Atan(Deg)", x => Deg( Math.Atan( x ) ), "atan(", ") = ", "deg" ) );
		g.Add( Unary( "rad2deg", "Radians to Degrees", Deg, "", "rad = ", "deg" ) );
		g.Add( Unary( "deg2rad", "Degrees to Radians", Rad, "", "deg = ", "rad" ) );

		g.Add( new GateAction
		{
			Key = "angdiff", Name = "Difference(rad)",
			Inputs = new[] { "A", "B" },
			Output = ( gate, a ) => Rad( AngleDifference( Deg( N( a[0] ) ), Deg( N( a[1] ) ) ) ),
			Label = ( o, a ) => S( a[0] ) + "deg - " + S( a[1] ) + "deg = " + S( o ) + "deg",
		} );

		g.Add( new GateAction
		{
			Key = "angdiff_d", Name = "Difference(deg)",
			Inputs = new[] { "A", "B" },
			Output = ( gate, a ) => AngleDifference( N( a[0] ), N( a[1] ) ),
			Label = ( o, a ) => S( a[0] ) + "deg - " + S( a[1] ) + "deg = " + S( o ) + "deg",
		} );

		g.Add( new GateAction
		{
			Key = "atan2", Name = "Atan2",
			Inputs = new[] { "A", "B" },
			Output = ( gate, a ) => Math.Atan2( N( a[0] ), N( a[1] ) ),
			Label = ( o, a ) => "atan2(" + S( a[0] ) + "," + S( a[1] ) + ") = " + S( o ),
		} );

		g.Category();
	}
}

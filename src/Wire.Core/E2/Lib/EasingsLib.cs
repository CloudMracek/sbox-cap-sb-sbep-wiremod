using System;
namespace Wire.E2.Lib;

/// <summary>
/// core/easings.lua: easeX(n) for the 30 names of from_easings, each calling math.ease[X](n).
/// GAP: math.ease is GMod's own Lua (lua/includes/extensions/math/ease.lua), which is not in sources/; the formulas below are the easings.net ones
/// the GMod wiki documents for math.ease, written from them, not from that file. Not checked against the original.
/// </summary>
public static class EasingsLib
{
	const double c1 = 1.70158, c2 = c1 * 1.525, c3 = c1 + 1, c4 = 2 * Math.PI / 3, c5 = 2 * Math.PI / 4.5;
	const double n1 = 7.5625, d1 = 2.75;

	static double OutBounce( double x )
	{
		if ( x < 1 / d1 ) return n1 * x * x;
		if ( x < 2 / d1 ) { x -= 1.5 / d1; return n1 * x * x + 0.75; }
		if ( x < 2.5 / d1 ) { x -= 2.25 / d1; return n1 * x * x + 0.9375; }
		x -= 2.625 / d1; return n1 * x * x + 0.984375;
	}

	static readonly (string Name, Func<double, double> Fn)[] Easings =
	{
		("OutElastic", x => x == 0 ? 0 : x == 1 ? 1 : Math.Pow( 2, -10 * x ) * Math.Sin( (x * 10 - 0.75) * c4 ) + 1),
		("OutCirc", x => Math.Sqrt( 1 - Math.Pow( x - 1, 2 ) )),
		("InOutQuint", x => x < 0.5 ? 16 * x * x * x * x * x : 1 - Math.Pow( -2 * x + 2, 5 ) / 2),
		("InCubic", x => x * x * x),
		("InOutCubic", x => x < 0.5 ? 4 * x * x * x : 1 - Math.Pow( -2 * x + 2, 3 ) / 2),
		("InOutBounce", x => x < 0.5 ? (1 - OutBounce( 1 - 2 * x )) / 2 : (1 + OutBounce( 2 * x - 1 )) / 2),
		("InOutSine", x => -(Math.Cos( Math.PI * x ) - 1) / 2),
		("OutQuad", x => 1 - (1 - x) * (1 - x)),
		("InOutCirc", x => x < 0.5 ? (1 - Math.Sqrt( 1 - Math.Pow( 2 * x, 2 ) )) / 2 : (Math.Sqrt( 1 - Math.Pow( -2 * x + 2, 2 ) ) + 1) / 2),
		("InElastic", x => x == 0 ? 0 : x == 1 ? 1 : -Math.Pow( 2, 10 * x - 10 ) * Math.Sin( (x * 10 - 10.75) * c4 )),
		("OutBack", x => 1 + c3 * Math.Pow( x - 1, 3 ) + c1 * Math.Pow( x - 1, 2 )),
		("InQuint", x => x * x * x * x * x),
		("InSine", x => 1 - Math.Cos( x * Math.PI / 2 )),
		("InBounce", x => 1 - OutBounce( 1 - x )),
		("InQuart", x => x * x * x * x),
		("OutSine", x => Math.Sin( x * Math.PI / 2 )),
		("OutExpo", x => x == 1 ? 1 : 1 - Math.Pow( 2, -10 * x )),
		("InOutExpo", x => x == 0 ? 0 : x == 1 ? 1 : x < 0.5 ? Math.Pow( 2, 20 * x - 10 ) / 2 : (2 - Math.Pow( 2, -20 * x + 10 )) / 2),
		("InQuad", x => x * x),
		("InOutElastic", x => x == 0 ? 0 : x == 1 ? 1 : x < 0.5
			? -(Math.Pow( 2, 20 * x - 10 ) * Math.Sin( (20 * x - 11.125) * c5 )) / 2
			: Math.Pow( 2, -20 * x + 10 ) * Math.Sin( (20 * x - 11.125) * c5 ) / 2 + 1),
		("InOutQuart", x => x < 0.5 ? 8 * x * x * x * x : 1 - Math.Pow( -2 * x + 2, 4 ) / 2),
		("InExpo", x => x == 0 ? 0 : Math.Pow( 2, 10 * x - 10 )),
		("OutCubic", x => 1 - Math.Pow( 1 - x, 3 )),
		("OutQuint", x => 1 - Math.Pow( 1 - x, 5 )),
		("OutBounce", OutBounce),
		("InCirc", x => 1 - Math.Sqrt( 1 - Math.Pow( x, 2 ) )),
		("InBack", x => c3 * x * x * x - c1 * x * x),
		("InOutQuad", x => x < 0.5 ? 2 * x * x : 1 - Math.Pow( -2 * x + 2, 2 ) / 2),
		("OutQuart", x => 1 - Math.Pow( 1 - x, 4 )),
		("InOutBack", x => x < 0.5 ? Math.Pow( 2 * x, 2 ) * ((c2 + 1) * 2 * x - c2) / 2 : (Math.Pow( 2 * x - 2, 2 ) * ((c2 + 1) * (x * 2 - 2) + c2) + 2) / 2),
	};

	public static void Register( E2Registry r )
	{
		r.SetCost( 2 );
		foreach ( var (name, fn) in Easings )
			r.RegisterFunction( "ease" + name, "n", "n", ( s, a, t ) => fn( (double)a[0]! ) );
	}
}

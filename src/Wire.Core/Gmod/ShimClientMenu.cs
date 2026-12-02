using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What lua/stargate/client/menu.lua calls that no other port needed: table.GetLastValue and HSVToColor.

public static partial class table
{
	/// <summary>table.GetLastValue(tbl): tbl[#tbl].</summary>
	public static T GetLastValue<T>( List<T> tbl ) => tbl[^1];
}

public static partial class Gmod
{
	/// <summary>
	/// HSVToColor(hue, saturation, value): the Color (alpha 255) of the hue in degrees (taken modulo 360) and saturation / value in 0..1; the
	/// channels are truncated to whole numbers. GMod does it in C (the usual six sector conversion); inferred, not measured against the engine.
	/// </summary>
	public static WireColor HSVToColor( double hue, double saturation, double value )
	{
		hue = ( ( hue % 360 ) + 360 ) % 360;
		var c = value * saturation;
		var x = c * ( 1 - Math.Abs( ( hue / 60 ) % 2 - 1 ) );
		var m = value - c;
		var (r, g, b) = hue < 60 ? (c, x, 0.0) : hue < 120 ? (x, c, 0.0) : hue < 180 ? (0.0, c, x) : hue < 240 ? (0.0, x, c) : hue < 300 ? (x, 0.0, c) : (c, 0.0, x);
		return new WireColor( Math.Floor( ( r + m ) * 255 ), Math.Floor( ( g + m ) * 255 ), Math.Floor( ( b + m ) * 255 ), 255 );
	}
}

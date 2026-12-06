using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>gmod_wire_indicator: colour (and overlay) follow a value between A and B.</summary>
public class WireIndicator : WireDevice
{
	public override string ClassName => "gmod_wire_indicator";
	public override string PrintName => "Wire Indicator";
	public override string WireDebugName => "Indicator";

	public double A, Ar, Ag, Ab, Aa, B_, Br, Bg, Bb, Ba;
	/// <summary>The entity colour after the last input (SetColor).</summary>
	public WireColor Color { get; private set; }
	/// <summary>The value last shown (overlay data "value").</summary>
	public double Shown { get; private set; }

	public WireIndicator( WireWorld w ) : base( w ) => WireLib.CreateInputs( this, new[] { "A" } );

	static double Clamp( double v, double lo, double hi ) => Lua.Min( Lua.Max( v, lo ), hi );

	public double GetFactorFromValue( double value ) => Clamp( (value - A) / (B_ - A), 0, 1 );

	public WireColor GetColorFromValue( double value )
	{
		double f = GetFactorFromValue( value );
		return new WireColor( Clamp( (Br - Ar) * f + Ar, 0, 255 ), Clamp( (Bg - Ag) * f + Ag, 0, 255 ),
			Clamp( (Bb - Ab) * f + Ab, 0, 255 ), Clamp( (Ba - Aa) * f + Aa, 0, 255 ) );
	}

	public void Setup( double? a, double? ar, double? ag, double? ab, double? aa, double? b, double? br, double? bg, double? bb, double? ba )
	{
		A = a ?? 0; Ar = ar ?? 255; Ag = ag ?? 0; Ab = ab ?? 0; Aa = aa ?? 255;
		B_ = b ?? 1; Br = br ?? 0; Bg = bg ?? 255; Bb = bb ?? 0; Ba = ba ?? 255;
		WireLib.TriggerInput( this, "A", A );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name != "A" ) return;
		double v = (double)value;
		Shown = v;
		// The client draws a colour slider from the overlay data; as text this is its numeric content.
		double f = GetFactorFromValue( v );
		SetOverlayText( $"A color: {(long)Ar},{(long)Ag},{(long)Ab},{(long)Aa}\nA value: {(long)A}\nB color: {(long)Br},{(long)Bg},{(long)Bb},{(long)Ba}\nB value: {(long)B_}\n{T( Math.Round( v * 100 ) / 100 )} ({(long)(f * 100)}%)" );
		Color = GetColorFromValue( v );
	}

	public override Dictionary<string, object> Settings => new()
	{
		["a"] = A, ["ar"] = Ar, ["ag"] = Ag, ["ab"] = Ab, ["aa"] = Aa, ["b"] = B_, ["br"] = Br, ["bg"] = Bg, ["bb"] = Bb, ["ba"] = Ba,
	};
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		double? N( string k ) => s.TryGetValue( k, out var v ) && v is double d ? d : null;
		Setup( N( "a" ), N( "ar" ), N( "ag" ), N( "ab" ), N( "aa" ), N( "b" ), N( "br" ), N( "bg" ), N( "bb" ), N( "ba" ) );
	}
}

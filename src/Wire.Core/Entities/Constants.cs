using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Wire.Entities;

/// <summary>One row of the Constant Value's "value" setting.</summary>
public sealed record ValueEntry( string DataType, string Value );

/// <summary>gmod_wire_value: constant outputs of several types, parsed from text.</summary>
public class WireValue : WireDevice
{
	public override string ClassName => "gmod_wire_value";
	public override string PrintName => "Wire Value";
	public override string WireDebugName => "Value";

	public bool LegacyOutputs;
	public IReadOnlyList<ValueEntry>? Value { get; private set; }
	List<string> types = new();
	List<object?> values = new();

	public WireValue( WireWorld w ) : base( w ) => WireLib.CreateOutputs( this, new[] { "Out" } );

	static object? Zero( string tp ) => tp switch
	{
		"NORMAL" => 0.0, "ANGLE" => Ang.Zero, "VECTOR" => Vec3.Zero,
		"VECTOR2" => new double[] { 0, 0 }, "VECTOR4" => new double[] { 0, 0, 0, 0 }, "STRING" => "", _ => null,
	};
	static bool Known( string tp ) => tp is "NORMAL" or "ANGLE" or "VECTOR" or "VECTOR2" or "VECTOR4" or "STRING";

	public void SetupLegacy( IReadOnlyList<string> vals )
	{
		var rows = new List<ValueEntry>();
		foreach ( var v in vals )
		{
			// ^ *([^: ]+) *:(.*)$
			var m = Regex.Match( v, @"^ *([^: ]+) *:(.*)$", RegexOptions.Singleline );
			var tp = Lua.Upper( m.Success ? m.Groups[1].Value : "NORMAL" );
			if ( Known( tp ) ) rows.Add( new ValueEntry( tp, m.Success ? m.Groups[2].Value : v ) );
		}
		LegacyOutputs = true;
		Setup( rows );
	}

	const string Num = @"([^\s,]+)";
	object? ParseValue( string value, string tp )
	{
		object? ret = null;
		switch ( tp )
		{
			case "NORMAL": { var n = Lua.ToNumber( value ); if ( n != null ) ret = n.Value; break; }
			case "VECTOR":
			{
				var m = Regex.Match( value, $@"^ *{Num} *, *{Num} *, *{Num} *$" );
				if ( m.Success && Lua.ToNumber( m.Groups[1].Value ) is { } x && Lua.ToNumber( m.Groups[2].Value ) is { } y )
					ret = new Vec3( x, y, Lua.ToNumber( m.Groups[3].Value ) ?? 0 ); // upstream checks y twice and never z
				break;
			}
			case "VECTOR2":
			{
				var m = Regex.Match( value, $@"^ *{Num} *, *{Num} *$" );
				if ( m.Success && Lua.ToNumber( m.Groups[1].Value ) is { } x && Lua.ToNumber( m.Groups[2].Value ) is { } y ) ret = new[] { x, y };
				break;
			}
			case "VECTOR4":
			{
				var m = Regex.Match( value, $@"^ *{Num} *, *{Num} *, *{Num} *, *{Num} *$" );
				if ( m.Success && Lua.ToNumber( m.Groups[1].Value ) is { } x && Lua.ToNumber( m.Groups[2].Value ) is { } y && Lua.ToNumber( m.Groups[4].Value ) is { } w )
					ret = new[] { x, y, Lua.ToNumber( m.Groups[3].Value ) ?? 0, w };
				break;
			}
			case "ANGLE":
			{
				var m = Regex.Match( value, $@"^ *{Num} *, *{Num} *, *{Num} *$" );
				if ( m.Success && Lua.ToNumber( m.Groups[1].Value ) is { } p && Lua.ToNumber( m.Groups[2].Value ) is { } y && Lua.ToNumber( m.Groups[3].Value ) is { } r ) ret = new Ang( p, y, r );
				break;
			}
			case "STRING": ret = WireText.ParseEscapes( value ); break;
			default: return null;
		}
		if ( ret != null ) return ret;
		Notify( "Constant Value: Unable to parse value '" + value + "' as type '" + tp + "'." );
		return Zero( tp );
	}

	public void Setup( IReadOnlyList<ValueEntry>? valuesIn )
	{
		if ( valuesIn == null ) return;
		if ( valuesIn.Count == 0 )
		{
			Notify( "Constant Value: No values found!" );
			return;
		}
		Value = valuesIn;
		var names = new List<string>();
		var tps = new List<string>();
		var vals = new List<object?>();
		var descs = new List<string?>();
		for ( int k = 0; k < valuesIn.Count; k++ )
		{
			var v = valuesIn[k];
			var tp = Lua.Upper( v.DataType );
			if ( tp == "NUMBER" ) tp = "NORMAL";
			names.Add( (k + 1).ToString() );
			if ( Known( tp ) )
			{
				tps.Add( tp );
				var parsed = ParseValue( v.Value, tp );
				vals.Add( parsed );
				descs.Add( parsed != null ? v.Value : "*ERROR*" );
			}
			else
			{
				Notify( "Constant Value: Invalid type '" + tp + "' specified." );
				tps.Add( "STRING" );
				vals.Add( "INVALID TYPE SPECIFIED" );
				descs.Add( "*ERROR*" );
			}
		}
		if ( LegacyOutputs ) for ( int k = 0; k < names.Count; k++ ) names[k] = "Value" + names[k];
		WireLib.AdjustOutputs( this, names, tps, descs );
		var txt = new List<string>();
		for ( int k = 0; k < names.Count; k++ )
		{
			txt.Add( names[k] + " [" + tps[k] + "]: " + descs[k] );
			Out( names[k], vals[k]! );
		}
		SetOverlayText( string.Join( "\n", txt ) );
		types = tps;
		values = vals;
	}

	public override bool HasReadCell => true;

	public override double? ReadCell( double address )
	{
		int a = (int)Math.Floor( address );
		if ( a >= 0 && a < types.Count && types[a] == "NORMAL" ) return (double?)values[a];
		return 0;
	}

	public override Dictionary<string, object> Settings => new() { ["value"] = Value ?? (IReadOnlyList<ValueEntry>)new List<ValueEntry>() };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.TryGetValue( "value", out var v ) && v is IReadOnlyList<ValueEntry> l ? l : null );
}

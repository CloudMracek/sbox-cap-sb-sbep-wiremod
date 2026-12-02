using System.Collections;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_value.lua, whole, in the order of the Lua file.

/// <summary>One row { DataType = ..., Value = ... } of the value table (the tool's net message and the entity's self.value); ENT:Setup upper-cases DataType in place.</summary>
public sealed record ValueEntry( string DataType, string Value )
{
	public string DataType { get; set; } = DataType;
}

public class GmodWireValue : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireValue()
	{
		PrintName = "Wire Value";
		WireDebugName = "Value";
	}

	// if CLIENT then return end -- No more client

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Outputs = WireLib.CreateOutputs( this, new[] { "Out" } );
	}

	static readonly Dictionary<string, System.Func<object?>> types_lookup = new()
	{
		["NORMAL"] = () => 0.0,
		["ANGLE"] = () => new Ang( 0, 0, 0 ),
		["VECTOR"] = () => new Vec3( 0, 0, 0 ),
		["VECTOR2"] = () => new List<object?> { 0.0, 0.0 },
		["VECTOR4"] = () => new List<object?> { 0.0, 0.0, 0.0, 0.0 },
		["STRING"] = () => "",
	};

	/// <summary>self.LegacyOutputs, self.value (the duplicator saves it), self.types, self.values: fields of the entity table.</summary>
	public bool LegacyOutputs;
	public object? value { get => this["value"]; set => this["value"] = value; }
	public List<string>? types;
	public List<object?>? values;

	public void SetupLegacy( IList values )
	{
		var @new = new List<ValueEntry>();

		foreach ( var o in values ) // for k,v in pairs( values ) do
		{
			var v = Lua.ToStr( o );
			var m = gmstring.match( v, "^ *([^: ]+) *:(.*)$" ); // local tp, val = string.match( ... )
			var tp = Lua.Upper( (string?)m?[0] ?? "NORMAL" );
			var val = (string?)m?[1];

			if ( types_lookup.ContainsKey( tp ) )
			{
				@new.Add( new ValueEntry( tp, val ?? v ) ); // new[#new+1] = { DataType = tp, Value = val or v }
			}
		}

		LegacyOutputs = true;
		Setup( @new );
	}

	// local tonumber = tonumber
	static double? tonumber( object? v ) => v is string s ? Lua.ToNumber( s ) : null;

	static readonly Dictionary<string, System.Func<string, object?>> parsers = new()
	{
		["NORMAL"] = val => tonumber( val ),
		["VECTOR"] = val =>
		{
			var m = gmstring.match( val, "^ *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *$" );
			object? x = m?[0], y = m?[1], z = m?[2];
			if ( tonumber( x ) != null && tonumber( y ) != null && tonumber( y ) != null )
			{
				return new Vec3( tonumber( x )!.Value, tonumber( y )!.Value, tonumber( z ) ?? 0 ); // Vector(x, y, nil): z is 0
			}
			return null;
		},
		["VECTOR2"] = val =>
		{
			var m = gmstring.match( val, "^ *([^%s,]+) *, *([^%s,]+) *$" );
			object? x = m?[0], y = m?[1];
			if ( tonumber( x ) != null && tonumber( y ) != null ) return new List<object?> { tonumber( x ), tonumber( y ) };
			return null;
		},
		["VECTOR4"] = val =>
		{
			var m = gmstring.match( val, "^ *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *$" );
			object? x = m?[0], y = m?[1], z = m?[2], w = m?[3];
			if ( tonumber( x ) != null && tonumber( y ) != null && tonumber( y ) != null && tonumber( w ) != null )
			{
				return new List<object?> { tonumber( x ), tonumber( y ), tonumber( z ), tonumber( w ) }; // tonumber(z) may be nil, as in the Lua
			}
			return null;
		},
		["ANGLE"] = val =>
		{
			var m = gmstring.match( val, "^ *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *$" );
			object? p = m?[0], y = m?[1], r = m?[2];
			if ( tonumber( p ) != null && tonumber( y ) != null && tonumber( r ) != null )
			{
				return new Ang( tonumber( p )!.Value, tonumber( y )!.Value, tonumber( r )!.Value );
			}
			return null;
		},
		["STRING"] = val => WireLib.ParseEscapes( val ), // parsers.STRING = WireLib.ParseEscapes
	};

	public object? ParseValue( string value, string tp )
	{
		if ( parsers.TryGetValue( tp, out var parser ) )
		{
			var ret = parser( value );
			if ( ret != null )
			{
				return ret;
			}
			else
			{
				WireLib.AddNotify( GetPlayer(), "Constant Value: Unable to parse value '" + Lua.ToStr( value ) + "' as type '" + tp + "'.", NOTIFY_ERROR, 5, NOTIFYSOUND_ERROR1 );
				return types_lookup[tp]();
			}
		}
		return null;
	}

	public void Setup( object? valuesin )
	{
		if ( valuesin is not IList rows ) return; // if not valuesin then return end

		var val = rows.Count > 0 ? rows[0] : null; // local _, val = next( valuesin )
		if ( val == null )
		{
			WireLib.AddNotify( GetPlayer(), "Constant Value: No values found!", NOTIFY_ERROR, 5, NOTIFYSOUND_ERROR1 );
		}
		else if ( val is not ValueEntry ) // not istable( val ): old dupe
		{
			SetupLegacy( rows );
		}
		else
		{
			value = valuesin; // Wirelink/Duplicator Info

			var names = new List<string>();
			var types = new List<string?>();
			var values = new List<object?>();
			var descs = new List<string?>();

			for ( var k = 1; k <= rows.Count; k++ ) // for k,v in pairs(valuesin) do
			{
				var v = (ValueEntry)rows[k - 1]!;
				v.DataType = Lua.Upper( v.DataType );
				if ( v.DataType == "NUMBER" ) v.DataType = "NORMAL";

				if ( types_lookup.ContainsKey( Lua.Upper( v.DataType ) ) ) // types_lookup[...] ~= nil
				{
					names.Add( Lua.ToStr( (double)k ) );
					types.Add( Lua.Upper( v.DataType ) );
					values.Add( ParseValue( v.Value, Lua.Upper( v.DataType ) ) );
					descs.Add( values[k - 1] != null ? v.Value : "*ERROR*" );
				}
				else
				{
					WireLib.AddNotify( GetPlayer(), "Constant Value: Invalid type '" + Lua.Upper( v.DataType ) + "' specified.", NOTIFY_ERROR, 5, NOTIFYSOUND_ERROR1 );
					names.Add( Lua.ToStr( (double)k ) );
					types.Add( "STRING" );
					values.Add( "INVALID TYPE SPECIFIED" );
					descs.Add( "*ERROR*" );
				}
			}

			if ( LegacyOutputs )
			{
				// Gmod12 Constant Values will have outputs like Value1, Value2...
				// To avoid breaking old dupes, we'll use those names if we're created from an old dupe
				for ( var k = 0; k < names.Count; k++ )
				{
					names[k] = "Value" + names[k];
				}
			}

			// this is where storing the values as strings comes in: they are the descriptions for the inputs.
			WireLib.AdjustSpecialOutputs( this, names, types, descs );

			var txt = new List<string>();
			for ( var k = 0; k < rows.Count; k++ ) // for k,v in pairs(valuesin) do
			{
				txt.Add( gmstring.format( "%s [%s]: %s", names[k], types[k], descs[k] ) );
				WireLib.TriggerOutput( this, names[k], values[k] );
			}
			SetOverlayText( string.Join( "\n", txt ) ); // table.concat( txt, "\n" )

			this.types = types!;
			this.values = values;
		}
	}

	public double ReadCell( double Address )
	{
		var a = (int)math.floor( Address );
		var tp = a + 1 >= 1 && a + 1 <= types!.Count ? types[a] : null; // self.types[Address+1]
		// we can only retrieve numbers here, unfortunately.
		// This is because the ReadCell function assumes that things like vectors and strings store one of their values per cell,
		// which the constant value does not. While this could be worked around, it's just not worth the effort imo, and it'd just be confusing to use
		// If you need to get other types, you'll need to use E2's "Wlk[OutputName,OutputType]" index syntax instead
		if ( tp == "NORMAL" )
		{
			return (double)values![a]!;
		}

		return 0;
	}

	// ent:Setup(...) / ent:ReadCell(...) by name (WireLib.MakeWireEnt, the tool's update, the memory callers' ent.ReadCell)
	public override bool Has( string name ) => name is "Setup" or "ReadCell" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( args.Length > 0 ? args[0] : null ); return null; }
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( args[0] ) );
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_value", WireLib.MakeWireEnt, "Data", "value")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_value", () => new GmodWireValue() );
		duplicator.RegisterEntityClass( "gmod_wire_value", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "value" );
	}
}

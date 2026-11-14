using System;
using System.Collections;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using Wire.Space;
using System.Linq;

namespace Wire.Space.Caf;

/// <summary>
/// lua/autorun/inputs.lua (Spacebuild): the table `inputs` with register(ent, input_data, output_data, shared_data) that gives an entity the wire
/// inputs and the getX / setX mutators (client: the data of the input menu).
/// </summary>
public static class inputs
{
	//
	// Created by IntelliJ IDEA.
	// User: Stijn
	// Date: 25/03/12
	// Time: 11:04
	// To change this template use File | Settings | File Templates.
	//

	const double version = 1;

	// local WireAddon = WireAddon
	static bool WireAddon => Wire.Gmod.Gmod.WireAddon;

	/// <summary>inputs.version (nil until the file ran).</summary>
	public static double? Version;

	// local types = { NONE = 0, STRING = 1, NUMBER = 2, VECTOR = 3, ENTITY = 4; CUSTOM = 255 }
	public static class types
	{
		public const double NONE = 0, STRING = 1, NUMBER = 2, VECTOR = 3, ENTITY = 4, CUSTOM = 255;
	}

	// local convert = { tostring, tonumber, function(vector_string) return {} end, function(ent_id) return Entity(tonumer(entid)) end }
	static readonly Func<object?, object?>[] convert =
	{
		v => v switch { null => "nil", bool b => b ? "true" : "false", double d => Lua.Num( d ), _ => v.ToString() }, // tostring
		v => v is double ? v : Lua.ToNumber( v as string ), // tonumber
		vector_string => new Dictionary<string, object?>(), //TODO
		ent_id => throw new InvalidOperationException( "attempt to call global 'tonumer' (a nil value)" ), // tonumer is a typo of the Lua, so is entid
	};

	static string capitalize( string str )
	{
		// return str:gsub("^%l", string.upper)
		return str.Length > 0 && str[0] >= 'a' && str[0] <= 'z' ? char.ToUpperInvariant( str[0] ) + str.Substring( 1 ) : str;
	}

	static (string, string) generateMutatorNames( string str )
	{
		str = capitalize( str );
		return ("get" + str, "set" + str);
	}

	static object? convertValue( Dictionary<string, object?>? data, object? value )
	{
		if ( data != null )
		{
			var type = data.GetValueOrDefault( "type" );
			if ( !Lua.RawEq( type, types.NONE ) )
			{
				if ( Lua.RawEq( type, types.CUSTOM ) )
				{
					if ( data.GetValueOrDefault( "convert" ) is Delegate c )
					{
						value = c.DynamicInvoke( value );
					}
				}
				else
				{
					// if (convert[data.type]) then
					if ( type is double t && t >= 1 && t <= convert.Length && t == Math.Floor( t ) )
					{
						value = convert[(int)t - 1]( value );
					}
				}
			}
		}
		return value;
	}

	// local tmp, tmp2, tmp3;
	static object? tmp;

	/// <summary>Converts a sequential table to { [v] = { name = v, type = types.STRING } }.</summary>
	static Dictionary<string, object?> ToInputData( object? data )
	{
		var r = new Dictionary<string, object?>();
		foreach ( var v in table.Values( data ) )
			r[(string)v!] = new Dictionary<string, object?> { ["name"] = v, ["type"] = types.STRING };
		return r;
	}

	public static void register( Entity ent, object? input_data, object? output_data, object? shared_data )
	{
		ent["inputenabled"] = true;

		//convert tables to correct input
		if ( table.IsSequential( input_data ) )
		{
			tmp = input_data;
			input_data = ToInputData( tmp );
		}
		if ( table.IsSequential( output_data ) )
		{
			tmp = output_data;
			output_data = ToInputData( tmp );
		}
		if ( table.IsSequential( shared_data ) )
		{
			tmp = shared_data;
			shared_data = ToInputData( tmp );
		}

		var input = (Dictionary<string, object?>)input_data!;
		var output = (Dictionary<string, object?>)output_data!;
		var shared = (Dictionary<string, object?>?)shared_data;

		if ( SERVER )
		{
			foreach ( var kv in shared!.ToArray() )
			{
				input[kv.Key] = kv.Value;
				output[kv.Key] = kv.Value;
			}
			shared = null;
		}
		else
		{
			ent["menu_inputs"] = input;
			ent["menu_shared"] = shared;
			ent["menu_outputs"] = output;
		}

		//Enable setter function
		ent.Tbl.TryGetValue( "TriggerInput", out var oldTriggerInput );

		// function ent:TriggerInput(iname, value)
		ent["TriggerInput"] = (Func<object?, string, object?, object?>)( ( self, iname, value ) =>
		{
			var (get, set) = generateMutatorNames( iname );
			if ( ent.Tbl.GetValueOrDefault( set ) is Delegate )
			{
				ent.Call( set, convertValue( input.GetValueOrDefault( iname ) as Dictionary<string, object?>, value ) );
			}
			else if ( oldTriggerInput is Delegate old )
			{
				// oldTriggerInput(iname, value): the call has no self, so the arguments are shifted by one
				old.DynamicInvoke( iname, value, null );
			}
			return null;
		} );

		//Enable getter function
		ent["getValue"] = (Func<object?, string, object?>)( ( self, iname ) =>
		{
			var (get, set) = generateMutatorNames( iname );
			if ( ent.Tbl.GetValueOrDefault( get ) is Delegate )
			{
				return ent.Call( get );
			}
			return ent[iname];
		} );

		ent["setValue"] = (Func<object?, string, object?, object?>)( ( self, iname, value ) =>
		{
			// self:TriggerInput(iname, value)
			if ( self is not Entity e ) throw new InvalidOperationException( "attempt to call method 'TriggerInput' (a " + type( self ) + " value)" );
			return e.Call( "TriggerInput", e, iname, value );
		} );


		// first we add support for wire inputs
		if ( SERVER && WireAddon )
		{
			var input_keys = new List<string>();
			var output_keys = new List<string>();

			foreach ( var k in input.Keys )
				input_keys.Add( k );
			foreach ( var k in output.Keys )
				output_keys.Add( k );

			ent["WireDebugName"] = ent["PrintName"];
			ent["Inputs"] = Wire_CreateInputs( ent, input_keys.ToArray() );
			ent["Outputs"] = Wire_CreateOutputs( ent, output_keys.ToArray() );
		}
	}

	static void drawMenu( Entity ent )
	{
	}

	static void setvalue( Entity player, string command, string[] arguments )
	{
		var ent = arguments.Length > 0 ? arguments[0] : null;
		var e = ent == null ? null : GmodGlobals.Entity( (int)(Lua.ToNumber( ent ) ?? 0) );
		if ( e != null && e.Tbl.GetValueOrDefault( "setValue" ) is Delegate f )
		{
			// ent.setValue(arguments[2], arguments[3]): a dot call, so arguments[2] is the self of the function
			f.DynamicInvoke( arguments.Length > 1 ? arguments[1] : null, arguments.Length > 2 ? arguments[2] : null, null );
		}
	}

	static void getvalue( Entity player, string command, string[] arguments )
	{
		var ent = arguments.Length > 0 ? arguments[0] : null;
		var e = ent == null ? null : GmodGlobals.Entity( (int)(Lua.ToNumber( ent ) ?? 0) );
		if ( e != null && e.Tbl.GetValueOrDefault( "getValue" ) is Delegate f )
		{
			// local value = ent.getValue(arguments[2]): the argument is the self of the function, the name is nil
			var value = f.DynamicInvoke( arguments.Length > 1 ? arguments[1] : null, null );
			// TODO send it back to the client
		}
	}

	/// <summary>The file level of inputs.lua: it runs once (<c>if not inputs or not inputs.version or inputs.version &lt; version</c>).</summary>
	public static void Load()
	{
		if ( Version != null && Version >= version ) return;
		Version = version;

		properties.Add( "inputmenu", new Dictionary<string, object?>
		{
			["MenuLabel"] = "Open Input Menu",
			["Order"] = 1000.0,
			["Filter"] = (Func<object?, Entity?, object?>)( ( self, ent ) =>
			{
				if ( !IsValid( ent ) ) return false;
				if ( ent!.IsPlayer() ) return false;
				return ent["inputenabled"];
			} ),
			["Action"] = (Action<object?, Entity?>)( ( self, ent ) => drawMenu( ent! ) ),
		} );

		if ( SERVER )
		{
			concommand.Add( "input_set_value", setvalue );
			concommand.Add( "input_get_value", getvalue );
		}
	}
}

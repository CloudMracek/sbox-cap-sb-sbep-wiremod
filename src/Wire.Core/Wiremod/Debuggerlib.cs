using System;
using System.Collections;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/server/debuggerlib.lua, whole, in the order of the Lua file.

/// <summary>
/// The formatPort table: setmetatable({}, { __index = function(_, k) return function() return k end end }). A raw key holds a
/// function(value, OrientVertical); a missing key answers a function that returns the key.
/// </summary>
public sealed class DebuggerFormatPort : Dictionary<string, object?>
{
	/// <summary>formatPort[k] through __index.</summary>
	public Func<object?, object?, string> Index( string k )
	{
		if ( TryGetValue( k, out var f ) && f is Func<object?, object?, string> fn ) return fn;
		return ( _, _ ) => k;
	}

	/// <summary>formatPort[k] = v (nil removes the raw key).</summary>
	public void Set( string k, Func<object?, object?, string>? v )
	{
		if ( v == null ) Remove( k ); else this[k] = v;
	}
}

public static partial class WireLib
{
	/// <summary>e2_tostring_bone, the global of entities/gmod_wire_expression2/core/bone.lua. GAP: nil until bone.lua is translated (E2 runs on its own bone library).</summary>
	public static Func<object?, string>? e2_tostring_bone
	{
		get => GmodWorld.Current.E2TostringBone;
		set => GmodWorld.Current.E2TostringBone = value;
	}

	/// <summary>WireLib.Debugger.formatPort of this world (nil before LoadDebuggerlib).</summary>
	public static DebuggerFormatPort? DebuggerFormatPort => Debugger?.GetValueOrDefault( "formatPort" ) as DebuggerFormatPort;

	/// <summary>The file level of debuggerlib.lua.</summary>
	public static void LoadDebuggerlib()
	{
		var formatPort = new DebuggerFormatPort();

		Debugger = new Dictionary<string, object?> { ["formatPort"] = formatPort }; // Make it global
		formatPort.Set( "NORMAL", ( value, _ ) =>
		{
			return Wire.Gates.G.CFloat( FormatNumber( value, 2 ), 3 );
		} );

		formatPort.Set( "STRING", ( value, _ ) =>
		{
			return "\"" + Concat( value ) + "\"";
		} );

		formatPort.Set( "VECTOR", ( value, _ ) =>
		{
			return "(" + Wire.Gates.G.CFloat( FormatNumber( Idx( value, 1 ), 2 ), 1 ) + "," + Wire.Gates.G.CFloat( FormatNumber( Idx( value, 2 ), 3 ), 1 ) + "," + Wire.Gates.G.CFloat( FormatNumber( Idx( value, 3 ), 4 ), 1 ) + ")";
		} );

		formatPort.Set( "ANGLE", ( value, _ ) =>
		{
			return "(" + Wire.Gates.G.CFloat( FormatNumber( Idx( value, 1 ), 2 ), 1 ) + "," + Wire.Gates.G.CFloat( FormatNumber( Idx( value, 2 ), 3 ), 1 ) + "," + Wire.Gates.G.CFloat( FormatNumber( Idx( value, 3 ), 4 ), 1 ) + ")";
		} );

		formatPort.Set( "ENTITY", ( ent, _ ) =>
		{
			if ( !IsValidAny( ent ) ) return "(null)";
			return Lua.ToStr( ent );
		} );
		var bone = e2_tostring_bone;
		formatPort.Set( "BONE", bone == null ? null : ( v, _ ) => bone( v ) );

		formatPort.Set( "MATRIX", ( value, _ ) =>
		{
			var RetText = "[11=" + Concat( Idx( value, 1 ) ) + ",12=" + Concat( Idx( value, 2 ) ) + ",13=" + Concat( Idx( value, 3 ) );
			RetText = RetText + ",21=" + Concat( Idx( value, 4 ) ) + ",22=" + Concat( Idx( value, 5 ) ) + ",23=" + Concat( Idx( value, 6 ) );
			RetText = RetText + ",31=" + Concat( Idx( value, 7 ) ) + ",32=" + Concat( Idx( value, 8 ) ) + ",33=" + Concat( Idx( value, 9 ) ) + "]";
			return RetText;
		} );

		formatPort.Set( "MATRIX2", ( value, _ ) =>
		{
			var RetText = "[11=" + Concat( Idx( value, 1 ) ) + ",12=" + Concat( Idx( value, 2 ) );
			RetText = RetText + ",21=" + Concat( Idx( value, 3 ) ) + ",22=" + Concat( Idx( value, 4 ) ) + "]";
			return RetText;
		} );

		formatPort.Set( "MATRIX4", ( value, _ ) =>
		{
			var RetText = "[11=" + Concat( Idx( value, 1 ) ) + ",12=" + Concat( Idx( value, 2 ) ) + ",13=" + Concat( Idx( value, 3 ) ) + ",14=" + Concat( Idx( value, 4 ) );
			RetText = RetText + ",21=" + Concat( Idx( value, 5 ) ) + ",22=" + Concat( Idx( value, 6 ) ) + ",23=" + Concat( Idx( value, 7 ) ) + ",24=" + Concat( Idx( value, 8 ) );
			RetText = RetText + ",31=" + Concat( Idx( value, 9 ) ) + ",32=" + Concat( Idx( value, 10 ) ) + ",33=" + Concat( Idx( value, 11 ) ) + ",34=" + Concat( Idx( value, 12 ) );
			RetText = RetText + ",41=" + Concat( Idx( value, 13 ) ) + ",42=" + Concat( Idx( value, 14 ) ) + ",43=" + Concat( Idx( value, 15 ) ) + ",44=" + Concat( Idx( value, 16 ) ) + "]";
			return RetText;
		} );

		formatPort.Set( "ARRAY", ( value, OrientVertical ) =>
		{
			var RetText = "";
			var ElementCount = 0;
			foreach ( var (Index, Element) in Ipairs( value ) )
			{
				ElementCount = ElementCount + 1;
				if ( ElementCount > 10 )
				{
					break;
				}
				RetText = RetText + Index + "=";
				//Check for array element type
				if ( isnumber( Element ) ) //number
				{
					RetText = RetText + formatPort.Index( "NORMAL" )( Element, null );
				}
				else if ( (istable( Element ) && VonLua.Len( Element! ) == 3) || Element is Vec3 ) //vector
				{
					RetText = RetText + formatPort.Index( "VECTOR" )( Element, null );
				}
				else if ( istable( Element ) && VonLua.Len( Element! ) == 2 ) //vector2
				{
					RetText = RetText + formatPort.Index( "VECTOR2" )( Element, null );
				}
				else if ( istable( Element ) && VonLua.Len( Element! ) == 4 ) //vector4
				{
					RetText = RetText + formatPort.Index( "VECTOR4" )( Element, null );
				}
				else if ( (istable( Element ) && VonLua.Len( Element! ) == 3) || Element is Ang ) //angle
				{
					if ( Element is Ang )
					{
						RetText = RetText + formatPort.Index( "ANGLE" )( Element, null );
					}
					else
					{
						RetText = RetText + "(" + Lua.Num( math.Round( FormatNumber( Idx( Element, 1 ), 1 ), 1 ) ) + "," + Lua.Num( math.Round( FormatNumber( Idx( Element, 2 ), 1 ), 1 ) ) + "," + Lua.Num( math.Round( FormatNumber( Idx( Element, 3 ), 1 ), 1 ) ) + ")";
					}
				}
				else if ( istable( Element ) && VonLua.Len( Element! ) == 9 ) //matrix
				{
					RetText = RetText + formatPort.Index( "MATRIX" )( Element, null );
				}
				else if ( istable( Element ) && VonLua.Len( Element! ) == 16 ) //matrix4
				{
					RetText = RetText + formatPort.Index( "MATRIX4" )( Element, null );
				}
				else if ( isstring( Element ) ) //string
				{
					RetText = RetText + formatPort.Index( "STRING" )( Element, null );
				}
				else if ( isentity( Element ) ) //entity
				{
					RetText = RetText + formatPort.Index( "ENTITY" )( Element, null );
				}
				else if ( type( Element ) == "Player" ) //player
				{
					RetText = RetText + Lua.ToStr( Element );
				}
				else if ( type( Element ) == "Weapon" ) //weapon
				{
					RetText = RetText + Lua.ToStr( Element ) + ((Entity)Element!).GetClass();
				}
				else if ( Element is PhysObj && CallTostringBone( Element ) != "(null)" ) //Bone
				{
					RetText = RetText + formatPort.Index( "BONE" )( Element, null );
				}
				else
				{
					RetText = RetText + "No Display for " + TypeOf( Element );
				}
				//TODO: add matrix 2
				if ( Truthy( OrientVertical ) )
				{
					RetText = RetText + ",\n";
				}
				else
				{
					RetText = RetText + ", ";
				}
			}
			RetText = Lua.Sub( RetText, 1, -3 );
			return "{" + RetText + "}";
		} );

		formatPort.Set( "TABLE", ( value, OrientVertical ) =>
		{
			var RetText = "";
			var ElementCount = 0;
			foreach ( var (Index_, Element) in Pairs( value ) )
			{
				ElementCount = ElementCount + 1;
				if ( ElementCount > 7 )
				{
					break;
				}

				var Index = Concat( Index_ );
				var long_typeid = Lua.Sub( Index, 1, 1 ) == "x";
				var typeid = Lua.Sub( Index, 1, long_typeid ? 3 : 1 );
				var IdxID = Lua.Sub( Index, (long_typeid ? 3 : 1) + 1 );

				RetText = RetText + IdxID + "=";
				//Check for array element type
				if ( typeid == "n" ) //number
				{
					RetText = RetText + formatPort.Index( "NORMAL" )( Element, null );
				}
				else if ( (istable( Element ) && VonLua.Len( Element! ) == 3) || Element is Vec3 ) //vector
				{
					RetText = RetText + formatPort.Index( "VECTOR" )( Element, null );
				}
				else if ( istable( Element ) && VonLua.Len( Element! ) == 2 ) //vector2
				{
					RetText = RetText + formatPort.Index( "VECTOR2" )( Element, null );
				}
				else if ( istable( Element ) && VonLua.Len( Element! ) == 4 && typeid == "v4" ) //vector4
				{
					RetText = RetText + formatPort.Index( "VECTOR4" )( Element, null );
				}
				else if ( (istable( Element ) && VonLua.Len( Element! ) == 3) || Element is Ang ) //angle
				{
					if ( Element is Ang )
					{
						RetText = RetText + formatPort.Index( "ANGLE" )( Element, null );
					}
					else
					{
						RetText = RetText + "(" + Lua.Num( math.Round( FormatNumber( Idx( Element, 1 ), 1 ) * 10, 0 ) / 10 ) + "," + Lua.Num( math.Round( FormatNumber( Idx( Element, 2 ), 1 ) * 10, 0 ) / 10 ) + "," + Lua.Num( math.Round( FormatNumber( Idx( Element, 3 ), 1 ) * 10, 0 ) / 10 ) + ")";
					}
				}
				else if ( istable( Element ) && VonLua.Len( Element! ) == 9 ) //matrix
				{
					RetText = RetText + formatPort.Index( "MATRIX" )( Element, null );
				}
				else if ( istable( Element ) && VonLua.Len( Element! ) == 16 ) //matrix4
				{
					RetText = RetText + formatPort.Index( "MATRIX4" )( Element, null );
				}
				else if ( typeid == "s" ) //string
				{
					RetText = RetText + formatPort.Index( "STRING" )( Element, null );
				}
				else if ( isentity( Element ) && typeid == "e" ) //entity
				{
					RetText = RetText + formatPort.Index( "ENTITY" )( Element, null );
				}
				else if ( type( Element ) == "Player" ) //player
				{
					RetText = RetText + Lua.ToStr( Element );
				}
				else if ( type( Element ) == "Weapon" ) //weapon
				{
					RetText = RetText + Lua.ToStr( Element ) + ((Entity)Element!).GetClass();
				}
				else if ( typeid == "b" )
				{
					RetText = RetText + formatPort.Index( "BONE" )( Element, null );
				}
				else
				{
					RetText = RetText + "No Display for " + TypeOf( Element );
				}
				//TODO: add matrix 2
				if ( Truthy( OrientVertical ) )
				{
					RetText = RetText + ",\n";
				}
				else
				{
					RetText = RetText + ", ";
				}
			}
			RetText = Lua.Sub( RetText, 1, -3 );
			return "{" + RetText + "}";
		} );
	}

	/// <summary>WireLib.registerDebuggerFormat(typename, func)</summary>
	public static void registerDebuggerFormat( string typename, Func<object?, object?, string>? func )
	{
		DebuggerFormatPort!.Set( Lua.Upper( typename ), func );
	}

	// ---- the Lua operators the file leans on ----

	/// <summary>The number string.format("%f") takes: a number, or a string that converts; anything else is the Lua argument error.</summary>
	static double FormatNumber( object? v, int arg ) => v switch
	{
		double d => d,
		int n => n,
		float f => f,
		long l => l,
		string s when Lua.ToNumber( s ) is double d => d,
		_ => throw new LuaError( "bad argument #" + arg + " to 'format' (number expected, got " + TypeOf( v ) + ")" ),
	};

	/// <summary>a .. b of a string or number operand; anything else is the Lua concatenation error.</summary>
	static string Concat( object? v ) => v switch
	{
		string s => s,
		double or int or float or long => Lua.Num( Convert.ToDouble( v ) ),
		_ => throw new LuaError( "attempt to concatenate a " + TypeOf( v ) + " value" ),
	};

	/// <summary>value[i] of a table, a Vector or an Angle.</summary>
	static object? Idx( object? value, int i ) => value switch
	{
		Vec3 v => i == 1 ? v.X : i == 2 ? v.Y : i == 3 ? v.Z : null,
		Ang a => i == 1 ? a.P : i == 2 ? a.Y : i == 3 ? a.R : null,
		IList or IDictionary => VonLua.Index( value, (double)i ),
		_ => throw new LuaError( "attempt to index a " + TypeOf( value ) + " value" ),
	};

	/// <summary>ipairs(value): 1.. up to the first nil.</summary>
	static IEnumerable<(int, object?)> Ipairs( object? value )
	{
		if ( value is not (IList or IDictionary) ) throw new LuaError( "bad argument #1 to 'ipairs' (table expected, got " + TypeOf( value ) + ")" );
		for ( int i = 1; ; i++ )
		{
			var v = VonLua.Index( value, (double)i );
			if ( v == null ) yield break;
			yield return (i, v);
		}
	}

	/// <summary>pairs(value).</summary>
	static IEnumerable<(object, object?)> Pairs( object? value )
	{
		if ( value is IList l )
		{
			for ( int i = 0; i < l.Count; i++ ) if ( l[i] != null ) yield return ((double)(i + 1), l[i]);
		}
		else if ( value is IDictionary d )
		{
			var ps = new List<(object, object?)>();
			foreach ( DictionaryEntry e in d ) if ( e.Value != null ) ps.Add( (e.Key, e.Value) );
			foreach ( var p in ps ) yield return p;
		}
		else throw new LuaError( "bad argument #1 to 'pairs' (table expected, got " + TypeOf( value ) + ")" );
	}

	/// <summary>type(v), with PhysObj (the shim's type() answers userdata for it).</summary>
	static string TypeOf( object? v ) => v is PhysObj ? "PhysObj" : type( v );

	/// <summary>isentity(v): every entity kind (Entity, Player, Weapon, NPC, Vehicle, NextBot).</summary>
	static bool isentity( object? v ) => v is Entity or IWireEntity or WireEntityRef;

	/// <summary>IsValid(ent) of any value.</summary>
	static bool IsValidAny( object? v ) => v switch
	{
		Entity e => e.IsValid(),
		IWireEntity w => w.IsValid,
		WireEntityRef r => r.IsValid,
		_ => false,
	};

	static string CallTostringBone( object? v ) => (e2_tostring_bone ?? throw new LuaError( "attempt to call global 'e2_tostring_bone' (a nil value)" ))( v );
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// The Lua base library and the table library of GMod (type, table.HasValue / Count / Copy / insert / remove) the CAF helper modules
// (ArrayList, HashMap, Json ...) call. A Lua table is a List<object?> (array part) or a Dictionary (hash part): the translated files
// keep their tables as those.

public static partial class Gmod
{
	/// <summary>type(v): the type name GMod answers ("nil", "number", "string", "boolean", "table", "function", "Vector", "Angle", "Entity", "Player", "NPC", "Vehicle", "Weapon").</summary>
	public static string type( object? v ) => v switch
	{
		null => "nil",
		double or int or float or long => "number",
		string => "string",
		bool => "boolean",
		Vec3 => "Vector",
		Ang => "Angle",
		WireColor => "table",
		Entity e => e.IsPlayer() ? "Player" : e.IsNPC() ? "NPC" : e.IsVehicle() ? "Vehicle" : e.IsWeapon() ? "Weapon" : "Entity",
		IWireEntity => "Entity",
		Delegate => "function",
		IList or IDictionary => "table",
		_ => "userdata",
	};

	/// <summary>The Lua truth value: everything but nil and false.</summary>
	public static bool Truthy( object? v ) => v is not null && v is not false;
}

/// <summary>table.* of GMod. (A class of the shim named like the Lua library: translated files that have a field `table` call it as Wire.Gmod.table.)</summary>
public static partial class table
{
	/// <summary>The values of a table in pairs() order.</summary>
	public static IEnumerable<object?> Values( object? t )
	{
		if ( t is IDictionary d ) { foreach ( DictionaryEntry e in d ) if ( e.Value != null ) yield return e.Value; }
		else if ( t is IList l ) { foreach ( var v in l ) if ( v != null ) yield return v; }
	}

	/// <summary>table.HasValue(t, value): a value of the table equal to it (raw equality).</summary>
	public static bool HasValue( object? t, object? value )
	{
		foreach ( var v in Values( t ) )
			if ( Lua.RawEq( v, value ) || (v is int i && value is double dd && i == dd) ) return true;
		return false;
	}

	/// <summary>table.IsSequential(t) of GMod (<c>for key, value in pairs(t) do if t[i] == nil then return false end i = i + 1 end return true</c>); pairs(nil) is an error.</summary>
	public static bool IsSequential( object? t )
	{
		if ( t is IList ) return true; // a list holds the keys 1..n
		if ( t is IDictionary d ) return d.Count == 0; // the keys of a dictionary are names: t[1] is nil for the first pair
		throw new System.InvalidOperationException( "bad argument #1 to 'for iterator' (table expected, got " + Gmod.type( t ) + ")" );
	}

	/// <summary>table.concat(t, sep): the values of the array joined by the separator.</summary>
	public static string concat( object? t, string sep = "" ) => string.Join( sep, Values( t ).Select( v => v is double d ? Lua.Num( d ) : v?.ToString() ) );

	/// <summary>table.Count(t): the number of pairs of the table.</summary>
	public static int Count( object? t )
	{
		var n = 0;
		foreach ( var _ in Values( t ) ) n++;
		return n;
	}

	/// <summary>table.Copy(t): a deep copy (tables inside are copied too, everything else is shared).</summary>
	public static object? Copy( object? t )
	{
		if ( t is List<object?> l )
		{
			var r = new List<object?>( l.Count );
			foreach ( var v in l ) r.Add( v is List<object?> or Dictionary<string, object?> or Dictionary<object, object?> ? Copy( v ) : v );
			return r;
		}
		if ( t is Dictionary<string, object?> ds )
		{
			var r = new Dictionary<string, object?>();
			foreach ( var kv in ds ) r[kv.Key] = kv.Value is List<object?> or Dictionary<string, object?> or Dictionary<object, object?> ? Copy( kv.Value ) : kv.Value;
			return r;
		}
		if ( t is Dictionary<object, object?> dobj )
		{
			var r = new Dictionary<object, object?>();
			foreach ( var kv in dobj ) r[kv.Key] = kv.Value is List<object?> or Dictionary<string, object?> or Dictionary<object, object?> ? Copy( kv.Value ) : kv.Value;
			return r;
		}
		return t;
	}

	/// <summary>table.Merge(dest, source) of lua/includes/extensions/table.lua: a table value meeting a table in dest is merged into it, everything else is copied over.</summary>
	public static Dictionary<string, object?> Merge( Dictionary<string, object?> dest, Dictionary<string, object?> source )
	{
		foreach ( var kv in source )
		{
			if ( kv.Value is Dictionary<string, object?> sv && dest.TryGetValue( kv.Key, out var dv ) && dv is Dictionary<string, object?> dt ) Merge( dt, sv );
			else dest[kv.Key] = kv.Value;
		}
		return dest;
	}

	/// <summary>table.Add(dest, source): the values of source are appended to dest.</summary>
	public static List<object?> Add( List<object?> dest, IEnumerable<object?> source )
	{
		foreach ( var v in source ) dest.Add( v );
		return dest;
	}

	/// <summary>table.insert(t, value): at the end.</summary>
	public static void insert( List<object?> t, object? value ) { if ( value != null ) t.Add( value ); }

	/// <summary>table.insert(t, pos, value): the position has to be 1..#t + 1 ("bad argument #2 to 'insert' (position out of bounds)" otherwise).</summary>
	public static void insert( List<object?> t, double pos, object? value )
	{
		if ( pos < 1 || pos > t.Count + 1 ) throw new InvalidOperationException( "bad argument #2 to 'insert' (position out of bounds)" );
		t.Insert( (int)pos - 1, value );
	}

	/// <summary>table.remove(t, pos): the removed value, nil when the position is outside 1..#t.</summary>
	public static object? remove( List<object?> t, double pos )
	{
		if ( pos < 1 || pos > t.Count ) return null;
		var v = t[(int)pos - 1];
		t.RemoveAt( (int)pos - 1 );
		return v;
	}
}

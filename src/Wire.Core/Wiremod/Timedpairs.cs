using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire
{

// sources/wiremod_wire lua/wire/timedpairs.lua, whole, in the order of the Lua file. The file runs in both Lua states; one process holds both
// here, so the server state is WireLib.Timedpairs* (hook "Think") and the client state WireLib.Client.Timedpairs* (hook "PostRenderVGUI"),
// each with its own `functions` table, kept per world on GmodWorld.TimedpairsState.

/// <summary>The local `functions` of timedpairs.lua, one per Lua state.</summary>
public sealed class TimedpairsState
{
	public readonly Dictionary<string, Dictionary<string, object?>> functions = new(), cl_functions = new();
}

/// <summary>tickcallback(key, value, ...) / endcallback(lastkey, lastvalue, ...); return false to break the loop.</summary>
public delegate object? TimedpairsCallback( object? key, object? value, params object?[] args );

public static partial class WireLib
{
	// -- Timedpairs by Grocel. (Rewrite by Divran)
	// -- It allows you to go through long tables, but without game freezing.
	// -- Its like a for-pairs loop.
	// --
	// -- How to use:
	// -- WireLib.Timedpairs(string unique name, table, number ticks done at once, function tickcallback[, function endcallback, ...])
	// --
	// -- tickcallback is called every tick, it ticks for each KeyValue of the table.
	// -- Its arguments are the current key and value.
	// -- Return false in the tickcallback function to break the loop.
	// -- tickcallback(key, value, ...)
	// --
	// -- endcallback is called after the last tickcallback has been called.
	// -- Its arguments are the same as the last arguments of WireLib.Timedpairs
	// -- endcallback(lastkey, lastvalue, ...)

	static TimedpairsState Tp => GmodWorld.Current.TimedpairsState ??= new TimedpairsState();

	public static Dictionary<string, Dictionary<string, object?>> TimedpairsGetTable() => Tp.functions;

	public static void TimedpairsStop( string name ) => Tp.functions.Remove( name );

	/// <summary>custom table copy function to convert to numerically indexed table</summary>
	static List<Dictionary<string, object?>> TimedpairsCopy( object t )
	{
		var ret = new List<Dictionary<string, object?>>();
		switch ( t )
		{
			case IDictionary d:
				foreach ( DictionaryEntry kv in d ) ret.Add( new() { ["key"] = kv.Key, ["value"] = kv.Value } );
				break;
			case IList l: // a Lua sequence: keys 1..n
				for ( var i = 0; i < l.Count; i++ ) ret.Add( new() { ["key"] = (double)(i + 1), ["value"] = l[i] } );
				break;
			default: throw new InvalidOperationException( "bad argument #1 to 'pairs' (table expected, got " + type( t ) + ")" );
		}
		return ret;
	}

	static void Timedpairs( Dictionary<string, Dictionary<string, object?>> functions )
	{
		if ( functions.Count == 0 ) return;

		var toremove = new List<string>();

		foreach ( var (name, data) in functions.ToArray() ) // pairs: an entry set to nil by a callback is not visited
		{
			if ( !functions.TryGetValue( name, out var live ) || !ReferenceEquals( live, data ) ) continue;
			var step = Convert.ToDouble( data["step"] );
			for ( var i = 1; i <= step; i++ )
			{
				data["currentindex"] = Convert.ToDouble( data["currentindex"] ) + 1; // increment index counter
				var currentindex = (int)Convert.ToDouble( data["currentindex"] );
				var lookup = data["lookup"] as List<Dictionary<string, object?>> ?? new();
				var args = (object?[])data["args"]!;
				if ( currentindex <= lookup.Count ) // If there are any more values..
				{
					var kv = lookup[currentindex - 1]; // Get the current key and value
					object? err = null;
					string? msg = null;
					try { err = ((TimedpairsCallback)data["callback"]!)( kv["key"], kv["value"], args ); } // DO EET
					catch ( Exception e ) { msg = e.Message; } // GAP: debug.traceback has no Lua stack to add

					if ( msg != null ) // oh noes
					{
						ErrorNoHalt( "Error in Timedpairs '" + name + "': " + msg );
						toremove.Add( name );
						break;
					}
					else if ( err is false ) // They returned false inside the function
					{
						toremove.Add( name );
						break;
					}
				}
				else // Out of keys. Entire table looped
				{
					if ( data["endcallback"] is TimedpairsCallback endcallback ) // If we had any end callback function
					{
						var kv = currentindex - 2 >= 0 && currentindex - 2 < lookup.Count ? lookup[currentindex - 2] : new(); // get previous key & value
						try { endcallback( kv.GetValueOrDefault( "key" ), kv.GetValueOrDefault( "value" ), args ); }
						catch ( Exception e ) { ErrorNoHalt( "Error in Timedpairs '" + name + "' (in end function): " + e.Message ); }
					}
					toremove.Add( name );
					break;
				}
			}
		}

		foreach ( var name in toremove ) // Remove all that were flagged for removal
		{
			functions.Remove( name );
		}
	}

	public static void Timedpairs( string name, object tab, double step, TimedpairsCallback callback, TimedpairsCallback? endcallback = null, params object?[] args )
	{
		Tp.functions[name] = TimedpairsEntry( tab, step, callback, endcallback, args );
	}

	static Dictionary<string, object?> TimedpairsEntry( object tab, double step, TimedpairsCallback callback, TimedpairsCallback? endcallback, object?[] args ) =>
		new() { ["lookup"] = TimedpairsCopy( tab ), ["step"] = step, ["currentindex"] = 0.0, ["callback"] = callback, ["endcallback"] = endcallback, ["args"] = args };

	/// <summary>calls the given function like simple timer, but isn't affected by game pausing.</summary>
	public static void Timedcall( Action<object?[]> callback, params object?[] args )
	{
		var dummytab = new List<object?> { true };
		Timedpairs( "Timedcall_" + Wire.Gates.G.Tostr( dummytab ), dummytab, 1, ( k, v, a ) => { callback( a ); return null; }, null, args );
	}

	/// <summary>The file level: the hook that walks the tables, per state.</summary>
	public static void LoadTimedpairs()
	{
		hook.Add( "Think", "WireLib_Timedpairs", _ => { Timedpairs( Tp.functions ); return null; } ); // Servers still uses Think.
	}

	/// <summary>The CLIENT branch of the file level.</summary>
	/// <remarks>GAP: nothing raises hook "PostRenderVGUI" in the shim yet (the client render loop of the engine layer), so the client table does not tick until it does.</remarks>
	public static void LoadTimedpairsClient()
	{
		hook.Add( "PostRenderVGUI", "WireLib_Timedpairs", _ => { Timedpairs( Tp.cl_functions ); return null; } ); // Doesn't get paused in single player. Can be important for vguis.
	}

	public static partial class Client
	{
		public static Dictionary<string, Dictionary<string, object?>> TimedpairsGetTable() => Tp.cl_functions;
		public static void TimedpairsStop( string name ) => Tp.cl_functions.Remove( name );
		public static void Timedpairs( string name, object tab, double step, TimedpairsCallback callback, TimedpairsCallback? endcallback = null, params object?[] args ) =>
			Tp.cl_functions[name] = TimedpairsEntry( tab, step, callback, endcallback, args );
		public static void Timedcall( Action<object?[]> callback, params object?[] args )
		{
			var dummytab = new List<object?> { true };
			Timedpairs( "Timedcall_" + Wire.Gates.G.Tostr( dummytab ), dummytab, 1, ( k, v, a ) => { callback( a ); return null; }, null, args );
		}
	}
}

}

namespace Wire.Gmod
{
public sealed partial class GmodWorld
{
	/// <summary>The `functions` tables of timedpairs.lua (server and client state) of this world.</summary>
	public Wire.TimedpairsState? TimedpairsState;
}
}

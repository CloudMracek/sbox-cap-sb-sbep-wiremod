using System;
using System.Collections.Generic;
using Wire.Gmod;

namespace Wire;

/// <summary>
/// GAP (typed device layer): the Lua hands ENT:Setup the positional values TOOL:GetConVars returns; the typed devices
/// (Entities/*.cs, ApplySettings) take them by name. <see cref="Names"/> is the Setup parameter list of each class, in the
/// order of the Lua's ENT:Setup(...); a trailing "#n" marks a parameter the Lua reads as a number (the convar strings are coerced,
/// as tonumber / math.Clamp do inside the Lua Setup). Values past the list are dropped, as a Lua function drops extra arguments.
/// Deleted per class once the entity is on the shim layer (it then gets the positional values through ENT:Setup).
/// </summary>
public static class WireToolArgs
{
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> Names = new();

	public static IReadOnlyDictionary<string, object> ToSettings( string? wireClass, object?[] args )
	{
		var d = new Dictionary<string, object>();
		if ( wireClass == null || !Names.TryGetValue( wireClass, out var names ) ) return d;
		for ( int i = 0; i < names.Length && i < args.Length; i++ )
		{
			var n = names[i];
			var v = args[i];
			if ( v == null ) continue;
			if ( n.EndsWith( "#n" ) )
			{
				n = n.Substring( 0, n.Length - 2 );
				if ( v is string s ) { if ( Lua.ToNumber( s ) is not { } num ) continue; v = num; }
				else if ( v is int iv ) v = (double)iv; // a Lua number is a double
			}
			d[n] = v;
		}
		return d;
	}
}

using System.Collections.Generic;

namespace Wire.Gmod;

// The calls the translated gmod_wire_hdd / gmod_wire_dhdd make on top of the shim.

public static partial class table
{
	/// <summary>table.maxn(t): the largest positive numeric key of the table (0 when there is none).</summary>
	public static double maxn( Dictionary<double, object?> t )
	{
		double size = 0;
		foreach ( var (k, v) in t ) if ( v != null && k > size ) size = k;
		return size;
	}
	/// <summary>table.maxn(t) of a list value (an array wire value): its last non-nil index.</summary>
	public static double maxn( List<object?> t )
	{
		double size = 0;
		for ( var i = 0; i < t.Count; i++ ) if ( t[i] != null ) size = i + 1;
		return size;
	}
}

public static partial class gmstring
{
	/// <summary>string.GetPathFromFilename(path): everything up to and including the last slash.</summary>
	public static string GetPathFromFilename( string path )
	{
		var i = path.LastIndexOfAny( new[] { '/', '\\' } );
		return i < 0 ? "" : path.Substring( 0, i + 1 );
	}
}

public static partial class gmstring
{
	/// <summary>string.Right(str, num) of lua/includes/extensions/string.lua: string.sub( str, -num ).</summary>
	public static string Right( string str, double num ) => Lua.Sub( str, -(int)num );
}

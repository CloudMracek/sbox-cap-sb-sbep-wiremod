using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Shim pieces of sources/spacebuild_sbep entities/gyropod_advanced and wireless_gyropod:
// table.Empty / table.sort / table.SortDesc, Vehicle:GetDriver, WireLib.CreateSpecialInputs / CreateSpecialOutputs.

public static partial class table
{
	/// <summary>table.Empty(t): every pair of the table is removed.</summary>
	public static void Empty( object? t )
	{
		if ( t is System.Collections.IDictionary d ) d.Clear();
		else if ( t is List<object?> l ) l.Clear();
	}

	/// <summary>table.sort(t) without a comparison function: the values in the order of Lua's `&lt;` (numbers by value, strings in byte order).</summary>
	public static void sort( List<object?> t )
	{
		var s = t.OrderBy( v => v, Comparer<object?>.Create( LessThan ) ).ToList();
		t.Clear();
		t.AddRange( s );
	}

	/// <summary>table.sort(t, comp): comp( a, b ) is true when a goes before b.</summary>
	public static void sort( List<object?> t, Func<object?, object?, bool> comp )
	{
		var s = t.OrderBy( v => v, Comparer<object?>.Create( ( a, b ) => comp( a, b ) ? -1 : comp( b, a ) ? 1 : 0 ) ).ToList();
		t.Clear();
		t.AddRange( s );
	}

	/// <summary>table.SortDesc(t) of GMod: table.sort( t, function( a, b ) return a &gt; b end ).</summary>
	public static void SortDesc( List<object?> t ) => sort( t, ( a, b ) => LessThan( b, a ) < 0 );

	/// <summary>Lua's `a &lt; b` as a comparison: numbers by value, strings in byte order; any other pair is the Lua error.</summary>
	internal static int LessThan( object? a, object? b )
	{
		if ( a is IConvertible && b is IConvertible && a is not string && b is not string )
			return Convert.ToDouble( a ).CompareTo( Convert.ToDouble( b ) );
		if ( a is string sa && b is string sb ) return string.CompareOrdinal( sa, sb );
		throw new InvalidOperationException( "attempt to compare " + Gmod.type( a ) + " with " + Gmod.type( b ) );
	}
}

public partial class Entity
{
	/// <summary>Vehicle:GetDriver(): the player in the driver's seat (nil for none). GAP: the engine layer's seat is GetPassenger( 0 ).</summary>
	public Entity? GetDriver() => GetPassenger( 0 );
}

public static partial class GmodConst
{
	/// <summary>IN_LEFT, IN_RIGHT, IN_WALK, IN_ZOOM (the bits of the usercmd buttons that the other shim files do not define).</summary>
	public const int IN_LEFT = 128, IN_RIGHT = 256, IN_WALK = 262144, IN_ZOOM = 524288;
}

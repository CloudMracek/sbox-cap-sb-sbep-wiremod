using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// table.sort( t, comp ) as LuaJIT runs it (lib_table.c, tab_sort / auxsort, the same in 2.0 and 2.1): a quicksort on the median of three,
// not stable, so equal rows end in the order this exact algorithm leaves them. An inconsistent comp raises
// "invalid order function for sorting" where LuaJIT's index checks catch it.

public static partial class table
{
	/// <summary>table.sort(t, comp) on a 1 based array of the Lua: t[i] is List[i - 1].</summary>
	public static void sort<T>( List<T> t, Func<T, T, bool> comp )
	{
		auxsort( t, 1, t.Count, comp );
	}

	static void set2<T>( List<T> t, int i, int j )
	{
		( t[i - 1], t[j - 1] ) = ( t[j - 1], t[i - 1] );
	}

	static void auxsort<T>( List<T> t, int l, int u, Func<T, T, bool> sort_comp )
	{
		while ( l < u )
		{ /* for tail recursion */
			int i, j;
			/* sort elements a[l], a[(l+u)/2] and a[u] */
			if ( sort_comp( t[u - 1], t[l - 1] ) ) /* a[u] < a[l]? */
				set2( t, l, u ); /* swap a[l] - a[u] */
			if ( u - l == 1 ) break; /* only 2 elements */
			i = ( l + u ) / 2;
			if ( sort_comp( t[i - 1], t[l - 1] ) ) /* a[i]<a[l]? */
				set2( t, i, l );
			else
			{
				if ( sort_comp( t[u - 1], t[i - 1] ) ) /* a[u]<a[i]? */
					set2( t, i, u );
			}
			if ( u - l == 2 ) break; /* only 3 elements */
			var P = t[i - 1]; /* Pivot */
			set2( t, i, u - 1 );
			/* a[l] <= P == a[u-1] <= a[u], only need to sort from l+1 to u-2 */
			i = l; j = u - 1;
			for ( ; ; )
			{ /* invariant: a[l..i] <= P <= a[j..u] */
				/* repeat ++i until a[i] >= P */
				while ( sort_comp( t[++i - 1], P ) )
				{
					if ( i >= u ) throw new LuaError( "invalid order function for sorting" );
				}
				/* repeat --j until a[j] <= P */
				while ( sort_comp( P, t[--j - 1] ) )
				{
					if ( j <= l ) throw new LuaError( "invalid order function for sorting" );
				}
				if ( j < i )
				{
					break;
				}
				set2( t, i, j );
			}
			set2( t, u - 1, i ); /* swap pivot (a[u-1]) with a[i] */
			/* a[l..i-1] <= a[i] == P <= a[i+1..u] */
			/* adjust so that smaller half is in [j..i] and larger one in [l..u] */
			if ( i - l < u - i )
			{
				j = l; i = i - 1; l = i + 2;
			}
			else
			{
				j = i + 1; i = u; u = j - 2;
			}
			auxsort( t, j, i, sort_comp ); /* call recursively the smaller one */
		} /* repeat the routine for the larger one */
	}

	// ---- garrysmod/lua/includes/extensions/table.lua: table.SortByMember and the sorted pairs functions ----
	// GAP: toKeyValues / getKeys walk pairs( tbl ), whose order in LuaJIT is the hash layout; here it is the order the C# table enumerates
	// (insertion order for a Dictionary). Only rows the comparison calls equal can end up differently.

	/// <summary>table.SortByMember( tab, memberName, bAsc ): <paramref name="member"/> reads tab[i][memberName]; a null entry is !istable.</summary>
	public static void SortByMember<T>( List<T> tab, Func<T, object?> member, bool bAsc = false )
	{
		bool TableMemberSort( T a, T b, bool bReverse )
		{
			// --
			// -- All this error checking kind of sucks, but really is needed
			// --
			if ( a == null ) return !bReverse;
			if ( b == null ) return bReverse;
			var am = member( a );
			var bm = member( b );
			if ( am is null or false ) return !bReverse;
			if ( bm is null or false ) return bReverse;

			if ( am is string sa )
			{
				if ( bReverse )
				{
					return LessThan( gmstring.lower( sa ), gmstring.lower( LuaString( bm ) ) ) < 0;
				}
				else
				{
					return LessThan( gmstring.lower( LuaString( bm ) ), gmstring.lower( sa ) ) < 0;
				}
			}

			if ( bReverse )
			{
				return LessThan( am, bm ) < 0;
			}
			else
			{
				return LessThan( bm, am ) < 0;
			}
		}

		sort( tab, ( a, b ) => TableMemberSort( a, b, bAsc ) );
	}

	/// <summary>v:lower() on a value that is not a string: Lua's error (numbers have no string methods here).</summary>
	static string LuaString( object? v ) => v as string ?? throw new LuaError( "attempt to index a " + Gmod.type( v ) + " value" );

	static List<KeyValuePair<K, V>> toKeyValues<K, V>( IEnumerable<KeyValuePair<K, V>> tbl )
	{
		var result = new List<KeyValuePair<K, V>>();

		foreach ( var kv in tbl )
		{
			result.Add( kv ); // table.insert( result, { key = k, val = v } )
		}

		return result;
	}

	/// <summary>SortedPairs( pTable, Desc ): the pairs in the order of the keys (Lua's &lt;; mixed key types are the Lua error).</summary>
	public static List<KeyValuePair<K, V>> SortedPairs<K, V>( IEnumerable<KeyValuePair<K, V>> pTable, bool Desc = false )
	{
		var keys = toKeyValues( pTable ); // getKeys( pTable ), each key with its pTable[ key ]

		if ( Desc )
		{
			sort( keys, ( a, b ) => LessThan( b.Key, a.Key ) < 0 ); // a > b
		}
		else
		{
			sort( keys, ( a, b ) => LessThan( a.Key, b.Key ) < 0 );
		}

		return keys;
	}

	/// <summary>SortedPairsByValue( pTable, Desc ).</summary>
	public static List<KeyValuePair<K, V>> SortedPairsByValue<K, V>( IEnumerable<KeyValuePair<K, V>> pTable, bool Desc = false )
	{
		var sortedTbl = toKeyValues( pTable );

		if ( Desc )
		{
			sort( sortedTbl, ( a, b ) => LessThan( b.Value, a.Value ) < 0 ); // a.val > b.val
		}
		else
		{
			sort( sortedTbl, ( a, b ) => LessThan( a.Value, b.Value ) < 0 );
		}

		return sortedTbl;
	}

	/// <summary>SortedPairsByMemberValue( pTable, pValueName, Desc ): <paramref name="member"/> reads v[ pValueName ].</summary>
	public static List<KeyValuePair<K, V>> SortedPairsByMemberValue<K, V>( IEnumerable<KeyValuePair<K, V>> pTable, Func<V, object?> member, bool Desc = false )
	{
		var sortedTbl = toKeyValues( pTable );

		// for k, v in pairs( sortedTbl ) do v.member = v.val[ pValueName ] end
		SortByMember( sortedTbl, kv => member( kv.Value ), !Desc );

		return sortedTbl;
	}
}

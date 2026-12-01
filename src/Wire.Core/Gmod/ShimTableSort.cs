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
}

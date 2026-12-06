using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Wire;

/// <summary>
/// A Lua table for the translated HL-ZASM compiler (wire/client/hlzasm). The compiler keeps its labels, code tree leaves, settings and
/// tokens in tables whose fields differ by use, so the C# keeps them as tables with the Lua field names: t["Type"], t[1], t[x] = nil.
/// Keys are strings, numbers (always held as double), booleans or tables (by reference). A nil value removes the key.
/// pairs() visits the array part 1..border first, then the other keys in insertion order (the order of the Lua hash part is unspecified).
/// </summary>
public sealed class LuaT : IEnumerable<KeyValuePair<object, object?>>
{
	readonly Dictionary<object, object?> d = new();
	readonly List<object> order = new();

	public LuaT() { }

	/// <summary>setmetatable(t, meta): only __index (a table or a function) is honoured.</summary>
	public LuaT? Meta;

	/// <summary>{ a, b, c }: an array constructor.</summary>
	public static LuaT Arr( params object?[] items )
	{
		var t = new LuaT();
		for ( var i = 0; i < items.Length; i++ ) t[i + 1] = items[i];
		return t;
	}

	static object Key( object k ) => k switch
	{
		int i => (double)i,
		long l => (double)l,
		float f => (double)f,
		_ => k,
	};

	public object? this[object key]
	{
		get => key == null ? null : d.TryGetValue( Key( key ), out var v ) ? v : null;
		set
		{
			var k = Key( key );
			if ( value is int i ) value = (double)i;
			if ( value == null )
			{
				if ( d.Remove( k ) ) order.Remove( k );
			}
			else
			{
				if ( !d.ContainsKey( k ) ) order.Add( k );
				d[k] = value;
			}
		}
	}

	/// <summary>#t: the border of the array part (the largest n with t[1]..t[n] all set).</summary>
	public int Len()
	{
		var n = 0;
		while ( d.ContainsKey( (double)( n + 1 ) ) ) n++;
		return n;
	}

	/// <summary>table.insert(t, v).</summary>
	public void Insert( object? v ) { if ( v != null ) this[Len() + 1] = v; }

	/// <summary>table.insert(t, pos, v).</summary>
	public void Insert( int pos, object? v )
	{
		var n = Len();
		if ( pos < 1 || pos > n + 1 ) throw new InvalidOperationException( "bad argument #2 to 'insert' (position out of bounds)" );
		for ( var i = n; i >= pos; i-- ) this[i + 1] = this[i];
		this[pos] = v;
	}

	/// <summary>table.remove(t, pos).</summary>
	public object? Remove( int pos )
	{
		var n = Len();
		if ( n == 0 && pos == 0 ) return null;
		if ( pos < 1 || pos > n + 1 ) return null;
		var v = this[pos];
		for ( var i = pos; i < n; i++ ) this[i] = this[i + 1];
		if ( pos <= n ) this[n] = null;
		return v;
	}

	/// <summary>table.remove(t): the last element.</summary>
	public object? Remove() { var n = Len(); return n == 0 ? null : Remove( n ); }

	/// <summary>pairs(t).</summary>
	public IEnumerable<KeyValuePair<object, object?>> Pairs()
	{
		var n = Len();
		for ( var i = 1; i <= n; i++ ) yield return new( (double)i, d[(double)i] );
		foreach ( var k in order.ToArray() )
		{
			if ( k is double dk && dk >= 1 && dk <= n && dk == Math.Floor( dk ) ) continue;
			if ( d.TryGetValue( k, out var v ) ) yield return new( k, v );
		}
	}

	/// <summary>ipairs(t).</summary>
	public IEnumerable<(int Index, object? Value)> IPairs()
	{
		for ( var i = 1; d.TryGetValue( (double)i, out var v ); i++ ) yield return (i, v);
	}

	public IEnumerator<KeyValuePair<object, object?>> GetEnumerator() => Pairs().GetEnumerator();
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public bool Has( object key ) => d.ContainsKey( Key( key ) );
}

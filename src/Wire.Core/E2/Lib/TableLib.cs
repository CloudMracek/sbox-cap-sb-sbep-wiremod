using System;
using System.Collections.Generic;
using System.Text;
using G = Wire.Gates.G;

namespace Wire.E2.Lib;

/// <summary>
/// core/table.lua (with WireLib.E2Table's Unset / Remove). The n part is a <see cref="Dictionary{TKey,TValue}"/>:
/// pairs() visits positive integer keys ascending, then the other keys in insertion order (Lua's hash order is not
/// reproducible); #t is LuaJIT's unbound_search border of a hash-only table; table.insert / table.remove follow
/// LuaJIT 2.0's C versions over that border.
/// </summary>
public static class TableLib
{
	const double Opcost = 1.0 / 3;
	const double TableInitCost = Opcost * 3;

	static E2Table T( object? v ) => (E2Table)v!;
	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;

	static readonly HashSet<string> Tbls = new() { "r", "t", "xgt" };
	static readonly HashSet<string> BlockedTypes = new() { "xgt" };
	static readonly HashSet<string> IOTableTypes = new() { "r", "t", "v", "xv2", "xv4", "a", "q" };

	// ---- Lua table emulation over the n part ----

	/// <summary>Lua number keys: -0 is 0; NaN cannot be a key.</summary>
	static double Key( double k )
	{
		if ( double.IsNaN( k ) ) throw new E2InternalException( "table index is NaN" );
		return k == 0 ? 0 : k;
	}

	static void RawSet<TV>( Dictionary<double, TV> t, double k, TV? v ) where TV : class
	{
		if ( v == null ) { if ( !double.IsNaN( k ) ) t.Remove( k == 0 ? 0 : k ); return; }
		t[Key( k )] = v;
	}

	static TV? RawGet<TV>( Dictionary<double, TV> t, double k ) where TV : class => t.TryGetValue( k == 0 ? 0 : k, out var v ) ? v : null;

	/// <summary>pairs(t) order over a number-keyed part (a snapshot).</summary>
	public static List<double> Keys<TV>( Dictionary<double, TV> t )
	{
		var ints = new List<double>();
		var rest = new List<double>();
		foreach ( var k in t.Keys )
		{
			if ( k >= 1 && k == Math.Floor( k ) && k < 2147483648.0 ) ints.Add( k );
			else rest.Add( k );
		}
		ints.Sort();
		ints.AddRange( rest );
		return ints;
	}

	/// <summary>#t: lj_tab_len for a table without an array part (unbound_search(t, 0)).</summary>
	public static int Border<TV>( Dictionary<double, TV> t )
	{
		long i = 0, j = 1;
		while ( t.ContainsKey( j ) )
		{
			i = j;
			j *= 2;
			if ( j > int.MaxValue - 2 )
			{
				i = 1;
				while ( t.ContainsKey( i ) ) i++;
				return (int)(i - 1);
			}
		}
		while ( j - i > 1 )
		{
			long m = (i + j) / 2;
			if ( t.ContainsKey( m ) ) i = m; else j = m;
		}
		return (int)i;
	}

	/// <summary>table.remove(t, pos): the removed value (nil when nothing was removed).</summary>
	static TV? LuaRemove<TV>( Dictionary<double, TV> t, double? pos ) where TV : class
	{
		int e = Border( t );
		int p = pos is double d ? Lua.ToInt( d ) : e;
		if ( !(1 <= p && p <= e) ) return null;
		var old = RawGet( t, p );
		for ( ; p < e; p++ ) RawSet( t, p, RawGet( t, p + 1 ) );
		t.Remove( e );
		return old;
	}

	/// <summary>table.insert(t, pos, v)</summary>
	static void LuaInsert<TV>( Dictionary<double, TV> t, double pos, TV v ) where TV : class
	{
		// lj_lib_checkint(2^31) wraps to INT_MIN and LuaJIT would shift ~2^31 slots; store at the key instead
		if ( pos >= 2147483648.0 ) { RawSet( t, pos, v ); return; }
		int n = Lua.ToInt( pos );
		long i = Border( t ) + 1L;
		for ( ; i > n; i-- ) RawSet( t, i, RawGet( t, i - 1 ) );
		RawSet( t, n, v );
	}

	/// <summary>E2Table:Unset(key) for a number key: the type id it had (nil if absent).</summary>
	static string? UnsetN( E2Table t, double key )
	{
		var typeid = RawGet( t.NTypes, key );
		if ( typeid != null )
		{
			RawSet<object>( t.N, key, null );
			RawSet<string>( t.NTypes, key, null );
			t.Size--;
		}
		return typeid;
	}

	static string? UnsetS( E2Table t, string key )
	{
		if ( !t.STypes.TryGetValue( key, out var typeid ) ) return null;
		t.S.Remove( key );
		t.STypes.Remove( key );
		t.Size--;
		return typeid;
	}

	/// <summary>E2Table:Remove(key) for a number key.</summary>
	static string? RemoveN( E2Table t, double key )
	{
		var typeid = RawGet( t.NTypes, key );
		if ( typeid != null )
		{
			if ( LuaRemove( t.NTypes, key ) != null ) LuaRemove( t.N, key );
			else
			{
				RawSet<object>( t.N, key, null );
				RawSet<string>( t.NTypes, key, null );
			}
			t.Size--;
		}
		return typeid;
	}

	// ---- perf ----

	static double NumPerfCheck( E2Context self, double size )
	{
		var prf = self.Prf + size * Opcost;
		if ( prf > E2Quota.TickQuota ) throw self.ForceThrow( "perf" );
		self.Prf = prf;
		return prf;
	}

	static int TablePerfCheck( E2Context self, E2Table tbl )
	{
		NumPerfCheck( self, tbl.Size );
		return tbl.Size;
	}

	static E2Table DeepCopy( E2Context self, E2Table tbl, Dictionary<E2Table, E2Table>? lookup = null )
	{
		int size = tbl.Size;
		var prf = self.Prf + size * Opcost;
		if ( lookup == null ) lookup = new( ReferenceEqualityComparer.Instance );
		else prf += TableInitCost;
		if ( prf > E2Quota.TickQuota ) throw self.ForceThrow( "perf" );
		self.Prf = prf;

		var ret = new E2Table { Size = size };
		lookup[tbl] = ret;

		foreach ( var k in Keys( tbl.NTypes ) )
		{
			var v = tbl.NTypes[k];
			ret.NTypes[k] = v;
			var x = RawGet( tbl.N, k );
			RawSet( ret.N, k, CopyValue( self, v, x, lookup, prf ) );
		}
		foreach ( var (k, v) in new List<KeyValuePair<string, string>>( tbl.STypes ) )
		{
			ret.STypes[k] = v;
			tbl.S.TryGetValue( k, out var x );
			if ( CopyValue( self, v, x, lookup, prf ) is { } c ) ret.S[k] = c; else ret.S.Remove( k );
		}
		// The collectgarbage("count") memory charge (prf += KiB * 20) has no counterpart here.
		return ret;
	}

	static object? CopyValue( E2Context self, string typeid, object? x, Dictionary<E2Table, E2Table> lookup, double prf )
	{
		if ( typeid == "t" )
		{
			var tbl2 = T( x );
			return lookup.TryGetValue( tbl2, out var looked ) ? looked : DeepCopy( self, tbl2, lookup );
		}
		if ( typeid == "r" )
		{
			var arr2 = (List<object?>)x!;
			int len = arr2.Count;
			self.Prf += TableInitCost + Opcost * len;
			if ( prf > E2Quota.TickQuota ) throw self.ForceThrow( "perf" ); // the stale local, as upstream
			return new List<object?>( arr2 );
		}
		return x;
	}

	static E2Table ShallowCopy( E2Context self, E2Table tbl )
	{
		int size = TablePerfCheck( self, tbl );
		var ret = new E2Table { Size = size };
		foreach ( var k in Keys( tbl.NTypes ) )
		{
			ret.NTypes[k] = tbl.NTypes[k];
			RawSet( ret.N, k, RawGet( tbl.N, k ) );
		}
		foreach ( var (k, v) in tbl.STypes )
		{
			ret.STypes[k] = v;
			if ( tbl.S.TryGetValue( k, out var x ) ) ret.S[k] = x;
		}
		return ret;
	}

	// ---- tostrings ----

	static string Num( double d ) => Lua.Num( d );

	/// <summary>table.concat(t, sep) of a Lua sequence (strings and numbers only).</summary>
	static string LuaConcat( IReadOnlyList<object?> t, string sep )
	{
		var sb = new StringBuilder();
		for ( int i = 0; i < t.Count; i++ )
		{
			if ( i > 0 ) sb.Append( sep );
			sb.Append( t[i] switch
			{
				double d => Num( d ),
				string s => s,
				_ => throw new E2InternalException( "invalid value (at index " + (i + 1) + ") in table for 'concat'" ),
			} );
		}
		return sb.ToString();
	}

	static string TostringsTable( object? v ) => v switch
	{
		List<object?> l => "[" + LuaConcat( l, "," ) + "]",
		double[] d => "[" + LuaConcat( Array.ConvertAll( d, x => (object?)x ), "," ) + "]",
		_ => "[]", // E2 tables and lambdas have no array part
	};

	static string Vector( object? v ) => v switch
	{
		Vec3 x => "[" + Num( x.X ) + "," + Num( x.Y ) + "," + Num( x.Z ) + "]",
		Ang a => "[" + Num( a.P ) + "," + Num( a.Y ) + "," + Num( a.R ) + "]",
		_ => throw new E2InternalException( "attempt to index a nil value" ),
	};

	static string VectorN( object? v, int n )
	{
		var d = (double[])v!;
		var sb = new StringBuilder( "[" );
		for ( int i = 0; i < n; i++ )
		{
			if ( i > 0 ) sb.Append( ',' );
			// ("%s"):format(nil) is an error
			if ( i >= d.Length ) throw new E2InternalException( "bad argument #" + (i + 1) + " to 'format' (string expected, got no value)" );
			sb.Append( Num( d[i] ) );
		}
		return sb.Append( ']' ).ToString();
	}

	/// <summary>tostrings[type(v)]: null when the Lua type has no entry.</summary>
	static Func<object?, string>? TostringsFor( object? v ) => v switch
	{
		double or string or WireEntityRef or IWireEntity => ArrayLib.Tostring,
		null => _ => "(null)",
		Vec3 => Vector,
		List<object?> or double[] or E2Table or E2Lambda => TostringsTable,
		_ => null,
	};

	/// <summary>type(v) for the values E2 stores.</summary>
	static string LuaType( object? v ) => v switch
	{
		null => "nil",
		double => "number",
		string => "string",
		Vec3 => "Vector",
		Ang => "Angle",
		WireEntityRef or IWireEntity => "Entity",
		bool => "boolean",
		_ => "table",
	};

	static Func<object?, string>? TostringTypeid( string? typeid ) => typeid switch
	{
		"c" => _ => "COMPLEX", // formatPort.COMPLEX: complex.lua registers its format after table.lua loads
		"q" => _ => "QUATERNION",
		"b" or "e" or "xwl" or "xrd" or "n" or "r" or "t" or "f" => ArrayLib.Tostring,
		"s" => v => (string)v!,
		"xm4" or "m" or "xm2" => TostringsTable,
		"v" or "a" => Vector,
		"xv2" => v => VectorN( v, 2 ),
		"xv4" => v => VectorN( v, 4 ),
		_ => null,
	};

	static string KeyStr( object k ) => k is double d ? Num( d ) : (string)k;

	const string Aborted = "\n- Aborted to prevent lag -";

	static bool CheckAbort( List<string> ret, double cost, double? abortafter )
	{
		if ( abortafter is double a && cost > a )
		{
			if ( ret.Count == 0 || ret[^1] != Aborted ) ret.Add( Aborted );
			return true;
		}
		return false;
	}

	static (string, double) NormalTableTostring( List<object?> tbl, int indenting, double? abortafter, double cost )
	{
		var ret = new List<string>();
		for ( int i = 0; i < tbl.Count; i++ )
		{
			var v = tbl[i];
			if ( v == null ) continue;
			var f = TostringsFor( v ) ?? ArrayLib.Tostring;
			ret.Add( new string( '\t', indenting ) + Num( i + 1 ) + "\t=\t" + f( v ) + "\n" );
			cost += 1;
			if ( CheckAbort( ret, cost, abortafter ) ) return (string.Concat( ret ), cost);
		}
		return (string.Concat( ret ), cost);
	}

	static (string, double) VarTostring( object k, object? v, string? typeid, int indenting, HashSet<object> printed, double? abortafter, double cost )
	{
		string ret;
		cost += 1;
		var tabs = new string( '\t', Math.Max( indenting, 0 ) );
		if ( typeid == "t" && v != null && !printed.Contains( v ) )
		{
			printed.Add( v );
			ret = tabs + KeyStr( k ) + ":\n";
			var (ret2, cost2) = TableTostring( T( v ), indenting + 2, printed, abortafter, cost );
			ret += ret2;
			cost += cost2;
		}
		else if ( typeid == "r" && v != null && !printed.Contains( v ) )
		{
			printed.Add( v );
			ret = tabs + KeyStr( k ) + ":\n";
			var (ret2, cost2) = NormalTableTostring( (List<object?>)v, indenting + 2, abortafter, cost );
			ret += ret2;
			cost = cost2;
		}
		else
		{
			var f = TostringTypeid( typeid ) ?? ArrayLib.Tostring;
			ret = tabs + KeyStr( k ) + "\t=\t" + f( v ) + "\n";
		}
		return (ret, cost + ret.Length * 0.05);
	}

	static (string, double) TableTostring( E2Table tbl, int indenting, HashSet<object> printed, double? abortafter, double cost )
	{
		var ret = new List<string>();
		foreach ( var k in Keys( tbl.N ) )
		{
			if ( CheckAbort( ret, cost, abortafter ) ) return (string.Concat( ret ), cost);
			var (ret2, cost2) = VarTostring( k, RawGet( tbl.N, k ), RawGet( tbl.NTypes, k ), indenting, printed, abortafter, cost );
			ret.Add( ret2 );
			cost = cost2;
		}
		foreach ( var (k, v) in new List<KeyValuePair<string, object>>( tbl.S ) )
		{
			if ( CheckAbort( ret, cost, abortafter ) ) return (string.Concat( ret ), cost);
			var (ret2, cost2) = VarTostring( k, v, tbl.STypes.GetValueOrDefault( k ), indenting, printed, abortafter, cost );
			ret.Add( ret2 );
			cost = cost2;
		}
		return (string.Concat( ret ), cost);
	}

	static IGamePlayer? Owner( E2Context self ) => self.Player is IGamePlayer p && p.IsValid ? p : null;

	static object? Input( E2Context? ctx, object? input ) => input is E2Table t && t.Size != 0 ? t : new E2Table();

	/// <summary>The local concat(self, tab, delimeter, startindex, endindex) helper over this.n.</summary>
	static string Concat( E2Context self, Dictionary<double, object> tab, string delimiter, double? startindex, double? endindex )
	{
		int len = Border( tab );
		double start = startindex ?? 1;
		if ( start > len ) return "";
		double end = G.Clamp( endindex ?? len, start, len );
		NumPerfCheck( self, end - start );
		var sb = new StringBuilder();
		bool first = true;
		for ( double i = start; i <= end; i++ )
		{
			if ( !first ) sb.Append( delimiter );
			first = false;
			sb.Append( ArrayLib.Tostring( RawGet( tab, i ) ) );
		}
		return sb.ToString();
	}

	public static void Register( E2Registry r )
	{
		r.RegisterType( "table", "t", () => new E2Table(), Input, null, v => v is not E2Table );

		r.SetCost( 1 );
		r.Def( "number operator_is(table this)", ( s, a, t ) => T( a[0] ).Size > 0 ? 1.0 : 0.0 );

		r.SetCost( 1 );
		r.Def( "table table(...tbl)", ( s, a, t ) =>
		{
			NumPerfCheck( s, a.Length );
			var ret = new E2Table();
			if ( a.Length == 0 ) return ret;
			int size = 0;
			for ( int i = 0; i < a.Length && a[i] != null; i++ )
			{
				var tid = t[i];
				if ( BlockedTypes.Contains( tid ) )
					s.Throw<object?>( "Type '" + (r.TypeById( tid )?.Name ?? tid) + "' is not allowed inside of a table", null );
				else
				{
					size++;
					ret.N[i + 1] = a[i]!;
					ret.NTypes[i + 1] = tid;
				}
			}
			ret.Size = size;
			return ret;
		} );

		r.SetCost( 3 );
		r.Def( "void table:clear()", ( s, a, t ) =>
		{
			var tbl = T( a[0] );
			tbl.N.Clear(); tbl.NTypes.Clear(); tbl.S.Clear(); tbl.STypes.Clear();
			tbl.Size = 0;
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "number table:count()", ( s, a, t ) => (double)T( a[0] ).Size );

		r.SetCost( 3 );
		r.Def( "number table:ncount()", ( s, a, t ) => (double)Border( T( a[0] ).N ) );

		r.SetCost( 1 );
		r.Def( "number table:exists( index )", ( s, a, t ) => RawGet( T( a[0] ).N, N( a[1] ) ) != null ? 1.0 : 0.0 );
		r.Def( "number table:exists( string index )", ( s, a, t ) => T( a[0] ).S.ContainsKey( S( a[1] ) ) ? 1.0 : 0.0 );

		r.SetCost( 5 );
		r.Def( "void printTable( table tbl )", ( s, a, t ) =>
		{
			var ply = Owner( s );
			if ( ply == null ) return null;
			var tbl = T( a[0] );
			if ( tbl.Size > 200 )
			{
				ply.ChatPrint( "Table has more than 200 (" + tbl.Size + ") elements. PrintTable cancelled to prevent lag" );
				return null;
			}
			var printed = new HashSet<object>( ReferenceEqualityComparer.Instance ) { tbl };
			var (ret, cost) = TableTostring( tbl, 0, printed, 200, 0 );
			s.Prf += cost;
			foreach ( var str in ret.Split( '\n' ) )
			{
				if ( str.Length == 0 ) continue;
				if ( str.Length > 250 )
				{
					s.Prf += 100;
					ply.ChatPrint( "PrintTable attempted to print too much. PrintTable was cancelled to prevent lag" );
					return null;
				}
				ply.ChatPrint( str );
			}
			return null;
		} );

		r.SetCost( 5 );
		r.Def( "table table:flip()", ( s, a, t ) =>
		{
			var self = T( a[0] );
			var ret = new E2Table();
			foreach ( var k in Keys( self.N ) )
			{
				if ( RawGet( self.NTypes, k ) == "s" )
				{
					var v = S( self.N[k] );
					ret.S[v] = k;
					ret.STypes[v] = "n";
				}
			}
			foreach ( var (k, v) in self.S )
			{
				if ( self.STypes.GetValueOrDefault( k ) == "n" )
				{
					var key = N( v );
					RawSet( ret.N, key, k );
					RawSet( ret.NTypes, key, "s" );
				}
			}
			s.Prf += self.Size * Opcost;
			return ret;
		} );

		r.Def( "table table:typeids()", ( s, a, t ) =>
		{
			var self = T( a[0] );
			int size = TablePerfCheck( s, self );
			var ret = new E2Table { Size = size };
			foreach ( var k in Keys( self.NTypes ) )
			{
				ret.N[k] = self.NTypes[k];
				ret.NTypes[k] = "s";
			}
			foreach ( var (k, v) in self.STypes )
			{
				ret.S[k] = v;
				ret.STypes[k] = "s";
			}
			return ret;
		} );

		E2Fn removeS = ( s, a, t ) =>
		{
			var self = T( a[0] );
			if ( self.S.Count == 0 ) return 0.0;
			if ( UnsetS( self, S( a[1] ) ) != null )
			{
				s.GlobalScope.Vclk.Add( self );
				return 1.0;
			}
			return 0.0;
		};

		r.Def( "number table:remove( number index )", ( s, a, t ) =>
		{
			var self = T( a[0] );
			if ( Border( self.N ) == 0 ) return 0.0;
			if ( RemoveN( self, N( a[1] ) ) != null )
			{
				s.GlobalScope.Vclk.Add( self );
				return 1.0;
			}
			return 0.0;
		} );

		r.Def( "number table:remove( string index )", removeS );

		r.Def( "number table:unset( index )", ( s, a, t ) =>
		{
			var self = T( a[0] );
			if ( UnsetN( self, N( a[1] ) ) != null )
			{
				s.GlobalScope.Vclk.Remove( self ); // vclk[this] = exists, an undefined global (nil)
				return 1.0;
			}
			return 0.0;
		} );

		r.Def( "number table:unset( string index ) = e2function number table:remove( string index )", removeS );

		r.Def( "table table:clipToTypeid( string typeid )", ( s, a, t ) =>
		{
			var self = T( a[0] );
			var typeid = S( a[1] );
			TablePerfCheck( s, self );
			var ret = new E2Table();
			int retSize = 0;
			foreach ( var k in Keys( self.N ) )
			{
				if ( RawGet( self.NTypes, k ) == typeid )
				{
					int n = retSize + 1;
					ret.N[n] = self.N[k];
					ret.NTypes[n] = typeid;
					retSize++;
				}
			}
			foreach ( var (k, v) in self.S )
			{
				if ( self.STypes.GetValueOrDefault( k ) == typeid )
				{
					ret.S[k] = v;
					ret.STypes[k] = typeid;
					retSize++;
				}
			}
			ret.Size = retSize;
			return ret;
		} );

		r.Def( "table table:clipFromTypeid( string typeid )", ( s, a, t ) =>
		{
			var self = T( a[0] );
			var typeid = S( a[1] );
			TablePerfCheck( s, self );
			var ret = new E2Table();
			foreach ( var k in Keys( self.N ) )
			{
				var ty = RawGet( self.NTypes, k );
				if ( ty != typeid )
				{
					var v = self.N[k];
					// prf_clone is not defined anywhere
					if ( LuaType( v ) == "table" ) throw new E2InternalException( "attempt to call global 'prf_clone' (a nil value)" );
					ret.N[k] = v;
					RawSet( ret.NTypes, k, ty );
					ret.Size++;
				}
			}
			foreach ( var (k, v) in self.S )
			{
				var ty = self.STypes.GetValueOrDefault( k );
				if ( ty != typeid )
				{
					if ( LuaType( v ) == "table" ) throw new E2InternalException( "attempt to call global 'prf_clone' (a nil value)" );
					ret.S[k] = v;
					if ( ty != null ) ret.STypes[k] = ty; else ret.STypes.Remove( k );
					ret.Size++;
				}
			}
			return ret;
		} );

		r.SetCost( 10 );
		r.Def( "table table:clone()", ( s, a, t ) => DeepCopy( s, T( a[0] ) ) );
		r.Def( "table table:copy()", ( s, a, t ) => ShallowCopy( s, T( a[0] ) ) );

		r.SetCost( 1 );
		r.Def( "string table:id()", ( s, a, t ) => G.Tostr( a[0] ) );

		r.SetCost( 5 );
		r.Def( "string table:toString()", ( s, a, t ) =>
		{
			var self = T( a[0] );
			var printed = new HashSet<object>( ReferenceEqualityComparer.Instance ) { self };
			var (ret, cost) = TableTostring( self, 0, printed, 4000, 0 );
			s.Prf += cost * Opcost;
			if ( s.Prf > E2Quota.TickQuota ) throw s.ForceThrow( "perf" );
			return ret;
		} );

		r.Def( "table table:add( table rv2 )", ( s, a, t ) =>
		{
			E2Table self = T( a[0] ), rv2 = T( a[1] );
			TablePerfCheck( s, rv2 );
			var ret = ShallowCopy( s, self );
			int size = ret.Size;
			int count = Border( ret.N );
			foreach ( var k in Keys( rv2.N ) )
			{
				var id = RawGet( rv2.NTypes, k );
				if ( id == null || !BlockedTypes.Contains( id ) )
				{
					count++;
					size++;
					ret.N[count] = rv2.N[k];
					RawSet( ret.NTypes, count, id );
				}
			}
			foreach ( var (k, v) in rv2.S )
			{
				if ( !ret.S.ContainsKey( k ) )
				{
					var id = rv2.STypes.GetValueOrDefault( k );
					if ( id == null || !BlockedTypes.Contains( id ) )
					{
						size++;
						ret.S[k] = v;
						if ( id != null ) ret.STypes[k] = id; else ret.STypes.Remove( k );
					}
				}
			}
			ret.Size = size;
			return ret;
		} );

		r.Def( "table table:merge( table rv2 )", ( s, a, t ) =>
		{
			E2Table self = T( a[0] ), rv2 = T( a[1] );
			TablePerfCheck( s, rv2 );
			var ret = ShallowCopy( s, self );
			int size = ret.Size;
			foreach ( var k in Keys( rv2.N ) )
			{
				var id = RawGet( rv2.NTypes, k );
				if ( id == null || !BlockedTypes.Contains( id ) )
				{
					if ( !ret.N.ContainsKey( k ) ) size++;
					ret.N[k] = rv2.N[k];
					RawSet( ret.NTypes, k, id );
				}
			}
			foreach ( var (k, v) in rv2.S )
			{
				var id = rv2.STypes.GetValueOrDefault( k );
				if ( id == null || !BlockedTypes.Contains( id ) )
				{
					if ( !ret.S.ContainsKey( k ) ) size++;
					ret.S[k] = v;
					if ( id != null ) ret.STypes[k] = id; else ret.STypes.Remove( k );
				}
			}
			ret.Size = size;
			return ret;
		} );

		r.Def( "table table:difference( table rv2 )", ( s, a, t ) =>
		{
			E2Table self = T( a[0] ), rv2 = T( a[1] );
			TablePerfCheck( s, self );
			var ret = new E2Table();
			int size = 0;
			foreach ( var k in Keys( self.N ) )
			{
				if ( !rv2.N.ContainsKey( k ) )
				{
					size++;
					ret.N[size] = self.N[k];
					RawSet( ret.NTypes, size, RawGet( self.NTypes, k ) );
				}
			}
			foreach ( var (k, v) in self.S )
			{
				if ( !rv2.S.ContainsKey( k ) )
				{
					size++;
					ret.S[k] = v;
					if ( self.STypes.TryGetValue( k, out var ty ) ) ret.STypes[k] = ty;
				}
			}
			ret.Size = size;
			return ret;
		} );

		r.Def( "table table:intersect( table rv2 )", ( s, a, t ) =>
		{
			E2Table self = T( a[0] ), rv2 = T( a[1] );
			TablePerfCheck( s, self );
			var ret = new E2Table();
			double cost = 0;
			int size = 0;
			foreach ( var k in Keys( self.N ) )
			{
				cost++;
				if ( rv2.N.ContainsKey( k ) )
				{
					size++;
					ret.N[size] = self.N[k];
					RawSet( ret.NTypes, size, RawGet( self.NTypes, k ) );
				}
			}
			foreach ( var (k, v) in self.S )
			{
				cost++;
				if ( rv2.S.ContainsKey( k ) )
				{
					size++;
					ret.S[k] = v;
					if ( self.STypes.TryGetValue( k, out var ty ) ) ret.STypes[k] = ty;
				}
			}
			s.Prf += cost * Opcost;
			ret.Size = size;
			return ret;
		} );

		r.SetCost( 3 );
		r.Def( "number table:pop()", ( s, a, t ) =>
		{
			var self = T( a[0] );
			int n = Border( self.N );
			if ( n == 0 ) return 0.0;
			self.N.Remove( n );
			self.NTypes.Remove( n );
			self.Size--;
			s.GlobalScope.Vclk.Add( self );
			return 1.0;
		} );

		r.Def( "number table:shift()", ( s, a, t ) =>
		{
			var self = T( a[0] );
			var result = LuaRemove( self.N, 1 ) != null ? 1.0 : 0.0;
			LuaRemove( self.NTypes, 1 );
			self.Size--;
			s.GlobalScope.Vclk.Add( self );
			return result;
		} );

		r.SetCost( 5 );
		r.Def( "number table:min()", ( s, a, t ) => Extreme( s, T( a[0] ), false ).Value );
		r.Def( "number table:max()", ( s, a, t ) => Extreme( s, T( a[0] ), true ).Value );
		r.Def( "number table:maxIndex()", ( s, a, t ) => Extreme( s, T( a[0] ), true ).Index );
		r.Def( "number table:minIndex()", ( s, a, t ) => Extreme( s, T( a[0] ), false ).Index );

		r.Def( "array table:typeidsArray()", ( s, a, t ) =>
		{
			var self = T( a[0] );
			if ( self.N.Count == 0 ) return new List<object?>();
			TablePerfCheck( s, self );
			var ret = new List<object?>();
			for ( int i = 1; self.NTypes.TryGetValue( i, out var v ); i++ ) ret.Add( v );
			return ret;
		} );

		r.Def( "array table:toArray()", ( s, a, t ) =>
		{
			var self = T( a[0] );
			if ( self.N.Count == 0 ) return new List<object?>();
			TablePerfCheck( s, self );
			var ret = new List<object?>();
			foreach ( var k in Keys( self.N ) )
			{
				var id = RawGet( self.NTypes, k );
				if ( id == null || !Tbls.Contains( id ) ) E2Compiler.ArraySet( ret, k, self.N[k] );
			}
			return ret;
		} );

		r.SetCost( 20 );
		r.Def( "table findToTable()", ( s, a, t ) =>
		{
			var ret = new E2Table();
			// find.lua's construct hook sets data.findlist = {}; without find.lua it stays empty
			if ( s.Data.GetValueOrDefault( "findlist" ) is List<object?> list )
			{
				for ( int k = 1; k <= list.Count && list[k - 1] != null; k++ )
				{
					ret.N[k] = list[k - 1]!;
					ret.NTypes[k] = "e";
					ret.Size = k;
				}
			}
			return ret;
		} );

		r.SetCost( 1 );
		r.Def( "string table:concat()", ( s, a, t ) => Concat( s, T( a[0] ).N, "", null, null ) );
		r.Def( "string table:concat(string delimiter)", ( s, a, t ) => Concat( s, T( a[0] ).N, S( a[1] ), null, null ) );
		r.Def( "string table:concat(string delimiter, startindex)", ( s, a, t ) => Concat( s, T( a[0] ).N, S( a[1] ), N( a[2] ), null ) );
		r.Def( "string table:concat(string delimiter, startindex, endindex)", ( s, a, t ) => Concat( s, T( a[0] ).N, S( a[1] ), N( a[2] ), N( a[3] ) ) );
		r.Def( "string table:concat(startindex)", ( s, a, t ) => Concat( s, T( a[0] ).N, "", N( a[1] ), null ) );
		r.Def( "string table:concat(startindex,endindex)", ( s, a, t ) => Concat( s, T( a[0] ).N, "", N( a[1] ), N( a[2] ) ) );

		r.SetCost( 5 );
		r.Def( "table invert(array arr)", ( s, a, t ) =>
		{
			var arr = (List<object?>)a[0]!;
			NumPerfCheck( s, arr.Count );
			var ret = new E2Table();
			int size = 0;
			for ( int i = 0; i < arr.Count && arr[i] != null; i++ )
			{
				var v = arr[i];
				var f = TostringsFor( v );
				if ( f != null )
				{
					var key = f( v );
					ret.S[key] = (double)(i + 1);
					ret.STypes[key] = "n";
					size++;
				}
				else Owner( s )?.ChatPrint( "E2: invert(R): Invalid type (" + LuaType( v ) + ") in array. Ignored." );
			}
			ret.Size = size;
			return ret;
		} );

		r.Def( "table invert(table tbl)", ( s, a, t ) =>
		{
			var tbl = T( a[0] );
			TablePerfCheck( s, tbl );
			var ret = new E2Table();
			int size = 0;
			foreach ( var i in Keys( tbl.N ) )
			{
				var typeid = RawGet( tbl.NTypes, i );
				var f = TostringTypeid( typeid );
				if ( f != null )
				{
					var key = f( tbl.N[i] );
					ret.S[key] = i;
					ret.STypes[key] = "n";
					size++;
				}
				else Owner( s )?.ChatPrint( "E2: invert(T): Invalid type (" + (typeid ?? throw new E2InternalException( "attempt to concatenate local 'typeid' (a nil value)" )) + ") in table. Ignored." );
			}
			foreach ( var (i, v) in tbl.S )
			{
				var typeid = tbl.STypes.GetValueOrDefault( i );
				var f = TostringTypeid( typeid );
				if ( f != null )
				{
					var key = f( v );
					ret.S[key] = i;
					ret.STypes[key] = "s";
					size++;
				}
				else Owner( s )?.ChatPrint( "E2: invert(T): Invalid type (" + (typeid ?? throw new E2InternalException( "attempt to concatenate local 'typeid' (a nil value)" )) + ") in table. Ignored." );
			}
			ret.Size = size;
			return ret;
		} );

		r.Def( "array table:keys()", ( s, a, t ) =>
		{
			var self = T( a[0] );
			TablePerfCheck( s, self );
			var ret = new List<object?>();
			foreach ( var k in Keys( self.N ) ) ret.Add( k );
			foreach ( var k in self.S.Keys ) ret.Add( k );
			return ret;
		} );

		r.Def( "array table:values()", ( s, a, t ) =>
		{
			var self = T( a[0] );
			TablePerfCheck( s, self );
			var ret = new List<object?>();
			foreach ( var k in Keys( self.N ) )
			{
				var id = RawGet( self.NTypes, k );
				if ( id == null || !Tbls.Contains( id ) ) ret.Add( self.N[k] );
			}
			foreach ( var (k, v) in self.S )
			{
				var id = self.STypes.GetValueOrDefault( k );
				if ( id == null || !Tbls.Contains( id ) ) ret.Add( v );
			}
			return ret;
		} );

		// "lookup" stuff: propagates in-place changes of tables/arrays to the variables (outputs) holding them
		r.RegisterCallback( "postexecute", self =>
		{
			var scope = self.GlobalScope;
			var vclk = scope.Vclk;
			var lookup = scope.Lookup;
			if ( lookup == null ) return null;
			foreach ( var (value, varnames) in new List<KeyValuePair<object, HashSet<string>>>( lookup ) )
			{
				bool clk = vclk.Contains( value );
				bool stillAssigned = false;
				foreach ( var varname in new List<string>( varnames ) )
				{
					if ( ReferenceEquals( value, scope.Get( varname ) ) )
					{
						if ( clk ) vclk.Add( varname );
						stillAssigned = true;
					}
					else varnames.Remove( varname );
				}
				if ( !stillAssigned ) lookup.Remove( value );
				if ( varnames.Count == 0 ) lookup.Remove( value );
			}
			return null;
		} );

		r.RegisterCallback( "construct", self =>
		{
			var scope = self.GlobalScope;
			var lookup = new Dictionary<object, HashSet<string>>( ReferenceEqualityComparer.Instance );
			scope.Lookup = lookup;
			var outports = self.Entity?.Directives?.Outputs.Lookup;
			if ( outports == null ) return null;
			foreach ( var (k, v) in new List<KeyValuePair<string, object?>>( scope ) )
			{
				if ( v != null && outports.TryGetValue( k, out var datatype ) && datatype != null && IOTableTypes.Contains( datatype ) )
				{
					if ( !lookup.TryGetValue( v, out var set ) ) lookup[v] = set = new HashSet<string>();
					set.Add( k );
				}
			}
			return null;
		} );
	}

	static (double Value, double Index) Extreme( E2Context s, E2Table self, bool max )
	{
		if ( self.N.Count == 0 ) return (0, 0);
		TablePerfCheck( s, self );
		double? best = null;
		double index = 0;
		foreach ( var k in Keys( self.N ) )
		{
			if ( RawGet( self.NTypes, k ) != "n" ) continue;
			var v = N( self.N[k] );
			if ( best == null || (max ? v > best.Value : v < best.Value) ) { best = v; index = k; }
		}
		return (best ?? 0, index);
	}

	/// <summary>The "postinit" loop: t[key, type] indexing, remove/push/pop/insert/unshift&lt;Type&gt; and foreach.</summary>
	public static void PostInit( E2Registry r )
	{
		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			if ( BlockedTypes.Contains( id ) ) continue;
			var def = type.Default;
			var typecheck = type.TypeCheck;

			r.SetCost( 3 );

			if ( typecheck != null )
			{
				r.RegisterOperator( "indexget", "ts" + id, id, ( s, a, t ) =>
				{
					var tbl = T( a[0] );
					var key = S( a[1] );
					if ( !tbl.S.TryGetValue( key, out var v ) || tbl.STypes.GetValueOrDefault( key ) != id ) return def();
					if ( typecheck( v ) ) return def();
					return v;
				} );
				r.RegisterOperator( "indexget", "tn" + id, id, ( s, a, t ) =>
				{
					var tbl = T( a[0] );
					var key = N( a[1] );
					var v = RawGet( tbl.N, key );
					if ( v == null || RawGet( tbl.NTypes, key ) != id ) return def();
					if ( typecheck( v ) ) return def();
					return v;
				}, 2 );
			}
			else
			{
				r.RegisterOperator( "indexget", "ts" + id, id, ( s, a, t ) =>
				{
					var tbl = T( a[0] );
					var key = S( a[1] );
					if ( !tbl.S.TryGetValue( key, out var v ) || tbl.STypes.GetValueOrDefault( key ) != id ) return def();
					return v;
				}, 1 );
				r.RegisterOperator( "indexget", "tn" + id, id, ( s, a, t ) =>
				{
					var tbl = T( a[0] );
					var key = N( a[1] );
					var v = RawGet( tbl.N, key );
					if ( v == null || RawGet( tbl.NTypes, key ) != id ) return def();
					return v;
				}, 1 );
			}

			r.RegisterOperator( "indexset", "ts" + id, "", ( s, a, t ) =>
			{
				var tbl = T( a[0] );
				var key = S( a[1] );
				var value = a[2];
				bool had = tbl.S.ContainsKey( key );
				if ( !had && value != null ) tbl.Size++;
				else if ( had && value == null ) tbl.Size--;
				if ( value != null ) tbl.S[key] = value; else tbl.S.Remove( key );
				tbl.STypes[key] = id;
				s.GlobalScope.Vclk.Add( tbl );
				return null;
			} );

			r.RegisterOperator( "indexset", "tn" + id, "", ( s, a, t ) =>
			{
				var tbl = T( a[0] );
				var key = N( a[1] );
				var value = a[2];
				bool had = RawGet( tbl.N, key ) != null;
				if ( !had && value != null ) tbl.Size++;
				else if ( had && value == null ) tbl.Size--;
				RawSet( tbl.N, key, value );
				RawSet( tbl.NTypes, key, id );
				s.GlobalScope.Vclk.Add( tbl );
				return null;
			} );

			r.SetCost( 8 );

			object? RemoveFunc( E2Context self, E2Table? rv1, object? rv2, bool numidx )
			{
				if ( rv1 == null || rv2 == null ) return def();
				if ( numidx )
				{
					var k = N( rv2 );
					var ret = RawGet( rv1.N, k );
					if ( ret == null || RawGet( rv1.NTypes, k ) != id ) return def();
					if ( k < 1 )
					{
						RawSet<object>( rv1.N, k, null );
						RawSet<string>( rv1.NTypes, k, null );
					}
					else
					{
						LuaRemove( rv1.N, k );
						LuaRemove( rv1.NTypes, k );
					}
					rv1.Size--;
					self.GlobalScope.Vclk.Add( rv1 );
					return ret;
				}
				else
				{
					var k = S( rv2 );
					if ( !rv1.S.TryGetValue( k, out var ret ) || rv1.STypes.GetValueOrDefault( k ) != id ) return def();
					rv1.S.Remove( k );
					rv1.STypes.Remove( k );
					self.GlobalScope.Vclk.Add( rv1 );
					rv1.Size--;
					return ret;
				}
			}

			var name = ArrayLibUpperfirst( type.Name );
			if ( name == "Normal" ) name = "Number";

			r.RegisterFunction( "remove" + name, "t:s", id, ( s, a, t ) => RemoveFunc( s, T( a[0] ), a[1], false ) );
			r.RegisterFunction( "remove" + name, "t:n", id, ( s, a, t ) => RemoveFunc( s, T( a[0] ), a[1], true ) );

			r.SetCost( 10 );

			r.RegisterFunction( "push" + name, "t:" + id, "", ( s, a, t ) =>
			{
				var rv1 = T( a[0] );
				var rv2 = a[1];
				if ( rv2 == null ) return null;
				int n = Border( rv1.N ) + 1;
				rv1.Size++;
				rv1.N[n] = rv2;
				rv1.NTypes[n] = id;
				s.GlobalScope.Vclk.Add( rv1 );
				return rv2;
			} );

			r.RegisterFunction( "pop" + name, "t:", id, ( s, a, t ) =>
			{
				var rv1 = T( a[0] );
				return RemoveFunc( s, rv1, (double)Border( rv1.N ), true );
			} );

			r.RegisterFunction( "insert" + name, "t:n" + id, "", ( s, a, t ) =>
			{
				var rv1 = T( a[0] );
				var rv2 = N( a[1] );
				var rv3 = a[2];
				if ( rv3 == null ) return null;
				if ( rv2 < 0 ) return s.Throw<object?>( "Insert key cannot be negative!", null );
				if ( rv2 > 2147483648.0 ) return s.Throw<object?>( "Insert key too large!", null );
				rv1.Size++;
				LuaInsert( rv1.N, rv2, rv3 );
				LuaInsert( rv1.NTypes, rv2, id );
				s.GlobalScope.Vclk.Add( rv1 );
				return rv3;
			} );

			r.RegisterFunction( "unshift" + name, "t:" + id, "", ( s, a, t ) =>
			{
				var rv1 = T( a[0] );
				var rv2 = a[1];
				if ( rv2 == null ) return null;
				rv1.Size++;
				LuaInsert( rv1.N, 1, rv2 );
				LuaInsert( rv1.NTypes, 1, id );
				s.GlobalScope.Vclk.Add( rv1 );
				return rv2;
			} );

			r.SetCost( 0 );

			r.RegisterOperator( "iter", "s" + id + "=t", "", ( s, a, t ) => IterS( T( a[0] ), id ) );
			r.RegisterOperator( "iter", "n" + id + "=t", "", ( s, a, t ) => IterN( T( a[0] ), id ) );
		}
	}

	static string ArrayLibUpperfirst( string word ) => Lua.Upper( Lua.Sub( word, 1, 1 ) ) + Lua.Lower( Lua.Sub( word, 2 ) );

	/// <summary>next() over tbl.n, skipping entries of other types (keys snapshotted, values read live).</summary>
	static IEnumerable<(object? Key, object? Value)> IterN( E2Table tbl, string id )
	{
		foreach ( var k in Keys( tbl.N ) )
		{
			var v = RawGet( tbl.N, k );
			if ( v == null || RawGet( tbl.NTypes, k ) != id ) continue;
			yield return (k, v);
		}
	}

	static IEnumerable<(object? Key, object? Value)> IterS( E2Table tbl, string id )
	{
		foreach ( var k in new List<string>( tbl.S.Keys ) )
		{
			if ( !tbl.S.TryGetValue( k, out var v ) || tbl.STypes.GetValueOrDefault( k ) != id ) continue;
			yield return (k, v);
		}
	}
}

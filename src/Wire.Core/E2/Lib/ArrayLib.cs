using System;
using System.Collections.Generic;
using System.Text;
using G = Wire.Gates.G;

namespace Wire.E2.Lib;

/// <summary>
/// core/array.lua. An E2 array is a Lua sequence; here a <see cref="List{T}"/> where index i + 1 is list[i],
/// holes are null and trailing nils are trimmed, so #array is the list's count (a valid border of the Lua table,
/// though LuaJIT may pick a smaller one when the array has holes). Keys that are not integers in 1 .. 2^24 are
/// not stored (upstream they land in the hash part, invisible to # and ipairs but readable by exact key).
/// table.insert / table.remove follow LuaJIT 2.0's C versions (positions truncated to int32).
/// </summary>
public static class ArrayLib
{
	static List<object?> L( object? v ) => (List<object?>)v!;
	static double N( object? v ) => (double)v!;

	/// <summary>tostring(v), with E2 lambdas' __tostring.</summary>
	public static string Tostring( object? v ) => v is E2Lambda l ? l.ToString() : G.Tostr( v );

	/// <summary>tonumber(v) for a Lua value.</summary>
	public static double? ToNumber( object? v ) => v switch
	{
		double d => d,
		string s => Lua.ToNumber( s ),
		_ => null,
	};

	/// <summary>t[k] (raw get with a number key).</summary>
	public static object? Get( List<object?> a, double k ) => k >= 1 && k <= a.Count && k == Math.Floor( k ) ? a[(int)k - 1] : null;

	/// <summary>t[k] = v; Lua raises for a NaN key.</summary>
	public static void Set( List<object?> a, double k, object? v )
	{
		if ( double.IsNaN( k ) ) throw new E2InternalException( "table index is NaN" );
		E2Compiler.ArraySet( a, k, v );
	}

	static void Trim( List<object?> a )
	{
		while ( a.Count > 0 && a[^1] == null ) a.RemoveAt( a.Count - 1 );
	}

	/// <summary>table.remove(t, pos): (false, nil) when nothing was removed (no return value).</summary>
	public static (bool Removed, object? Value) Remove( List<object?> a, double? pos = null )
	{
		int e = a.Count;
		int p = pos is double d ? Lua.ToInt( d ) : e;
		if ( !(1 <= p && p <= e) ) return (false, null);
		var old = a[p - 1];
		a.RemoveAt( p - 1 );
		Trim( a );
		return (true, old);
	}

	/// <summary>table.insert(t, pos, v)</summary>
	public static void Insert( List<object?> a, double pos, object? v )
	{
		int n = Lua.ToInt( pos ), i = a.Count + 1;
		if ( i > n )
		{
			if ( n >= 1 ) a.Insert( n - 1, v );
			else if ( a.Count > 0 ) a.Insert( 0, null ); // t[1] = t[0] (nil here); v goes to t[n], outside the sequence
			Trim( a );
			return;
		}
		Set( a, n, v );
	}

	/// <summary>The input serializer: a copy, prf += #input / 3.</summary>
	static object? Input( E2Context? ctx, object? input )
	{
		var src = input as List<object?> ?? new List<object?>();
		if ( ctx != null ) ctx.Prf += src.Count / 3.0;
		return new List<object?>( src );
	}

	static string Upperfirst( string word ) => Lua.Upper( Lua.Sub( word, 1, 1 ) ) + Lua.Lower( Lua.Sub( word, 2 ) );

	public static void Register( E2Registry r )
	{
		r.RegisterType( "array", "r", () => new List<object?>(), Input, null, v => v is not List<object?> );

		r.SetCost( 1 );
		r.Def( "array array(...args)", ( s, a, t ) =>
		{
			s.Prf += a.Length * (1.0 / 4);
			return new List<object?>( a );
		} );

		r.Def( "number operator_is(array this)", ( s, a, t ) => 1.0 );

		r.SetCost( 2 );
		r.Def( "number array:pop()", ( s, a, t ) =>
		{
			var arr = L( a[0] );
			var (_, v) = Remove( arr );
			s.GlobalScope.Vclk.Add( arr );
			return v != null ? 1.0 : 0.0;
		} );

		r.SetCost( 3 );
		r.Def( "number array:shift()", ( s, a, t ) =>
		{
			var arr = L( a[0] );
			var (_, v) = Remove( arr, 1 );
			s.GlobalScope.Vclk.Add( arr );
			return v != null ? 1.0 : 0.0;
		} );

		r.SetCost( 2 );
		r.Def( "number array:remove( index )", ( s, a, t ) =>
		{
			var arr = L( a[0] );
			var (_, v) = Remove( arr, N( a[1] ) );
			s.GlobalScope.Vclk.Add( arr );
			return v != null ? 1.0 : 0.0;
		} );

		r.Def( "number array:unset( index )", ( s, a, t ) =>
		{
			var arr = L( a[0] );
			var k = N( a[1] );
			if ( Get( arr, k ) == null ) return 0.0;
			Set( arr, k, null );
			s.GlobalScope.Vclk.Add( arr );
			return 1.0;
		} );

		r.SetCost( 1 );
		r.Def( "number array:exists( index )", ( s, a, t ) => Get( L( a[0] ), N( a[1] ) ) != null ? 1.0 : 0.0 );

		r.SetCost( 3 );
		r.Def( "number array:count()", ( s, a, t ) => (double)L( a[0] ).Count );

		r.SetCost( 1 );
		r.Def( "void array:clear()", ( s, a, t ) =>
		{
			var arr = L( a[0] );
			s.Prf += arr.Count / 3.0;
			arr.Clear();
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "array array:clone()", ( s, a, t ) =>
		{
			var arr = L( a[0] );
			s.Prf += arr.Count / 3.0;
			return new List<object?>( arr );
		} );

		r.SetCost( 1 );
		r.Def( "number array:sum()", ( s, a, t ) =>
		{
			double ret = 0, indexes = 0;
			foreach ( var v in L( a[0] ) )
			{
				if ( v == null ) continue;
				indexes++;
				ret += ToNumber( v ) ?? 0;
			}
			s.Prf += indexes / 2;
			return ret;
		} );

		r.SetCost( 1 );
		r.Def( "number array:average()", ( s, a, t ) =>
		{
			double ret = 0, indexes = 0;
			foreach ( var v in L( a[0] ) )
			{
				if ( v == null ) continue;
				indexes++;
				ret += ToNumber( v ) ?? 0;
			}
			s.Prf += indexes / 2;
			return ret / indexes;
		} );

		r.SetCost( 1 );
		r.Def( "number array:min()", ( s, a, t ) => Extreme( s, L( a[0] ), false ).Num );
		r.SetCost( 1 );
		r.Def( "number array:minIndex()", ( s, a, t ) => Extreme( s, L( a[0] ), false ).Index );
		r.SetCost( 1 );
		r.Def( "number array:max()", ( s, a, t ) => Extreme( s, L( a[0] ), true ).Num );
		r.SetCost( 1 );
		r.Def( "number array:maxIndex()", ( s, a, t ) => Extreme( s, L( a[0] ), true ).Index );

		r.SetCost( 1 );
		r.Def( "string array:concat()", ( s, a, t ) =>
		{
			var arr = L( a[0] ); s.Prf += arr.Count / 3.0;
			return Concat( arr, null, null, null );
		} );
		r.Def( "string array:concat(string delimiter)", ( s, a, t ) =>
		{
			var arr = L( a[0] ); s.Prf += arr.Count / 3.0;
			return Concat( arr, (string)a[1]!, null, null );
		} );
		r.Def( "string array:concat(string delimiter, startindex)", ( s, a, t ) =>
		{
			var arr = L( a[0] ); s.Prf += arr.Count / 3.0;
			return Concat( arr, (string)a[1]!, N( a[2] ), null );
		} );
		r.Def( "string array:concat(string delimiter, startindex, endindex)", ( s, a, t ) =>
		{
			var arr = L( a[0] ); s.Prf += arr.Count / 3.0;
			return Concat( arr, (string)a[1]!, N( a[2] ), N( a[3] ) );
		} );
		// concat(this, "", startindex, endindex) with endindex an undefined global (nil)
		r.Def( "string array:concat(startindex)", ( s, a, t ) =>
		{
			var arr = L( a[0] ); s.Prf += arr.Count / 3.0;
			return Concat( arr, "", N( a[1] ), null );
		} );
		r.Def( "string array:concat(startindex,endindex)", ( s, a, t ) =>
		{
			var arr = L( a[0] ); s.Prf += arr.Count / 3.0;
			return Concat( arr, "", N( a[1] ), N( a[2] ) );
		} );

		r.SetCost( 1 );
		r.Def( "string array:id()", ( s, a, t ) => G.Tostr( a[0] ) );

		r.SetCost( 1 );
		r.Def( "array array:add( array other )", ( s, a, t ) =>
		{
			List<object?> self = L( a[0] ), other = L( a[1] );
			if ( self.Count == 0 && other.Count == 0 ) return new List<object?>();
			var ret = new List<object?>( self );
			// ret[#ret + 1] = other[i]: nil holes of other are skipped
			foreach ( var v in other ) if ( v != null ) ret.Add( v );
			s.Prf += ret.Count / 3.0;
			return ret;
		} );

		r.SetCost( 1 );
		r.Def( "array array:merge( array other )", ( s, a, t ) =>
		{
			List<object?> self = L( a[0] ), other = L( a[1] );
			if ( self.Count == 0 && other.Count == 0 ) return new List<object?>();
			var ret = new List<object?>();
			int n = Math.Max( self.Count, other.Count );
			for ( int i = 0; i < n; i++ ) ret.Add( (i < other.Count ? other[i] : null) ?? (i < self.Count ? self[i] : null) );
			Trim( ret );
			s.Prf += ret.Count / 3.0;
			return ret;
		} );

		r.SetCost( 2 );
		E2Fn toString = ( s, a, t ) =>
		{
			var arr = L( a[0] );
			int len = arr.Count;
			s.Prf += len;
			if ( s.Prf > E2Quota.TickQuota ) throw E2RuntimeException.Str( "perf" );
			var buf = new string[len];
			for ( int i = 0; i < len; i++ )
			{
				var val = arr[i];
				buf[i] = val switch
				{
					Vec3 v => G.Fmt( "vec(%g,%g,%g)", v.X, v.Y, v.Z ),
					Ang an => G.Fmt( "ang(%g,%g,%g)", an.P, an.Y, an.R ),
					string str => G.Quote( str ),
					_ => Tostring( val ),
				};
			}
			return "array(" + string.Join( ", ", buf ) + ")";
		};
		r.Def( "string toString(array array)", toString );
		r.Def( "string array:toString() = e2function string toString(array array)", toString );
	}

	static (double Num, double Index) Extreme( E2Context s, List<object?> arr, bool max )
	{
		double? num = null, index = null;
		double indexes = 0;
		for ( int i = 0; i < arr.Count; i++ )
		{
			var v = arr[i];
			if ( v == null ) continue;
			indexes++;
			var val = ToNumber( v ) ?? 0;
			if ( num == null || (max ? val > num.Value : val < num.Value) ) { num = val; index = i + 1; }
		}
		s.Prf += indexes / 2;
		return (num ?? 0, index ?? 0);
	}

	/// <summary>The local concat(tab, delimeter, startindex, endindex) helper.</summary>
	static string Concat( List<object?> tab, string? delimiter, double? startindex, double? endindex )
	{
		int len = tab.Count;
		double start = startindex ?? 1;
		if ( start > len ) return "";
		double end = G.Clamp( endindex ?? len, start, len );
		var sb = new StringBuilder();
		bool first = true;
		for ( double i = start; i <= end; i++ )
		{
			if ( !first ) sb.Append( delimiter ?? "" );
			first = false;
			sb.Append( Tostring( Get( tab, i ) ) );
		}
		return sb.ToString();
	}

	/// <summary>The "postinit" loop: per-type indexing, getters/setters, push/insert/pop/unshift/shift/remove, indexOf and foreach.</summary>
	public static void PostInit( E2Registry r )
	{
		var noLegacy = new E2Attrs { Legacy = false };
		var deprecated = new E2Attrs { Legacy = false, Deprecated = true };

		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			if ( id is "t" or "r" or "xgt" ) continue;
			var name = Lua.Lower( type.Name );
			if ( name == "normal" ) name = "number";
			var upper = Upperfirst( name );
			var def = type.Default;
			Func<object?, bool> typecheck = type.TypeCheck ?? (v => v == null);

			r.SetCost( 1 );

			object? Getter( E2Context self, List<object?>? array, double? index, bool doremove )
			{
				if ( array == null || index == null ) return def();
				object? ret;
				if ( doremove )
				{
					ret = Remove( array, index.Value ).Value;
					self.GlobalScope.Vclk.Add( array );
				}
				else ret = Get( array, Math.Floor( index.Value ) );
				if ( typecheck( ret ) ) return def();
				return ret;
			}

			r.RegisterOperator( "indexget", "rn" + id, id, ( s, a, t ) =>
			{
				var ret = Get( L( a[0] ), Math.Floor( N( a[1] ) ) );
				return typecheck( ret ) ? def() : ret;
			} );

			r.SetCost( 5 );

			r.RegisterFunction( name, "r:n", id, ( s, a, t ) => Getter( s, L( a[0] ), N( a[1] ), false ), attrs: deprecated );

			object? Setter( E2Context self, List<object?>? array, double? index, object? value, bool doinsert )
			{
				if ( array == null || index == null ) return def();
				if ( typecheck( value ) ) return def();
				if ( doinsert )
				{
					if ( index > 2147483648.0 || index < 0 ) return def();
					Insert( array, index.Value, value );
				}
				else Set( array, Math.Floor( index.Value ), value );
				self.GlobalScope.Vclk.Add( array );
				return value;
			}

			r.RegisterOperator( "indexset", "rn" + id, id, ( s, a, t ) =>
			{
				if ( typecheck( a[2] ) ) return def();
				var array = L( a[0] );
				Set( array, Math.Floor( N( a[1] ) ), a[2] );
				s.GlobalScope.Vclk.Add( array );
				return null;
			}, 2 );

			r.RegisterFunction( "set" + upper, "r:n" + id, id, ( s, a, t ) => Setter( s, L( a[0] ), N( a[1] ), a[2], false ), attrs: deprecated );

			r.SetCost( 7 );

			r.RegisterFunction( "push" + upper, "r:" + id, id, ( s, a, t ) => { var arr = L( a[0] ); return Setter( s, arr, arr.Count + 1, a[1], false ); }, attrs: noLegacy );
			r.RegisterFunction( "insert" + upper, "r:n" + id, id, ( s, a, t ) => Setter( s, L( a[0] ), N( a[1] ), a[2], true ), attrs: noLegacy );
			r.RegisterFunction( "pop" + upper, "r:", id, ( s, a, t ) => { var arr = L( a[0] ); return Getter( s, arr, arr.Count, true ); }, attrs: noLegacy );
			r.RegisterFunction( "unshift" + upper, "r:" + id, id, ( s, a, t ) => Setter( s, L( a[0] ), 1, a[1], true ), attrs: noLegacy );
			r.RegisterFunction( "shift" + upper, "r:", id, ( s, a, t ) => Getter( s, L( a[0] ), 1, true ), attrs: noLegacy );
			r.RegisterFunction( "remove" + upper, "r:n", id, ( s, a, t ) => Getter( s, L( a[0] ), N( a[1] ), true ), attrs: noLegacy );

			// indexOf: with the type's == operator when there is one, plain Lua == otherwise
			var eqFn = r.GetFunction( "op:eq(" + id + id + ")" );
			E2Fn indexOf;
			if ( eqFn != null )
			{
				var eq = eqFn.Op!;
				var eqTypes = new[] { id, id };
				indexOf = ( s, a, t ) =>
				{
					var arr = L( a[0] );
					var val = a[1];
					int l = arr.Count;
					for ( int i = 1; i <= l; i++ )
					{
						var v = arr[i - 1];
						if ( !(typecheck( v ) || typecheck( val )) && (double)eq( s, new[] { v, val }, eqTypes )! != 0 )
						{
							s.Prf += i;
							return (double)i;
						}
					}
					s.Prf += l;
					return 0.0;
				};
			}
			else indexOf = ( s, a, t ) =>
			{
				var arr = L( a[0] );
				var val = a[1];
				int l = arr.Count;
				for ( int i = 1; i <= l; i++ )
				{
					if ( E2Compiler.LuaEquals( arr[i - 1], val ) )
					{
						s.Prf += i;
						return (double)i;
					}
				}
				s.Prf += l;
				return 0.0;
			};
			r.RegisterFunction( "indexOf", "r:" + id, "n", indexOf, null, new[] { "value" }, noLegacy );

			r.SetCost( 0 );

			r.RegisterOperator( "iter", "n" + id + "=r", "", ( s, a, t ) => Iter( L( a[0] ), typecheck ) );
		}
	}

	/// <summary>The array foreach iterator: keys 1, 2, ... while the value has the loop's type (read live).</summary>
	static IEnumerable<(object? Key, object? Value)> Iter( List<object?> array, Func<object?, bool> typecheck )
	{
		for ( int i = 1; ; i++ )
		{
			var v = i <= array.Count ? array[i - 1] : null;
			if ( typecheck( v ) ) yield break;
			yield return ((double)i, v);
		}
	}
}

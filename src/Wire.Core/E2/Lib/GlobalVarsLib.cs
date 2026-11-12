using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.E2.Lib;

/// <summary>A gtable: the Lua table behind gTable(), keys are type id .. index.</summary>
public sealed class GTable
{
	public Dictionary<string, object> Values { get; } = new();
}

/// <summary>
/// core/globalvars.lua. The file-local gvars table is server-global, kept per <see cref="WireWorld"/>
/// (<see cref="WireWorld.Globals"/>). gvars[uid] / gvars.shared / gvars.safe are keyed by group name (string) or
/// by the gTableSafe hash (number), as Lua keeps "1" and 1 apart.
/// </summary>
public static class GlobalVarsLib
{
	const string File = "entities/gmod_wire_expression2/core/globalvars.lua:";

	sealed class Store
	{
		public Dictionary<string, Dictionary<object, GTable>> Users = new();
		public Dictionary<object, GTable> Shared = new();
		public Dictionary<object, GTable> Safe = new();
	}

	/// <summary>self.data.gvars of the deprecated group functions.</summary>
	sealed class ChipData
	{
		public string Group = "default";
		public double Shared;
	}

	/// <summary>Contexts without a chip (no world) share this one.</summary>
	static readonly Store Fallback = new();

	static Store StoreOf( E2Context s )
	{
		var world = s.Entity?.World;
		if ( world == null ) return Fallback;
		if ( !world.Globals.TryGetValue( "gvars", out var st ) ) world.Globals["gvars"] = st = new Store();
		return (Store)st;
	}

	/// <summary>hook "Wire_EmergencyRamClear": gvars = {} (chips error until they are constructed again).</summary>
	public static void EmergencyRamClear( WireWorld world ) => world.Globals["gvars"] = new Store();

	/// <summary>self.uid = IsValid(self.player) and self.player:UniqueID() or "World"; UniqueID is util.CRC("gm_"..SteamID().."_gm").</summary>
	public static string Uid( E2Context s ) =>
		s.Player is IGamePlayer p && p.IsValid ? Hashes.Crc( "gm_" + p.SteamID() + "_gm" ) : "World";

	static Exception LuaErr( int line, string msg ) => new E2InternalException( File + line + ": " + msg );

	/// <summary>gvars[self.uid], erroring like `gvars[self.uid][x]` when it is nil.</summary>
	static Dictionary<object, GTable> User( E2Context s, int line ) =>
		StoreOf( s ).Users.GetValueOrDefault( Uid( s ) ) ?? throw LuaErr( line, "attempt to index field '?' (a nil value)" );

	static Dictionary<object, GTable> UserPairs( E2Context s, int line ) =>
		StoreOf( s ).Users.GetValueOrDefault( Uid( s ) ) ?? throw LuaErr( line, "bad argument #1 to 'pairs' (table expected, got nil)" );

	static GTable GetOrCreate( Dictionary<object, GTable> d, object key )
	{
		if ( !d.TryGetValue( key, out var g ) ) d[key] = g = new GTable();
		return g;
	}

	static GTable GT( object? v ) => (GTable)v!;
	static string S( object? v ) => (string)v!;
	static double N( object? v ) => (double)v!;

	static ChipData Data( E2Context s ) => (ChipData)s.Data["gvars"]!;

	static string Upperfirst( string word ) => Lua.Upper( Lua.Sub( word, 1, 1 ) ) + Lua.Lower( Lua.Sub( word, 2 ) );

	/// <summary>string.Left(k, #prefix) == prefix</summary>
	static bool HasPrefix( string k, string prefix ) => Lua.Sub( k, 1, prefix.Length ) == prefix;

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "gtable", true );
		r.RegisterType( "gtable", "xgt", () => new GTable(),
			inputSerialize: ( s, v ) => { s?.Entity?.Error( "You may not input a gtable." ); return null; },
			outputSerialize: ( s, v ) => { s?.Entity?.Error( "You may not output a gtable." ); return null; },
			typeCheck: v => v is not GTable );

		r.SetCost( 1 );

		r.Def( "number operator_is(gtable this)", ( s, a, t ) => a[0] is GTable ? 1.0 : 0.0 );

		r.SetCost( 1 );

		r.Def( "gtable gTable( string groupname )", ( s, a, t ) => GetOrCreate( User( s, 45 ), S( a[0] ) ) );

		r.Def( "gtable gTable( string groupname, number shared )", ( s, a, t ) =>
		{
			if ( N( a[1] ) == 0 ) return GetOrCreate( User( s, 51 ), S( a[0] ) );
			return GetOrCreate( StoreOf( s ).Shared, S( a[0] ) );
		} );

		r.Def( "gtable gTableSafe( number shared )", ( s, a, t ) =>
		{
			var buffer = s.Entity?.Original ?? "";
			s.Prf += System.Text.Encoding.UTF8.GetByteCount( buffer ) / 10.0;
			object hash = (double)Hashes.Crc32( buffer );
			if ( N( a[0] ) == 0 ) return GetOrCreate( User( s, 63 ), hash );
			return GetOrCreate( StoreOf( s ).Safe, hash );
		} );

		r.SetCost( 5 );

		r.Def( "void gRemoveAll()", ( s, a, t ) =>
		{
			var user = UserPairs( s, 75 );
			foreach ( var k in new List<object>( user.Keys ) )
			{
				s.Prf += 0.3;
				var v = user[k];
				foreach ( var k2 in new List<string>( v.Values.Keys ) )
				{
					s.Prf += 0.3;
					v.Values.Remove( k2 );
				}
				user.Remove( k );
			}
			return null;
		} );

		r.Def( "void gtable:clear()", ( s, a, t ) =>
		{
			var g = GT( a[0] );
			foreach ( var k in new List<string>( g.Values.Keys ) )
			{
				g.Values.Remove( k );
				s.Prf += 0.3;
			}
			return null;
		} );

		r.Def( "number gtable:count()", ( s, a, t ) =>
		{
			double ret = GT( a[0] ).Values.Count;
			s.Prf += ret / 3;
			return ret;
		} );

		r.Def( "table gtable:toTable()", ( s, a, t ) =>
		{
			var ret = new E2Table();
			foreach ( var (k, v) in new List<KeyValuePair<string, object>>( GT( a[0] ).Values ) )
			{
				if ( s.Prf > E2Quota.TickQuota ) throw E2RuntimeException.Str( "perf" );
				string typeid = Lua.Sub( k, 1, 1 ), index = Lua.Sub( k, 2 );
				if ( typeid == "x" )
				{
					typeid = Lua.Sub( k, 1, 3 );
					index = Lua.Sub( k, 4 );
				}
				ret.S[index] = v;
				ret.STypes[index] = typeid;
				ret.Size++;
				s.Prf += 3;
			}
			return ret;
		} );

		// Deprecated group management.
		r.SetCost( 1 );

		r.Def( "void gSetGroup( string groupname )", ( s, a, t ) => { Data( s ).Group = S( a[0] ); return null; }, "[deprecated]" );
		r.Def( "string gGetGroup()", ( s, a, t ) => Data( s ).Group, "[deprecated]" );
		r.Def( "void gShare( number share )", ( s, a, t ) => { Data( s ).Shared = G.Clamp( N( a[0] ), 0, 1 ); return null; }, "[deprecated]" );
		r.Def( "number gGetShare()", ( s, a, t ) => Data( s ).Shared, "[deprecated]" );
		r.Def( "void gResetGroup()", ( s, a, t ) => { Data( s ).Group = "default"; return null; }, "[deprecated]" );

		r.RegisterCallback( "construct", s =>
		{
			s.Data["gvars"] = new ChipData();
			var users = StoreOf( s ).Users;
			var uid = Uid( s );
			if ( !users.ContainsKey( uid ) ) users[uid] = new();
			return null;
		} );
	}

	public static void PostInit( E2Registry r )
	{
		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			if ( id == "xgt" ) continue;
			var k = type.Name == "NORMAL" ? "NUMBER" : type.Name;
			k = Upperfirst( k );
			var def = type.Default;

			r.SetCost( 5 );

			object? Getf( object?[] a )
			{
				var key = a[1] is double d ? Lua.Num( d ) : S( a[1] );
				return GT( a[0] ).Values.TryGetValue( id + key, out var val ) ? val : def();
			}

			object? Setf( object?[] a )
			{
				var key = a[1] is double d ? Lua.Num( d ) : S( a[1] );
				var g = GT( a[0] );
				if ( a[2] == null ) g.Values.Remove( id + key ); else g.Values[id + key] = a[2]!;
				return a[2];
			}

			r.RegisterOperator( "indexget", "xgts" + id, id, ( s, a, t ) => Getf( a ) );
			r.RegisterOperator( "indexset", "xgts" + id, "", ( s, a, t ) => { Setf( a ); return null; } );
			r.RegisterOperator( "indexget", "xgtn" + id, id, ( s, a, t ) => Getf( a ) );
			r.RegisterOperator( "indexset", "xgtn" + id, "", ( s, a, t ) => { Setf( a ); return null; } );

			r.RegisterFunction( "remove" + k, "xgt:s", id, ( s, a, t ) =>
			{
				var g = GT( a[0] );
				var key = id + S( a[1] );
				if ( g.Values.TryGetValue( key, out var val ) )
				{
					g.Values.Remove( key );
					return val;
				}
				return def();
			} );

			r.RegisterFunction( "gRemoveAll" + k + "s", "", "", ( s, a, t ) =>
			{
				foreach ( var v2 in new List<GTable>( UserPairs( s, 182 ).Values ) )
				{
					foreach ( var k3 in new List<string>( v2.Values.Keys ) )
					{
						s.Prf += 0.3;
						if ( HasPrefix( k3, id ) ) v2.Values.Remove( k3 );
					}
				}
				return null;
			} );

			r.RegisterFunction( "gRemoveAll" + k + "s", "s", "", ( s, a, t ) =>
			{
				if ( User( s, 197 ).TryGetValue( S( a[0] ), out var g ) )
				{
					foreach ( var k2 in new List<string>( g.Values.Keys ) )
					{
						s.Prf += 0.3;
						if ( HasPrefix( k2, id ) ) g.Values.Remove( k2 );
					}
				}
				return null;
			} );

			r.SetCost( 1 );

			r.RegisterOperator( "iter", "s" + id + "=xgt", "", ( s, a, t ) => Iter( GT( a[0] ), id ) );
		}

		DeprecatedPostInit( r );
	}

	/// <summary>
	/// The iterator: next(tbl, i), ending at the first key without the type prefix (keys of other types end the loop).
	/// The key is the stored key including the prefix. Lua's next() order is its hash order; this walks insertion order.
	/// </summary>
	static IEnumerable<(object? Key, object? Value)> Iter( GTable g, string id )
	{
		foreach ( var key in new List<string>( g.Values.Keys ) )
		{
			if ( !g.Values.TryGetValue( key, out var value ) ) continue;
			if ( !HasPrefix( key, id ) ) yield break;
			yield return (key, value);
		}
	}

	static void DeprecatedPostInit( E2Registry r )
	{
		var types = new (string K, string Id)[] { ("Str", "s"), ("Num", "n"), ("Ent", "e"), ("Vec", "v"), ("Ang", "a") };
		var deprecated = new E2Attrs { Legacy = true, Deprecated = true };

		foreach ( var (k, id) in types )
		{
			object? Default( E2Context s ) => s.Registry.DefaultFor( id );

			// GetVar(Group, Tbl, Index, Type)
			object? GetVar( string group, Dictionary<object, GTable>? tbl, string index )
			{
				if ( tbl == null ) throw LuaErr( 279, "attempt to index local 'Tbl' (a nil value)" );
				if ( tbl.TryGetValue( group, out var g ) && g.Values.TryGetValue( id + index, out var val ) ) return val;
				return null;
			}

			object? Set( E2Context s, string index, object? value, int line )
			{
				var d = Data( s );
				var g = d.Shared == 1 ? GetOrCreate( StoreOf( s ).Shared, d.Group ) : GetOrCreate( User( s, line ), d.Group );
				if ( value == null ) g.Values.Remove( id + index ); else g.Values[id + index] = value;
				return null;
			}

			object? Get( E2Context s, string index )
			{
				var d = Data( s );
				var tbl = d.Shared == 1 ? StoreOf( s ).Shared : StoreOf( s ).Users.GetValueOrDefault( Uid( s ) );
				return GetVar( d.Group, tbl, index ) ?? Default( s );
			}

			object? Delete( E2Context s, string index, int line )
			{
				var d = Data( s );
				var tbl = d.Shared == 1 ? StoreOf( s ).Shared : User( s, line );
				if ( tbl.TryGetValue( d.Group, out var g ) && g.Values.TryGetValue( id + index, out var val ) )
				{
					g.Values.Remove( id + index );
					return val;
				}
				return Default( s );
			}

			r.RegisterFunction( "gSet" + k, "s" + id, "", ( s, a, t ) => Set( s, S( a[0] ), a[1], 296 ), 8, null, deprecated );
			r.RegisterFunction( "gGet" + k, "s", id, ( s, a, t ) => Get( s, S( a[0] ) ), 8, null, deprecated );
			r.RegisterFunction( "gSet" + k, "n" + id, "", ( s, a, t ) => Set( s, Lua.Num( N( a[0] ) ), a[1], 324 ), 8, null, deprecated );
			r.RegisterFunction( "gGet" + k, "n", id, ( s, a, t ) => Get( s, Lua.Num( N( a[0] ) ) ), 8, null, deprecated );
			r.RegisterFunction( "gDelete" + k, "s", id, ( s, a, t ) => Delete( s, S( a[0] ), 357 ), 8, null, deprecated );
			r.RegisterFunction( "gDelete" + k, "n", id, ( s, a, t ) => Delete( s, Lua.Num( N( a[0] ) ), 381 ), 8, null, deprecated );

			// gDeleteAll*(): `v` is shadowed by the loop value, so `#v[1]` indexes the stored value and nothing is deleted.
			r.RegisterFunction( "gDeleteAll" + k, "", "", ( s, a, t ) =>
			{
				var group = User( s, 394 ).GetValueOrDefault( Data( s ).Group )
					?? throw LuaErr( 394, "bad argument #1 to 'pairs' (table expected, got nil)" );
				foreach ( var v in new List<object>( group.Values.Values ) )
				{
					s.Prf += 0.3;
					LengthOfFirst( v );
				}
				return null;
			}, 5, null, deprecated );
		}
	}

	/// <summary>`#v[1]` on a stored value: errors unless v[1] has a length (strings index to their first character).</summary>
	static void LengthOfFirst( object v )
	{
		object? first = v switch
		{
			double => throw LuaErr( 396, "attempt to index local 'v' (a number value)" ),
			string str => Lua.Sub( str, 1, 1 ),
			Vec3 vec => vec.X,
			Ang ang => ang.P,
			double[] arr => arr.Length > 0 ? arr[0] : null,
			List<object?> list => list.Count > 0 ? list[0] : null,
			_ => null,
		};
		string? bad = first switch
		{
			null => "nil",
			double => "number",
			Vec3 or Ang or WireEntityRef => "userdata",
			_ => null,
		};
		if ( bad != null ) throw LuaErr( 396, "attempt to get length of a " + bad + " value" );
	}
}

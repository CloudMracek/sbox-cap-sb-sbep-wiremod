using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Wire.E2.Lib;

/// <summary>
/// core/serialization.lua with WireLib.von (lua/wire/von.lua 1.3.4) and GMod's util.TableToJSON / util.JSONToTable
/// (engine functions, reimplemented). Decoded data is first a plain Lua table (<see cref="LuaTable"/>), then goes
/// through sanitizeOutput into E2 values. pairs() order is the port's usual one: positive integer keys ascending,
/// then the other keys in insertion order; an E2 table's own fields come in the order LuaJIT gives them
/// (ntypes, s, n, size, stypes). last_von_error / last_json_error and the antispam table are server-global,
/// kept per <see cref="WireWorld"/>.
/// </summary>
public static class SerializationLib
{
	const string File = "entities/gmod_wire_expression2/core/serialization.lua:";
	const string VonFile = "wire/von.lua:";

	/// <summary>A plain Lua table (decoded vON / JSON, or the Lua side of jsonEncode).</summary>
	public sealed class LuaTable
	{
		readonly Dictionary<object, (long Seq, object Value)> map = new();
		long seq;

		static object Norm( object k ) => k is double d && d == 0 ? 0.0 : k;

		public object? Get( object? key ) => key != null && map.TryGetValue( Norm( key ), out var e ) ? e.Value : null;

		/// <summary>Raw set; nil removes. Lua's "table index is nil/NaN" come back as the message.</summary>
		public string? TrySet( object? key, object? value )
		{
			if ( key == null ) return "table index is nil";
			if ( key is double d && double.IsNaN( d ) ) return "table index is NaN";
			key = Norm( key );
			if ( value == null ) map.Remove( key );
			else if ( map.TryGetValue( key, out var e ) ) map[key] = (e.Seq, value);
			else map[key] = (seq++, value);
			return null;
		}

		public int Count => map.Count;

		/// <summary>pairs order: integer keys 1.. ascending, then the rest in insertion order.</summary>
		public List<KeyValuePair<object, object>> Pairs()
		{
			var ints = new List<(double K, object V)>();
			var rest = new List<(long Seq, object K, object V)>();
			foreach ( var (k, e) in map )
			{
				if ( k is double d && d >= 1 && d == Math.Floor( d ) && d < 2147483648.0 ) ints.Add( (d, e.Value) );
				else rest.Add( (e.Seq, k, e.Value) );
			}
			ints.Sort( ( a, b ) => a.K.CompareTo( b.K ) );
			rest.Sort( ( a, b ) => a.Seq.CompareTo( b.Seq ) );
			var res = new List<KeyValuePair<object, object>>( map.Count );
			foreach ( var (k, v) in ints ) res.Add( new( k, v ) );
			foreach ( var (_, k, v) in rest ) res.Add( new( k, v ) );
			return res;
		}

		/// <summary>#t (the border counted from 1).</summary>
		public int Length
		{
			get
			{
				int n = 0;
				while ( map.ContainsKey( (double)(n + 1) ) ) n++;
				return n;
			}
		}
	}

	sealed class State
	{
		public readonly Dictionary<string, double> Antispam = new();
		public string? LastVonError, LastJsonError;
	}

	static readonly State Fallback = new();

	static State StateOf( E2Context s )
	{
		var world = s.Entity?.World;
		if ( world == null ) return Fallback;
		if ( !world.Globals.TryGetValue( "serialization", out var st ) ) world.Globals["serialization"] = st = new State();
		return (State)st;
	}

	static double CurTime( E2Context s ) => s.Entity?.World.CurTime ?? 0;

	sealed class LuaError : Exception
	{
		public LuaError( string message ) : base( message ) { }
	}

	static LuaError VonErr( int line, string msg ) => new( VonFile + line + ": " + msg );
	static E2InternalException Err( int line, string msg ) => new( File + line + ": " + msg );

	static bool Antispam( E2Context s )
	{
		var st = StateOf( s );
		var uid = GlobalVarsLib.Uid( s );
		if ( st.Antispam.TryGetValue( uid, out var t ) && t > CurTime( s ) ) return false;
		st.Antispam[uid] = CurTime( s ) + 0.5;
		return true;
	}

	/// <summary>WireLib.ClientError(message, self.player)</summary>
	static void ClientError( E2Context s, string message )
	{
		if ( s.Player is IGamePlayer p && p.IsValid ) p.WireClientError( Lua.Sub( message, 1, 65532 ) );
	}

	/// <summary>The pcall failure branch: remember the error, then tell the owner unless rate limited.</summary>
	static void Failed( E2Context s, bool json, string prefix, string message )
	{
		var st = StateOf( s );
		if ( json ) st.LastJsonError = message; else st.LastVonError = message;
		if ( !Antispam( s ) ) return;
		ClientError( s, prefix + message );
	}

	// ---- Lua view of E2 values ----

	/// <summary>type(v) as Lua sees the E2 value.</summary>
	static string TypeName( object? v ) => v switch
	{
		null => "nil",
		double => "number",
		string => "string",
		bool => "boolean",
		Vec3 => "Vector",
		Ang => "Angle",
		WireEntityRef => "Entity",
		List<object?> or double[] or E2Table or LuaTable or E2Lambda or GTable or TableView => "table",
		_ => "userdata",
	};

	/// <summary>A table's #t, its 1..#t values and the other key/value pairs in next() order.</summary>
	sealed class TableView
	{
		public int Len;
		public Func<int, object?> At = _ => null;
		public List<KeyValuePair<object, object?>> KeyVals = new();
	}

	static bool IsArrayKey( object k, int len ) => k is double d && d >= 1 && d <= len && d % 1 == 0;

	static TableView View( object t )
	{
		switch ( t )
		{
			case TableView v: return v;
			case List<object?> a: return new TableView { Len = a.Count, At = i => a[i - 1] };
			case double[] d: return new TableView { Len = d.Length, At = i => d[i - 1] };
			case LuaTable lt:
			{
				int len = lt.Length;
				var v = new TableView { Len = len, At = i => lt.Get( (double)i ) };
				foreach ( var (k, x) in lt.Pairs() ) if ( !IsArrayKey( k, len ) ) v.KeyVals.Add( new( k, x ) );
				return v;
			}
			case E2Table e:
				return new TableView
				{
					KeyVals = new()
					{
						new( "ntypes", NumView( e.NTypes ) ),
						new( "s", StrView( e.S ) ),
						new( "n", NumView( e.N ) ),
						new( "size", (double)e.Size ),
						new( "stypes", StrView( e.STypes ) ),
					},
				};
			case GTable g: return StrView( g.Values );
			case E2Lambda: throw VonErr( 207, "vON: No serializer defined for type \"function\"!" );
		}
		throw VonErr( 207, "vON: No serializer defined for type \"" + TypeName( t ) + "\"!" );
	}

	static TableView NumView<TV>( Dictionary<double, TV> d ) where TV : class
	{
		int len = TableLib.Border( d );
		var v = new TableView { Len = len, At = i => d.TryGetValue( i, out var x ) ? x : null };
		foreach ( var k in TableLib.Keys( d ) ) if ( !IsArrayKey( k, len ) ) v.KeyVals.Add( new( k, d[k] ) );
		return v;
	}

	static TableView StrView<TV>( Dictionary<string, TV> d ) where TV : class
	{
		var v = new TableView();
		foreach ( var (k, x) in d ) v.KeyVals.Add( new( k, x ) );
		return v;
	}

	/// <summary>The table-valued children CheckCyclic follows (the values of pairs(tbl)).</summary>
	static IEnumerable<object> TableChildren( object t )
	{
		switch ( t )
		{
			case List<object?> a: foreach ( var x in a ) if ( IsTable( x ) ) yield return x!; break;
			case LuaTable lt: foreach ( var (_, x) in lt.Pairs() ) if ( IsTable( x ) ) yield return x; break;
			case E2Table e:
				foreach ( var x in e.N.Values ) if ( IsTable( x ) ) yield return x;
				foreach ( var x in e.S.Values ) if ( IsTable( x ) ) yield return x;
				break;
		}
	}

	static bool IsTable( object? v ) => v is List<object?> or E2Table or LuaTable or double[] or E2Lambda or GTable;

	/// <summary>CheckCyclic(tbl, parents) (serialization.lua:198): a table reachable from itself is an error.</summary>
	static void CheckCyclic( object tbl, HashSet<object> parents )
	{
		parents.Add( tbl );
		foreach ( var v in TableChildren( tbl ) )
		{
			if ( parents.Contains( v ) ) throw new LuaError( File + "202: Cannot encode a table with cyclic references" );
			CheckCyclic( v, parents );
		}
		parents.Remove( tbl );
	}

	static HashSet<object> NewIdentitySet() => new( ReferenceEqualityComparer.Instance );

	// ---- vON serialization ----

	static string Tail( bool isKey, bool isLast ) => isKey || isLast ? "" : ";";

	static (string Text, string Type) AnyVariable( object? data, string? lastType, bool isKey, bool isLast )
	{
		var tp = TypeName( data );
		bool must = lastType != tp;
		switch ( tp )
		{
			case "table": return ("{" + SerializeTable( data!, false ) + "}", tp);
			case "number": return ((must ? "n" : "") + Lua.Num( (double)data! ) + Tail( isKey, isLast ), tp);
			case "string":
			{
				var str = (string)data!;
				var esc = str.Replace( "\"", "\\\"" );
				return (str.EndsWith( '\\' ) ? "\"" + esc + "v\"" : "'" + esc + "\"", tp);
			}
			case "boolean": return ((must ? "b" : "") + ((bool)data! ? "1" : "0"), tp);
			case "nil": return ("@", tp);
			case "Entity":
			{
				var e = (WireEntityRef)data!;
				int idx = e.IsValid ? e.Target!.EntIndex : 0;
				return ((must ? "e" : "") + idx + Tail( isKey, isLast ), tp);
			}
			case "Vector":
			{
				var v = (Vec3)data!;
				return ((must ? "v" : "") + Lua.Num( v.X ) + "," + Lua.Num( v.Y ) + "," + Lua.Num( v.Z ) + Tail( isKey, isLast ), tp);
			}
			case "Angle":
			{
				var a = (Ang)data!;
				return ((must ? "a" : "") + Lua.Num( a.P ) + "," + Lua.Num( a.Y ) + "," + Lua.Num( a.R ) + Tail( isKey, isLast ), tp);
			}
		}
		throw VonErr( 207, "vON: No serializer defined for type \"" + tp + "\"!" );
	}

	/// <summary>_serialize.table (von.lua:444); <paramref name="first"/> is the main chunk without braces.</summary>
	static string SerializeTable( object data, bool first )
	{
		var v = View( data );
		var sb = new StringBuilder();
		string? lastType = null;
		for ( int i = 1; i <= v.Len; i++ )
		{
			(var val, lastType) = AnyVariable( v.At( i ), lastType, false, i == v.Len && !first );
			sb.Append( val );
		}
		if ( v.KeyVals.Count > 0 )
		{
			sb.Append( '~' );
			for ( int i = 0; i < v.KeyVals.Count; i++ )
			{
				(var key, lastType) = AnyVariable( v.KeyVals[i].Key, lastType, true, false );
				sb.Append( key ).Append( ':' );
				(var val, lastType) = AnyVariable( v.KeyVals[i].Value, lastType, false, i == v.KeyVals.Count - 1 && !first );
				sb.Append( val );
			}
		}
		return sb.ToString();
	}

	// ---- vON deserialization ----

	sealed class VonReader
	{
		readonly string s;
		readonly int len;
		readonly E2Context ctx;
		readonly Dictionary<double, LuaTable> refs = new();

		public VonReader( E2Context ctx, string s )
		{
			this.ctx = ctx;
			this.s = s;
			len = s.Length;
		}

		char C( int i ) => s[i - 1];
		string Sub( int i, int j ) => Lua.Sub( s, i, j );

		/// <summary>find(s, "[;:}~]", i), or 0.</summary>
		int FindEnd( int i )
		{
			for ( int p = Math.Max( i, 1 ); p <= len; p++ ) if ( s[p - 1] is ';' or ':' or '}' or '~' ) return p;
			return 0;
		}

		int Find( char c, int i )
		{
			if ( i > len ) return 0;
			int p = s.IndexOf( c, Math.Max( i, 1 ) - 1 );
			return p < 0 ? 0 : p + 1;
		}

		public LuaTable Main() => Table( 1, true ).Val;

		(object? Val, int I, string? Type) FindVariable( int i, string? lastType )
		{
			bool typeRead = false;
			while ( true )
			{
				if ( i > len ) throw VonErr( 84, "vON: Reached end of string, cannot form proper variable." );
				char c = C( i );
				if ( typeRead )
				{
					var (val, ni) = Deserialize( lastType!, i );
					return (val, ni, lastType);
				}
				switch ( c )
				{
					case '@': return (null, i, lastType);
					case '$': lastType = "table_reference"; typeRead = true; break;
					case 'n': lastType = "number"; typeRead = true; break;
					case 'b': lastType = "boolean"; typeRead = true; break;
					case '\'': lastType = "string"; typeRead = true; break;
					case '"': lastType = "oldstring"; typeRead = true; break;
					case '{': lastType = "table"; typeRead = true; break;
					case 'e': case 'p': lastType = "Entity"; typeRead = true; break;
					case 'v': lastType = "Vector"; typeRead = true; break;
					case 'a': lastType = "Angle"; typeRead = true; break;
					default:
						if ( lastType != null )
						{
							var (val, ni) = Deserialize( lastType, i );
							return (val, ni, lastType);
						}
						throw VonErr( 180, "vON: Malformed data... Can't find a proper type definition. Char#" + i + ":" + c );
				}
				i++;
			}
		}

		(object? Val, int I) Deserialize( string type, int i ) => type switch
		{
			"table" => Table( i, false ),
			"table_reference" => TableReference( i ),
			"number" => Number( i ),
			"boolean" => Boolean( i ),
			"oldstring" => Str( i, true ),
			"string" => Str( i, false ),
			"Entity" => Entity( i ),
			"Vector" => Triple( i, false ),
			_ => Triple( i, true ),
		};

		static void Set( LuaTable t, object? key, object? val, int line )
		{
			var err = t.TrySet( key, val );
			if ( err != null ) throw VonErr( line, err );
		}

		(LuaTable Val, int I) Table( int i, bool unnecessaryEnd )
		{
			var ret = new LuaTable();
			bool numeric = true, expectValue = false;
			string? lastType = null;
			object? key = null;
			double ind = 1;

			if ( Sub( i, i ) == "#" )
			{
				int e = Find( '#', i + 2 );
				if ( e == 0 ) throw VonErr( 247, "vON: Malformed table! Cannot find end of reference ID start at char #" + i + "!" );
				var id = Lua.ToNumber( Sub( i + 1, e - 1 ) );
				if ( id == null ) throw VonErr( 244, "vON: Malformed table! Reference ID starting at char #" + i + " doesn't contain a number!" );
				if ( refs.ContainsKey( Key( id.Value ) ) ) throw VonErr( 237, "vON: There already is a table of reference #" + Lua.Num( id.Value ) + "! Missing an option maybe?" );
				if ( double.IsNaN( id.Value ) ) throw VonErr( 240, "table index is NaN" );
				refs[Key( id.Value )] = ret;
				i = e + 1;
			}

			while ( true )
			{
				if ( i > len )
				{
					if ( unnecessaryEnd ) return (ret, i);
					throw VonErr( 261, "vON: Reached end of string, incomplete table definition." );
				}
				char c = C( i );
				if ( c == '}' ) return (ret, i);
				else if ( c == '~' ) numeric = false;
				else if ( c == ';' ) { }
				else if ( numeric )
				{
					(var val, i, lastType) = FindVariable( i, lastType );
					Set( ret, ind, val, 286 );
					ind++;
				}
				else if ( expectValue )
				{
					(var val, i, lastType) = FindVariable( i, lastType );
					Set( ret, key, val, 297 );
					expectValue = false;
					key = null;
				}
				else if ( c == ':' ) expectValue = true;
				else if ( Lua.Truthy( key ) ) throw VonErr( 309, "vON: Malformed table... Two keys declared successively? Char#" + i + ":" + c );
				else (key, i, lastType) = FindVariable( i, lastType );
				i++;
			}
		}

		static double Key( double d ) => d == 0 ? 0 : d;

		(object? Val, int I) TableReference( int i )
		{
			int a = FindEnd( i );
			if ( a == 0 ) throw VonErr( 343, "vON: Number definition started... Found no end." );
			var n = Lua.ToNumber( Sub( i, a - 1 ) );
			if ( n == null ) throw VonErr( 337, "vON: Table reference definition does not contain a valid number!" );
			if ( !double.IsNaN( n.Value ) && refs.TryGetValue( Key( n.Value ), out var t ) ) return (t, a - 1);
			throw VonErr( 335, "vON: Table reference does not point to a (yet) known table!" );
		}

		(object? Val, int I) Number( int i )
		{
			int a = FindEnd( i );
			if ( a == 0 ) throw VonErr( 370, "vON: Number definition started... Found no end." );
			a--;
			var c = Sub( i, a );
			double? v = Lua.ToNumber( c );
			if ( v == null )
			{
				if ( c == "inf" ) v = double.PositiveInfinity;
				else if ( c == "-inf" ) v = double.NegativeInfinity;
				else if ( c == "nan" || c == "an" ) v = double.NaN;
				else throw VonErr( 364, "vON: Number definition does not contain a valid number!" );
			}
			return (v.Value, a);
		}

		(object? Val, int I) Boolean( int i )
		{
			var c = Sub( i, i );
			if ( c == "1" ) return (true, i);
			if ( c == "0" ) return (false, i);
			throw VonErr( 390, "vON: Invalid value on boolean type... Char#" + i + ": " + c );
		}

		(object? Val, int I) Str( int i, bool old )
		{
			var res = new StringBuilder();
			while ( true )
			{
				int a = Find( '"', i );
				if ( a == 0 ) throw VonErr( old ? 410 : 431, old ? "vON: Old string definition started... Found no end." : "vON: String definition started... Found no end." );
				if ( Sub( a - 1, a - 1 ) == "\\" )
				{
					res.Append( Sub( i, a - 2 ) ).Append( '"' );
					i = a + 1;
				}
				else return (res.Append( Sub( i, old ? a - 2 : a - 1 ) ).ToString(), a);
			}
		}

		(object? Val, int I) Entity( int i )
		{
			int a = FindEnd( i );
			if ( a == 0 ) throw VonErr( 613, "vON: Entity ID definition started... Found no end." );
			var id = Lua.ToNumber( Sub( i, a - 1 ) );
			if ( id == null ) throw new LuaError( "bad argument #1 to 'Entity' (number expected, got nil)" );
			var ent = ctx.Entity?.World.Game?.GetEntity( Lua.ToInt( id.Value ) );
			return (ent != null && ent.IsValid ? WireEntityRef.Of( ent ) : WireEntityRef.Null, a - 1);
		}

		(object? Val, int I) Triple( int i, bool angle )
		{
			double? x = null, y = null, z = null;
			int a = Find( ',', i );
			if ( a != 0 ) { x = Lua.ToNumber( Sub( i, a - 1 ) ); i = a + 1; }
			a = Find( ',', i );
			if ( a != 0 ) { y = Lua.ToNumber( Sub( i, a - 1 ) ); i = a + 1; }
			a = FindEnd( i );
			if ( a != 0 ) z = Lua.ToNumber( Sub( i, a - 1 ) );
			if ( x != null && y != null && z != null )
				return (angle ? new Ang( x.Value, y.Value, z.Value ) : new Vec3( x.Value, y.Value, z.Value ), a - 1);
			throw angle ? VonErr( 679, "vON: Angle definition started... Found no end." ) : VonErr( 646, "vON: Vector definition started... Found no end." );
		}
	}

	// ---- sanitizeOutput ----

	sealed class SafeMap
	{
		public readonly Dictionary<object, object> R = new();
		public readonly Dictionary<object, object> T = new();
	}

	static readonly HashSet<string> Forbidden = new() { "xgt", "xwl" };
	static readonly Dictionary<string, int> NumericArrayTypes = new() { ["c"] = 2, ["m"] = 9, ["q"] = 4, ["xm2"] = 4, ["xm4"] = 16, ["xv2"] = 2, ["xv4"] = 4 };
	/// <summary>Types whose is_invalid needs a value the port has no counterpart for: nothing decoded passes.</summary>
	static readonly HashSet<string> Opaque = new() { "xrd", "b", "xef", "xdm", "xcd", "f" };

	static object Memo( Dictionary<object, object> map, object key, object value, int line )
	{
		if ( key is double d && double.IsNaN( d ) ) throw Err( line, "table index is NaN" );
		map[key is double z && z == 0 ? 0.0 : key] = value;
		return value;
	}

	static bool MemoGet( Dictionary<object, object> map, object? key, out object value )
	{
		value = null!;
		return key != null && !(key is double d && double.IsNaN( d )) && map.TryGetValue( key is double z && z == 0 ? 0.0 : key, out value! );
	}

	/// <summary>sanitizeOutput(self, glonOutputObject, objectType, safeGlonObjectMap) (serialization.lua:152)</summary>
	static object? SanitizeOutput( E2Context s, object? o, object? objectType, SafeMap? map = null )
	{
		s.Prf += 1;
		if ( objectType == null ) return null;
		if ( objectType is string f && Forbidden.Contains( f ) ) return null;
		map ??= new SafeMap();

		switch ( objectType )
		{
			case "r": return SanitizeArray( o, map );
			case "t": return SanitizeTable( s, o, map );
			case "external_t": return SanitizeExternal( s, o, map );
			case "v": return o is Vec3 ? o : Triple( o, false );
			case "a": return o is Ang ? o : Triple( o, true );
		}
		var id = objectType as string;
		var type = id != null ? s.Registry.TypeById( id ) : null;
		if ( type == null ) throw Err( 165, "attempt to index field '?' (a nil value)" );
		if ( NumericArrayTypes.TryGetValue( id!, out var n ) )
		{
			var def = (double[])s.Registry.DefaultFor( id! )!;
			if ( o is not LuaTable lt ) return def;
			var safe = new double[n];
			for ( int i = 0; i < n; i++ ) safe[i] = ToNumber( lt.Get( (double)(i + 1) ) ) ?? def[i];
			return safe;
		}
		if ( Opaque.Contains( id! ) ) return null;
		if ( o is LuaTable or bool ) return null;
		if ( type.TypeCheck != null && type.TypeCheck( o ) ) return null;
		return o;
	}

	static double? ToNumber( object? v ) => v switch { double d => d, string str => Lua.ToNumber( str ), _ => null };

	/// <summary>Vector(o[1], o[2], o[3]) / Angle(...) for the pre-#2399 table form (serialization.lua:56-67).</summary>
	static object Triple( object? o, bool angle )
	{
		object? At( int i ) => o switch
		{
			LuaTable t => t.Get( (double)i ),
			string str => i <= str.Length ? str[i - 1].ToString() : "",
			Vec3 v => i == 1 ? v.X : i == 2 ? v.Y : v.Z,
			Ang a => i == 1 ? a.P : i == 2 ? a.Y : a.R,
			WireEntityRef => null,
			_ => throw Err( angle ? 64 : 58, "attempt to index local 'glonOutputObject' (a " + TypeName( o ) + " value)" ),
		};
		var c = new double[3];
		for ( int i = 1; i <= 3; i++ )
		{
			var x = At( i );
			if ( x == null ) continue;
			c[i - 1] = ToNumber( x ) ?? throw new E2InternalException( "bad argument #" + i + " to '" + (angle ? "Angle" : "Vector") + "' (number expected, got " + TypeName( x ) + ")" );
		}
		return angle ? new Ang( c[0], c[1], c[2] ) : new Vec3( c[0], c[1], c[2] );
	}

	/// <summary>A raw Lua table kept inside an array: its numeric part as an E2 array (nested the same way).</summary>
	static object? Raw( object? v, Dictionary<LuaTable, List<object?>> seen )
	{
		if ( v is not LuaTable t ) return v;
		if ( seen.TryGetValue( t, out var done ) ) return done;
		var a = new List<object?>();
		seen[t] = a;
		foreach ( var (k, x) in t.Pairs() )
			if ( k is double d ) E2Compiler.ArraySet( a, d, Raw( x, seen ) );
		return a;
	}

	static object SanitizeArray( object? o, SafeMap map )
	{
		if ( MemoGet( map.R, o, out var done ) ) return done;
		var safe = new List<object?>();
		if ( !Lua.Truthy( o ) ) return safe;
		Memo( map.R, o!, safe, 76 );
		if ( o is not LuaTable t ) return safe;
		var seen = new Dictionary<LuaTable, List<object?>>( ReferenceEqualityComparer.Instance );
		foreach ( var (k, v) in t.Pairs() )
			if ( k is double d ) E2Compiler.ArraySet( safe, d, Raw( v, seen ) );
		return safe;
	}

	static object SanitizeTable( E2Context s, object? o, SafeMap map )
	{
		if ( MemoGet( map.T, o, out var done ) ) return done;
		var safe = new E2Table();
		if ( !Lua.Truthy( o ) ) return safe;
		Memo( map.T, o!, safe, 95 );
		if ( o is not LuaTable t ) return safe;

		if ( t.Get( "s" ) is LuaTable ss && t.Get( "stypes" ) is LuaTable st )
		{
			foreach ( var (k, v) in ss.Pairs() )
			{
				var objectType = st.Get( k );
				var obj = SanitizeOutput( s, v, objectType, map );
				if ( Lua.Truthy( obj ) )
				{
					var key = k is string or double or bool ? Lua.ToStr( k ) : TypeName( k ) + ": 0x" + k.GetHashCode().ToString( "x8", CultureInfo.InvariantCulture );
					safe.S[key] = obj!;
					safe.STypes[key] = (string)objectType!;
					safe.Size++;
				}
			}
		}
		if ( t.Get( "n" ) is LuaTable ns && t.Get( "ntypes" ) is LuaTable nt )
		{
			foreach ( var (k, v) in ns.Pairs() )
			{
				if ( k is not double d ) continue;
				var objectType = nt.Get( k );
				var obj = SanitizeOutput( s, v, objectType, map );
				if ( Lua.Truthy( obj ) )
				{
					safe.N[d] = obj!;
					safe.NTypes[d] = (string)objectType!;
					safe.Size++;
				}
			}
		}
		return safe;
	}

	static object SanitizeExternal( E2Context s, object? o, SafeMap map )
	{
		if ( MemoGet( map.T, o, out var done ) ) return done;
		var safe = new LuaTable();
		if ( !Lua.Truthy( o ) ) return safe;
		Memo( map.T, o!, safe, 134 );
		if ( o is not LuaTable t ) return safe;
		foreach ( var (k, v0) in t.Pairs() )
		{
			var (objectType, v) = LuaTypeToWireTypeid( s, v0 );
			if ( objectType == "t" ) objectType = "external_t";
			var obj = SanitizeOutput( s, v, objectType, map );
			if ( Lua.Truthy( obj ) )
			{
				var err = safe.TrySet( k, obj );
				if ( err != null ) throw Err( 144, err );
			}
		}
		return safe;
	}

	/// <summary>luaTypeToWireTypeid(v) (serialization.lua:28): booleans become numbers.</summary>
	static (string? Id, object? V) LuaTypeToWireTypeid( E2Context s, object? v )
	{
		if ( v is bool b ) return ("n", b ? 1.0 : 0.0);
		var name = v switch
		{
			double => "NORMAL",
			string => "STRING",
			LuaTable or List<object?> or double[] => "TABLE",
			Vec3 => "VECTOR",
			Ang => "ANGLE",
			WireEntityRef => "ENTITY",
			_ => Lua.Upper( TypeName( v ) ),
		};
		foreach ( var t in s.Registry.Types )
			if ( t.Name == name ) return (t.Id, v);
		throw Err( 43, "attempt to index field '?' (a nil value)" );
	}

	// ---- JSON (util.TableToJSON / util.JSONToTable) ----

	/// <summary>A number as GMod's JSON writer prints it: integers plainly, others shortest round-trip (RapidJSON style).</summary>
	public static string JsonNumber( double d )
	{
		if ( double.IsNaN( d ) ) return "NaN";
		if ( double.IsPositiveInfinity( d ) ) return "Infinity";
		if ( double.IsNegativeInfinity( d ) ) return "-Infinity";
		if ( d == Math.Floor( d ) && Math.Abs( d ) < 9.2233720368547758e18 ) return ((long)d).ToString( CultureInfo.InvariantCulture );

		// shortest round-trip digits, laid out like RapidJSON's Prettify
		var rt = d.ToString( "R", CultureInfo.InvariantCulture );
		bool neg = rt.StartsWith( '-' );
		if ( neg ) rt = rt.Substring( 1 );
		int exp = 0;
		int ei = rt.IndexOfAny( new[] { 'E', 'e' } );
		if ( ei >= 0 ) { exp = int.Parse( rt.Substring( ei + 1 ), CultureInfo.InvariantCulture ); rt = rt.Substring( 0, ei ); }
		int dot = rt.IndexOf( '.' );
		string digits = dot >= 0 ? rt.Remove( dot, 1 ) : rt;
		int intLen = dot >= 0 ? dot : rt.Length;
		int lead = 0;
		while ( lead < digits.Length - 1 && digits[lead] == '0' ) { lead++; }
		digits = digits.Substring( lead );
		intLen -= lead;
		digits = digits.TrimEnd( '0' );
		if ( digits.Length == 0 ) digits = "0";
		int length = digits.Length;
		int kk = intLen + exp; // decimal point position
		var sb = new StringBuilder();
		if ( neg ) sb.Append( '-' );
		int k = kk - length;
		if ( 0 <= k && kk <= 21 ) sb.Append( digits ).Append( '0', k ).Append( ".0" );
		else if ( 0 < kk && kk <= 21 ) sb.Append( digits, 0, kk ).Append( '.' ).Append( digits, kk, length - kk );
		else if ( -6 < kk && kk <= 0 ) sb.Append( "0." ).Append( '0', -kk ).Append( digits );
		else if ( length == 1 ) sb.Append( digits ).Append( 'e' ).Append( (kk - 1).ToString( CultureInfo.InvariantCulture ) );
		else sb.Append( digits[0] ).Append( '.' ).Append( digits, 1, length - 1 ).Append( 'e' ).Append( (kk - 1).ToString( CultureInfo.InvariantCulture ) );
		return sb.ToString();
	}

	static string Fixed4( double v )
	{
		var s = v.ToString( "F4", CultureInfo.InvariantCulture );
		if ( s.Contains( '.' ) ) s = s.TrimEnd( '0' ).TrimEnd( '.' );
		return s == "-0" ? "0" : s;
	}

	static void JsonString( StringBuilder sb, string s )
	{
		sb.Append( '"' );
		foreach ( var c in s )
		{
			switch ( c )
			{
				case '"': sb.Append( "\\\"" ); break;
				case '\\': sb.Append( "\\\\" ); break;
				case '\b': sb.Append( "\\b" ); break;
				case '\f': sb.Append( "\\f" ); break;
				case '\n': sb.Append( "\\n" ); break;
				case '\r': sb.Append( "\\r" ); break;
				case '\t': sb.Append( "\\t" ); break;
				default:
					if ( c < 0x20 ) sb.Append( "\\u00" ).Append( ((int)c).ToString( "X2", CultureInfo.InvariantCulture ) );
					else sb.Append( c );
					break;
			}
		}
		sb.Append( '"' );
	}

	static bool JsonWritable( object? v ) => v is double or string or bool or Vec3 or Ang or LuaTable or double[];

	static string JsonKey( object k ) => k switch
	{
		double d => Lua.Num( d ),
		bool b => b ? "true" : "false",
		_ => Lua.ToStr( k ),
	};

	/// <summary>util.TableToJSON(tbl, pretty): sequential tables (keys exactly 1..n) are arrays, the rest objects.</summary>
	public static string TableToJson( object table, bool pretty )
	{
		var sb = new StringBuilder();
		WriteJson( sb, table, pretty, 0 );
		return sb.ToString();
	}

	/// <summary>util.JSONToTable(str) for callers outside E2 (the reader is private): the table, or null when the text is not valid JSON or not a table.</summary>
	public static LuaTable? JsonToTable( string s ) => JsonReader.Parse( s );

	static void Indent( StringBuilder sb, int depth ) => sb.Append( '\t', depth );

	static void WriteJson( StringBuilder sb, object? v, bool pretty, int depth )
	{
		switch ( v )
		{
			case double d: sb.Append( JsonNumber( d ) ); return;
			case string str: JsonString( sb, str ); return;
			case bool b: sb.Append( b ? "true" : "false" ); return;
			case Vec3 vec: JsonString( sb, "[" + Fixed4( vec.X ) + " " + Fixed4( vec.Y ) + " " + Fixed4( vec.Z ) + "]" ); return;
			case Ang ang: JsonString( sb, "{" + Fixed4( ang.P ) + " " + Fixed4( ang.Y ) + " " + Fixed4( ang.R ) + "}" ); return;
		}

		var pairs = new List<KeyValuePair<object, object>>();
		if ( v is double[] arr ) for ( int i = 0; i < arr.Length; i++ ) pairs.Add( new( (double)(i + 1), arr[i] ) );
		else pairs = ((LuaTable)v!).Pairs();
		pairs.RemoveAll( p => !JsonWritable( p.Value ) );

		bool sequential = true;
		for ( int i = 0; i < pairs.Count; i++ )
			if ( pairs[i].Key is not double k || k != i + 1 ) { sequential = false; break; }

		sb.Append( sequential ? '[' : '{' );
		for ( int i = 0; i < pairs.Count; i++ )
		{
			if ( i > 0 ) sb.Append( ',' );
			if ( pretty ) { sb.Append( '\n' ); Indent( sb, depth + 1 ); }
			if ( !sequential )
			{
				JsonString( sb, JsonKey( pairs[i].Key ) );
				sb.Append( pretty ? ": " : ":" );
			}
			WriteJson( sb, pairs[i].Value, pretty, depth + 1 );
		}
		if ( pretty && pairs.Count > 0 ) { sb.Append( '\n' ); Indent( sb, depth ); }
		sb.Append( sequential ? ']' : '}' );
	}

	sealed class JsonReader
	{
		readonly string s;
		int p;

		JsonReader( string s ) => this.s = s;

		sealed class Invalid : Exception { }

		/// <summary>util.JSONToTable(str): the table, or null when the text is not valid JSON or not a table.</summary>
		public static LuaTable? Parse( string s )
		{
			var r = new JsonReader( s );
			try
			{
				r.Ws();
				var v = r.Value();
				r.Ws();
				if ( r.p != s.Length ) return null;
				return v as LuaTable;
			}
			catch ( Invalid )
			{
				return null;
			}
		}

		void Ws() { while ( p < s.Length && s[p] is ' ' or '\t' or '\n' or '\r' ) p++; }

		char Peek() => p < s.Length ? s[p] : '\0';

		void Expect( string lit )
		{
			if ( string.CompareOrdinal( s, p, lit, 0, lit.Length ) != 0 ) throw new Invalid();
			p += lit.Length;
		}

		object? Value()
		{
			switch ( Peek() )
			{
				case '{': return Object();
				case '[': return Array();
				case '"': return StringValue( String() );
				case 't': Expect( "true" ); return true;
				case 'f': Expect( "false" ); return false;
				case 'n': Expect( "null" ); return null;
				default: return Number();
			}
		}

		/// <summary>Strings of the form "[x y z]" / "{p y r}" are GMod's Vector / Angle.</summary>
		static object StringValue( string str )
		{
			if ( str.Length >= 2 && str[0] == '[' && str[^1] == ']' )
			{
				var c = Floats( str.Substring( 1, str.Length - 2 ) );
				return new Vec3( c[0], c[1], c[2] );
			}
			if ( str.Length >= 2 && str[0] == '{' && str[^1] == '}' )
			{
				var c = Floats( str.Substring( 1, str.Length - 2 ) );
				return new Ang( c[0], c[1], c[2] );
			}
			return str;
		}

		/// <summary>sscanf("%f %f %f"): fields that do not parse stay 0 and stop the scan.</summary>
		static double[] Floats( string str )
		{
			var res = new double[3];
			var parts = str.Split( new[] { ' ', '\t', '\n', '\r', '\v', '\f' }, StringSplitOptions.RemoveEmptyEntries );
			for ( int i = 0; i < 3 && i < parts.Length; i++ )
			{
				var m = System.Text.RegularExpressions.Regex.Match( parts[i], @"^[+-]?(\d+\.?\d*|\.\d+)([eE][+-]?\d+)?" );
				if ( !m.Success ) break;
				res[i] = double.Parse( m.Value, NumberStyles.Float, CultureInfo.InvariantCulture );
				if ( m.Length != parts[i].Length ) break;
			}
			return res;
		}

		LuaTable Object()
		{
			p++;
			var t = new LuaTable();
			Ws();
			if ( Peek() == '}' ) { p++; return t; }
			while ( true )
			{
				Ws();
				if ( Peek() != '"' ) throw new Invalid();
				var key = String();
				Ws();
				if ( Peek() != ':' ) throw new Invalid();
				p++;
				Ws();
				var v = Value();
				object k = key == "true" ? true : key == "false" ? false : Lua.ToNumber( key ) is double n ? n : key;
				if ( v != null )
				{
					var err = t.TrySet( k, v );
					if ( err != null ) throw new LuaError( err );
				}
				Ws();
				if ( Peek() == ',' ) { p++; continue; }
				if ( Peek() == '}' ) { p++; return t; }
				throw new Invalid();
			}
		}

		LuaTable Array()
		{
			p++;
			var t = new LuaTable();
			Ws();
			if ( Peek() == ']' ) { p++; return t; }
			for ( double i = 1; ; i++ )
			{
				Ws();
				var v = Value();
				if ( v != null ) t.TrySet( i, v );
				Ws();
				if ( Peek() == ',' ) { p++; continue; }
				if ( Peek() == ']' ) { p++; return t; }
				throw new Invalid();
			}
		}

		static int Hex( char c ) => c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : c >= 'A' && c <= 'F' ? c - 'A' + 10 : throw new Invalid();

		int Hex4()
		{
			if ( p + 4 > s.Length ) throw new Invalid();
			int v = 0;
			for ( int i = 0; i < 4; i++ ) v = v * 16 + Hex( s[p + i] );
			p += 4;
			return v;
		}

		string String()
		{
			p++;
			var sb = new StringBuilder();
			while ( true )
			{
				if ( p >= s.Length ) throw new Invalid();
				char c = s[p++];
				if ( c == '"' ) return sb.ToString();
				if ( c < 0x20 ) throw new Invalid();
				if ( c != '\\' ) { sb.Append( c ); continue; }
				if ( p >= s.Length ) throw new Invalid();
				char e = s[p++];
				switch ( e )
				{
					case '"': sb.Append( '"' ); break;
					case '\\': sb.Append( '\\' ); break;
					case '/': sb.Append( '/' ); break;
					case 'b': sb.Append( '\b' ); break;
					case 'f': sb.Append( '\f' ); break;
					case 'n': sb.Append( '\n' ); break;
					case 'r': sb.Append( '\r' ); break;
					case 't': sb.Append( '\t' ); break;
					case 'u':
					{
						int cp = Hex4();
						if ( cp >= 0xD800 && cp <= 0xDBFF )
						{
							if ( p + 1 >= s.Length || s[p] != '\\' || s[p + 1] != 'u' ) throw new Invalid();
							p += 2;
							int lo = Hex4();
							if ( lo < 0xDC00 || lo > 0xDFFF ) throw new Invalid();
							cp = (((cp - 0xD800) << 10) | (lo - 0xDC00)) + 0x10000;
						}
						Utf8( sb, cp );
						break;
					}
					default: throw new Invalid();
				}
			}
		}

		/// <summary>Strings are byte strings: a code point goes in as its UTF-8 bytes.</summary>
		static void Utf8( StringBuilder sb, int cp )
		{
			if ( cp < 0x80 ) sb.Append( (char)cp );
			else if ( cp < 0x800 ) sb.Append( (char)(0xC0 | (cp >> 6)) ).Append( (char)(0x80 | (cp & 0x3F)) );
			else if ( cp < 0x10000 ) sb.Append( (char)(0xE0 | (cp >> 12)) ).Append( (char)(0x80 | ((cp >> 6) & 0x3F)) ).Append( (char)(0x80 | (cp & 0x3F)) );
			else sb.Append( (char)(0xF0 | (cp >> 18)) ).Append( (char)(0x80 | ((cp >> 12) & 0x3F)) ).Append( (char)(0x80 | ((cp >> 6) & 0x3F)) ).Append( (char)(0x80 | (cp & 0x3F)) );
		}

		double Number()
		{
			int start = p;
			if ( Peek() == '-' ) p++;
			if ( Peek() == '0' ) p++;
			else if ( Peek() >= '1' && Peek() <= '9' ) while ( char.IsAsciiDigit( Peek() ) ) p++;
			else throw new Invalid();
			if ( Peek() == '.' )
			{
				p++;
				if ( !char.IsAsciiDigit( Peek() ) ) throw new Invalid();
				while ( char.IsAsciiDigit( Peek() ) ) p++;
			}
			if ( Peek() is 'e' or 'E' )
			{
				p++;
				if ( Peek() is '+' or '-' ) p++;
				if ( !char.IsAsciiDigit( Peek() ) ) throw new Invalid();
				while ( char.IsAsciiDigit( Peek() ) ) p++;
			}
			var v = double.Parse( s.AsSpan( start, p - start ), NumberStyles.Float, CultureInfo.InvariantCulture );
			if ( double.IsInfinity( v ) ) throw new Invalid();
			return v;
		}
	}

	// ---- the e2functions' bodies ----

	static string VonEncode( E2Context s, object data )
	{
		try
		{
			CheckCyclic( data, NewIdentitySet() );
		}
		catch ( LuaError e )
		{
			Failed( s, false, "vonEncode error: ", e.Message );
			return "";
		}
		string ret;
		try
		{
			ret = SerializeTable( data, true );
		}
		catch ( LuaError e )
		{
			Failed( s, false, "vonEncode error: ", e.Message );
			return "";
		}
		s.Prf += ret.Length / 2.0;
		return ret;
	}

	static object? VonDecode( E2Context s, string data, string type, string prefix )
	{
		s.Prf += data.Length / 2.0;
		LuaTable ret;
		try
		{
			ret = new VonReader( s, data ).Main();
		}
		catch ( LuaError e )
		{
			Failed( s, false, prefix, e.Message );
			return null;
		}
		return SanitizeOutput( s, ret, type );
	}

	/// <summary>jsonEncode_recurse (serialization.lua:364): an E2 table as a plain Lua table, arrays reduced to numbers and strings.</summary>
	static LuaTable JsonEncodeRecurse( E2Context s, E2Table data, Dictionary<E2Table, LuaTable> copied )
	{
		var luatable = new LuaTable();
		copied[data] = luatable;
		void One( object k, object v, string? tp )
		{
			s.Prf += 0.3;
			object? val = v;
			if ( tp == "r" )
			{
				var arr = new LuaTable();
				var list = (List<object?>)v;
				for ( int i = 0; i < list.Count; i++ )
					if ( list[i] is double or string ) arr.TrySet( (double)(i + 1), list[i] );
				val = arr;
			}
			else if ( tp == "t" )
				val = copied.TryGetValue( (E2Table)v, out var c ) ? c : JsonEncodeRecurse( s, (E2Table)v, copied );
			else if ( tp != null && s.Registry.TypeById( tp )?.OutputSerialize is { } ser )
				val = ser( s, v );
			luatable.TrySet( k, val );
		}
		foreach ( var k in TableLib.Keys( data.N ) ) One( k, data.N[k], data.NTypes.GetValueOrDefault( k ) );
		foreach ( var k in new List<string>( data.S.Keys ) ) One( k, data.S[k], data.STypes.GetValueOrDefault( k ) );
		return luatable;
	}

	static string JsonEncode( E2Context s, E2Table data, double prettyprint )
	{
		var luatable = JsonEncodeRecurse( s, data, new Dictionary<E2Table, LuaTable>( ReferenceEqualityComparer.Instance ) );
		try
		{
			CheckCyclic( luatable, NewIdentitySet() );
		}
		catch ( LuaError e )
		{
			Failed( s, true, "jsonEncode error: ", e.Message );
			return "";
		}
		var ret = TableToJson( luatable, prettyprint != 0 );
		s.Prf += ret.Length / 2.0;
		return ret;
	}

	static E2Table JsonDecode( E2Context s, string data )
	{
		if ( data == "" ) return JsonDecodeRecurse( s, new LuaTable() );
		s.Prf += data.Length / 2.0;
		LuaTable? parsed;
		try
		{
			parsed = JsonReader.Parse( data );
		}
		catch ( LuaError e )
		{
			Failed( s, true, "jsonDecode error: ", e.Message );
			return JsonDecodeRecurse( s, new LuaTable() );
		}
		return JsonDecodeRecurse( s, (LuaTable)SanitizeOutput( s, parsed, "external_t" )! );
	}

	/// <summary>jsonDecode_recurse (serialization.lua:424)</summary>
	static E2Table JsonDecodeRecurse( E2Context s, LuaTable luatable )
	{
		var e2table = new E2Table();
		foreach ( var (k, v0) in luatable.Pairs() )
		{
			var (typeid, v) = LuaTypeToWireTypeid( s, v0 );
			if ( typeid == "t" ) v = JsonDecodeRecurse( s, (LuaTable)v! );
			if ( k is double d )
			{
				e2table.NTypes[d] = typeid!;
				e2table.N[d] = v!;
				e2table.Size++;
			}
			else if ( k is string str )
			{
				e2table.STypes[str] = typeid!;
				e2table.S[str] = v!;
				e2table.Size++;
			}
		}
		s.Prf += 0.3 * e2table.Size;
		return e2table;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "serialization", true );
		r.SetCost( 10 );
		r.Def( "string vonEncode(array data)", ( s, a, t ) => VonEncode( s, a[0]! ) );
		r.Def( "array vonDecode(string data)", ( s, a, t ) =>
		{
			var data = (string)a[0]!;
			if ( data == "" ) return new List<object?>();
			return VonDecode( s, data, "r", "vonDecode error: " ) ?? new List<object?>();
		} );

		r.SetCost( 1 );
		r.Def( "string vonError()", ( s, a, t ) => StateOf( s ).LastVonError ?? "" );

		r.SetCost( 15 );
		r.Def( "string vonEncode(table data) = e2function string vonEncode(array data)", ( s, a, t ) => VonEncode( s, a[0]! ) );

		r.SetCost( 25 );
		r.Def( "table vonDecodeTable(string data)", ( s, a, t ) =>
		{
			var data = (string)a[0]!;
			if ( data == "" ) return new E2Table();
			return VonDecode( s, data, "t", "von.decode error: " ) ?? new E2Table();
		} );

		r.SetCost( 1 );
		r.Def( "string jsonError()", ( s, a, t ) => StateOf( s ).LastJsonError ?? "" );

		r.SetCost( 50 );
		r.Def( "string jsonEncode( table data ) return jsonEncode_start( self, data, 0 ) end", ( s, a, t ) => JsonEncode( s, (E2Table)a[0]!, 0 ) );
		r.Def( "string jsonEncode( table data, prettyprint ) return jsonEncode_start( self, data, prettyprint ) end", ( s, a, t ) => JsonEncode( s, (E2Table)a[0]!, (double)a[1]! ) );
		r.Def( "table jsonDecode( string data )", ( s, a, t ) => JsonDecode( s, (string)a[0]! ) );
	}
}

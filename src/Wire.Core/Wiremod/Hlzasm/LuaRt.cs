using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire;

/// <summary>A Lua function value: arguments in, return values out.</summary>
public delegate object?[] LuaFn( object?[] a );

/// <summary>
/// The Lua runtime under the HL-ZASM compiler (wire/client/hlzasm). The compiler is translated from the Lua source by tools/lua2cs.py
/// statement by statement; this class holds the value semantics that translation calls (arithmetic, indexing, calls, pairs) and the
/// few standard library functions the compiler uses. Values: nil = null, numbers = double, strings, bool, LuaT, LuaFn.
/// </summary>
public static class Lx
{
	public static readonly object?[] None = Array.Empty<object?>();

	/// <summary>_G.</summary>
	public static readonly LuaT G = new();

	/// <summary>The string library, also what indexing a string finds (s:sub(...)).</summary>
	public static readonly LuaT Str = new();

	/// <summary>Loaders of the Lua files include() runs, by their path as the Lua source writes it.</summary>
	public static readonly Dictionary<string, Action> Includes = new();

	static readonly LuaFn PairsNext;
	static readonly LuaFn IPairsNext;

	/// <summary>file.Read(path, "GAME") and file.Write(path, text) of the compiler.</summary>
	public static Func<string, string?> FileRead = _ => null;
	public static Action<string, string> FileWrite = ( _, _ ) => { };
	public static Action<string> Print = _ => { };
	public static Func<string, string> OsDate = f => DateTime.Now.ToString( f.Replace( "%Y", "yyyy" ).Replace( "%m", "MM" ).Replace( "%d", "dd" ).Replace( "%H", "HH" ).Replace( "%M", "mm" ).Replace( "%S", "ss" ) );

	public static bool Truthy( object? v ) => v is not null && v is not false;

	// ---------------------------------------------------------------- values

	public static bool IsNum( object? v ) => v is double or int or long or float;

	public static double N( object? v ) => v switch
	{
		double x => x,
		int i => i,
		long l => l,
		float f => f,
		string s when Lua.ToNumber( s ) is double p => p,
		_ => throw new LuaError( "attempt to perform arithmetic on a " + GmodLib.type( v ) + " value" ),
	};

	public static string S( object? v ) => v switch
	{
		string s => s,
		double or int or long or float => Lua.Num( N( v ) ),
		_ => throw new LuaError( "attempt to concatenate a " + GmodLib.type( v ) + " value" ),
	};

	public static bool Eq( object? a, object? b )
	{
		if ( a == null || b == null ) return a == null && b == null;
		if ( a is string sa ) return b is string sb && sa == sb;
		if ( a is bool ba ) return b is bool bb && ba == bb;
		if ( IsNum( a ) && IsNum( b ) ) return N( a ) == N( b );
		return ReferenceEquals( a, b );
	}

	public static object? Add( object? a, object? b ) => N( a ) + N( b );
	public static object? Sub( object? a, object? b ) => N( a ) - N( b );
	public static object? Mul( object? a, object? b ) => N( a ) * N( b );
	public static object? Div( object? a, object? b ) => N( a ) / N( b );
	public static object? Mod( object? a, object? b ) { var x = N( a ); var y = N( b ); return x - Math.Floor( x / y ) * y; }
	public static object? Pow( object? a, object? b ) => Math.Pow( N( a ), N( b ) );
	public static object? Unm( object? a ) => -N( a );
	public static object? Concat( object? a, object? b ) => S( a ) + S( b );
	public static object? Len( object? a ) => a switch
	{
		string s => (double)s.Length,
		LuaT t => (double)t.Len(),
		_ => throw new LuaError( "attempt to get length of a " + GmodLib.type( a ) + " value" ),
	};

	static int Cmp( object? a, object? b )
	{
		if ( IsNum( a ) && IsNum( b ) ) return N( a ).CompareTo( N( b ) );
		if ( a is string x && b is string y ) return string.CompareOrdinal( x, y );
		throw new LuaError( "attempt to compare " + GmodLib.type( a ) + " with " + GmodLib.type( b ) );
	}

	public static bool Lt( object? a, object? b ) => IsNum( a ) && IsNum( b ) ? N( a ) < N( b ) : Cmp( a, b ) < 0;
	public static bool Le( object? a, object? b ) => IsNum( a ) && IsNum( b ) ? N( a ) <= N( b ) : Cmp( a, b ) <= 0;

	/// <summary>a and b: b is evaluated only when a is true.</summary>
	public static object? And( object? a, Func<object?> b ) => Truthy( a ) ? b() : a;

	/// <summary>a or b: b is evaluated only when a is false.</summary>
	public static object? Or( object? a, Func<object?> b ) => Truthy( a ) ? a : b();

	// ---------------------------------------------------------------- tables and calls

	public static object? Index( object? o, object? k )
	{
		if ( o is not LuaT t ) return o is string ? Str[k] : throw new LuaError( "attempt to index a " + GmodLib.type( o ) + " value" );
		var v = t[k];
		if ( v != null || t.Meta == null ) return v;
		return t.Meta["__index"] switch
		{
			LuaFn f => First( f( new object?[] { t, k } ) ),
			LuaT it => Index( it, k ),
			_ => null,
		};
	}

	public static void SetIndex( object? o, object? k, object? v )
	{
		if ( o is not LuaT t ) throw new LuaError( "attempt to index a " + GmodLib.type( o ) + " value" );
		if ( k == null ) throw new LuaError( "table index is nil" );
		t[k] = v;
	}

	public static object? Arg( object?[] a, int i ) => i < a.Length ? a[i] : null;

	public static object?[] Rest( object?[] a, int i ) => i < a.Length ? a[i..] : None;

	public static object? First( object?[] r ) => r.Length > 0 ? r[0] : null;

	public static object? At( object?[] r, int i ) => i < r.Length ? r[i] : null;

	/// <summary>f(args...) where the last argument expression was a call or ...: its values are all passed.</summary>
	public static object?[] Cat( object?[] head, object?[] tail ) => head.Length == 0 ? tail : tail.Length == 0 ? head : head.Concat( tail ).ToArray();

	public static object?[] Call( object? f, params object?[] args ) => CallA( f, args );

	/// <summary>f(...) with an argument list built at run time (the last argument expression was a call or ...).</summary>
	public static object?[] CallA( object? f, object?[] args )
	{
		if ( f is not LuaFn fn ) throw new LuaError( "attempt to call a " + GmodLib.type( f ) + " value" );
		return fn( args );
	}

	/// <summary>o:name(...) with an argument list built at run time.</summary>
	public static object?[] CallMA( object? o, string name, object?[] args )
	{
		var f = Index( o, name );
		if ( f is not LuaFn fn ) throw new LuaError( "attempt to call method '" + name + "' (a " + GmodLib.type( f ) + " value)" );
		return fn( Cat( new object?[] { o }, args ) );
	}

	public static bool Gt( object? a, object? b ) => Lt( b, a );
	public static bool Ge( object? a, object? b ) => Le( b, a );

	/// <summary>{ [k] = v, ... } in constructor order.</summary>
	public static LuaT Tbl( params (object? K, object? V)[] kv )
	{
		var t = new LuaT();
		foreach ( var (k, v) in kv )
		{
			if ( k == null ) throw new LuaError( "table index is nil" );
			t[k] = v;
		}
		return t;
	}

	/// <summary>{ ..., f() }: the values of the last call are appended from index start + 1.</summary>
	public static LuaT TblM( object?[] tail, int start, params (object? K, object? V)[] kv )
	{
		var t = Tbl( kv );
		for ( var i = 0; i < tail.Length; i++ ) t[(double)( start + i )] = tail[i];
		return t;
	}

	/// <summary>o:name(args...)</summary>
	public static object?[] CallM( object? o, string name, params object?[] args )
	{
		var f = Index( o, name );
		if ( f is not LuaFn fn ) throw new LuaError( "attempt to call method '" + name + "' (a " + GmodLib.type( f ) + " value)" );
		var all = new object?[args.Length + 1];
		all[0] = o;
		Array.Copy( args, 0, all, 1, args.Length );
		return fn( all );
	}

	/// <summary>The values a generic for loop gets from its iterator, as arrays of nvars values.</summary>
	public static IEnumerable<object?[]> ForIn( object?[] triple, int nvars )
	{
		var f = At( triple, 0 );
		var s = At( triple, 1 );
		var ctl = At( triple, 2 );
		if ( ReferenceEquals( f, PairsNext ) && s is LuaT pt )
		{
			foreach ( var kv in pt.Pairs() ) yield return Fit( new[] { kv.Key, kv.Value }, nvars );
			yield break;
		}
		if ( ReferenceEquals( f, IPairsNext ) && s is LuaT it )
		{
			for ( var i = 1; ; i++ )
			{
				var v = it[(double)i];
				if ( v == null ) yield break;
				yield return Fit( new[] { (double)i, v }, nvars );
			}
		}
		while ( true )
		{
			var r = Call( f, s, ctl );
			if ( r.Length == 0 || r[0] == null ) yield break;
			ctl = r[0];
			yield return Fit( r, nvars );
		}
	}

	static object?[] Fit( object?[] r, int n )
	{
		if ( r.Length == n ) return r;
		var o = new object?[n];
		Array.Copy( r, o, Math.Min( n, r.Length ) );
		return o;
	}

	public static object? Fn1( Func<object?[], object?> f ) => new LuaFn( a => new[] { f( a ) } );

	// ---------------------------------------------------------------- standard library

	static void Reg( LuaT lib, string name, LuaFn f ) => lib[name] = f;

	static string AsStr( object?[] a, int i, string fn )
	{
		var v = Arg( a, i );
		if ( v is string s ) return s;
		if ( IsNum( v ) ) return Lua.Num( N( v ) );
		throw new LuaError( "bad argument #" + ( i + 1 ) + " to '" + fn + "' (string expected, got " + GmodLib.type( v ) + ")" );
	}

	static double AsNum( object?[] a, int i, string fn, double? def = null )
	{
		var v = Arg( a, i );
		if ( v == null && def != null ) return def.Value;
		if ( Lua.ToNumber( v ) is double d ) return d;
		throw new LuaError( "bad argument #" + ( i + 1 ) + " to '" + fn + "' (number expected, got " + ( v == null ? "no value" : GmodLib.type( v ) ) + ")" );
	}

	/// <summary>string.sub(s, i, j) as Lua 5.1: 1-based, negative from the end.</summary>
	public static string Sub( string s, double i, double j )
	{
		var l = s.Length;
		var st = (int)Math.Truncate( i );
		var en = (int)Math.Truncate( j );
		if ( st < 0 ) { st = l + st + 1; if ( st < 1 ) st = 1; }
		else if ( st == 0 ) st = 1;
		if ( en < 0 ) en = l + en + 1;
		else if ( en > l ) en = l;
		return st > en ? "" : s.Substring( st - 1, en - st + 1 );
	}

	static object?[] Caps( object[] caps ) => caps.Select( c => (object?)c ).ToArray();

	static Lx()
	{
		G["_G"] = G;
		var str = Str;
		Reg( str, "sub", a => new object?[] { Sub( AsStr( a, 0, "sub" ), AsNum( a, 1, "sub" ), AsNum( a, 2, "sub", -1 ) ) } );
		Reg( str, "len", a => new object?[] { (double)AsStr( a, 0, "len" ).Length } );
		Reg( str, "lower", a => new object?[] { AsStr( a, 0, "lower" ).ToLowerInvariant() } );
		Reg( str, "upper", a => new object?[] { AsStr( a, 0, "upper" ).ToUpperInvariant() } );
		Reg( str, "reverse", a => new object?[] { new string( AsStr( a, 0, "reverse" ).Reverse().ToArray() ) } );
		Reg( str, "rep", a =>
		{
			var s = AsStr( a, 0, "rep" );
			var n = (int)AsNum( a, 1, "rep" );
			return new object?[] { n <= 0 ? "" : new StringBuilder( s.Length * n ).Insert( 0, s, n ).ToString() };
		} );
		Reg( str, "byte", a =>
		{
			var s = AsStr( a, 0, "byte" );
			var i = AsNum( a, 1, "byte", 1 );
			var j = AsNum( a, 2, "byte", i );
			var sub = Sub( s, i, j );
			return sub.Select( c => (object?)(double)c ).ToArray();
		} );
		Reg( str, "char", a => new object?[] { new string( a.Select( v => (char)(int)N( v ) ).ToArray() ) } );
		Reg( str, "find", a =>
		{
			var s = AsStr( a, 0, "find" );
			var p = AsStr( a, 1, "find" );
			var init = (int)AsNum( a, 2, "find", 1 );
			if ( Truthy( Arg( a, 3 ) ) )
			{
				var r = LuaPattern.FindPlain( s, p, init );
				return r == null ? new object?[] { null } : new object?[] { (double)r.Value.Start, (double)r.Value.End };
			}
			var f = LuaPattern.Find( s, p, init );
			if ( f == null ) return new object?[] { null };
			return Cat( new object?[] { (double)f.Value.Start, (double)f.Value.End }, Caps( f.Value.Captures ) );
		} );
		Reg( str, "match", a =>
		{
			var m = LuaPattern.Match( AsStr( a, 0, "match" ), AsStr( a, 1, "match" ), (int)AsNum( a, 2, "match", 1 ) );
			return m == null ? new object?[] { null } : Caps( m );
		} );
		Reg( str, "gsub", a =>
		{
			var s = AsStr( a, 0, "gsub" );
			var p = AsStr( a, 1, "gsub" );
			var max = Arg( a, 3 ) == null ? int.MaxValue : (int)AsNum( a, 3, "gsub" );
			var repl = Arg( a, 2 );
			(string Result, int Count) r;
			if ( repl is string || IsNum( repl ) ) r = LuaPattern.Gsub( s, p, S( repl ), max );
			else if ( repl is LuaT rt ) r = LuaPattern.Gsub( s, p, c => rt[c[0]], max );
			else if ( repl is LuaFn rf ) r = LuaPattern.Gsub( s, p, c => First( rf( Caps( c ) ) ), max );
			else throw new LuaError( "bad argument #3 to 'gsub' (string/function/table expected, got " + GmodLib.type( repl ) + ")" );
			return new object?[] { r.Result, (double)r.Count };
		} );
		Reg( str, "format", a => new object?[] { Format( AsStr( a, 0, "format" ), Rest( a, 1 ) ) } );
		Reg( str, "GetPathFromFilename", a => new object?[] { LuaPattern.Match( AsStr( a, 0, "GetPathFromFilename" ), "^(.*[/\\\\])[^/\\\\]-$" )?[0] as string ?? "" } );
		G["string"] = str;

		var table = new LuaT();
		Reg( table, "insert", a =>
		{
			var t = (LuaT)a[0]!;
			if ( a.Length >= 3 ) t.Insert( (int)AsNum( a, 1, "insert" ), a[2] );
			else t.Insert( Arg( a, 1 ) );
			return None;
		} );
		Reg( table, "remove", a =>
		{
			var t = (LuaT)a[0]!;
			return new[] { a.Length >= 2 ? t.Remove( (int)AsNum( a, 1, "remove" ) ) : t.Remove() };
		} );
		Reg( table, "concat", a =>
		{
			var t = (LuaT)a[0]!;
			var sep = Arg( a, 1 ) == null ? "" : AsStr( a, 1, "concat" );
			var i = (int)AsNum( a, 2, "concat", 1 );
			var j = (int)AsNum( a, 3, "concat", t.Len() );
			var sb = new List<string>();
			for ( var k = i; k <= j; k++ ) sb.Add( S( t[(double)k] ) );
			return new object?[] { string.Join( sep, sb ) };
		} );
		G["table"] = table;

		var math = new LuaT();
		Reg( math, "floor", a => new object?[] { Math.Floor( AsNum( a, 0, "floor" ) ) } );
		Reg( math, "ceil", a => new object?[] { Math.Ceiling( AsNum( a, 0, "ceil" ) ) } );
		Reg( math, "abs", a => new object?[] { Math.Abs( AsNum( a, 0, "abs" ) ) } );
		Reg( math, "min", a => new object?[] { a.Select( ( _, i ) => AsNum( a, i, "min" ) ).Min() } );
		Reg( math, "max", a => new object?[] { a.Select( ( _, i ) => AsNum( a, i, "max" ) ).Max() } );
		G["math"] = math;

		var os = new LuaT();
		Reg( os, "date", a => new object?[] { OsDate( AsStr( a, 0, "date" ) ) } );
		G["os"] = os;

		var file = new LuaT();
		Reg( file, "Read", a => new object?[] { FileRead( AsStr( a, 0, "Read" ) ) } );
		Reg( file, "Write", a => { FileWrite( AsStr( a, 0, "Write" ), AsStr( a, 1, "Write" ) ); return None; } );
		G["file"] = file;

		Reg( G, "tonumber", a =>
		{
			var v = Arg( a, 0 );
			if ( Arg( a, 1 ) != null && v is string s )
			{
				try { return new object?[] { (double)Convert.ToInt64( s.Trim(), (int)N( a[1] ) ) }; }
				catch ( Exception ) { return new object?[] { null }; }
			}
			return new object?[] { Lua.ToNumber( v ) };
		} );
		Reg( G, "tostring", a => new object?[] { Arg( a, 0 ) switch { LuaT => "table: 0x00000000", LuaFn => "function: 0x00000000", var v => Lua.ToStr( v ) } } );
		Reg( G, "type", a => new object?[] { Arg( a, 0 ) switch { LuaFn => "function", var v => GmodLib.type( v ) } } );
		PairsNext = a => new object?[] { null };
		IPairsNext = a => new object?[] { null };
		Reg( G, "next", PairsNext );
		Reg( G, "pairs", a => new object?[] { PairsNext, a[0], null } );
		Reg( G, "ipairs", a => new object?[] { IPairsNext, a[0], 0.0 } );
		Reg( G, "select", a =>
		{
			if ( Arg( a, 0 ) is "#" ) return new object?[] { (double)( a.Length - 1 ) };
			var n = (int)AsNum( a, 0, "select" );
			return n < 0 ? a[( a.Length + n )..] : n >= a.Length ? None : a[n..];
		} );
		Reg( G, "error", a => throw new LuaError( Arg( a, 0 ) is string s ? s : Lua.ToStr( Arg( a, 0 ) ) ) );
		Reg( G, "assert", a =>
		{
			if ( !Truthy( Arg( a, 0 ) ) ) throw new LuaError( Arg( a, 1 ) is string s ? s : "assertion failed!" );
			return a;
		} );
		Reg( G, "print", a => { Print( string.Join( "\t", a.Select( Lua.ToStr ) ) ); return None; } );
		Reg( G, "collectgarbage", a => None );
		Reg( G, "include", a =>
		{
			var path = AsStr( a, 0, "include" );
			if ( !Includes.TryGetValue( path, out var load ) ) throw new LuaError( "include: no translation registered for " + path );
			load();
			return None;
		} );
	}

	/// <summary>string.format with the conversions %d %i %s %x %X %c %f %g %e %o %%, flags, width and precision.</summary>
	public static string Format( string fmt, object?[] args )
	{
		var sb = new StringBuilder();
		var ai = 0;
		for ( var i = 0; i < fmt.Length; i++ )
		{
			var c = fmt[i];
			if ( c != '%' ) { sb.Append( c ); continue; }
			i++;
			if ( i >= fmt.Length ) throw new LuaError( "invalid option '%' to 'format'" );
			if ( fmt[i] == '%' ) { sb.Append( '%' ); continue; }
			var flags = "";
			while ( i < fmt.Length && "-+ #0".IndexOf( fmt[i] ) >= 0 ) flags += fmt[i++];
			var width = 0;
			while ( i < fmt.Length && char.IsDigit( fmt[i] ) ) width = width * 10 + ( fmt[i++] - '0' );
			var prec = -1;
			if ( i < fmt.Length && fmt[i] == '.' )
			{
				i++; prec = 0;
				while ( i < fmt.Length && char.IsDigit( fmt[i] ) ) prec = prec * 10 + ( fmt[i++] - '0' );
			}
			var conv = fmt[i];
			var arg = ai < args.Length ? args[ai] : null;
			ai++;
			string body;
			switch ( conv )
			{
				case 'd': case 'i':
				{
					var n = (long)Math.Truncate( N( arg ) );
					body = Math.Abs( n ).ToString();
					if ( prec >= 0 ) body = body.PadLeft( prec, '0' );
					var sign = n < 0 ? "-" : flags.Contains( '+' ) ? "+" : flags.Contains( ' ' ) ? " " : "";
					if ( flags.Contains( '0' ) && !flags.Contains( '-' ) && prec < 0 ) body = body.PadLeft( Math.Max( 0, width - sign.Length ), '0' );
					body = sign + body;
					break;
				}
				case 'x': case 'X': case 'o':
				{
					var n = (long)Math.Truncate( N( arg ) );
					body = conv == 'o' ? Convert.ToString( n, 8 ) : n.ToString( conv == 'x' ? "x" : "X" );
					if ( prec >= 0 ) body = body.PadLeft( prec, '0' );
					if ( flags.Contains( '0' ) && !flags.Contains( '-' ) ) body = body.PadLeft( width, '0' );
					break;
				}
				case 'c': body = ( (char)(int)N( arg ) ).ToString(); break;
				case 's':
					body = arg is string s ? s : Lua.ToStr( arg );
					if ( prec >= 0 && body.Length > prec ) body = body.Substring( 0, prec );
					break;
				case 'f': case 'F': body = CPrintf.F( Math.Abs( N( arg ) ), prec < 0 ? 6 : prec ); if ( N( arg ) < 0 ) body = "-" + body; break;
				case 'e': case 'E': body = CPrintf.E( Math.Abs( N( arg ) ), prec < 0 ? 6 : prec, conv == 'E' ); if ( N( arg ) < 0 ) body = "-" + body; break;
				case 'g': case 'G': body = CPrintf.G( Math.Abs( N( arg ) ), prec < 0 ? 6 : prec, conv == 'G' ); if ( N( arg ) < 0 ) body = "-" + body; break;
				default: throw new LuaError( "invalid option '%" + conv + "' to 'format'" );
			}
			sb.Append( flags.Contains( '-' ) ? body.PadRight( width ) : body.PadLeft( width ) );
		}
		return sb.ToString();
	}
}

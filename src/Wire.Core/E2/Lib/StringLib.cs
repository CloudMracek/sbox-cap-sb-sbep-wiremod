using System;
using System.Collections.Generic;
using System.Text;
using Wire.Gates;

namespace Wire.E2.Lib;

/// <summary>core/string.lua: string operators and functions, with LuaJIT / GMod string semantics.</summary>
public static class StringLib
{
	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;
	static double B( bool b ) => b ? 1.0 : 0.0;

	/// <summary>A Lua error caught by pcall: anything but an E2 runtime exception (perf, exit, thrown errors).</summary>
	static bool IsLuaError( Exception ex ) => ex is not E2RuntimeException;

	// ---- GMod / wire helpers ----

	/// <summary>The chunk name and line prefixed to WireLib.CheckRegex's error (error(msg) at level 1).</summary>
	public const string CheckRegexWhere = "lua/wire/wireshared.lua:1405: ";

	static readonly double[] RegexLimits = { 50000000, 15000, 500, 150, 70, 40 };

	/// <summary>WireLib.CheckRegex(data, pattern): raises "Regex is too complex! ..." for patterns that could take too long.</summary>
	public static void CheckRegex( string data, string pattern )
	{
		// strip escaped things
		var (stripped, nrepl) = LuaPattern.Gsub( pattern, "%%.", "" );
		// strip bracketed things
		var (stripped2, nrepl2) = LuaPattern.Gsub( stripped, "%[.-%]", "" );
		// strip captures
		stripped = LuaPattern.Gsub( stripped2, "[()]", "" ).Result;
		// Find extenders
		int n = LuaPattern.Gsub( stripped, "[%+%-%*]", "" ).Count;
		string msg;
		if ( n <= 5 )
		{
			double limit = RegexLimits[n];
			if ( (double)data.Length * (stripped.Length + nrepl - n + nrepl2) > limit )
				msg = n + " ext search length too long (" + Lua.Num( limit ) + " max)";
			else return;
		}
		else msg = "too many extenders";
		throw new WireException( CheckRegexWhere + "Regex is too complex! " + msg );
	}

	/// <summary>string.ToTable(str)</summary>
	static List<object?> ToTable( string str )
	{
		var tbl = new List<object?>( str.Length );
		foreach ( var c in str ) tbl.Add( c.ToString() );
		return tbl;
	}

	/// <summary>GMod's string.Explode(separator, str, withpattern)</summary>
	public static List<object?> Explode( string separator, string str, bool withpattern = false )
	{
		if ( separator == "" ) return ToTable( str );

		var ret = new List<object?>();
		int currentPos = 1;
		for ( int i = 1; i <= str.Length; i++ )
		{
			int startPos, endPos;
			if ( withpattern )
			{
				var f = LuaPattern.Find( str, separator, currentPos );
				if ( f == null ) break;
				(startPos, endPos) = (f.Value.Start, f.Value.End);
			}
			else
			{
				var f = LuaPattern.FindPlain( str, separator, currentPos );
				if ( f == null ) break;
				(startPos, endPos) = f.Value;
			}
			// ret[i] = ...: i is always #ret + 1 here, as every iteration either appends or breaks.
			ret.Add( Lua.Sub( str, currentPos, startPos - 1 ) );
			currentPos = endPos + 1;
		}
		ret.Add( Lua.Sub( str, currentPos ) );
		return ret;
	}

	/// <summary>GMod's string.Replace(str, tofind, toreplace)</summary>
	public static string Replace( string str, string tofind, string toreplace )
	{
		var tbl = Explode( tofind, str );
		if ( tbl.Count > 0 )
		{
			var sb = new StringBuilder();
			for ( int i = 0; i < tbl.Count; i++ )
			{
				if ( i > 0 ) sb.Append( toreplace );
				sb.Append( (string)tbl[i]! );
			}
			return sb.ToString();
		}
		return str;
	}

	/// <summary>
	/// LuaJIT tonumber(s, base) for base != 10: optional whitespace and sign, then strtoul digits (a "0x" prefix
	/// in base 16), optional trailing whitespace; anything else is nil.
	/// </summary>
	public static double? ToNumberBase( string s, int @base )
	{
		if ( @base == 10 ) return Lua.ToNumber( s );
		int end = s.IndexOf( '\0' );
		if ( end < 0 ) end = s.Length;
		int p = 0;
		static bool Space( char c ) => c == ' ' || (c >= '\t' && c <= '\r');
		static int Digit( char c ) => c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'z' ? c - 'a' + 10 : c >= 'A' && c <= 'Z' ? c - 'A' + 10 : 99;
		while ( p < end && Space( s[p] ) ) p++;
		bool neg = false;
		if ( p < end && s[p] == '-' ) { p++; neg = true; }
		else if ( p < end && s[p] == '+' ) p++;
		if ( p >= end || !char.IsAsciiLetterOrDigit( s[p] ) ) return null;
		int q = p;
		if ( @base == 16 && q + 2 < end + 1 && s[q] == '0' && q + 1 < end && (s[q + 1] == 'x' || s[q + 1] == 'X') && q + 2 < end && Digit( s[q + 2] ) < 16 ) q += 2;
		ulong ul = 0;
		bool overflow = false;
		int start = q;
		while ( q < end && Digit( s[q] ) < @base )
		{
			ulong next = ul * (ulong)@base + (ulong)Digit( s[q] );
			if ( ul > (ulong.MaxValue - (ulong)Digit( s[q] )) / (ulong)@base ) overflow = true;
			ul = next;
			q++;
		}
		if ( q == start ) return null;
		if ( overflow ) ul = ulong.MaxValue;
		while ( q < end && Space( s[q] ) ) q++;
		if ( q != end ) return null;
		double n = ul;
		return neg ? -n : n;
	}

	// ---- GMod's utf8 library ----

	static Exception LuaErr( string msg ) => new WireException( msg );

	static int ByteAt( string s, double pos )
	{
		var b = Lua.Byte( s, pos );
		if ( b == null ) throw LuaErr( "attempt to compare nil with number" );
		return (int)b.Value;
	}

	/// <summary>strRelToAbs(str, ...): negative positions count from the end; outside 1..#str is an error.</summary>
	static double RelToAbs( string str, double v )
	{
		v = v > 0 ? v : str.Length + v + 1;
		if ( v < 1 || v > str.Length ) throw LuaErr( "bad index to string (out of range)" );
		return v;
	}

	/// <summary>decode(str, startPos): the sequence bounds and code point, or null for an invalid sequence.</summary>
	static (double Start, double End, double Code)? Decode( string str, double startPos )
	{
		startPos = RelToAbs( str, startPos );
		int b1 = ByteAt( str, startPos );
		if ( b1 < 0x80 ) return (startPos, startPos, b1);
		if ( b1 > 0xF4 || b1 < 0xC2 ) return null;
		int cont = b1 >= 0xF0 ? 3 : b1 >= 0xE0 ? 2 : 1;
		double endPos = startPos + cont;
		// str:byte(startPos + 1, endPos): only the bytes that exist are checked
		for ( double i = startPos + 1; i <= endPos && i <= str.Length; i++ )
			if ( (str[(int)i - 1] & 0xC0) != 0x80 ) return null;
		int code = b1 & (0x7F >> (cont + 1));
		for ( int i = 1; i <= cont; i++ )
		{
			var b = Lua.Byte( str, startPos + i );
			if ( b == null ) throw LuaErr( "bad argument #1 to 'band' (number expected, got nil)" );
			code = (code << 6) | ((int)b.Value & 0x3F);
		}
		return (startPos, endPos, code);
	}

	/// <summary>utf8.char(...)</summary>
	public static string Utf8Char( IReadOnlyList<double> codepoints )
	{
		var sb = new StringBuilder();
		for ( int k = 0; k < codepoints.Count; k++ )
		{
			double v = codepoints[k];
			if ( v < 0 || v > 0x10FFFF ) throw LuaErr( "bad argument #" + (k + 1) + " to char (out of range)" );
			if ( v < 0x80 ) { sb.Append( Lua.Char( v ) ); continue; }
			int x = Lua.ToBit( v );
			if ( v < 0x800 )
			{
				sb.Append( (char)(0xC0 | ((x >> 6) & 0x1F)) ).Append( (char)(0x80 | (x & 0x3F)) );
			}
			else if ( v < 0x10000 )
			{
				sb.Append( (char)(0xE0 | ((x >> 12) & 0x0F)) ).Append( (char)(0x80 | ((x >> 6) & 0x3F)) ).Append( (char)(0x80 | (x & 0x3F)) );
			}
			else
			{
				sb.Append( (char)(0xF0 | ((x >> 18) & 0x07)) ).Append( (char)(0x80 | ((x >> 12) & 0x3F)) )
					.Append( (char)(0x80 | ((x >> 6) & 0x3F)) ).Append( (char)(0x80 | (x & 0x3F)) );
			}
		}
		return sb.ToString();
	}

	/// <summary>utf8.codepoint(str, i, j)</summary>
	public static List<object?> Utf8Codepoint( string str, double i, double? j = null )
	{
		double startPos = RelToAbs( str, i ), endPos = RelToAbs( str, j ?? i );
		var ret = new List<object?>();
		double seqEnd;
		do
		{
			var d = Decode( str, startPos ) ?? throw LuaErr( "invalid UTF-8 code" );
			seqEnd = d.End;
			startPos = seqEnd + 1;
			ret.Add( d.Code );
		} while ( !(seqEnd >= endPos) );
		return ret;
	}

	/// <summary>utf8.len(str, i, j): the count, or null (false, pos) at an invalid sequence.</summary>
	public static double? Utf8Len( string str, double i = 1, double j = -1 )
	{
		double startPos = RelToAbs( str, i ), endPos = RelToAbs( str, j );
		double len = 0, seqEnd;
		do
		{
			var d = Decode( str, startPos );
			if ( d == null ) return null;
			seqEnd = d.Value.End;
			startPos = seqEnd + 1;
			len++;
		} while ( !(seqEnd >= endPos) );
		return len;
	}

	static string ToUnicodeChar( E2Context self, IReadOnlyList<object?> args )
	{
		int count = args.Count;
		if ( count == 0 ) return "";
		self.Prf += count * 4;
		var codepoints = new List<double>();
		foreach ( var value in args )
		{
			if ( value is double d )
			{
				d = Math.Floor( d );
				if ( 0 <= d && d <= 0x10FFFF ) codepoints.Add( d );
			}
		}
		return Utf8Char( codepoints );
	}

	/// <summary>gmatch(self, this, pattern): a table of capture arrays.</summary>
	static E2Table Gmatch( E2Context self, string str, string pattern )
	{
		var ret = new E2Table();
		int num = 0;
		foreach ( var caps in LuaPattern.Gmatch( str, pattern ) )
		{
			num++;
			ret.N[num] = new List<object?>( caps );
			ret.NTypes[num] = "r";
		}
		self.Prf += num;
		ret.Size = num;
		return ret;
	}

	static void PerfCheck( E2Context self )
	{
		if ( self.Prf > E2Quota.TickQuota ) throw E2RuntimeException.Str( "perf" );
	}

	static IEnumerable<(object? Key, object? Value)> IterChars( string str )
	{
		for ( int i = 1; i <= str.Length; i++ ) yield return ((double)i, str[i - 1].ToString());
	}

	static IEnumerable<(object? Key, object? Value)> IterBytes( string str )
	{
		for ( int i = 1; i <= str.Length; i++ ) yield return ((double)i, (double)str[i - 1]);
	}

	public static void Register( E2Registry r )
	{
		r.SetCost( 3 );

		r.RegisterOperator( "iter", "ns=s", "", ( state, a, t ) =>
		{
			var str = S( a[0] );
			state.Prf += str.Length;
			return IterChars( str );
		} );

		r.RegisterOperator( "iter", "nn=s", "", ( state, a, t ) =>
		{
			var str = S( a[0] );
			state.Prf += str.Length;
			return IterBytes( str );
		} );

		r.Def( "number operator_is(string this)", ( s, a, t ) => B( S( a[0] ) != "" ) );

		r.Def( "number operator>=(string lhs, string rhs)", ( s, a, t ) => { var (x, y) = (S( a[0] ), S( a[1] )); s.Prf += Math.Min( x.Length, y.Length ) / 10.0; return B( string.CompareOrdinal( x, y ) >= 0 ); } );
		r.Def( "number operator<=(string lhs, string rhs)", ( s, a, t ) => { var (x, y) = (S( a[0] ), S( a[1] )); s.Prf += Math.Min( x.Length, y.Length ) / 10.0; return B( string.CompareOrdinal( x, y ) <= 0 ); } );
		r.Def( "number operator>(string lhs, string rhs)", ( s, a, t ) => { var (x, y) = (S( a[0] ), S( a[1] )); s.Prf += Math.Min( x.Length, y.Length ) / 10.0; return B( string.CompareOrdinal( x, y ) > 0 ); } );
		r.Def( "number operator<(string lhs, string rhs)", ( s, a, t ) => { var (x, y) = (S( a[0] ), S( a[1] )); s.Prf += Math.Min( x.Length, y.Length ) / 10.0; return B( string.CompareOrdinal( x, y ) < 0 ); } );

		r.SetCost( 1 );

		r.Def( "string operator+(string lhs, string rhs)", ( s, a, t ) => { var (x, y) = (S( a[0] ), S( a[1] )); s.Prf += x.Length * 0.01 + y.Length * 0.01; return x + y; } );
		r.Def( "string operator+(string lhs, number rhs)", ( s, a, t ) => { var x = S( a[0] ); s.Prf += x.Length * 0.01; return x + Lua.Num( N( a[1] ) ); } );
		r.Def( "string operator+(number lhs, string rhs)", ( s, a, t ) => { var y = S( a[1] ); s.Prf += y.Length * 0.01; return Lua.Num( N( a[0] ) ) + y; } );

		r.SetCost( 2 );

		r.Def( "number string:toNumber()", ( s, a, t ) => Lua.ToNumber( S( a[0] ) ) ?? 0.0 );
		r.Def( "number string:toNumber(number base)", ( s, a, t ) =>
		{
			var b = N( a[1] );
			if ( b < 2 || b > 36 ) return s.Throw( "Base out of range", 0.0 );
			return ToNumberBase( S( a[0] ), Lua.ToInt( b ) ) ?? 0.0;
		} );

		r.SetCost( 1 );

		r.Def( "string toChar(number n)", ( s, a, t ) =>
		{
			var n = N( a[0] );
			if ( double.IsNaN( n ) || n < 0 || n > 255 ) return s.Throw( "Invalid argument (" + Lua.Num( n ) + ") (must not be NaN and be between 0 and 255)", "" );
			return Lua.Char( n );
		} );
		r.Def( "number toByte(string c)", ( s, a, t ) => Lua.Byte( S( a[0] ), 1 ) ?? -1.0 );
		r.Def( "number toByte(string str, number idx)", ( s, a, t ) => Lua.Byte( S( a[0] ), N( a[1] ) ) ?? -1.0 );

		r.SetCost( 5 );

		r.Def( "string toUnicodeChar(number byte)", ( s, a, t ) =>
		{
			var b = N( a[0] );
			if ( double.IsNaN( b ) || b < 1 || b > 1114112 ) return s.Throw( "Invalid argument (" + Lua.Num( b ) + ") (must not be NaN and be between 1 and 1,114,112)", "" );
			return Utf8Char( new[] { b } );
		} );
		r.Def( "number toUnicodeByte(string c)", ( s, a, t ) =>
		{
			var c = S( a[0] );
			if ( c == "" ) return -1.0;
			return Utf8Codepoint( c, 1 )[0];
		} );

		r.SetCost( 1 );

		r.Def( "string string:index(number idx)", ( s, a, t ) => { int i = Lua.ToInt( N( a[1] ) ); return Lua.Sub( S( a[0] ), i, i ); }, "[deprecated = \"Use the indexing operator instead\"]" );
		r.Def( "string string:left(number idx)", ( s, a, t ) => Lua.Sub( S( a[0] ), 1, Lua.ToInt( N( a[1] ) ) ) );
		r.Def( "string string:right(number idx)", ( s, a, t ) => Lua.Sub( S( a[0] ), Lua.ToInt( -N( a[1] ) ) ) );
		r.Def( "string string:sub(number start, number finish)", ( s, a, t ) => Lua.Sub( S( a[0] ), Lua.ToInt( N( a[1] ) ), Lua.ToInt( N( a[2] ) ) ) );
		r.Def( "string string:sub(start)", ( s, a, t ) => Lua.Sub( S( a[0] ), Lua.ToInt( N( a[1] ) ) ) );

		r.RegisterOperator( "indexget", "sn", "s", ( state, a, t ) => { int i = Lua.ToInt( N( a[1] ) ); return Lua.Sub( S( a[0] ), i, i ); } );

		r.Def( "string string:upper()", ( s, a, t ) => Lua.Upper( S( a[0] ) ) );
		r.Def( "string string:lower()", ( s, a, t ) => Lua.Lower( S( a[0] ) ) );
		r.Def( "number string:length()", ( s, a, t ) => (double)S( a[0] ).Length );

		r.SetCost( 10 );

		r.Def( "number string:unicodeLength()", ( s, a, t ) =>
		{
			var str = S( a[0] );
			double length = 0;
			int i = 1;
			while ( i <= str.Length )
			{
				int b = str[i - 1];
				if ( b >= 240 ) i += 4;
				else if ( b >= 224 ) i += 3;
				else if ( b >= 192 ) i += 2;
				else i += 1;
				length++;
			}
			s.Prf += length * 0.1;
			return length;
		} );

		r.SetCost( 3 );

		r.Def( "string string:repeat(number times)", ( s, a, t ) =>
		{
			var str = S( a[0] );
			var times = N( a[1] );
			var len = str.Length * times;
			if ( len <= 0 || double.IsNaN( len ) ) return "";

			s.Prf += len * 0.01;
			PerfCheck( s );

			int n = Lua.ToInt( times );
			if ( n <= 0 ) return "";
			var sb = new StringBuilder( str.Length * n );
			for ( int i = 0; i < n; i++ ) sb.Append( str );
			return sb.ToString();
		} );

		r.SetCost( 2 );

		r.Def( "string string:trim()", ( s, a, t ) => E2Debug.Trim( S( a[0] ) ) );
		r.Def( "string string:trimLeft()", ( s, a, t ) => E2Debug.TrimLeft( S( a[0] ) ) );
		r.Def( "string string:trimRight()", ( s, a, t ) => E2Debug.TrimRight( S( a[0] ) ) );

		r.SetCost( 10 );

		r.Def( "number string:findRE(string pattern)", ( s, a, t ) =>
		{
			var (str, pattern) = (S( a[0] ), S( a[1] ));
			try
			{
				CheckRegex( str, pattern );
				return (double?)LuaPattern.Find( str, pattern )?.Start ?? 0.0;
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, 0.0 ); }
		} );
		r.Def( "number string:findRE(string pattern, start)", ( s, a, t ) =>
		{
			var (str, pattern) = (S( a[0] ), S( a[1] ));
			try
			{
				CheckRegex( str, pattern );
				return (double?)LuaPattern.Find( str, pattern, Lua.ToInt( N( a[2] ) ) )?.Start ?? 0.0;
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, 0.0 ); }
		} );

		r.SetCost( 6 );

		r.Def( "number string:find(string needle)", ( s, a, t ) => (double?)LuaPattern.FindPlain( S( a[0] ), S( a[1] ), 1 )?.Start ?? 0.0 );
		r.Def( "number string:find(string needle, start)", ( s, a, t ) => (double?)LuaPattern.FindPlain( S( a[0] ), S( a[1] ), N( a[2] ) )?.Start ?? 0.0 );

		r.SetCost( 8 );

		r.Def( "string string:replace(string needle, string new)", ( s, a, t ) =>
		{
			var (str, needle, nw) = (S( a[0] ), S( a[1] ), S( a[2] ));
			if ( needle == "" ) return str;
			s.Prf += str.Length * 0.1 + nw.Length * 0.1;
			PerfCheck( s );
			return Replace( str, needle, nw );
		} );

		r.SetCost( 12 );

		r.Def( "string string:replaceRE(string pattern, string new)", ( s, a, t ) =>
		{
			var (str, pattern, nw) = (S( a[0] ), S( a[1] ), S( a[2] ));
			s.Prf += str.Length * 0.1 + nw.Length * 0.1;
			PerfCheck( s );
			try
			{
				CheckRegex( str, pattern );
				return LuaPattern.Gsub( str, pattern, nw ).Result;
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, "" ); }
		} );

		r.SetCost( 2 );

		r.Def( "array string:explode(string delim)", ( s, a, t ) =>
		{
			var str = S( a[0] );
			var ret = Explode( S( a[1] ), str );
			s.Prf += ret.Count * 0.3 + str.Length * 0.1;
			return ret;
		} );

		r.SetCost( 5 );

		r.Def( "array string:explodeRE( string delim )", ( s, a, t ) =>
		{
			var (str, delim) = (S( a[0] ), S( a[1] ));
			s.Prf += str.Length * 0.1;
			List<object?> ret;
			try
			{
				CheckRegex( str, delim );
				ret = Explode( delim, str, true );
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, new List<object?>() ); }

			s.Prf += ret.Count * 0.3;
			return ret;
		} );

		r.SetCost( 6 );

		r.Def( "string string:reverse()", ( s, a, t ) =>
		{
			var c = S( a[0] ).ToCharArray();
			Array.Reverse( c );
			return new string( c );
		} );

		r.SetCost( 3 );

		r.Def( "string format(string fmt, ...args)", ( s, a, t ) =>
		{
			var args = new object?[a.Length - 1];
			Array.Copy( a, 1, args, 0, args.Length );
			s.Prf += args.Length * 2;
			try { return G.Fmt( S( a[0] ), args ); }
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, "" ); }
		} );

		r.SetCost( 10 );

		r.Def( "array string:match(string pattern)", ( s, a, t ) =>
		{
			var (str, pattern) = (S( a[0] ), S( a[1] ));
			try
			{
				CheckRegex( str, pattern );
				var m = LuaPattern.Match( str, pattern );
				return m == null ? new List<object?>() : new List<object?>( m );
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, new List<object?>() ); }
		} );
		r.Def( "array string:match(string pattern, position)", ( s, a, t ) =>
		{
			var (str, pattern) = (S( a[0] ), S( a[1] ));
			try
			{
				CheckRegex( str, pattern );
				var m = LuaPattern.Match( str, pattern, Lua.ToInt( N( a[2] ) ) );
				return m == null ? new List<object?>() : new List<object?>( m );
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, new List<object?>() ); }
		} );

		r.SetCost( 12 );

		r.Def( "table string:gmatch(string pattern)", ( s, a, t ) =>
		{
			var (str, pattern) = (S( a[0] ), S( a[1] ));
			try
			{
				CheckRegex( str, pattern );
				return Gmatch( s, str, pattern );
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, new E2Table() ); }
		} );
		r.Def( "table string:gmatch(string pattern, position)", ( s, a, t ) =>
		{
			// this = this:Right(-position - 1), i.e. string.sub(this, position + 1)
			var str = Lua.Sub( S( a[0] ), Lua.ToInt( -(-N( a[2] ) - 1) ) );
			var pattern = S( a[1] );
			try
			{
				CheckRegex( str, pattern );
				return Gmatch( s, str, pattern );
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, new E2Table() ); }
		} );

		r.SetCost( 10 );

		r.Def( "string string:matchFirst(string pattern)", ( s, a, t ) =>
		{
			var (str, pattern) = (S( a[0] ), S( a[1] ));
			try
			{
				CheckRegex( str, pattern );
				return LuaPattern.Match( str, pattern )?[0] ?? "";
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, "" ); }
		} );
		r.Def( "string string:matchFirst(string pattern, position)", ( s, a, t ) =>
		{
			var (str, pattern) = (S( a[0] ), S( a[1] ));
			try
			{
				CheckRegex( str, pattern );
				return LuaPattern.Match( str, pattern, Lua.ToInt( N( a[2] ) ) )?[0] ?? "";
			}
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return s.Throw( ex.Message, "" ); }
		} );

		r.SetCost( 3 );

		r.Def( "string toUnicodeChar(...args)", ( s, a, t ) => ToUnicodeChar( s, a ) );
		r.Def( "string toUnicodeChar(array args)", ( s, a, t ) => ToUnicodeChar( s, (List<object?>)a[0]! ) );

		r.Def( "array string:toUnicodeByte(number startPos, number endPos)", ( s, a, t ) =>
		{
			var str = S( a[0] );
			if ( str.Length == 0 ) return new List<object?>();
			List<object?> codepoints;
			try { codepoints = Utf8Codepoint( str, N( a[1] ), N( a[2] ) ); }
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return new List<object?>(); }
			s.Prf += codepoints.Count * 3;
			return codepoints;
		} );

		r.Def( "number string:unicodeLength(number startPos, number endPos)", ( s, a, t ) =>
		{
			var str = S( a[0] );
			if ( str.Length == 0 ) return 0.0;
			s.Prf += str.Length;
			try { return Utf8Len( str, N( a[1] ), N( a[2] ) ) ?? -1.0; }
			catch ( Exception ex ) when ( IsLuaError( ex ) ) { return -1.0; }
		} );

		r.SetCost( 10 );

		r.Def( "string compress(string plaintext)", ( s, a, t ) =>
		{
			var text = S( a[0] );
			if ( text.Length > 32768 ) return s.Throw( "Input string is too long!", "" );
			s.Prf += text.Length * 0.1;
			return System.Text.Encoding.Latin1.GetString( Lzma.Compress( System.Text.Encoding.Latin1.GetBytes( text ) ) );
		} );

		r.Def( "string decompress(string compressed)", ( s, a, t ) =>
		{
			var text = S( a[0] );
			if ( text.Length > 32768 ) return s.Throw( "Input string is too long!", "" );
			s.Prf += text.Length * 0.5;
			var plain = Lzma.Decompress( System.Text.Encoding.Latin1.GetBytes( text ) );
			return plain != null ? System.Text.Encoding.Latin1.GetString( plain ) : s.Throw( "Invalid input for decompression!", "" );
		} );

		r.SetCost( 5 );

		r.Def( "string hashCRC(string text)", ( s, a, t ) => HashGeneric( s, S( a[0] ), Hashes.Crc ), "[nodiscard]" );
		r.Def( "string hashMD5(string text)", ( s, a, t ) => HashGeneric( s, S( a[0] ), Hashes.Md5 ), "[nodiscard]" );
		r.Def( "string hashSHA1(string text)", ( s, a, t ) => HashGeneric( s, S( a[0] ), Hashes.Sha1 ), "[nodiscard]" );
		r.Def( "string hashSHA256(string text)", ( s, a, t ) => HashGeneric( s, S( a[0] ), Hashes.Sha256 ), "[nodiscard]" );
	}

	static string HashGeneric( E2Context self, string text, Func<string, string> func )
	{
		int len = text.Length;
		if ( len > 131072 ) throw self.ForceThrow( "Input string is too long!" );
		self.Prf += len * 0.01;
		return func( text );
	}
}

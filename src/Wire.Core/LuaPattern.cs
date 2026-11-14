using System;
using System.Text;

namespace Wire;

/// <summary>
/// Lua 5.1 / LuaJIT string patterns (lib_string.c match machinery) over strings whose chars are bytes.
/// The pattern ends at its first '\0' as in C; match recursion is capped at 200 levels ("pattern too
/// complex", LJ_MAX_XLEVEL); character classes are ASCII-only like LuaJIT's lj_char_* tables.
/// Lua errors are raised as <see cref="WireException"/>.
/// </summary>
public static class LuaPattern
{
	const int CapUnfinished = -1, CapPosition = -2, MaxCaptures = 32, MaxLevel = 200;

	sealed class State
	{
		public required string Src;
		public required string Pat;
		public int Level, Depth;
		public readonly int[] CapInit = new int[MaxCaptures];
		public readonly int[] CapLen = new int[MaxCaptures];
		/// <summary>*p, reading '\0' past the end like the NUL terminator.</summary>
		public char P( int i ) => i < Pat.Length ? Pat[i] : '\0';
		public char S( int i ) => i < Src.Length ? Src[i] : '\0';
	}

	static bool IsLower( int c ) => c >= 'a' && c <= 'z';
	static bool IsUpper( int c ) => c >= 'A' && c <= 'Z';
	static bool IsAlpha( int c ) => IsLower( c ) || IsUpper( c );
	static bool IsDigit( int c ) => c >= '0' && c <= '9';
	static bool IsSpace( int c ) => c == ' ' || (c >= '\t' && c <= '\r');
	static bool IsCntrl( int c ) => c < 32 || c == 127;
	static bool IsPunct( int c ) => c >= 33 && c <= 126 && !IsAlpha( c ) && !IsDigit( c );
	static bool IsXDigit( int c ) => IsDigit( c ) || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

	static int ToLower( int c ) => IsUpper( c ) ? c + 32 : c;

	static bool MatchClass( int c, int cl )
	{
		bool res;
		switch ( ToLower( cl ) )
		{
			case 'a': res = IsAlpha( c ); break;
			case 'c': res = IsCntrl( c ); break;
			case 'd': res = IsDigit( c ); break;
			case 'l': res = IsLower( c ); break;
			case 'p': res = IsPunct( c ); break;
			case 's': res = IsSpace( c ); break;
			case 'u': res = IsUpper( c ); break;
			case 'w': res = IsAlpha( c ) || IsDigit( c ); break;
			case 'x': res = IsXDigit( c ); break;
			case 'z': res = c == 0; break;
			default: return cl == c;
		}
		return IsLower( cl ) ? res : !res;
	}

	static int ClassEnd( State ms, int p )
	{
		switch ( ms.P( p++ ) )
		{
			case '%':
				if ( ms.P( p ) == '\0' ) throw new WireException( "malformed pattern (ends with '%')" );
				return p + 1;
			case '[':
				if ( ms.P( p ) == '^' ) p++;
				do
				{
					if ( ms.P( p ) == '\0' ) throw new WireException( "malformed pattern (missing ']')" );
					if ( ms.P( p++ ) == '%' && ms.P( p ) != '\0' ) p++;
				} while ( ms.P( p ) != ']' );
				return p + 1;
			default:
				return p;
		}
	}

	/// <summary>p at '[', ec at the closing ']'.</summary>
	static bool MatchBracketClass( State ms, int c, int p, int ec )
	{
		bool sig = true;
		if ( ms.P( p + 1 ) == '^' ) { sig = false; p++; }
		while ( ++p < ec )
		{
			if ( ms.P( p ) == '%' )
			{
				p++;
				if ( MatchClass( c, ms.P( p ) ) ) return sig;
			}
			else if ( ms.P( p + 1 ) == '-' && p + 2 < ec )
			{
				p += 2;
				if ( ms.P( p - 2 ) <= c && c <= ms.P( p ) ) return sig;
			}
			else if ( ms.P( p ) == c ) return sig;
		}
		return !sig;
	}

	static bool SingleMatch( State ms, int c, int p, int ep ) => ms.P( p ) switch
	{
		'.' => true,
		'%' => MatchClass( c, ms.P( p + 1 ) ),
		'[' => MatchBracketClass( ms, c, p, ep - 1 ),
		var pc => pc == c,
	};

	static int MatchBalance( State ms, int s, int p )
	{
		if ( ms.P( p ) == '\0' || ms.P( p + 1 ) == '\0' ) throw new WireException( "unbalanced pattern" );
		if ( ms.S( s ) != ms.P( p ) ) return -1;
		char b = ms.P( p ), e = ms.P( p + 1 );
		int cont = 1;
		while ( ++s < ms.Src.Length )
		{
			char ch = ms.Src[s];
			if ( ch == e ) { if ( --cont == 0 ) return s + 1; }
			else if ( ch == b ) cont++;
		}
		return -1;
	}

	static int MaxExpand( State ms, int s, int p, int ep )
	{
		int i = 0;
		while ( s + i < ms.Src.Length && SingleMatch( ms, ms.Src[s + i], p, ep ) ) i++;
		while ( i >= 0 )
		{
			int res = Match( ms, s + i, ep + 1 );
			if ( res != -1 ) return res;
			i--;
		}
		return -1;
	}

	static int MinExpand( State ms, int s, int p, int ep )
	{
		for ( ; ; )
		{
			int res = Match( ms, s, ep + 1 );
			if ( res != -1 ) return res;
			if ( s < ms.Src.Length && SingleMatch( ms, ms.Src[s], p, ep ) ) s++;
			else return -1;
		}
	}

	static int StartCapture( State ms, int s, int p, int what )
	{
		int level = ms.Level;
		if ( level >= MaxCaptures ) throw new WireException( "too many captures" );
		ms.CapInit[level] = s;
		ms.CapLen[level] = what;
		ms.Level = level + 1;
		int res = Match( ms, s, p );
		if ( res == -1 ) ms.Level--;
		return res;
	}

	static int EndCapture( State ms, int s, int p )
	{
		int l = -1;
		for ( int level = ms.Level - 1; level >= 0; level-- )
			if ( ms.CapLen[level] == CapUnfinished ) { l = level; break; }
		if ( l < 0 ) throw new WireException( "invalid pattern capture" );
		ms.CapLen[l] = s - ms.CapInit[l];
		int res = Match( ms, s, p );
		if ( res == -1 ) ms.CapLen[l] = CapUnfinished;
		return res;
	}

	static int MatchCapture( State ms, int s, int l )
	{
		l -= '1';
		if ( l < 0 || l >= ms.Level || ms.CapLen[l] == CapUnfinished ) throw new WireException( "invalid capture index" );
		int len = ms.CapLen[l];
		if ( ms.Src.Length - s >= len && string.CompareOrdinal( ms.Src, ms.CapInit[l], ms.Src, s, len ) == 0 ) return s + len;
		return -1;
	}

	/// <summary>Returns the end of the match starting at s, or -1.</summary>
	static int Match( State ms, int s, int p )
	{
		if ( ++ms.Depth > MaxLevel ) throw new WireException( "pattern too complex" );
		try
		{
			for ( ; ; )
			{
				switch ( ms.P( p ) )
				{
					case '(':
						return ms.P( p + 1 ) == ')' ? StartCapture( ms, s, p + 2, CapPosition ) : StartCapture( ms, s, p + 1, CapUnfinished );
					case ')':
						return EndCapture( ms, s, p + 1 );
					case '\0':
						return s;
					case '$' when ms.P( p + 1 ) == '\0':
						return s == ms.Src.Length ? s : -1;
					case '%' when ms.P( p + 1 ) == 'b':
						s = MatchBalance( ms, s, p + 2 );
						if ( s == -1 ) return -1;
						p += 4;
						continue;
					case '%' when ms.P( p + 1 ) == 'f':
					{
						p += 2;
						if ( ms.P( p ) != '[' ) throw new WireException( "missing '[' after '%f' in pattern" );
						int ep2 = ClassEnd( ms, p );
						char previous = s == 0 ? '\0' : ms.Src[s - 1];
						if ( MatchBracketClass( ms, previous, p, ep2 - 1 ) || !MatchBracketClass( ms, ms.S( s ), p, ep2 - 1 ) ) return -1;
						p = ep2;
						continue;
					}
					case '%' when IsDigit( ms.P( p + 1 ) ):
						s = MatchCapture( ms, s, ms.P( p + 1 ) );
						if ( s == -1 ) return -1;
						p += 2;
						continue;
				}
				// A single-char pattern item, possibly with a quantifier.
				int ep = ClassEnd( ms, p );
				bool m = s < ms.Src.Length && SingleMatch( ms, ms.Src[s], p, ep );
				switch ( ms.P( ep ) )
				{
					case '?':
					{
						if ( m )
						{
							int res = Match( ms, s + 1, ep + 1 );
							if ( res != -1 ) return res;
						}
						p = ep + 1;
						continue;
					}
					case '*':
						return MaxExpand( ms, s, p, ep );
					case '+':
						return m ? MaxExpand( ms, s + 1, p, ep ) : -1;
					case '-':
						return MinExpand( ms, s, p, ep );
					default:
						if ( !m ) return -1;
						s++;
						p = ep;
						continue;
				}
			}
		}
		finally { ms.Depth--; }
	}

	static string PatternOf( string p )
	{
		int z = p.IndexOf( '\0' );
		return z < 0 ? p : p.Substring( 0, z );
	}

	/// <summary>Capture i of a match [s, e) as Lua would push it (string, or number for position captures).</summary>
	static object OneCapture( State ms, int i, int s, int e )
	{
		if ( i >= ms.Level )
		{
			if ( i == 0 ) return ms.Src.Substring( s, e - s );
			throw new WireException( "invalid capture index" );
		}
		int l = ms.CapLen[i];
		if ( l == CapUnfinished ) throw new WireException( "unfinished capture" );
		if ( l == CapPosition ) return (double)(ms.CapInit[i] + 1);
		return ms.Src.Substring( ms.CapInit[i], l );
	}

	/// <summary>
	/// string.gsub(src, pattern, repl) with a string replacement: "%0".."%9" insert captures, "%" before
	/// anything else inserts that char (a trailing "%" inserts the NUL terminator). Returns the result and
	/// the number of matches.
	/// </summary>
	public static (string Result, int Count) Gsub( string src, string pattern, string repl, int maxN = int.MaxValue )
	{
		var pat = PatternOf( pattern );
		int p = 0;
		bool anchor = pat.Length > 0 && pat[0] == '^';
		if ( anchor ) p = 1;
		var ms = new State { Src = src, Pat = pat };
		var b = new StringBuilder();
		int s = 0, n = 0;
		while ( n < maxN )
		{
			ms.Level = 0; ms.Depth = 0;
			int e = Match( ms, s, p );
			if ( e != -1 )
			{
				n++;
				AddS( ms, b, repl, s, e );
			}
			if ( e != -1 && e > s ) s = e;
			else if ( s < src.Length ) b.Append( src[s++] );
			else break;
			if ( anchor ) break;
		}
		b.Append( src, s, src.Length - s );
		return (b.ToString(), n);
	}

	/// <summary>
	/// string.gsub(src, pattern, repl) with a function replacement (add_value of lstrlib): the function gets the captures (the whole match when there are
	/// none); a string or number it returns replaces the match, nil or false keeps the match.
	/// </summary>
	public static (string Result, int Count) Gsub( string src, string pattern, Func<object[], object?> repl, int maxN = int.MaxValue )
	{
		var pat = PatternOf( pattern );
		int p = 0;
		bool anchor = pat.Length > 0 && pat[0] == '^';
		if ( anchor ) p = 1;
		var ms = new State { Src = src, Pat = pat };
		var b = new StringBuilder();
		int s = 0, n = 0;
		while ( n < maxN )
		{
			ms.Level = 0; ms.Depth = 0;
			int e = Match( ms, s, p );
			if ( e != -1 )
			{
				n++;
				int ncap = ms.Level == 0 ? 1 : ms.Level;
				var caps = new object[ncap];
				for ( int i = 0; i < ncap; i++ ) caps[i] = OneCapture( ms, i, s, e );
				var r = repl( caps );
				if ( r is null or false ) b.Append( src, s, e - s );
				else if ( r is string rs ) b.Append( rs );
				else if ( r is double rd ) b.Append( Lua.Num( rd ) );
				else throw new WireException( "invalid replacement value (a " + Wire.Gmod.Gmod.type( r ) + ")" );
			}
			if ( e != -1 && e > s ) s = e;
			else if ( s < src.Length ) b.Append( src[s++] );
			else break;
			if ( anchor ) break;
		}
		b.Append( src, s, src.Length - s );
		return (b.ToString(), n);
	}

	/// <summary>string.match(src, pattern) ~= nil (str_find_aux without init): tries each start position, only the first when anchored.</summary>
	public static bool Matches( string src, string pattern )
	{
		var pat = PatternOf( pattern );
		int p = 0;
		bool anchor = pat.Length > 0 && pat[0] == '^';
		if ( anchor ) p = 1;
		var ms = new State { Src = src, Pat = pat };
		int s = 0;
		do
		{
			ms.Level = 0; ms.Depth = 0;
			if ( Match( ms, s, p ) != -1 ) return true;
		} while ( s++ < src.Length && !anchor );
		return false;
	}

	/// <summary>
	/// string.find(src, pattern, init) in pattern mode as LuaJIT's str_find_aux: init is 1-based, negative
	/// counts from the end, below 1 is 1; past #src + 1 finds nothing. Returns the 1-based start and end and
	/// the captures (strings, or doubles for position captures; empty when the pattern has none), or null.
	/// </summary>
	public static (int Start, int End, object[] Captures)? Find( string src, string pattern, int init = 1 )
	{
		int st = init < 0 ? src.Length + init : init - 1;
		if ( st < 0 ) st = 0;
		if ( st > src.Length ) return null;
		var pat = PatternOf( pattern );
		int p = 0;
		bool anchor = pat.Length > 0 && pat[0] == '^';
		if ( anchor ) p = 1;
		var ms = new State { Src = src, Pat = pat };
		int s = st;
		do
		{
			ms.Level = 0; ms.Depth = 0;
			int e = Match( ms, s, p );
			if ( e != -1 )
			{
				var caps = new object[ms.Level];
				for ( int i = 0; i < ms.Level; i++ ) caps[i] = OneCapture( ms, i, s, e );
				return (s + 1, e, caps);
			}
		} while ( s++ < src.Length && !anchor );
		return null;
	}

	/// <summary>string.match(src, pattern, init): the captures, or the whole match when there are none; null if no match.</summary>
	public static object[]? Match( string src, string pattern, int init = 1 )
	{
		var f = Find( src, pattern, init );
		if ( f == null ) return null;
		var (s, e, caps) = f.Value;
		return caps.Length > 0 ? caps : new object[] { src.Substring( s - 1, e - s + 1 ) };
	}

	/// <summary>
	/// string.gmatch(src, pattern) as LuaJIT 2.1 (gmatch_aux): '^' is not an anchor, every start position is
	/// tried, and an empty match advances by one. Yields the captures, or the whole match when there are none.
	/// </summary>
	public static System.Collections.Generic.IEnumerable<object[]> Gmatch( string src, string pattern )
	{
		var pat = PatternOf( pattern );
		var ms = new State { Src = src, Pat = pat };
		int pos = 0;
		while ( true )
		{
			object[]? found = null;
			for ( int s = pos; s <= src.Length; s++ )
			{
				ms.Level = 0; ms.Depth = 0;
				int e = Match( ms, s, 0 );
				if ( e == -1 ) continue;
				pos = e == s ? e + 1 : e;
				int n = ms.Level == 0 ? 1 : ms.Level;
				found = new object[n];
				for ( int i = 0; i < n; i++ ) found[i] = OneCapture( ms, i, s, e );
				break;
			}
			if ( found == null ) yield break;
			yield return found;
		}
	}

	static void AddS( State ms, StringBuilder b, string news, int s, int e )
	{
		int l = news.Length;
		for ( int i = 0; i < l; i++ )
		{
			if ( news[i] != '%' ) { b.Append( news[i] ); continue; }
			i++;
			char c = i < l ? news[i] : '\0';
			if ( !IsDigit( c ) ) b.Append( c );
			else if ( c == '0' ) b.Append( ms.Src, s, e - s );
			else
			{
				var cap = OneCapture( ms, c - '1', s, e );
				b.Append( cap is double d ? Lua.Num( d ) : (string)cap );
			}
		}
	}

	/// <summary>
	/// string.find(s, p, init, true) as LuaJIT: init is truncated to an integer, negative counts from the
	/// end, below 1 is 1 and past the end clamps to #s + 1. Returns the 1-based start and end, or null.
	/// </summary>
	public static (int Start, int End)? FindPlain( string s, string p, double init = 1 )
	{
		int start = Lua.ToInt( init );
		if ( start < 0 ) start += s.Length; else start--;
		if ( start < 0 ) start = 0;
		if ( start > s.Length ) start = s.Length;
		int q = s.IndexOf( p, start, StringComparison.Ordinal );
		if ( q < 0 ) return null;
		return (q + 1, q + p.Length);
	}
}

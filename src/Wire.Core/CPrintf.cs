using System;
using System.Numerics;
using System.Text;

namespace Wire;

/// <summary>
/// printf's %f / %e / %g as glibc does them: the exact decimal expansion of the double, rounded half-to-even
/// (the default rounding mode). .NET's "F"/"E" formats round exact ties away from zero (2.5 -> "3", glibc "2").
/// </summary>
public static class CPrintf
{
	/// <summary>The exact value of a finite d &gt; 0 as Digits * 10^Scale (Digits without leading zeros).</summary>
	static (string Digits, int Scale) Exact( double d )
	{
		long bits = BitConverter.DoubleToInt64Bits( d );
		int be = (int)((bits >> 52) & 0x7FF);
		long m = bits & 0xFFFFFFFFFFFFFL;
		if ( be == 0 ) be = 1; else m |= 1L << 52;
		int e2 = be - 1075;
		if ( e2 >= 0 ) return ((new BigInteger( m ) << e2).ToString(), 0);
		// m / 2^k = m * 5^k / 10^k
		return ((new BigInteger( m ) * BigInteger.Pow( 5, -e2 )).ToString(), e2);
	}

	/// <summary>The first n digits of s rounded half-to-even on the rest (n may be 0); one digit longer on carry.</summary>
	static string Round( string s, int n )
	{
		if ( n >= s.Length ) return s.PadRight( n, '0' );
		if ( n < 0 ) return "";
		var kept = s.Substring( 0, n );
		char first = s[n];
		bool tail = false;
		for ( int i = n + 1; i < s.Length && !tail; i++ ) tail = s[i] != '0';
		bool odd = n > 0 && (kept[n - 1] - '0') % 2 == 1;
		if ( !(first > '5' || (first == '5' && (tail || odd))) ) return kept;
		var c = kept.ToCharArray();
		int k = n - 1;
		while ( k >= 0 && c[k] == '9' ) c[k--] = '0';
		if ( k >= 0 ) { c[k]++; return new string( c ); }
		return "1" + new string( c );
	}

	static string Exp2( int x ) => (x < 0 ? "-" : "+") + Math.Abs( x ).ToString( "00", System.Globalization.CultureInfo.InvariantCulture );

	/// <summary>%.{prec}e of d &gt;= 0 (finite): mantissa digits and the decimal exponent after rounding.</summary>
	static (string Digits, int X) ESig( double d, int sig )
	{
		if ( d == 0 ) return (new string( '0', sig ), 0);
		var (s, scale) = Exact( d );
		int x = s.Length - 1 + scale;
		var r = Round( s, sig );
		if ( r.Length > sig ) { x++; r = r.Substring( 0, sig ); }
		return (r, x);
	}

	public static string E( double d, int prec, bool upper = false, bool alt = false )
	{
		var (r, x) = ESig( d, prec + 1 );
		var sb = new StringBuilder();
		sb.Append( r[0] );
		if ( prec > 0 || alt ) sb.Append( '.' ).Append( r, 1, r.Length - 1 );
		return sb.Append( upper ? 'E' : 'e' ).Append( Exp2( x ) ).ToString();
	}

	public static string F( double d, int prec, bool alt = false )
	{
		string r;
		if ( d == 0 ) r = "";
		else
		{
			var (s, scale) = Exact( d );
			// digits of round(d * 10^prec)
			int n = s.Length + scale + prec;
			r = n >= s.Length ? s + new string( '0', n - s.Length ) : Round( s, n );
		}
		r = r.TrimStart( '0' ).PadLeft( prec + 1, '0' );
		var ip = r.Substring( 0, r.Length - prec );
		if ( prec == 0 ) return alt ? ip + "." : ip;
		return ip + "." + r.Substring( r.Length - prec );
	}

	public static string G( double d, int prec, bool upper = false, bool alt = false )
	{
		int p = prec == 0 ? 1 : prec;
		var (_, x) = ESig( d, p );
		string r = x < -4 || x >= p ? E( d, p - 1, upper, alt ) : F( d, p - 1 - x, alt );
		if ( alt ) return r;
		int ei = r.IndexOfAny( new[] { 'e', 'E' } );
		string mant = ei >= 0 ? r.Substring( 0, ei ) : r, rest = ei >= 0 ? r.Substring( ei ) : "";
		if ( mant.Contains( '.' ) ) mant = mant.TrimEnd( '0' ).TrimEnd( '.' );
		return mant + rest;
	}
}

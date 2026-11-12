using System.Globalization;

namespace Wire.E2.Lib;

/// <summary>
/// core/steamidconv.lua: util.SteamIDFrom64 / util.SteamIDTo64 (engine functions, reimplemented):
/// From64 parses the number like strtoull and formats the low 32 bits (the account id) as STEAM_0:Y:Z;
/// To64 reads "STEAM_%u:%u:%u" (the universe is ignored) and returns "0" when that does not match.
/// </summary>
public static class SteamIdConvLib
{
	const ulong Base = 76561197960265728; // universe 1 (public), account type 1 (individual), instance 1

	public static void Register( E2Registry r )
	{
		r.SetCost( 5 );

		r.Def( "string steamIDFrom64(string community_id)", ( s, a, t ) => SteamIDFrom64( (string)a[0]! ) );
		r.Def( "string steamIDTo64(string id)", ( s, a, t ) => SteamIDTo64( (string)a[0]! ) );
	}

	static bool IsSpace( char c ) => c == ' ' || (c >= '\t' && c <= '\r');

	/// <summary>strtoul-style read at <paramref name="i"/>: whitespace, sign, decimal digits (saturating). Null if no digits.</summary>
	static ulong? ReadUnsigned( string str, ref int i )
	{
		int p = i;
		while ( p < str.Length && IsSpace( str[p] ) ) p++;
		bool neg = false;
		if ( p < str.Length && (str[p] == '+' || str[p] == '-') ) { neg = str[p] == '-'; p++; }
		int start = p;
		ulong v = 0;
		bool overflow = false;
		while ( p < str.Length && str[p] >= '0' && str[p] <= '9' )
		{
			ulong d = (ulong)(str[p] - '0');
			if ( v > (ulong.MaxValue - d) / 10 ) overflow = true;
			else v = v * 10 + d;
			p++;
		}
		if ( p == start ) return null;
		i = p;
		if ( overflow ) return ulong.MaxValue;
		return neg ? unchecked(0 - v) : v;
	}

	public static string SteamIDFrom64( string id )
	{
		int i = 0;
		ulong n = ReadUnsigned( id, ref i ) ?? 0;
		uint account = unchecked((uint)n);
		return "STEAM_0:" + (account & 1) + ":" + (account >> 1);
	}

	public static string SteamIDTo64( string id )
	{
		if ( !id.StartsWith( "STEAM_", System.StringComparison.Ordinal ) ) return "0";
		int i = 6;
		if ( ReadUnsigned( id, ref i ) == null ) return "0";
		if ( i >= id.Length || id[i] != ':' ) return "0";
		i++;
		var y = ReadUnsigned( id, ref i );
		if ( y == null || i >= id.Length || id[i] != ':' ) return "0";
		i++;
		var z = ReadUnsigned( id, ref i );
		if ( z == null ) return "0";
		uint account = unchecked((uint)z.Value * 2 + (uint)y.Value);
		return (Base + account).ToString( CultureInfo.InvariantCulture );
	}
}

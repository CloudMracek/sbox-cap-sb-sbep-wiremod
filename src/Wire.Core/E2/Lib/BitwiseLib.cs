using System;

namespace Wire.E2.Lib;

/// <summary>core/bitwise.lua: LuaJIT's bit library (32-bit signed results, arguments normalised by bit.tobit).</summary>
public static class BitwiseLib
{
	static double N( object? v ) => (double)v!;
	static int T( object? v ) => Lua.ToBit( (double)v! );

	/// <summary>bit.tohex(x, n): n defaults to 8; a negative n gives upper-case digits; at most 8 digits.</summary>
	public static string ToHex( double x, double chars = 8 )
	{
		uint b = unchecked( (uint)Lua.ToBit( x ) );
		int n = Lua.ToBit( chars );
		const string lower = "0123456789abcdef", upper = "0123456789ABCDEF";
		var digits = lower;
		if ( n < 0 ) { n = -n; digits = upper; }
		if ( n > 8 ) n = 8;
		var buf = new char[n];
		for ( int i = n - 1; i >= 0; i-- ) { buf[i] = digits[(int)(b & 15)]; b >>= 4; }
		return new string( buf );
	}

	public static double BSwap( double x )
	{
		uint b = unchecked( (uint)Lua.ToBit( x ) );
		b = (b >> 24) | ((b >> 8) & 0xff00) | ((b & 0xff00) << 8) | (b << 24);
		return unchecked( (int)b );
	}

	static double Rol( int a, int n ) { n &= 31; return unchecked( (int)(((uint)a << n) | ((uint)a >> (32 - n))) ); }
	static double Ror( int a, int n ) { n &= 31; return unchecked( (int)(((uint)a >> n) | ((uint)a << (32 - n))) ); }

	public static void Register( E2Registry r )
	{
		r.SetCost( 2 );

		r.Def( "number bAnd(a, b)", ( s, a, t ) => (double)(T( a[0] ) & T( a[1] )) );
		r.Def( "number bOr(a, b)", ( s, a, t ) => (double)(T( a[0] ) | T( a[1] )) );
		r.Def( "number bXor(a, b)", ( s, a, t ) => (double)(T( a[0] ) ^ T( a[1] )) );
		r.Def( "number bShar(a, b)", ( s, a, t ) => (double)(T( a[0] ) >> (T( a[1] ) & 31)) );
		r.Def( "number bShr(a, b)", ( s, a, t ) => (double)unchecked( (int)((uint)T( a[0] ) >> (T( a[1] ) & 31)) ) );
		r.Def( "number bShl(a, b)", ( s, a, t ) => (double)(T( a[0] ) << (T( a[1] ) & 31)) );
		r.Def( "number bRol(a, b)", ( s, a, t ) => Rol( T( a[0] ), T( a[1] ) ) );
		r.Def( "number bRor(a, b)", ( s, a, t ) => Ror( T( a[0] ), T( a[1] ) ) );
		r.Def( "number bSwap(n)", ( s, a, t ) => BSwap( N( a[0] ) ) );
		r.Def( "number bToBit(n)", ( s, a, t ) => (double)T( a[0] ) );
		r.Def( "number bNot(n)", ( s, a, t ) => (double)~T( a[0] ) );
		r.Def( "number bNot(n, bits)", ( s, a, t ) =>
		{
			double n = N( a[0] ), bits = N( a[1] );
			if ( bits >= 32 || bits < 1 ) return -1 - n;
			return Math.Pow( 2, bits ) - 1 - n;
		} );
		r.Def( "string bToHex(n)", ( s, a, t ) => ToHex( N( a[0] ) ) );
		r.Def( "string bToHex(n, chars)", ( s, a, t ) => ToHex( N( a[0] ), N( a[1] ) ) );

		r.Def( "number operator_band(a, b)", ( s, a, t ) => (double)(T( a[0] ) & T( a[1] )) );
		r.Def( "number operator_bor(a, b)", ( s, a, t ) => (double)(T( a[0] ) | T( a[1] )) );
		r.Def( "number operator_bxor(a, b)", ( s, a, t ) => (double)(T( a[0] ) ^ T( a[1] )) );
		r.Def( "number operator_bshr(a, b)", ( s, a, t ) => (double)unchecked( (int)((uint)T( a[0] ) >> (T( a[1] ) & 31)) ) );
		r.Def( "number operator_bshl(a, b)", ( s, a, t ) => (double)(T( a[0] ) << (T( a[1] ) & 31)) );
	}
}

using System;
using System.Collections.Generic;

namespace Wire;

/// <summary>Source-style vector (x forward, y left, z up; inches). Compared component-wise like GMod's Vector __eq.</summary>
public readonly record struct Vec3( double X, double Y, double Z )
{
	public static readonly Vec3 Zero = new( 0, 0, 0 );
	public static Vec3 operator +( Vec3 a, Vec3 b ) => new( a.X + b.X, a.Y + b.Y, a.Z + b.Z );
	public static Vec3 operator -( Vec3 a, Vec3 b ) => new( a.X - b.X, a.Y - b.Y, a.Z - b.Z );
	public static Vec3 operator -( Vec3 a ) => new( -a.X, -a.Y, -a.Z );
	public static Vec3 operator *( Vec3 a, double s ) => new( a.X * s, a.Y * s, a.Z * s );
	public static Vec3 operator *( double s, Vec3 a ) => a * s;
	public static Vec3 operator /( Vec3 a, double s ) => new( a.X / s, a.Y / s, a.Z / s );
	public double Length => Math.Sqrt( X * X + Y * Y + Z * Z );
	public double Dot( Vec3 b ) => X * b.X + Y * b.Y + Z * b.Z;
	public Vec3 Cross( Vec3 b ) => new( Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X );
	public override string ToString() => $"{Lua.Num( X )} {Lua.Num( Y )} {Lua.Num( Z )}";
}

/// <summary>Source-style angle in degrees (pitch, yaw, roll).</summary>
public readonly record struct Ang( double P, double Y, double R )
{
	public static readonly Ang Zero = new( 0, 0, 0 );
	public static Ang operator +( Ang a, Ang b ) => new( a.P + b.P, a.Y + b.Y, a.R + b.R );
	public static Ang operator -( Ang a, Ang b ) => new( a.P - b.P, a.Y - b.Y, a.R - b.R );
	public static Ang operator -( Ang a ) => new( -a.P, -a.Y, -a.R );
	public static Ang operator *( Ang a, double s ) => new( a.P * s, a.Y * s, a.R * s );
	public override string ToString() => $"{Lua.Num( P )} {Lua.Num( Y )} {Lua.Num( R )}";
}

public readonly record struct WireColor( double R, double G, double B, double A = 255 );

/// <summary>
/// A reference to a game entity as wire sees it. The engine layer supplies the target; NULL is
/// <see cref="Null"/>. Equality is by target identity, like Entity == in Lua.
/// </summary>
public sealed class WireEntityRef : IEquatable<WireEntityRef>
{
	public static readonly WireEntityRef Null = new( null );
	public IWireEntity? Target { get; }
	public WireEntityRef( IWireEntity? target ) => Target = target;
	public bool IsValid => Target != null && Target.IsValid;
	public bool Equals( WireEntityRef? other ) => other is not null && ReferenceEquals( Target, other.Target );
	public override bool Equals( object? obj ) => obj is WireEntityRef r && Equals( r );
	public override int GetHashCode() => Target?.GetHashCode() ?? 0;
	public static implicit operator WireEntityRef( WireNode? n ) => Of( n );

	static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IWireEntity, WireEntityRef> refs = new();

	/// <summary>
	/// The reference for an entity, one per entity (GMod has one userdata per entity, so TriggerOutput's
	/// rawequal sees the same entity as unchanged). Null gives <see cref="Null"/>.
	/// </summary>
	public static WireEntityRef Of( IWireEntity? e ) => e == null ? Null : refs.GetValue( e, t => new WireEntityRef( t ) );
}

/// <summary>What wire needs from a game entity; implemented by the engine layer (and by WireNode).</summary>
public interface IWireEntity
{
	bool IsValid { get; }
	int EntIndex { get; }
	string ClassName { get; }
}

/// <summary>E2's table type: numeric and string keyed halves with a type id per value.</summary>
public sealed class E2Table
{
	public Dictionary<double, object> N { get; } = new();
	public Dictionary<double, string> NTypes { get; } = new();
	public Dictionary<string, object> S { get; } = new();
	public Dictionary<string, string> STypes { get; } = new();
	public int Size { get; set; }
}

/// <summary>Lua semantics helpers used where wire behaviour depends on them.</summary>
public static class Lua
{
	/// <summary>tostring(number) in Lua 5.1/LuaJIT: "%.14g" (glibc rounding), "inf", "-inf", "nan"/"-nan".</summary>
	public static string Num( double v )
	{
		if ( double.IsNaN( v ) ) return double.IsNegative( v ) ? "-nan" : "nan";
		if ( v == 0 ) return double.IsNegative( v ) ? "-0" : "0";
		if ( double.IsPositiveInfinity( v ) ) return "inf";
		if ( double.IsNegativeInfinity( v ) ) return "-inf";
		// Integers below 1e14 have at most 14 digits, which %.14g prints in full.
		if ( v == Math.Floor( v ) && Math.Abs( v ) < 1e14 ) return ((long)v).ToString( System.Globalization.CultureInfo.InvariantCulture );
		return (v < 0 ? "-" : "") + CPrintf.G( Math.Abs( v ), 14 );
	}

	/// <summary>tostring for any wire value.</summary>
	public static string ToStr( object? v ) => v switch
	{
		null => "nil",
		double d => Num( d ),
		string s => s,
		bool b => b ? "true" : "false",
		_ => v.ToString() ?? "",
	};

	/// <summary>
	/// The "value ~= output.Value" test in TriggerOutput: numbers, strings, vectors and angles by value,
	/// tables and arrays by reference.
	/// </summary>
	public static bool RawEq( object? a, object? b )
	{
		if ( a is null || b is null ) return a is null && b is null;
		if ( a is double x && b is double y ) return x == y; // NaN ~= NaN, as in Lua
		if ( a is string || a is Vec3 || a is Ang || a is WireColor || a is WireEntityRef ) return a.Equals( b );
		return ReferenceEquals( a, b );
	}

	/// <summary>string.sub(s, i, j) with Lua's 1-based, negative-from-end indices.</summary>
	public static string Sub( string s, int i, int j = -1 )
	{
		int l = s.Length;
		if ( i < 0 ) i = Math.Max( l + i + 1, 1 ); else if ( i == 0 ) i = 1;
		if ( j < 0 ) j = l + j + 1; else if ( j > l ) j = l;
		return i > j ? "" : s.Substring( i - 1, j - i + 1 );
	}

	/// <summary>string.byte(s, i) as LuaJIT (i truncated to an integer, negative from the end): the byte, or null for no result.</summary>
	public static double? Byte( string s, double i )
	{
		int len = s.Length, start = ToInt( i ), stop = start;
		if ( stop < 0 ) stop += len + 1; else if ( stop > len ) stop = len;
		if ( start < 0 ) start += len + 1; else if ( start == 0 ) start = 1;
		if ( start < 1 ) start = 1;
		return start > stop ? null : s[start - 1];
	}

	/// <summary>string.upper / string.lower: C-locale toupper/tolower, so only ASCII letters change.</summary>
	public static string Upper( string s ) { var c = s.ToCharArray(); for ( int i = 0; i < c.Length; i++ ) if ( c[i] >= 'a' && c[i] <= 'z' ) c[i] = (char)(c[i] - 32); return new string( c ); }
	public static string Lower( string s ) { var c = s.ToCharArray(); for ( int i = 0; i < c.Length; i++ ) if ( c[i] >= 'A' && c[i] <= 'Z' ) c[i] = (char)(c[i] + 32); return new string( c ); }

	/// <summary>string.char(n): n truncated to an integer; outside 0..255 is the Lua error "invalid value".</summary>
	public static string Char( double n )
	{
		int k = ToInt( n );
		if ( k < 0 || k > 255 ) throw new WireException( "bad argument #1 to 'char' (invalid value)" );
		return ((char)k).ToString();
	}

	/// <summary>Lua truthiness: everything except nil and false.</summary>
	public static bool Truthy( object? v ) => v is not null && v is not false;

	/// <summary>Lua's % operator: a - floor(a/b)*b (sign follows the divisor).</summary>
	public static double Mod( double a, double b ) => a - Math.Floor( a / b ) * b;
	/// <summary>
	/// LuaJIT math.max(a, b): the interpreter folds the arguments with SSE maxsd, which yields the
	/// accumulator only if it is strictly greater, so a NaN anywhere picks the later argument.
	/// </summary>
	public static double Max( double a, double b ) => a > b ? a : b;

	/// <summary>LuaJIT math.min(a, b) (minsd): the accumulator only if strictly smaller.</summary>
	public static double Min( double a, double b ) => a < b ? a : b;

	public static double Max( params double[] v ) { var acc = v[0]; for ( int i = 1; i < v.Length; i++ ) acc = Max( acc, v[i] ); return acc; }
	public static double Min( params double[] v ) { var acc = v[0]; for ( int i = 1; i < v.Length; i++ ) acc = Min( acc, v[i] ); return acc; }

	/// <summary>
	/// LuaJIT's lj_num2bit (bit.tobit): adds 2^52+2^51 and keeps the low 32 bits, i.e. rounds to
	/// nearest and wraps modulo 2^32. NaN and infinities give 0.
	/// </summary>
	public static int ToBit( double v ) => unchecked( (int)BitConverter.DoubleToInt64Bits( v + 6755399441055744.0 ) );

	/// <summary>
	/// lj_num2int, the (int32_t) cast LuaJIT library functions use for integer arguments
	/// (string.sub, string.char, string.rep...): truncates; NaN and out-of-range give INT_MIN as cvttsd2si does.
	/// </summary>
	public static int ToInt( double v ) => double.IsNaN( v ) || v >= 2147483648.0 || v <= -2147483649.0 ? int.MinValue : (int)v;

	/// <summary>(int64_t) cast used by string.format("%d"): truncates; NaN and out-of-range give INT64_MIN.</summary>
	public static long ToLong( double v ) => double.IsNaN( v ) || v >= 9223372036854775808.0 || v < -9223372036854775808.0 ? long.MinValue : (long)v;

	static bool IsLuaSpace( char c ) => c == ' ' || (c >= '\t' && c <= '\r');
	static int HexVal( char c ) => c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : c >= 'A' && c <= 'F' ? c - 'A' + 10 : -1;

	/// <summary>
	/// tonumber(string) as LuaJIT's lj_strscan (STRSCAN_OPT_TONUM): surrounding whitespace, an optional
	/// sign, decimal with exponent, hex "0x" with optional fraction and binary "p" exponent, "inf",
	/// "infinity" and "nan" (case-insensitive). Anything else (including "", "0x", "1e") is nil.
	/// </summary>
	/// <summary>tonumber(v) of any value: a number is itself, a string is parsed, anything else is nil.</summary>
	public static double? ToNumber( object? v ) => v switch { double d => d, int i => i, long l => l, float f => f, string s => ToNumber( s ), _ => null };

	public static double? ToNumber( string s )
	{
		int p = 0, e = s.Length;
		while ( p < e && IsLuaSpace( s[p] ) ) p++;
		while ( e > p && IsLuaSpace( s[e - 1] ) ) e--;
		if ( p >= e ) return null;
		bool neg = false;
		if ( s[p] == '-' || s[p] == '+' ) { neg = s[p] == '-'; p++; }
		var body = s.Substring( p, e - p );
		double v;
		var lower = body.ToLowerInvariant();
		if ( lower == "inf" || lower == "infinity" ) v = double.PositiveInfinity;
		else if ( lower == "nan" ) v = double.NaN;
		else if ( lower.StartsWith( "0x" ) )
		{
			int i = 2, digits = 0, fracDigits = 0;
			System.Numerics.BigInteger mant = 0;
			bool dot = false;
			for ( ; i < body.Length; i++ )
			{
				char c = body[i];
				if ( c == '.' && !dot ) { dot = true; continue; }
				int h = HexVal( c );
				if ( h < 0 ) break;
				mant = mant * 16 + h;
				digits++;
				if ( dot ) fracDigits++;
			}
			if ( digits == 0 ) return null;
			int exp = 0;
			if ( i < body.Length && (body[i] == 'p' || body[i] == 'P') )
			{
				i++;
				bool eneg = false;
				if ( i < body.Length && (body[i] == '+' || body[i] == '-') ) { eneg = body[i] == '-'; i++; }
				if ( i >= body.Length || !char.IsAsciiDigit( body[i] ) ) return null;
				long ev = 0;
				for ( ; i < body.Length && char.IsAsciiDigit( body[i] ); i++ ) ev = Math.Min( ev * 10 + (body[i] - '0'), 100000 );
				exp = (int)(eneg ? -ev : ev);
			}
			if ( i != body.Length ) return null;
			v = Math.ScaleB( (double)mant, exp - 4 * fracDigits );
		}
		else
		{
			if ( !System.Text.RegularExpressions.Regex.IsMatch( body, @"^([0-9]+\.?[0-9]*|\.[0-9]+)([eE][+-]?[0-9]+)?$" ) ) return null;
			v = double.Parse( body, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture );
		}
		return neg ? -v : v;
	}
}

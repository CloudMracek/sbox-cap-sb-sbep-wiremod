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
	public static implicit operator WireEntityRef( WireNode? n ) => n == null ? Null : new( n );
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
	/// <summary>tostring(number) in Lua 5.1/LuaJIT: integers without ".0", otherwise %.14g.</summary>
	public static string Num( double v )
	{
		if ( double.IsNaN( v ) ) return double.IsNegative( v ) ? "-nan" : "nan";
		if ( v == 0 ) return double.IsNegative( v ) ? "-0" : "0";
		if ( double.IsPositiveInfinity( v ) ) return "inf";
		if ( double.IsNegativeInfinity( v ) ) return "-inf";
		if ( v == Math.Floor( v ) && Math.Abs( v ) < 1e15 ) return ((long)v).ToString( System.Globalization.CultureInfo.InvariantCulture );
		var s = v.ToString( "G14", System.Globalization.CultureInfo.InvariantCulture );
		// .NET writes E+15, C writes e+15
		if ( s.Contains( 'E' ) )
		{
			var parts = s.Split( 'E' );
			var exp = int.Parse( parts[1], System.Globalization.CultureInfo.InvariantCulture );
			s = parts[0] + "e" + (exp < 0 ? "-" : "+") + Math.Abs( exp ).ToString( "00" );
		}
		return s;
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

	/// <summary>Lua truthiness: everything except nil and false.</summary>
	public static bool Truthy( object? v ) => v is not null && v is not false;

	/// <summary>Lua's % operator: a - floor(a/b)*b (sign follows the divisor).</summary>
	public static double Mod( double a, double b ) => a - Math.Floor( a / b ) * b;
}

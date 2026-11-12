using System;

namespace Wire.Gates;

/// <summary>Short helpers for gate bodies, which are written against Lua's loose typing.</summary>
static class G
{
	/// <summary>A wire value as a number. Gate inputs are typed, so a non-number here is a port bug: fail loudly.</summary>
	public static double N( object? v ) => v is double d ? d : throw new InvalidCastException( $"expected number, got {v?.GetType().Name ?? "nil"}" );
	public static string Str( object? v ) => v as string ?? throw new InvalidCastException( $"expected string, got {v?.GetType().Name ?? "nil"}" );
	public static Vec3 V( object? v ) => v is Vec3 x ? x : throw new InvalidCastException( $"expected vector, got {v?.GetType().Name ?? "nil"}" );
	public static Ang A( object? v ) => v is Ang x ? x : throw new InvalidCastException( $"expected angle, got {v?.GetType().Name ?? "nil"}" );
	/// <summary>tostring for label concatenation.</summary>
	public static string S( object? v ) => Lua.ToStr( v );
	public static double B( bool b ) => b ? 1.0 : 0.0;
}

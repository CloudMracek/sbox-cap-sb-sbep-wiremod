using System;
using System.Collections.Generic;

namespace Wire;

/// <summary>A wire data type: its zero value and what counts as a valid value (WireLib.DT).</summary>
public sealed class WireDataType
{
	public string Name { get; }
	public Func<object> Zero { get; }
	public Func<object, bool> Validator { get; }
	/// <summary>Bidirectional types link both ways on Link_End (BIDIRTABLE, BIDIRARRAY).</summary>
	public bool BiDir { get; }

	public WireDataType( string name, Func<object> zero, Func<object, bool> validator, bool biDir = false )
	{
		Name = name;
		Zero = zero;
		Validator = validator;
		BiDir = biDir;
	}
}

/// <summary>
/// Registry of wire data types, keyed by the upper-case name used in port declarations
/// ("NORMAL", "VECTOR", ...). E2 registers more (WIRELINK, XWL...) through <see cref="Register"/>,
/// which like registerType in E2 never replaces an existing entry.
/// </summary>
public static class WireTypes
{
	public const string Normal = "NORMAL";
	public const string Vector = "VECTOR";
	public const string Vector2 = "VECTOR2";
	public const string Vector4 = "VECTOR4";
	public const string Angle = "ANGLE";
	public const string Color = "COLOR";
	public const string Entity = "ENTITY";
	public const string String = "STRING";
	public const string Table = "TABLE";
	public const string BidirTable = "BIDIRTABLE";
	public const string Any = "ANY";
	public const string Array = "ARRAY";
	public const string BidirArray = "BIDIRARRAY";
	public const string Wirelink = "WIRELINK";
	public const string Ranger = "RANGER";

	// concurrent: E2 libraries register their types from whichever thread first touches them (the tests run in parallel)
	static readonly System.Collections.Concurrent.ConcurrentDictionary<string, WireDataType> types = new();

	static WireTypes()
	{
		Add( new( Normal, () => 0.0, v => v is double ) );
		Add( new( Vector, () => Vec3.Zero, v => v is Vec3 ) );
		Add( new( Vector2, () => new double[] { 0, 0 }, v => v is double[] a && a.Length >= 2 ) );
		Add( new( Vector4, () => new double[] { 0, 0, 0, 0 }, v => v is double[] a && a.Length >= 4 ) );
		Add( new( Angle, () => Ang.Zero, v => v is Ang ) );
		Add( new( Color, () => new WireColor( 0, 0, 0 ), v => v is WireColor ) );
		Add( new( Entity, () => WireEntityRef.Null, v => v is WireEntityRef ) );
		Add( new( String, () => "", v => v is string ) );
		Add( new( Table, () => new E2Table(), v => v is E2Table ) );
		Add( new( BidirTable, () => new E2Table(), v => v is E2Table, biDir: true ) );
		Add( new( Any, () => 0.0, _ => true ) );
		Add( new( Array, () => new List<object>(), v => v is List<object> ) );
		Add( new( BidirArray, () => new List<object>(), v => v is List<object>, biDir: true ) );
		// E2's registerType("wirelink", "xwl", nil, ...): zero is nil, anything validates.
		Add( new( Wirelink, () => null!, _ => true ) );
		// E2's registerType("ranger", "xrd", nil, ..., function(v) return not istable(v) or not v.HitPos end):
		// zero is nil, only trace tables validate.
		Add( new( Ranger, () => null!, v => v is TraceResult ) );
	}

	static void Add( WireDataType t ) => types[t.Name] = t;

	/// <summary>Adds a type unless one with that name already exists (E2 registerType semantics).</summary>
	public static void Register( WireDataType t )
	{
		types.TryAdd( t.Name.ToUpperInvariant(), t );
	}

	public static WireDataType? Get( string name ) => types.TryGetValue( name, out var t ) ? t : null;

	/// <summary>WireLib.GetDefaultForType. Throws for an unknown type, as indexing nil does in Lua.</summary>
	public static object GetDefault( string name )
	{
		if ( !types.TryGetValue( name, out var t ) )
			throw new WireException( $"unknown wire type '{name}'" );
		return t.Zero();
	}

	/// <summary>Replaces a value that fails the type's validator with the type's zero.</summary>
	public static object Coerce( string name, object value )
	{
		var t = Get( name );
		if ( t != null && (value == null || !t.Validator( value )) && t.Name != Any && t.Name != Wirelink )
			return t.Zero();
		return value!;
	}
}

public sealed class WireException : Exception
{
	public WireException( string message ) : base( message ) { }
}

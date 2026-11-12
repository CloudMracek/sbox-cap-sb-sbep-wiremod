using System;
using System.Collections.Generic;
using static Wire.Gates.G;

namespace Wire.Gates;

/// <summary>
/// lua/wire/gates/array.lua. The Lua builds array_read_X / array_find_X in a pairs() loop over
/// types_defaults; they are written out here so every key stays literal. The file never calls
/// GateActions() at its end, so the "Array" category stays open.
/// </summary>
static class ArrayGates
{
	/// <summary>types_defaults</summary>
	static object Default( string type ) => type switch
	{
		"NUMBER" => 0.0,
		"ANGLE" => Ang.Zero,
		"VECTOR" => Vec3.Zero,
		"STRING" => "",
		_ => WireEntityRef.Null,
	};

	/// <summary>types_formats</summary>
	static string Format( string type, object x ) => type switch
	{
		"ANGLE" => Fmt( "(%d,%d,%d)", ((Ang)x).P, ((Ang)x).R, ((Ang)x).Y ),
		"VECTOR" => Fmt( "(%d,%d,%d)", ((Vec3)x).X, ((Vec3)x).Y, ((Vec3)x).Z ),
		"STRING" => (string)x,
		_ => Tostr( x ),
	};

	/// <summary>#r: the border of the array part (trailing nils trimmed).</summary>
	static int Len( List<object> r )
	{
		int n = r.Count;
		while ( n > 0 && r[n - 1] == null ) n--;
		return n;
	}

	/// <summary>r[math.floor(index)]: integral keys 1..#r, anything else (NaN, 0, negatives) is nil.</summary>
	static object? At( List<object> r, double index )
	{
		double k = Math.Floor( index );
		return k >= 1 && k <= r.Count ? r[(int)k - 1] : null;
	}

	static object Norm( object v ) => v is IWireEntity e ? new WireEntityRef( e ) : v;

	static Func<WireGate, object[], object?> Read( string type ) => ( gate, a ) =>
	{
		var v = At( (List<object>)a[0], N( a[1] ) );
		if ( !T( v ) ) return Default( type );
		var tp = LuaType( v );
		if ( (tp == "Player" || tp == "NPC") && type == "ENTITY" ) return Norm( v! ); // Special case
		if ( Lua.Upper( tp ) != type ) return Default( type );
		return Norm( v! );
	};

	static Func<object, object[], string> ReadLabel( string type )
		=> ( o, a ) => Fmt( "%s[%s] = %s", a[0], a[1], Format( type, o ) );

	/// <summary>types_compare.VECTOR / ANGLE: a.x == b.x ... with a being whatever the array holds.</summary>
	static bool ComponentsEqual( object? var, Func<object, bool> same )
	{
		if ( var is null or double or bool ) throw new WireException( $"attempt to index local 'a' (a {LuaType( var )} value)" );
		return same( var );
	}

	static Func<WireGate, object[], object?> Find( string type ) => ( gate, a ) =>
	{
		var r = (List<object>)a[0];
		var value = a[1];
		int n = Len( r );
		for ( int i = 1; i <= n; i++ )
		{
			if ( i > 10000 ) return 0.0; // Stop iterating too much to prevent lag
			var var = r[i - 1];
			bool match = type switch
			{
				"ANGLE" => ComponentsEqual( var, x => x is Ang p && p.P == ((Ang)value).P && p.Y == ((Ang)value).Y && p.R == ((Ang)value).R ),
				"VECTOR" => ComponentsEqual( var, x => x is Vec3 v && v.X == ((Vec3)value).X && v.Y == ((Vec3)value).Y && v.Z == ((Vec3)value).Z ),
				_ => Eq( var is null ? null : Norm( var ), value ),
			};
			if ( match ) return (double)i;
		}
		return 0.0;
	};

	static readonly Func<object, object[], string> FindLabel = ( o, a ) => Fmt( "find(%s,%s) = %d", a[0], a[1], o );

	public static void Register( GateGroup g )
	{
		g.Category( "Array" );

		g.Add( new GateAction
		{
			Key = "array_read_NUMBER", Name = "Array Read (NUMBER)",
			Description = "Attempts to get a number from the array at the index.",
			Inputs = new[] { "R", "Index" }, InputTypes = new[] { "ARRAY", "NORMAL" }, OutputTypes = new[] { "NORMAL" },
			Output = Read( "NUMBER" ), Label = ReadLabel( "NUMBER" ),
		} );
		g.Add( new GateAction
		{
			Key = "array_find_NUMBER", Name = "Array Find (NUMBER)",
			Description = "Outputs the index of the specified number if it exists in the array.",
			Inputs = new[] { "R", "Value" }, InputTypes = new[] { "ARRAY", "NORMAL" }, OutputTypes = new[] { "NORMAL" },
			Output = Find( "NUMBER" ), Label = FindLabel,
		} );

		g.Add( new GateAction
		{
			Key = "array_read_ANGLE", Name = "Array Read (ANGLE)",
			Description = "Attempts to get a angle from the array at the index.",
			Inputs = new[] { "R", "Index" }, InputTypes = new[] { "ARRAY", "NORMAL" }, OutputTypes = new[] { "ANGLE" },
			Output = Read( "ANGLE" ), Label = ReadLabel( "ANGLE" ),
		} );
		g.Add( new GateAction
		{
			Key = "array_find_ANGLE", Name = "Array Find (ANGLE)",
			Description = "Outputs the index of the specified angle if it exists in the array.",
			Inputs = new[] { "R", "Value" }, InputTypes = new[] { "ARRAY", "ANGLE" }, OutputTypes = new[] { "NORMAL" },
			Output = Find( "ANGLE" ), Label = FindLabel,
		} );

		g.Add( new GateAction
		{
			Key = "array_read_VECTOR", Name = "Array Read (VECTOR)",
			Description = "Attempts to get a vector from the array at the index.",
			Inputs = new[] { "R", "Index" }, InputTypes = new[] { "ARRAY", "NORMAL" }, OutputTypes = new[] { "VECTOR" },
			Output = Read( "VECTOR" ), Label = ReadLabel( "VECTOR" ),
		} );
		g.Add( new GateAction
		{
			Key = "array_find_VECTOR", Name = "Array Find (VECTOR)",
			Description = "Outputs the index of the specified vector if it exists in the array.",
			Inputs = new[] { "R", "Value" }, InputTypes = new[] { "ARRAY", "VECTOR" }, OutputTypes = new[] { "NORMAL" },
			Output = Find( "VECTOR" ), Label = FindLabel,
		} );

		g.Add( new GateAction
		{
			Key = "array_read_STRING", Name = "Array Read (STRING)",
			Description = "Attempts to get a string from the array at the index.",
			Inputs = new[] { "R", "Index" }, InputTypes = new[] { "ARRAY", "NORMAL" }, OutputTypes = new[] { "STRING" },
			Output = Read( "STRING" ), Label = ReadLabel( "STRING" ),
		} );
		g.Add( new GateAction
		{
			Key = "array_find_STRING", Name = "Array Find (STRING)",
			Description = "Outputs the index of the specified string if it exists in the array.",
			Inputs = new[] { "R", "Value" }, InputTypes = new[] { "ARRAY", "STRING" }, OutputTypes = new[] { "NORMAL" },
			Output = Find( "STRING" ), Label = FindLabel,
		} );

		g.Add( new GateAction
		{
			Key = "array_read_ENTITY", Name = "Array Read (ENTITY)",
			Description = "Attempts to get a entity from the array at the index.",
			Inputs = new[] { "R", "Index" }, InputTypes = new[] { "ARRAY", "NORMAL" }, OutputTypes = new[] { "ENTITY" },
			Output = Read( "ENTITY" ), Label = ReadLabel( "ENTITY" ),
		} );
		g.Add( new GateAction
		{
			Key = "array_find_ENTITY", Name = "Array Find (ENTITY)",
			Description = "Outputs the index of the specified entity if it exists in the array.",
			Inputs = new[] { "R", "Value" }, InputTypes = new[] { "ARRAY", "ENTITY" }, OutputTypes = new[] { "NORMAL" },
			Output = Find( "ENTITY" ), Label = FindLabel,
		} );

		g.Add( new GateAction
		{
			Key = "array_gettype", Name = "Array Get Type",
			Description = "Gets the type of the element at the index as a string.",
			Inputs = new[] { "R", "Index" }, InputTypes = new[] { "ARRAY", "NORMAL" }, OutputTypes = new[] { "STRING" },
			Output = ( gate, a ) =>
			{
				var tp = LuaType( At( (List<object>)a[0], N( a[1] ) ) );
				if ( tp == "nil" ) return "NIL";
				if ( tp == "Player" ) return "ENTITY"; // Special case
				if ( tp == "NPC" ) return "ENTITY"; // Special case
				if ( Lua.Upper( tp ) is not ("NUMBER" or "ANGLE" or "VECTOR" or "STRING" or "ENTITY") ) return "TYPE NOT SUPPORTED";
				return tp;
			},
			Label = ( o, a ) => Fmt( "type(%s[%s]) = %s", a[0], a[1], o ),
		} );

		g.Add( new GateAction
		{
			Key = "array_count", Name = "Array Count",
			Inputs = new[] { "R" }, InputTypes = new[] { "ARRAY" }, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) => (double)Len( (List<object>)a[0] ),
			Label = ( o, a ) => Fmt( "#%s = %s", a[0], o ),
		} );
	}
}

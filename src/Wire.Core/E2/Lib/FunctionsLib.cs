using System.Collections.Generic;

namespace Wire.E2.Lib;

/// <summary>core/functions.lua: the lambda type (<see cref="E2Lambda"/>) and its methods.</summary>
public static class FunctionsLib
{
	/// <summary>`this.x` on a nil lambda (an unassigned function variable) is a Lua error.</summary>
	static E2Lambda F( object? v, int line ) =>
		v as E2Lambda ?? throw new E2InternalException( "entities/gmod_wire_expression2/core/functions.lua:" + line + ": attempt to index local 'this' (a nil value)" );

	/// <summary>tostring(func): "nil" for a nil lambda.</summary>
	static string ToStr( object? v ) => v is E2Lambda f ? f.ToString() : "nil";

	/// <summary>splitTypeFast(sig): one-character ids, or three when starting with "x".</summary>
	public static List<object?> SplitTypeFast( string sig )
	{
		var r = new List<object?>();
		int i = 1, len = sig.Length;
		while ( i <= len )
		{
			if ( Lua.Sub( sig, i, i ) == "x" )
			{
				r.Add( Lua.Sub( sig, i, i + 2 ) );
				i += 3;
			}
			else
			{
				r.Add( Lua.Sub( sig, i, i ) );
				i++;
			}
		}
		return r;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterType( "function", "f", () => null,
			inputSerialize: ( s, v ) => { s?.Entity?.Error( "You may not input a function" ); return null; },
			outputSerialize: ( s, v ) => { s?.Entity?.Error( "You may not output a function" ); return null; },
			typeCheck: v => v is not E2Lambda );

		r.SetCost( 1 );

		r.Def( "number operator_is(function f)", ( s, a, t ) => a[0] != null ? 1.0 : 0.0 );

		r.SetCost( 5 );

		r.Def( "array function:getParameterTypes()", ( s, a, t ) => SplitTypeFast( F( a[0], 40 ).ArgSig ) );

		r.SetCost( 1 );

		r.Def( "string function:getReturnType()", ( s, a, t ) => F( a[0], 46 ).Ret ?? "" );
		r.Def( "string toString(function func)", ( s, a, t ) => ToStr( a[0] ) );
		r.Def( "string function:toString() = e2function string toString(function func)", ( s, a, t ) => ToStr( a[0] ) );
	}
}

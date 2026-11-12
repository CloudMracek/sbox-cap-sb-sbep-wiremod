using System.Collections.Generic;
using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>Runs E2 code on a chip and reads its outputs / globals.</summary>
public static class E2Harness
{
	public static E2Chip Chip( string code, WireWorld? world = null )
	{
		var chip = new E2Chip( world ?? new WireWorld() );
		chip.Setup( code );
		return chip;
	}

	/// <summary>Runs the code and asserts it did not error.</summary>
	public static E2Chip Ok( string code, WireWorld? world = null )
	{
		var chip = Chip( code, world );
		Assert.False( chip.HasError, chip.LastError );
		return chip;
	}

	/// <summary>Runs "@outputs Out:type\nOut = expr" and returns Out.</summary>
	public static object? Eval( string type, string expr, string prelude = "" )
	{
		var chip = Ok( "@outputs Out:" + type + "\n" + prelude + "\nOut = " + expr );
		return chip.GetVar( "Out" );
	}

	public static double Num( string expr, string prelude = "" ) => (double)Eval( "number", expr, prelude )!;
	public static string Str( string expr, string prelude = "" ) => (string)Eval( "string", expr, prelude )!;
	public static List<object?> Arr( string expr, string prelude = "" ) => (List<object?>)Eval( "array", expr, prelude )!;

	/// <summary>Runs "@persist Out:type\nOut = expr" and returns Out (for types without a wire port).</summary>
	public static object? Persist( string type, string expr, string prelude = "" )
	{
		var chip = Ok( "@persist Out:" + type + "\n" + prelude + "\nOut = " + expr );
		return chip.GetVar( "Out" );
	}

	/// <summary>The compile error of the code (asserts compiling failed).</summary>
	public static string CompileError( string code )
	{
		var (ok, err, _) = E2Script.Compile( code );
		Assert.False( ok, "compiled, expected an error" );
		return err!;
	}

	/// <summary>Runs the code through E2Lib.compileScript semantics; returns the error or null.</summary>
	public static string? Run( string code )
	{
		var (ok, err, run) = E2Script.Compile( code );
		Assert.True( ok, err );
		return run!().Error;
	}

	/// <summary>The error a strict script raises.</summary>
	public static string? StrictError( string code ) => Run( "@strict\n" + code );
}

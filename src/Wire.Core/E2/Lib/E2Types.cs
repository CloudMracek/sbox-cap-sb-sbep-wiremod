using System;
using System.Collections.Generic;

namespace Wire.E2.Lib;

/// <summary>
/// The registerType calls of the stock extensions (number.lua, string.lua, and the type ids the other
/// extensions register), so signatures, @inputs/@outputs and defaults resolve. Only number and string have
/// operators ported; the other types carry their upstream id and zero value.
/// </summary>
public static class E2Types
{
	static Func<object?, bool> Len( int n ) => v => v is not double[] a || a.Length != n;

	public static void Register( E2Registry r )
	{
		// number.lua / string.lua (type_check returns true when the value is of the wrong type)
		r.RegisterType( "normal", "n", () => 0.0, typeCheck: v => v is not double );
		r.RegisterType( "string", "s", () => "", typeCheck: v => v is not string );
		// vector.lua, angle.lua, vector2.lua (vector2/vector4), entity.lua, matrix.lua, table.lua, array.lua,
		// complex.lua, quaternion.lua, ranger.lua, wirelink.lua, ... (zero values via fixDefault).
		// `not istable(v) or #v ~= n` for the table-backed types: only a double[] of that length passes here
		// (an E2 array of n elements read back as, say, a vector2 is not reinterpreted).
		r.RegisterType( "vector", "v", () => Vec3.Zero, typeCheck: v => v is not Vec3 );
		r.RegisterType( "angle", "a", () => Ang.Zero, typeCheck: v => v is not Ang );
		r.RegisterType( "vector2", "xv2", () => new double[2], typeCheck: Len( 2 ) );
		r.RegisterType( "vector4", "xv4", () => new double[4], typeCheck: Len( 4 ) );
		r.RegisterType( "entity", "e", () => WireEntityRef.Null, typeCheck: v => v is not WireEntityRef );
		r.RegisterType( "matrix2", "xm2", () => new double[4], typeCheck: Len( 4 ) );
		r.RegisterType( "matrix", "m", () => new double[9], typeCheck: Len( 9 ) );
		r.RegisterType( "matrix4", "xm4", () => new double[16], typeCheck: Len( 16 ) );
		r.RegisterType( "table", "t", () => new E2Table(), typeCheck: v => v is not E2Table );
		r.RegisterType( "array", "r", () => new List<object?>(), typeCheck: v => v is not List<object?> );
		r.RegisterType( "complex", "c", () => new double[2], typeCheck: Len( 2 ) );
		r.RegisterType( "quaternion", "q", () => new double[4], typeCheck: Len( 4 ) );
		// Types of unported extensions: no value of theirs exists, so only nil is checked.
		r.RegisterType( "ranger", "xrd", () => null, typeCheck: v => v is not TraceResult );
		r.RegisterType( "wirelink", "xwl", () => null, typeCheck: WirelinkLib.NotAWirelink );
		r.RegisterType( "bone", "b", () => null, typeCheck: BoneLib.NotABone );
		r.RegisterType( "effect", "xef", () => null, typeCheck: v => v == null );
		r.RegisterType( "damage", "xdm", () => null, typeCheck: v => v == null );
		r.RegisterType( "collision", "xcd", () => null, typeCheck: v => v is not GameCollision );
		r.RegisterType( "function", "f", () => null, typeCheck: v => v is not E2Lambda );

		// Wire port types the stock wire library lacks, so @inputs/@outputs of these types can be adjusted.
		foreach ( var (name, len) in new[] { ("COMPLEX", 2), ("QUATERNION", 4), ("MATRIX2", 4), ("MATRIX", 9), ("MATRIX4", 16) } )
			WireTypes.Register( new WireDataType( name, () => new double[len], v => v is double[] a && a.Length == len ) );
		foreach ( var name in new[] { "BONE", "EFFECT", "DAMAGE", "COLLISION", "FUNCTION" } )
			WireTypes.Register( new WireDataType( name, () => null!, _ => true ) );
	}
}

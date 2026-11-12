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
	public static void Register( E2Registry r )
	{
		// number.lua / string.lua
		r.RegisterType( "normal", "n", () => 0.0 );
		r.RegisterType( "string", "s", () => "" );
		// vector.lua, angle.lua, vector2.lua (vector2/vector4), entity.lua, matrix.lua, table.lua, array.lua,
		// complex.lua, quaternion.lua, ranger.lua, wirelink.lua, ... (zero values via fixDefault)
		r.RegisterType( "vector", "v", () => Vec3.Zero );
		r.RegisterType( "angle", "a", () => Ang.Zero );
		r.RegisterType( "vector2", "xv2", () => new double[2] );
		r.RegisterType( "vector4", "xv4", () => new double[4] );
		r.RegisterType( "entity", "e", () => WireEntityRef.Null );
		r.RegisterType( "matrix2", "xm2", () => new double[4] );
		r.RegisterType( "matrix", "m", () => new double[9] );
		r.RegisterType( "matrix4", "xm4", () => new double[16] );
		r.RegisterType( "table", "t", () => new E2Table() );
		r.RegisterType( "array", "r", () => new List<object?>() );
		r.RegisterType( "complex", "c", () => new double[2] );
		r.RegisterType( "quaternion", "q", () => new double[4] );
		r.RegisterType( "ranger", "xrd", () => null );
		r.RegisterType( "wirelink", "xwl", () => null );
		r.RegisterType( "bone", "b", () => null );
		r.RegisterType( "effect", "xef", () => null );
		r.RegisterType( "damage", "xdm", () => null );
		r.RegisterType( "collision", "xcd", () => null );
		r.RegisterType( "function", "f", () => null );

		// Wire port types the stock wire library lacks, so @inputs/@outputs of these types can be adjusted.
		foreach ( var (name, len) in new[] { ("COMPLEX", 2), ("QUATERNION", 4), ("MATRIX2", 4), ("MATRIX", 9), ("MATRIX4", 16) } )
			WireTypes.Register( new WireDataType( name, () => new double[len], v => v is double[] a && a.Length == len ) );
		foreach ( var name in new[] { "BONE", "EFFECT", "DAMAGE", "COLLISION", "FUNCTION" } )
			WireTypes.Register( new WireDataType( name, () => null!, _ => true ) );
	}
}

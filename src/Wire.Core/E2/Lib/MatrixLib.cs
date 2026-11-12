using System;
using static Wire.SourceMath;

namespace Wire.E2.Lib;

/// <summary>
/// core/matrix.lua: matrix2 / matrix / matrix4, row-major Lua tables of doubles (double[] here).
/// Upstream quirks kept: matrix2(matrix) and trace(matrix2) index nil globals (always a Lua error),
/// matrix2:operator_is ignores the 4th element, matrix2:swapElements clamps to 3, and the 4x4
/// "matrix:swapRows" redefinition replaces the 3x3 one.
/// A Lua table can hold nil holes / extra keys where this cannot: such slots read as 0 and keys past the
/// matrix size are dropped (only reachable through the two quirky swaps and NaN indices).
/// </summary>
public static class MatrixLib
{
	static double N( object? v ) => (double)v!;
	static double[] M( object? v ) => (double[])v!;
	static Vec3 V( object? v ) => (Vec3)v!;

	const string Src = "entities/gmod_wire_expression2/core/matrix.lua:";

	/// <summary>`if v &lt; 1 then 1 elseif v &gt; max then max else v - v % 1`; NaN gives null.</summary>
	static int? Idx( double v, int max )
	{
		if ( v < 1 ) return 1;
		if ( v > max ) return max;
		double k = v - Lua.Mod( v, 1 );
		return double.IsNaN( k ) ? null : (int)k;
	}

	/// <summary>this[k] (1-based) with nil (out of range / NaN index) read as 0.</summary>
	static double At( double[] m, int? k ) => k is int i && i >= 1 && i <= m.Length ? m[i - 1] : 0;

	static int NotNaN( int? k, int line ) => k ?? throw new E2InternalException( Src + line + ": table index is NaN" );

	/// <summary>a = clone(this); a[k1], a[k2] = this[k2], this[k1]</summary>
	static double[] SwapElements( double[] m, int? k1, int? k2, int line )
	{
		int a = NotNaN( k1, line ), b = NotNaN( k2, line );
		var r = (double[])m.Clone();
		double va = At( m, b ), vb = At( m, a );
		if ( a <= m.Length ) r[a - 1] = va;
		if ( b <= m.Length ) r[b - 1] = vb;
		return r;
	}

	/// <summary>Builds the Lua table literal { this[i1], this[i2], ... } (1-based indices) cut to the matrix size.</summary>
	static double[] Pick( double[] m, params int[] idx )
	{
		var r = new double[m.Length];
		for ( int i = 0; i < m.Length && i < idx.Length; i++ ) r[i] = At( m, idx[i] );
		return r;
	}

	static double B( bool b ) => b ? 1.0 : 0.0;

	static bool Eq( double[] a, double[] b )
	{
		for ( int i = 0; i < a.Length; i++ ) if ( a[i] != b[i] ) return false;
		return true;
	}

	static double[] Map( double[] m, Func<double, double> f )
	{
		var r = new double[m.Length];
		for ( int i = 0; i < m.Length; i++ ) r[i] = f( m[i] );
		return r;
	}

	static double[] Zip( double[] a, double[] b, Func<double, double, double> f )
	{
		var r = new double[a.Length];
		for ( int i = 0; i < a.Length; i++ ) r[i] = f( a[i], b[i] );
		return r;
	}

	/// <summary>n x n product, each entry summed left to right as written upstream.</summary>
	static double[] Mul( double[] a, double[] b, int n )
	{
		var r = new double[n * n];
		for ( int i = 0; i < n; i++ )
			for ( int j = 0; j < n; j++ )
			{
				double acc = a[i * n] * b[j];
				for ( int k = 1; k < n; k++ ) acc += a[i * n + k] * b[k * n + j];
				r[i * n + j] = acc;
			}
		return r;
	}

	static double[] Identity( int n )
	{
		var r = new double[n * n];
		for ( int i = 0; i < n; i++ ) r[i * n + i] = 1;
		return r;
	}

	static double[] Transpose( double[] m, int n )
	{
		var r = new double[n * n];
		for ( int i = 0; i < n; i++ ) for ( int j = 0; j < n; j++ ) r[i * n + j] = m[j * n + i];
		return r;
	}

	static double Det2( double[] a ) => a[0] * a[3] - a[2] * a[1];

	static double[] Inverse2( double[] a )
	{
		double det = Det2( a );
		if ( det == 0 ) return new double[4];
		return new[] { a[3] / det, -a[1] / det, -a[2] / det, a[0] / det };
	}

	static double Det3( double[] a ) =>
		a[0] * (a[4] * a[8] - a[7] * a[5]) -
		a[1] * (a[3] * a[8] - a[6] * a[5]) +
		a[2] * (a[3] * a[7] - a[6] * a[4]);

	static double[] Inverse3( double[] a )
	{
		double det = Det3( a );
		if ( det == 0 ) return new double[9];
		return new[]
		{
			(a[4] * a[8] - a[7] * a[5]) / det, (a[7] * a[2] - a[1] * a[8]) / det, (a[1] * a[5] - a[4] * a[2]) / det,
			(a[6] * a[5] - a[3] * a[8]) / det, (a[0] * a[8] - a[6] * a[2]) / det, (a[3] * a[2] - a[0] * a[5]) / det,
			(a[3] * a[7] - a[6] * a[4]) / det, (a[6] * a[1] - a[0] * a[7]) / det, (a[0] * a[4] - a[3] * a[1]) / det,
		};
	}

	const double Rad2Deg = 180 / Math.PI;

	static Ang ToEulerZYX( double a1, double a4, double a7, double a8, double a9 ) =>
		Ang( Math.Asin( -a7 ) * Rad2Deg, Math.Atan2( a4, a1 ) * Rad2Deg, Math.Atan2( a8, a9 ) * Rad2Deg );

	/// <summary>ang:Forward(), ang:Right() * -1, ang:Up() of Angle(ang[1], ang[2], ang[3]).</summary>
	static (Vec3 X, Vec3 Y, Vec3 Z) Frame( Ang ang )
	{
		var (f, r, u) = AngleVectors( Ang( ang.P, ang.Y, ang.R ) );
		return (f, SourceMath.Mul( r, -1 ), u);
	}

	/// <summary>The entity's local axes scaled by 10000, moved to the origin.</summary>
	static (Vec3 X, Vec3 Y, Vec3 Z, Vec3 Pos)? EntityFrame( object? v )
	{
		var e = ColorLib.Ent( v );
		if ( e == null || !e.IsValid ) return null;
		const double factor = 10000;
		var pos = e.GetPos();
		return (Sub( e.LocalToWorld( Vec( factor, 0, 0 ) ), pos ), Sub( e.LocalToWorld( Vec( 0, factor, 0 ) ), pos ),
			Sub( e.LocalToWorld( Vec( 0, 0, factor ) ), pos ), pos);
	}

	public static void Register( E2Registry r )
	{
		static object? Copy( E2Context? s, object? input ) => input is double[] a ? (double[])a.Clone() : input;
		r.RegisterType( "matrix2", "xm2", () => new double[4], inputSerialize: Copy, typeCheck: v => v is not double[] a || a.Length != 4 );

		// ---------------------------------------------------------------- 2x2

		r.SetCost( 1 );
		r.Def( "matrix2 matrix2()", ( s, a, t ) => new double[4] );

		r.SetCost( 5 );
		r.Def( "matrix2 matrix2(vector2 rv1, vector2 rv2)", ( s, a, t ) => { var x = M( a[0] ); var y = M( a[1] ); return new[] { x[0], y[0], x[1], y[1] }; } );
		r.Def( "matrix2 rowMatrix2(vector2 rv1, vector2 rv2)", ( s, a, t ) => { var x = M( a[0] ); var y = M( a[1] ); return new[] { x[0], x[1], y[0], y[1] }; } );
		r.Def( "matrix2 matrix2(rv1, rv2, rv3, rv4)", ( s, a, t ) => new[] { N( a[0] ), N( a[1] ), N( a[2] ), N( a[3] ) } );
		// rv2 is not a parameter here: indexing the nil global always errors
		r.Def( "matrix2 matrix2(matrix rv1)", ( s, a, t ) => throw new E2InternalException( Src + "75: attempt to index global 'rv2' (a nil value)" ) );
		r.Def( "matrix2 identity2()", ( s, a, t ) => Identity( 2 ) );
		r.Def( "number operator_is(matrix2 this)", ( s, a, t ) => { var m = M( a[0] ); return B( m[0] != 0 || m[1] != 0 || m[2] != 0 ); } );
		r.Def( "number operator==(matrix2 rv1, matrix2 rv2)", ( s, a, t ) => B( Eq( M( a[0] ), M( a[1] ) ) ) );

		r.Def( "matrix2 operator_neg(matrix2 rv1)", ( s, a, t ) => Map( M( a[0] ), x => -x ) );
		r.Def( "matrix2 operator+(matrix2 rv1, matrix2 rv2)", ( s, a, t ) => Zip( M( a[0] ), M( a[1] ), ( x, y ) => x + y ) );
		r.Def( "matrix2 operator-(matrix2 rv1, matrix2 rv2)", ( s, a, t ) => Zip( M( a[0] ), M( a[1] ), ( x, y ) => x - y ) );
		r.Def( "matrix2 operator*(rv1, matrix2 rv2)", ( s, a, t ) => { var n = N( a[0] ); return Map( M( a[1] ), x => n * x ); } );
		r.Def( "matrix2 operator*(matrix2 rv1, rv2)", ( s, a, t ) => { var n = N( a[1] ); return Map( M( a[0] ), x => x * n ); } );
		r.Def( "vector2 operator*(matrix2 rv1, vector2 rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); var v = M( a[1] );
			return new[] { m[0] * v[0] + m[1] * v[1], m[2] * v[0] + m[3] * v[1] };
		} );
		r.Def( "matrix2 operator*(matrix2 rv1, matrix2 rv2)", ( s, a, t ) => Mul( M( a[0] ), M( a[1] ), 2 ) );
		r.Def( "matrix2 operator/(matrix2 rv1, rv2)", ( s, a, t ) => { var n = N( a[1] ); return Map( M( a[0] ), x => x / n ); } );
		r.Def( "matrix2 operator^(matrix2 rv1, rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); double n = N( a[1] );
			if ( n == -1 ) return Inverse2( m );
			if ( n == 0 ) return Identity( 2 );
			if ( n == 1 ) return m;
			if ( n == 2 ) return Mul( m, m, 2 );
			return new double[4];
		} );

		r.Def( "vector2 matrix2:row(rv2)", ( s, a, t ) => { var m = M( a[0] ); var k = Idx( N( a[1] ), 2 ); return new[] { At( m, k * 2 - 1 ), At( m, k * 2 ) }; } );
		r.Def( "vector2 matrix2:column(rv2)", ( s, a, t ) => { var m = M( a[0] ); var k = Idx( N( a[1] ), 2 ); return new[] { At( m, k ), At( m, k + 2 ) }; } );
		r.Def( "matrix2 matrix2:setRow(rv2, rv3, rv4)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 2 ), 200 ) * 2;
			var m = (double[])M( a[0] ).Clone(); m[k - 2] = N( a[2] ); m[k - 1] = N( a[3] ); return m;
		} );
		r.Def( "matrix2 matrix2:setRow(rv2, vector2 rv3)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 2 ), 213 ) * 2; var v = M( a[2] );
			var m = (double[])M( a[0] ).Clone(); m[k - 2] = v[0]; m[k - 1] = v[1]; return m;
		} );
		r.Def( "matrix2 matrix2:setColumn(rv2, rv3, rv4)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 2 ), 227 );
			var m = (double[])M( a[0] ).Clone(); m[k - 1] = N( a[2] ); m[k + 1] = N( a[3] ); return m;
		} );
		r.Def( "matrix2 matrix2:setColumn(rv2, vector2 rv3)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 2 ), 240 ); var v = M( a[2] );
			var m = (double[])M( a[0] ).Clone(); m[k - 1] = v[0]; m[k + 1] = v[1]; return m;
		} );
		r.Def( "matrix2 matrix2:swapRows()", ( s, a, t ) => { var m = M( a[0] ); return new[] { m[2], m[3], m[0], m[1] }; } );
		r.Def( "matrix2 matrix2:swapColumns()", ( s, a, t ) => { var m = M( a[0] ); return new[] { m[1], m[0], m[3], m[2] }; } );
		r.Def( "number matrix2:element(rv2, rv3)", ( s, a, t ) =>
		{
			var i = Idx( N( a[1] ), 2 ); var j = Idx( N( a[2] ), 2 );
			return At( M( a[0] ), i + (j - 1) * 2 );
		} );
		r.Def( "matrix2 matrix2:setElement(rv2, rv3, rv4)", ( s, a, t ) =>
		{
			var i = Idx( N( a[1] ), 2 ); var j = Idx( N( a[2] ), 2 );
			int k = NotNaN( i + (j - 1) * 2, 284 );
			var m = (double[])M( a[0] ).Clone(); m[k - 1] = N( a[3] ); return m;
		} );
		// clamps to 3 (upstream copy of the 3x3 version): keys up to 7 on a 4 element table
		r.Def( "matrix2 matrix2:swapElements(rv2, rv3, rv4, rv5)", ( s, a, t ) =>
		{
			var i1 = Idx( N( a[1] ), 3 ); var j1 = Idx( N( a[2] ), 3 ); var i2 = Idx( N( a[3] ), 3 ); var j2 = Idx( N( a[4] ), 3 );
			return SwapElements( M( a[0] ), i1 + (j1 - 1) * 2, i2 + (j2 - 1) * 2, 310 );
		} );

		r.Def( "vector2 diagonal(matrix2 rv1)", ( s, a, t ) => { var m = M( a[0] ); return new[] { m[0], m[3] }; } );
		r.Def( "number trace(matrix2 rv1)", ( s, a, t ) => throw new E2InternalException( Src + "322: attempt to index global 'rv' (a nil value)" ) );
		r.Def( "number det(matrix2 rv1)", ( s, a, t ) => Det2( M( a[0] ) ) );
		r.Def( "matrix2 transpose(matrix2 rv1)", ( s, a, t ) => Transpose( M( a[0] ), 2 ) );
		r.Def( "matrix2 adj(matrix2 rv1)", ( s, a, t ) => { var m = M( a[0] ); return new[] { m[3], -m[1], -m[2], m[0] }; } );

		// ---------------------------------------------------------------- 3x3

		r.RegisterType( "matrix", "m", () => new double[9], inputSerialize: Copy, typeCheck: v => v is not double[] a || a.Length != 9 );

		r.SetCost( 1 );
		r.Def( "matrix matrix()", ( s, a, t ) => new double[9] );

		r.SetCost( 5 );
		r.Def( "matrix matrix(vector rv1, vector rv2, vector rv3)", ( s, a, t ) =>
		{
			var x = V( a[0] ); var y = V( a[1] ); var z = V( a[2] );
			return new[] { x.X, y.X, z.X, x.Y, y.Y, z.Y, x.Z, y.Z, z.Z };
		} );
		r.Def( "matrix rowMatrix(vector rv1, vector rv2, vector rv3)", ( s, a, t ) =>
		{
			var x = V( a[0] ); var y = V( a[1] ); var z = V( a[2] );
			return new[] { x.X, x.Y, x.Z, y.X, y.Y, y.Z, z.X, z.Y, z.Z };
		} );
		r.Def( "matrix matrix(rv1, rv2, rv3, rv4, rv5, rv6, rv7, rv8, rv9)", ( s, a, t ) =>
		{
			var m = new double[9];
			for ( int i = 0; i < 9; i++ ) m[i] = N( a[i] );
			return m;
		} );
		r.Def( "matrix matrix(matrix2 rv1)", ( s, a, t ) => { var m = M( a[0] ); return new[] { m[0], m[1], 0, m[2], m[3], 0, 0, 0, 0 }; } );
		r.Def( "matrix identity()", ( s, a, t ) => Identity( 3 ) );
		r.Def( "number operator_is(matrix this)", ( s, a, t ) => B( !Eq( M( a[0] ), new double[9] ) ) );
		r.Def( "number operator==(matrix rv1, matrix rv2)", ( s, a, t ) => B( Eq( M( a[0] ), M( a[1] ) ) ) );

		r.Def( "matrix operator_neg(matrix rv1)", ( s, a, t ) => Map( M( a[0] ), x => -x ) );
		r.Def( "matrix operator+(matrix rv1, matrix rv2)", ( s, a, t ) => Zip( M( a[0] ), M( a[1] ), ( x, y ) => x + y ) );
		r.Def( "matrix operator-(matrix rv1, matrix rv2)", ( s, a, t ) => Zip( M( a[0] ), M( a[1] ), ( x, y ) => x - y ) );
		r.Def( "matrix operator*(rv1, matrix rv2)", ( s, a, t ) => { var n = N( a[0] ); return Map( M( a[1] ), x => n * x ); } );
		r.Def( "matrix operator*(matrix rv1, rv2)", ( s, a, t ) => { var n = N( a[1] ); return Map( M( a[0] ), x => x * n ); } );
		r.Def( "vector operator*(matrix rv1, vector rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); var v = V( a[1] );
			return Vec( m[0] * v.X + m[1] * v.Y + m[2] * v.Z, m[3] * v.X + m[4] * v.Y + m[5] * v.Z, m[6] * v.X + m[7] * v.Y + m[8] * v.Z );
		} );
		r.Def( "matrix operator*(matrix rv1, matrix rv2)", ( s, a, t ) => Mul( M( a[0] ), M( a[1] ), 3 ) );
		r.Def( "matrix operator/(matrix rv1, rv2)", ( s, a, t ) => { var n = N( a[1] ); return Map( M( a[0] ), x => x / n ); } );
		r.Def( "matrix operator^(matrix rv1, rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); double n = N( a[1] );
			if ( n == -1 ) return Inverse3( m );
			if ( n == 0 ) return Identity( 3 );
			if ( n == 1 ) return m;
			if ( n == 2 ) return Mul( m, m, 3 );
			return new double[9];
		} );

		r.Def( "vector matrix:row(rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); var k = Idx( N( a[1] ), 3 ) * 3;
			return Vec( At( m, k - 2 ), At( m, k - 1 ), At( m, k ) ); // Vector(nil, ...) is 0
		} );
		r.Def( "vector matrix:column(rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); var k = Idx( N( a[1] ), 3 );
			return Vec( At( m, k ), At( m, k + 3 ), At( m, k + 6 ) );
		} );
		r.Def( "matrix matrix:setRow(rv2, rv3, rv4, rv5)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 3 ), 589 );
			var m = (double[])M( a[0] ).Clone(); m[k * 3 - 3] = N( a[2] ); m[k * 3 - 2] = N( a[3] ); m[k * 3 - 1] = N( a[4] ); return m;
		} );
		r.Def( "matrix matrix:setRow(rv2, vector rv3)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 3 ), 603 ); var v = V( a[2] );
			var m = (double[])M( a[0] ).Clone(); m[k * 3 - 3] = v.X; m[k * 3 - 2] = v.Y; m[k * 3 - 1] = v.Z; return m;
		} );
		r.Def( "matrix matrix:setColumn(rv2, rv3, rv4, rv5)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 3 ), 617 );
			var m = (double[])M( a[0] ).Clone(); m[k - 1] = N( a[2] ); m[k + 2] = N( a[3] ); m[k + 5] = N( a[4] ); return m;
		} );
		r.Def( "matrix matrix:setColumn(rv2, vector rv3)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 3 ), 631 ); var v = V( a[2] );
			var m = (double[])M( a[0] ).Clone(); m[k - 1] = v.X; m[k + 2] = v.Y; m[k + 5] = v.Z; return m;
		} );
		// matrix:swapRows is defined twice upstream; the second (matrix.lua:1174, 4x4 code) wins. See SwapRows4.
		r.Def( "matrix matrix:swapRows(rv2, rv3)", ( s, a, t ) => SwapRows4( M( a[0] ), N( a[1] ), N( a[2] ) ) );
		r.Def( "matrix matrix:swapColumns(rv2, rv3)", ( s, a, t ) =>
		{
			var m = M( a[0] );
			var r1 = Idx( N( a[1] ), 3 ); var r2 = Idx( N( a[2] ), 3 );
			if ( r1 == r2 ) return m; // also NaN == NaN fails below and returns this
			if ( (r1 == 1 && r2 == 2) || (r1 == 2 && r2 == 1) ) return Pick( m, 2, 1, 3, 5, 4, 6, 8, 7, 9 );
			if ( (r1 == 2 && r2 == 3) || (r1 == 3 && r2 == 2) ) return Pick( m, 1, 3, 2, 4, 6, 5, 7, 9, 8 );
			if ( (r1 == 1 && r2 == 3) || (r1 == 3 && r2 == 1) ) return Pick( m, 3, 2, 1, 6, 5, 4, 9, 8, 7 );
			return m;
		} );
		r.Def( "number matrix:element(rv2, rv3)", ( s, a, t ) =>
		{
			var i = Idx( N( a[1] ), 3 ); var j = Idx( N( a[2] ), 3 );
			return At( M( a[0] ), i + (j - 1) * 3 );
		} );
		r.Def( "matrix matrix:setElement(rv2, rv3, rv4)", ( s, a, t ) =>
		{
			var i = Idx( N( a[1] ), 3 ); var j = Idx( N( a[2] ), 3 );
			int k = NotNaN( i + (j - 1) * 3, 716 );
			var m = (double[])M( a[0] ).Clone(); m[k - 1] = N( a[3] ); return m;
		} );
		r.Def( "matrix matrix:swapElements(rv2, rv3, rv4, rv5)", ( s, a, t ) =>
		{
			var i1 = Idx( N( a[1] ), 3 ); var j1 = Idx( N( a[2] ), 3 ); var i2 = Idx( N( a[3] ), 3 ); var j2 = Idx( N( a[4] ), 3 );
			return SwapElements( M( a[0] ), i1 + (j1 - 1) * 3, i2 + (j2 - 1) * 3, 742 );
		} );
		r.Def( "matrix matrix:setDiagonal(vector rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); var v = V( a[1] );
			return new[] { v.X, m[3], m[6], m[1], v.Y, m[7], m[2], m[5], v.Z };
		} );
		r.Def( "matrix matrix:setDiagonal(rv2, rv3, rv4)", ( s, a, t ) =>
		{
			var m = M( a[0] );
			return new[] { N( a[1] ), m[3], m[6], m[1], N( a[2] ), m[7], m[2], m[5], N( a[3] ) };
		} );

		r.Def( "vector diagonal(matrix rv1)", ( s, a, t ) => { var m = M( a[0] ); return Vec( m[0], m[4], m[8] ); } );
		r.Def( "number trace(matrix rv1)", ( s, a, t ) => { var m = M( a[0] ); return m[0] + m[4] + m[8]; } );
		r.Def( "number det(matrix rv1)", ( s, a, t ) => Det3( M( a[0] ) ) );
		r.Def( "matrix transpose(matrix rv1)", ( s, a, t ) => Transpose( M( a[0] ), 3 ) );
		r.Def( "matrix adj(matrix rv1)", ( s, a, t ) =>
		{
			var m = M( a[0] );
			return new[]
			{
				m[4] * m[8] - m[7] * m[5], m[7] * m[2] - m[1] * m[8], m[1] * m[5] - m[4] * m[2],
				m[6] * m[5] - m[3] * m[8], m[0] * m[8] - m[6] * m[2], m[3] * m[2] - m[0] * m[5],
				m[3] * m[7] - m[6] * m[4], m[6] * m[1] - m[0] * m[7], m[0] * m[4] - m[3] * m[1],
			};
		} );

		r.Def( "matrix matrix(entity rv1)", ( s, a, t ) =>
		{
			if ( EntityFrame( a[0] ) is not { } fr ) return new double[9];
			var (x, y, z, _) = fr;
			const double f = 10000;
			return new[] { x.X / f, y.X / f, z.X / f, x.Y / f, y.Y / f, z.Y / f, x.Z / f, y.Z / f, z.Z / f };
		} );
		r.Def( "vector matrix:x()", ( s, a, t ) => { var m = M( a[0] ); return Vec( m[0], m[3], m[6] ); } );
		r.Def( "vector matrix:y()", ( s, a, t ) => { var m = M( a[0] ); return Vec( m[1], m[4], m[7] ); } );
		r.Def( "vector matrix:z()", ( s, a, t ) => { var m = M( a[0] ); return Vec( m[2], m[5], m[8] ); } );
		r.Def( "matrix matrix(angle ang)", ( s, a, t ) =>
		{
			var (x, y, z) = Frame( (Ang)a[0]! );
			return new[] { x.X, y.X, z.X, x.Y, y.Y, z.Y, x.Z, y.Z, z.Z };
		} );
		r.Def( "angle matrix:toAngle()", ( s, a, t ) => { var m = M( a[0] ); return ToEulerZYX( m[0], m[3], m[6], m[7], m[8] ); } );
		r.Def( "matrix mRotation(vector rv1, rv2)", ( s, a, t ) =>
		{
			var rv1 = V( a[0] );
			double len = Length( rv1 );
			Vec3 vec;
			if ( len == 1 ) vec = rv1;
			else if ( len > 0 ) vec = Vec( rv1.X / len, rv1.Y / len, rv1.Z / len );
			else return new double[9];
			var vec2 = Vec( vec.X * vec.X, vec.Y * vec.Y, vec.Z * vec.Z );
			double ang = N( a[1] ) * 3.14159265 / 180;
			double cos = Math.Cos( ang ), sin = Math.Sin( ang ), cosmin = 1 - cos;
			return new[]
			{
				vec2.X + (1 - vec2.X) * cos,
				vec.X * vec.Y * cosmin - vec.Z * sin,
				vec.X * vec.Z * cosmin + vec.Y * sin,
				vec.X * vec.Y * cosmin + vec.Z * sin,
				vec2.Y + (1 - vec2.Y) * cos,
				vec.Y * vec.Z * cosmin - vec.X * sin,
				vec.X * vec.Z * cosmin - vec.Y * sin,
				vec.Y * vec.Z * cosmin + vec.X * sin,
				vec2.Z + (1 - vec2.Z) * cos,
			};
		} );

		// ---------------------------------------------------------------- 4x4

		r.RegisterType( "matrix4", "xm4", () => new double[16], inputSerialize: Copy, typeCheck: v => v is not double[] a || a.Length != 16 );

		r.SetCost( 1 );
		r.Def( "matrix4 matrix4()", ( s, a, t ) => new double[16] );

		r.SetCost( 5 );
		r.Def( "matrix4 matrix4(vector4 rv1, vector4 rv2, vector4 rv3, vector4 rv4)", ( s, a, t ) =>
		{
			var m = new double[16];
			for ( int c = 0; c < 4; c++ ) { var v = M( a[c] ); for ( int row = 0; row < 4; row++ ) m[row * 4 + c] = v[row]; }
			return m;
		} );
		r.Def( "matrix4 rowMatrix4(vector4 rv1, vector4 rv2, vector4 rv3, vector4 rv4)", ( s, a, t ) =>
		{
			var m = new double[16];
			for ( int row = 0; row < 4; row++ ) { var v = M( a[row] ); for ( int c = 0; c < 4; c++ ) m[row * 4 + c] = v[c]; }
			return m;
		} );
		r.Def( "matrix4 matrix4(rv1, rv2, rv3, rv4, rv5, rv6, rv7, rv8, rv9, rv10, rv11, rv12, rv13, rv14, rv15, rv16)", ( s, a, t ) =>
		{
			var m = new double[16];
			for ( int i = 0; i < 16; i++ ) m[i] = N( a[i] );
			return m;
		} );
		r.Def( "matrix4 matrix4(matrix2 rv1)", ( s, a, t ) =>
		{
			var m = M( a[0] );
			return new[] { m[0], m[1], 0, 0, m[2], m[3], 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.0 };
		} );
		r.Def( "matrix4 matrix4(matrix2 rv1, matrix2 rv2, matrix2 rv3, matrix2 rv4)", ( s, a, t ) =>
		{
			var m1 = M( a[0] ); var m2 = M( a[1] ); var m3 = M( a[2] ); var m4 = M( a[3] );
			return new[]
			{
				m1[0], m1[1], m2[0], m2[1],
				m1[2], m1[3], m2[2], m2[3],
				m3[0], m3[1], m4[0], m4[1],
				m3[2], m3[3], m4[2], m4[3],
			};
		} );
		r.Def( "matrix4 matrix4(matrix rv1)", ( s, a, t ) =>
		{
			var m = M( a[0] );
			return new[] { m[0], m[1], m[2], 0, m[3], m[4], m[5], 0, m[6], m[7], m[8], 0, 0, 0, 0, 0.0 };
		} );
		r.Def( "matrix4 identity4()", ( s, a, t ) => Identity( 4 ) );
		r.Def( "number operator_is(matrix4 this)", ( s, a, t ) => B( !Eq( M( a[0] ), new double[16] ) ) );
		r.Def( "number operator==(matrix4 rv1, matrix4 rv2)", ( s, a, t ) => B( Eq( M( a[0] ), M( a[1] ) ) ) );

		r.Def( "matrix4 operator_neg(matrix4 rv1)", ( s, a, t ) => Map( M( a[0] ), x => -x ) );
		r.Def( "matrix4 operator+(matrix4 rv1, matrix4 rv2)", ( s, a, t ) => Zip( M( a[0] ), M( a[1] ), ( x, y ) => x + y ) );
		r.Def( "matrix4 operator-(matrix4 rv1, matrix4 rv2)", ( s, a, t ) => Zip( M( a[0] ), M( a[1] ), ( x, y ) => x - y ) );
		r.Def( "matrix4 operator*(rv1, matrix4 rv2)", ( s, a, t ) => { var n = N( a[0] ); return Map( M( a[1] ), x => n * x ); } );
		r.Def( "matrix4 operator*(matrix4 rv1, rv2)", ( s, a, t ) => { var n = N( a[1] ); return Map( M( a[0] ), x => x * n ); } );
		r.Def( "vector4 operator*(matrix4 rv1, vector4 rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); var v = M( a[1] );
			var o = new double[4];
			for ( int i = 0; i < 4; i++ ) o[i] = m[i * 4] * v[0] + m[i * 4 + 1] * v[1] + m[i * 4 + 2] * v[2] + m[i * 4 + 3] * v[3];
			return o;
		} );
		r.Def( "matrix4 operator*(matrix4 lhs, matrix4 rhs)", ( s, a, t ) => Mul( M( a[0] ), M( a[1] ), 4 ) );
		r.Def( "matrix4 operator/(matrix4 rv1, rv2)", ( s, a, t ) => { var n = N( a[1] ); return Map( M( a[0] ), x => x / n ); } );
		r.Def( "matrix4 operator^(matrix4 lhs, rhs)", ( s, a, t ) =>
		{
			var m = M( a[0] ); double n = N( a[1] );
			if ( n == 0 ) return Identity( 4 );
			if ( n == 1 ) return m;
			if ( n == 2 ) return Mul( m, m, 4 );
			return new double[16];
		} );

		r.Def( "vector4 matrix4:row(rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); var k = Idx( N( a[1] ), 4 ) * 4;
			return new[] { At( m, k - 3 ), At( m, k - 2 ), At( m, k - 1 ), At( m, k ) };
		} );
		r.Def( "vector4 matrix4:column(rv2)", ( s, a, t ) =>
		{
			var m = M( a[0] ); var k = Idx( N( a[1] ), 4 );
			return new[] { At( m, k ), At( m, k + 4 ), At( m, k + 8 ), At( m, k + 12 ) };
		} );
		r.Def( "matrix4 matrix4:setRow(rv2, rv3, rv4, rv5, rv6)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 4 ), 1122 );
			var m = (double[])M( a[0] ).Clone();
			for ( int i = 0; i < 4; i++ ) m[k * 4 - 4 + i] = N( a[2 + i] );
			return m;
		} );
		r.Def( "matrix4 matrix4:setRow(rv2, vector4 rv3)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 4 ), 1137 ); var v = M( a[2] );
			var m = (double[])M( a[0] ).Clone();
			for ( int i = 0; i < 4; i++ ) m[k * 4 - 4 + i] = v[i];
			return m;
		} );
		r.Def( "matrix4 matrix4:setColumn(rv2, rv3, rv4, rv5, rv6)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 4 ), 1152 );
			var m = (double[])M( a[0] ).Clone();
			for ( int i = 0; i < 4; i++ ) m[k - 1 + i * 4] = N( a[2 + i] );
			return m;
		} );
		r.Def( "matrix4 matrix4:setColumn(rv2, vector4 rv3)", ( s, a, t ) =>
		{
			int k = NotNaN( Idx( N( a[1] ), 4 ), 1167 ); var v = M( a[2] );
			var m = (double[])M( a[0] ).Clone();
			for ( int i = 0; i < 4; i++ ) m[k - 1 + i * 4] = v[i];
			return m;
		} );
		r.Def( "matrix4 matrix4:swapColumns(rv2, rv3)", ( s, a, t ) =>
		{
			var m = M( a[0] );
			var r1 = Idx( N( a[1] ), 4 ); var r2 = Idx( N( a[2] ), 4 );
			if ( r1 == r2 || r1 == null || r2 == null ) return m;
			int c1 = r1.Value, c2 = r2.Value;
			var o = (double[])m.Clone();
			for ( int row = 0; row < 4; row++ ) { o[row * 4 + c1 - 1] = m[row * 4 + c2 - 1]; o[row * 4 + c2 - 1] = m[row * 4 + c1 - 1]; }
			return o;
		} );
		r.Def( "number matrix4:element(rv2, rv3)", ( s, a, t ) =>
		{
			var i = Idx( N( a[1] ), 4 ); var j = Idx( N( a[2] ), 4 );
			return At( M( a[0] ), i + (j - 1) * 4 );
		} );
		r.Def( "matrix4 matrix4:setElement(rv2, rv3, rv4)", ( s, a, t ) =>
		{
			var i = Idx( N( a[1] ), 4 ); var j = Idx( N( a[2] ), 4 );
			int k = NotNaN( i + (j - 1) * 4, 1289 );
			var m = (double[])M( a[0] ).Clone(); m[k - 1] = N( a[3] ); return m;
		} );
		r.Def( "matrix4 matrix4:swapElements(rv2, rv3, rv4, rv5)", ( s, a, t ) =>
		{
			var i1 = Idx( N( a[1] ), 4 ); var j1 = Idx( N( a[2] ), 4 ); var i2 = Idx( N( a[3] ), 4 ); var j2 = Idx( N( a[4] ), 4 );
			return SwapElements( M( a[0] ), i1 + (j1 - 1) * 4, i2 + (j2 - 1) * 4, 1315 );
		} );
		r.Def( "matrix4 matrix4:setDiagonal(vector4 rv2)", ( s, a, t ) =>
		{
			var m = (double[])M( a[0] ).Clone(); var v = M( a[1] );
			m[0] = v[0]; m[5] = v[1]; m[10] = v[2]; m[15] = v[3];
			return m;
		} );
		r.Def( "matrix4 matrix4:setDiagonal(rv2, rv3, rv4, rv5)", ( s, a, t ) =>
		{
			var m = (double[])M( a[0] ).Clone();
			m[0] = N( a[1] ); m[5] = N( a[2] ); m[10] = N( a[3] ); m[15] = N( a[4] );
			return m;
		} );

		r.Def( "vector4 diagonal(matrix4 rv1)", ( s, a, t ) => { var m = M( a[0] ); return new[] { m[0], m[5], m[10], m[15] }; } );
		r.Def( "number trace(matrix4 rv1)", ( s, a, t ) => { var m = M( a[0] ); return m[0] + m[5] + m[10] + m[15]; } );
		r.Def( "matrix4 transpose(matrix4 rv1)", ( s, a, t ) => Transpose( M( a[0] ), 4 ) );
		r.Def( "matrix4 inverseA(matrix4 rv1)", ( s, a, t ) =>
		{
			var m = M( a[0] );
			double t1 = m[0] * m[3] + m[4] * m[7] + m[8] * m[11];
			double t2 = m[1] * m[3] + m[5] * m[7] + m[9] * m[11];
			double t3 = m[2] * m[3] + m[6] * m[7] + m[10] * m[11];
			return new[] { m[0], m[4], m[8], -t1, m[1], m[5], m[9], -t2, m[2], m[6], m[10], -t3, 0, 0, 0, 1.0 };
		} );

		r.Def( "matrix4 matrix4(entity rv1)", ( s, a, t ) =>
		{
			if ( EntityFrame( a[0] ) is not { } fr ) return new double[16];
			var (x, y, z, pos) = fr;
			const double f = 10000;
			return new[] { x.X / f, y.X / f, z.X / f, pos.X, x.Y / f, y.Y / f, z.Y / f, pos.Y, x.Z / f, y.Z / f, z.Z / f, pos.Z, 0, 0, 0, 1.0 };
		} );
		r.Def( "vector matrix4:x()", ( s, a, t ) => { var m = M( a[0] ); return Vec( m[0], m[4], m[8] ); } );
		r.Def( "vector matrix4:y()", ( s, a, t ) => { var m = M( a[0] ); return Vec( m[1], m[5], m[9] ); } );
		r.Def( "vector matrix4:z()", ( s, a, t ) => { var m = M( a[0] ); return Vec( m[2], m[6], m[10] ); } );
		r.Def( "vector matrix4:pos()", ( s, a, t ) => { var m = M( a[0] ); return Vec( m[3], m[7], m[11] ); } );
		r.Def( "matrix4 matrix4(angle ang)", ( s, a, t ) =>
		{
			var (x, y, z) = Frame( (Ang)a[0]! );
			return new[] { x.X, y.X, z.X, 0, x.Y, y.Y, z.Y, 0, x.Z, y.Z, z.Z, 0, 0, 0, 0, 1.0 };
		} );
		r.Def( "matrix4 matrix4(angle ang, vector pos)", ( s, a, t ) =>
		{
			var (x, y, z) = Frame( (Ang)a[0]! ); var p = V( a[1] );
			return new[] { x.X, y.X, z.X, p.X, x.Y, y.Y, z.Y, p.Y, x.Z, y.Z, z.Z, p.Z, 0, 0, 0, 1.0 };
		} );
		r.Def( "angle matrix4:toAngle()", ( s, a, t ) => { var m = M( a[0] ); return ToEulerZYX( m[0], m[4], m[8], m[9], m[10] ); } );
		r.Def( "matrix matrix4:rotationMatrix()", ( s, a, t ) =>
		{
			var m = M( a[0] );
			return new[] { m[0], m[1], m[2], m[4], m[5], m[6], m[8], m[9], m[10] };
		} );
	}

	/// <summary>
	/// The 4x4 swapRows body registered as "matrix:swapRows" (matrix.lua:1174): rows are clamped to 4 and the
	/// table literal reads this[1..16] of a 9 element matrix (nil past 9, kept here as 0, keys past 9 dropped).
	/// </summary>
	static double[] SwapRows4( double[] m, double a, double b )
	{
		var r1 = Idx( a, 4 ); var r2 = Idx( b, 4 );
		if ( r1 == r2 ) return m;
		int[]? order = null;
		bool P( int x, int y ) => (r1 == x && r2 == y) || (r1 == y && r2 == x);
		if ( P( 1, 2 ) ) order = new[] { 5, 6, 7, 8, 1, 2, 3, 4, 9, 10, 11, 12, 13, 14, 15, 16 };
		else if ( P( 2, 3 ) ) order = new[] { 1, 2, 3, 4, 9, 10, 11, 12, 5, 6, 7, 8, 13, 14, 15, 16 };
		else if ( P( 3, 4 ) ) order = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 13, 14, 15, 16, 9, 10, 11, 12 };
		else if ( P( 1, 3 ) ) order = new[] { 9, 10, 11, 12, 5, 6, 7, 8, 1, 2, 3, 4, 13, 14, 15, 16 };
		else if ( P( 2, 4 ) ) order = new[] { 1, 2, 3, 4, 13, 14, 15, 16, 9, 10, 11, 12, 5, 6, 7, 8 };
		else if ( P( 1, 4 ) ) order = new[] { 13, 14, 15, 16, 5, 6, 7, 8, 9, 10, 11, 12, 1, 2, 3, 4 };
		return order == null ? m : Pick( m, order );
	}
}

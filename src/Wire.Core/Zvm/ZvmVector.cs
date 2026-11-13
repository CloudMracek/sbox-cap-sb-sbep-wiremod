using System;

namespace Wire.Zvm;

public partial class ZvmMachine
{
	int VecN => R[VMODE] == 3 ? 3 : 2;

	protected double[] ReadVec( double addr, int n )
	{
		var v = new double[n];
		for ( int i = 0; i < n; i++ ) v[i] = Mem( addr + i );
		return v;
	}

	protected void WriteVec( double addr, double[] v )
	{
		for ( int i = 0; i < v.Length; i++ ) WriteCell( addr + i, v[i] );
	}

	double[] ReadMat( double addr ) => ReadVec( addr, 16 );

	static double[] Mul4( double[] a, double[] b )
	{
		var r = new double[16];
		for ( int i = 0; i < 4; i++ )
			for ( int j = 0; j < 4; j++ )
			{
				double s = 0;
				for ( int k = 0; k < 4; k++ ) s += a[i * 4 + k] * b[k * 4 + j];
				r[i * 4 + j] = s;
			}
		return r;
	}

	static double[] Identity()
	{
		var m = new double[16];
		m[0] = m[5] = m[10] = m[15] = 1;
		return m;
	}

	/// <summary>Vector and matrix extension opcodes (250-296 of the VEX set). Approximated: matrices are 4x4 row-major, rotation is Z*Y*X.</summary>
	bool ExecuteVector( int op )
	{
		int n = VecN;
		double a, b;
		double[] x, y, m;
		switch ( op )
		{
			case 250: case 251:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( a, n ); y = ReadVec( b, n );
				for ( int i = 0; i < n; i++ ) x[i] = op == 250 ? x[i] + y[i] : x[i] - y[i];
				WriteVec( a, x ); return true;
			case 252:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( a, n );
				for ( int i = 0; i < n; i++ ) x[i] *= b;
				WriteVec( a, x ); return true;
			case 253:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( a, n ); y = ReadVec( b, n );
				{ double s = 0; for ( int i = 0; i < n; i++ ) s += x[i] * y[i]; WriteCell( a, s ); }
				return true;
			case 254:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( a, n ); y = ReadVec( b, n );
				if ( n == 2 ) WriteCell( a, x[0] * y[1] - x[1] * y[0] );
				else WriteVec( a, new[] { x[1] * y[2] - x[2] * y[1], x[2] * y[0] - x[0] * y[2], x[0] * y[1] - x[1] * y[0] } );
				return true;
			case 255:
				a = Rd( 1 ); b = Rd( 2 );
				WriteVec( a, ReadVec( b, n ) ); return true;
			case 256:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( b, n );
				{
					double s = 0; for ( int i = 0; i < n; i++ ) s += x[i] * x[i];
					double len = Math.Sqrt( s ) + 1e-8;
					for ( int i = 0; i < n; i++ ) x[i] /= len;
				}
				WriteVec( a, x ); return true;
			case 257:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( b, 4 );
				for ( int i = 0; i < 4; i++ ) x[i] = Math.Max( 0, Math.Min( 255, x[i] ) );
				WriteVec( a, x ); return true;
			case 259:
				a = Rd( 1 ); b = Rd( 2 );
				if ( R[EDX] <= 0 ) { R[ECX] -= 1; R[EDX] = 0; if ( R[ECX] >= 0 ) Jump( a ); }
				else { R[EDX] -= 1; Jump( b ); }
				return true;
			case 260: case 261:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadMat( a ); y = ReadMat( b );
				for ( int i = 0; i < 16; i++ ) x[i] = op == 260 ? x[i] + y[i] : x[i] - y[i];
				WriteVec( a, x ); return true;
			case 262:
				a = Rd( 1 ); b = Rd( 2 );
				WriteVec( a, Mul4( ReadMat( a ), ReadMat( b ) ) ); return true;
			case 263:
				{
					a = Rd( 1 ); b = Rd( 2 );
					x = ReadVec( b, 3 );
					double cx = Math.Cos( x[0] ), sx = Math.Sin( x[0] ), cy = Math.Cos( x[1] ), sy = Math.Sin( x[1] ), cz = Math.Cos( x[2] ), sz = Math.Sin( x[2] );
					var rx = Identity(); rx[5] = cx; rx[6] = -sx; rx[9] = sx; rx[10] = cx;
					var ry = Identity(); ry[0] = cy; ry[2] = sy; ry[8] = -sy; ry[10] = cy;
					var rz = Identity(); rz[0] = cz; rz[1] = -sz; rz[4] = sz; rz[5] = cz;
					WriteVec( a, Mul4( rz, Mul4( ry, rx ) ) ); return true;
				}
			case 264:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( b, 3 ); m = Identity();
				m[0] = x[0]; m[5] = x[1]; m[10] = x[2];
				WriteVec( a, m ); return true;
			case 266:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( b, 3 ); m = Identity();
				m[3] = x[0]; m[7] = x[1]; m[11] = x[2];
				WriteVec( a, m ); return true;
			case 268:
				a = Rd( 1 ); b = Rd( 2 );
				WriteVec( a, ReadMat( b ) ); return true;
			case 269:
				b = Rd( 2 );
				x = ReadVec( b, n );
				{ double s = 0; for ( int i = 0; i < n; i++ ) s += x[i] * x[i]; Wr( 1, Math.Sqrt( s ) ); }
				return true;
			case 270:
				WriteVec( Rd( 1 ), Identity() ); return true;
			case 273:
				a = Math.Floor( Rd( 1 ) );
				R[VMODE] = a == 3 ? 3 : 2; return true;
			case 295:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( a, n );
				for ( int i = 0; i < n; i++ ) x[i] = Math.Abs( b ) < 1e-12 ? 0 : x[i] / b;
				WriteVec( a, x ); return true;
			case 296:
				a = Rd( 1 ); b = Rd( 2 );
				x = ReadVec( a, 4 ); x[3] = n == 3 ? 1 : x[3];
				m = ReadMat( b );
				{
					var r = new double[4];
					for ( int i = 0; i < 4; i++ ) r[i] = m[i * 4] * x[0] + m[i * 4 + 1] * x[1] + m[i * 4 + 2] * x[2] + m[i * 4 + 3] * x[3];
					WriteVec( a, r );
				}
				return true;
		}
		return false;
	}
}

using System;

namespace Wire;

/// <summary>
/// GMod's Vector and Angle userdata: three C floats (Source's Vector / QAngle), with the Source SDK 2013
/// mathlib routines GMod's methods call. Every value built here is rounded to single precision and every
/// C++-side computation is done in float arithmetic, as the engine does; Lua-side arithmetic (doubles) stays
/// with the callers.
/// </summary>
public static class SourceMath
{
	/// <summary>A Lua number stored into a float field.</summary>
	public static double F( double v ) => (float)v;

	/// <summary>Vector(x, y, z)</summary>
	public static Vec3 Vec( double x, double y, double z ) => new( (float)x, (float)y, (float)z );
	/// <summary>Angle(p, y, r)</summary>
	public static Ang Ang( double p, double y, double r ) => new( (float)p, (float)y, (float)r );

	static (float, float, float) Fl( Vec3 v ) => ((float)v.X, (float)v.Y, (float)v.Z);
	static (float, float, float) Fl( Ang a ) => ((float)a.P, (float)a.Y, (float)a.R);
	static Vec3 V( float x, float y, float z ) => new( x, y, z );

	// ---- Vector operators (float arithmetic; the number operand is converted to float first) ----

	public static Vec3 Add( Vec3 a, Vec3 b ) => V( (float)a.X + (float)b.X, (float)a.Y + (float)b.Y, (float)a.Z + (float)b.Z );
	public static Vec3 Sub( Vec3 a, Vec3 b ) => V( (float)a.X - (float)b.X, (float)a.Y - (float)b.Y, (float)a.Z - (float)b.Z );
	public static Vec3 Neg( Vec3 a ) => V( -(float)a.X, -(float)a.Y, -(float)a.Z );
	public static Vec3 Mul( Vec3 a, double n ) { float f = (float)n; return V( (float)a.X * f, (float)a.Y * f, (float)a.Z * f ); }

	/// <summary>Vector / number: VectorDivide multiplies by the float reciprocal.</summary>
	public static Vec3 Div( Vec3 a, double n ) { float oob = 1.0f / (float)n; return V( (float)a.X * oob, (float)a.Y * oob, (float)a.Z * oob ); }

	public static double Dot( Vec3 a, Vec3 b )
	{
		var (ax, ay, az) = Fl( a );
		var (bx, by, bz) = Fl( b );
		return ax * bx + ay * by + az * bz;
	}

	public static Vec3 Cross( Vec3 a, Vec3 b )
	{
		var (ax, ay, az) = Fl( a );
		var (bx, by, bz) = Fl( b );
		return V( ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx );
	}

	public static double LengthSqr( Vec3 a ) { var (x, y, z) = Fl( a ); return x * x + y * y + z * z; }
	public static double Length( Vec3 a ) => MathF.Sqrt( (float)LengthSqr( a ) );
	public static double Distance( Vec3 a, Vec3 b ) => Length( Sub( a, b ) );
	public static double DistToSqr( Vec3 a, Vec3 b ) => LengthSqr( Sub( a, b ) );

	/// <summary>Vector:GetNormalized(): VectorNormalize, x / (length + FLT_EPSILON) so zero stays zero.</summary>
	public static Vec3 Normalized( Vec3 a )
	{
		var (x, y, z) = Fl( a );
		float radius = MathF.Sqrt( x * x + y * y + z * z );
		float iradius = 1.0f / (radius + FltEpsilon);
		return V( x * iradius, y * iradius, z * iradius );
	}

	/// <summary>FLT_EPSILON (2^-23); .NET's float.Epsilon is the smallest subnormal instead.</summary>
	public const float FltEpsilon = 1.1920929e-07f;

	/// <summary>Vector:IsZero() / Angle:IsZero(): Source's IsZero with its default tolerance 0.01.</summary>
	public static bool IsZero( double x, double y, double z )
	{
		const float tol = 0.01f;
		return (float)x > -tol && (float)x < tol && (float)y > -tol && (float)y < tol && (float)z > -tol && (float)z < tol;
	}

	// ---- angles ----

	public static Ang Add( Ang a, Ang b ) => new( (float)a.P + (float)b.P, (float)a.Y + (float)b.Y, (float)a.R + (float)b.R );
	public static Ang Sub( Ang a, Ang b ) => new( (float)a.P - (float)b.P, (float)a.Y - (float)b.Y, (float)a.R - (float)b.R );
	public static Ang Neg( Ang a ) => new( -(float)a.P, -(float)a.Y, -(float)a.R );
	public static Ang Mul( Ang a, double n ) { float f = (float)n; return new( (float)a.P * f, (float)a.Y * f, (float)a.R * f ); }
	/// <summary>QAngle / float: component-wise division.</summary>
	public static Ang Div( Ang a, double n ) { float f = (float)n; return new( (float)a.P / f, (float)a.Y / f, (float)a.R / f ); }

	/// <summary>Angle:Normalize(): every component to [-180, 180) by floored modulo.</summary>
	public static Ang Normalize( Ang a ) => Ang( NormalizeComponent( a.P ), NormalizeComponent( a.Y ), NormalizeComponent( a.R ) );

	static double NormalizeComponent( double v ) => Lua.Mod( v + 180, 360 ) - 180;

	static readonly float Deg2RadF = (float)Math.PI / 180f;
	static readonly float Rad2DegF = 180f / (float)Math.PI;

	/// <summary>DEG2RAD: (float)x * (float)(M_PI_F / 180.f)</summary>
	static float Deg2Rad( float x ) => x * Deg2RadF;
	/// <summary>RAD2DEG: (float)x * (float)(180.f / M_PI_F)</summary>
	static float Rad2Deg( float x ) => x * Rad2DegF;

	static void SinCos( float radians, out float s, out float c )
	{
		s = (float)Math.Sin( radians );
		c = (float)Math.Cos( radians );
	}

	static float Atan2F( float y, float x ) => (float)Math.Atan2( y, x );

	/// <summary>AngleVectors(angles, &amp;forward, &amp;right, &amp;up)</summary>
	public static (Vec3 Forward, Vec3 Right, Vec3 Up) AngleVectors( Ang a )
	{
		var (p, y, r) = Fl( a );
		SinCos( Deg2Rad( y ), out var sy, out var cy );
		SinCos( Deg2Rad( p ), out var sp, out var cp );
		SinCos( Deg2Rad( r ), out var sr, out var cr );
		var forward = V( cp * cy, cp * sy, -sp );
		var right = V( -1 * sr * sp * cy + -1 * cr * -sy, -1 * sr * sp * sy + -1 * cr * cy, -1 * sr * cp );
		var up = V( cr * sp * cy + -sr * -sy, cr * sp * sy + -sr * cy, cr * cp );
		return (forward, right, up);
	}

	/// <summary>A 3x4 float matrix (matrix3x4_t), rows of [x, y, z, translation].</summary>
	public sealed class Matrix3x4
	{
		public readonly float[,] M = new float[3, 4];
		public float this[int r, int c] { get => M[r, c]; set => M[r, c] = value; }
	}

	/// <summary>AngleMatrix(angles, position, matrix)</summary>
	public static Matrix3x4 AngleMatrix( Ang a, Vec3 position = default )
	{
		var (p, y, r) = Fl( a );
		SinCos( Deg2Rad( y ), out var sy, out var cy );
		SinCos( Deg2Rad( p ), out var sp, out var cp );
		SinCos( Deg2Rad( r ), out var sr, out var cr );
		var m = new Matrix3x4();
		// matrix = (YAW * PITCH) * ROLL
		m[0, 0] = cp * cy;
		m[1, 0] = cp * sy;
		m[2, 0] = -sp;
		float crcy = cr * cy, crsy = cr * sy, srcy = sr * cy, srsy = sr * sy;
		m[0, 1] = sp * srcy - crsy;
		m[1, 1] = sp * srsy + crcy;
		m[2, 1] = sr * cp;
		m[0, 2] = sp * crcy + srsy;
		m[1, 2] = sp * crsy - srcy;
		m[2, 2] = cr * cp;
		m[0, 3] = (float)position.X;
		m[1, 3] = (float)position.Y;
		m[2, 3] = (float)position.Z;
		return m;
	}

	/// <summary>ConcatTransforms(in1, in2, out)</summary>
	public static Matrix3x4 ConcatTransforms( Matrix3x4 a, Matrix3x4 b )
	{
		var o = new Matrix3x4();
		for ( int i = 0; i < 3; i++ )
		{
			for ( int j = 0; j < 3; j++ )
				o[i, j] = a[i, 0] * b[0, j] + a[i, 1] * b[1, j] + a[i, 2] * b[2, j];
			o[i, 3] = a[i, 0] * b[0, 3] + a[i, 1] * b[1, 3] + a[i, 2] * b[2, 3] + a[i, 3];
		}
		return o;
	}

	/// <summary>MatrixInvert for an orthonormal transform: transpose, translation -R^T t.</summary>
	public static Matrix3x4 MatrixInvert( Matrix3x4 m )
	{
		var o = new Matrix3x4();
		for ( int i = 0; i < 3; i++ )
			for ( int j = 0; j < 3; j++ )
				o[i, j] = m[j, i];
		float t0 = m[0, 3], t1 = m[1, 3], t2 = m[2, 3];
		for ( int i = 0; i < 3; i++ )
			o[i, 3] = -(t0 * o[i, 0] + t1 * o[i, 1] + t2 * o[i, 2]);
		return o;
	}

	/// <summary>MatrixAngles(matrix, angles, position)</summary>
	public static (Ang Angle, Vec3 Position) MatrixAngles( Matrix3x4 m )
	{
		float f0 = m[0, 0], f1 = m[1, 0], f2 = m[2, 0];
		float l0 = m[0, 1], l1 = m[1, 1], l2 = m[2, 1];
		float u2 = m[2, 2];
		float xyDist = MathF.Sqrt( f0 * f0 + f1 * f1 );
		float p, y, r;
		if ( xyDist > 0.001f )
		{
			y = Rad2Deg( Atan2F( f1, f0 ) );
			p = Rad2Deg( Atan2F( -f2, xyDist ) );
			r = Rad2Deg( Atan2F( l2, u2 ) );
		}
		else
		{
			y = Rad2Deg( Atan2F( -l0, l1 ) );
			p = Rad2Deg( Atan2F( -f2, xyDist ) );
			r = 0;
		}
		return (new Ang( p, y, r ), V( m[0, 3], m[1, 3], m[2, 3] ));
	}

	/// <summary>VectorRotate(in, matrix, out): the dot product with each matrix row.</summary>
	public static Vec3 VectorRotate( Vec3 v, Matrix3x4 m )
	{
		var (x, y, z) = Fl( v );
		return V( x * m[0, 0] + y * m[0, 1] + z * m[0, 2], x * m[1, 0] + y * m[1, 1] + z * m[1, 2], x * m[2, 0] + y * m[2, 1] + z * m[2, 2] );
	}

	/// <summary>Vector:Rotate(ang)</summary>
	public static Vec3 Rotate( Vec3 v, Ang a ) => VectorRotate( v, AngleMatrix( a ) );

	/// <summary>LocalToWorld(localPos, localAng, originPos, originAngle)</summary>
	public static (Vec3 Pos, Ang Ang) LocalToWorld( Vec3 lpos, Ang lang, Vec3 opos, Ang oang )
	{
		var (a, p) = MatrixAngles( ConcatTransforms( AngleMatrix( oang, opos ), AngleMatrix( lang, lpos ) ) );
		return (p, a);
	}

	/// <summary>WorldToLocal(position, angle, newSystemOrigin, newSystemAngles)</summary>
	public static (Vec3 Pos, Ang Ang) WorldToLocal( Vec3 pos, Ang ang, Vec3 opos, Ang oang )
	{
		var (a, p) = MatrixAngles( ConcatTransforms( MatrixInvert( AngleMatrix( oang, opos ) ), AngleMatrix( ang, pos ) ) );
		return (p, a);
	}

	/// <summary>Vector:Angle(): VectorAngles(forward, angles), pitch and yaw in [0, 360).</summary>
	public static Ang VectorAngles( Vec3 v )
	{
		var (x, y, z) = Fl( v );
		float yaw, pitch;
		if ( y == 0 && x == 0 )
		{
			yaw = 0;
			pitch = z > 0 ? 270 : 90;
		}
		else
		{
			yaw = (float)(Atan2F( y, x ) * 180f / Math.PI);
			if ( yaw < 0 ) yaw += 360;
			float tmp = MathF.Sqrt( x * x + y * y );
			pitch = (float)(Atan2F( -z, tmp ) * 180f / Math.PI);
			if ( pitch < 0 ) pitch += 360;
		}
		return new Ang( pitch, yaw, 0 );
	}

	/// <summary>Vector:AngleEx(up): VectorAngles(forward, pseudoup, angles); not wrapped to [0, 360).</summary>
	public static Ang VectorAngles( Vec3 forward, Vec3 pseudoup )
	{
		var left = Cross( pseudoup, forward );
		var (l0, l1, l2) = Fl( left );
		// VectorNormalizeFast(left)
		float ool = 1.0f / MathF.Sqrt( FltEpsilon + l0 * l0 + l1 * l1 + l2 * l2 );
		l0 *= ool; l1 *= ool; l2 *= ool;
		var (f0, f1, f2) = Fl( forward );
		float xyDist = MathF.Sqrt( f0 * f0 + f1 * f1 );
		float p, y, r;
		if ( xyDist > 0.001f )
		{
			y = Rad2Deg( Atan2F( f1, f0 ) );
			p = Rad2Deg( Atan2F( -f2, xyDist ) );
			float upZ = l1 * f0 - l0 * f1;
			r = Rad2Deg( Atan2F( l2, upZ ) );
		}
		else
		{
			y = Rad2Deg( Atan2F( -l0, l1 ) );
			p = Rad2Deg( Atan2F( -f2, xyDist ) );
			r = 0;
		}
		return new Ang( p, y, r );
	}

	/// <summary>MatrixBuildRotationAboutAxis(axis, degrees, dst)</summary>
	public static Matrix3x4 RotationAboutAxis( Vec3 axis, double degrees )
	{
		var (x, y, z) = Fl( axis );
		float radians = (float)((float)degrees * (Math.PI / 180.0));
		float s = (float)Math.Sin( radians ), c = (float)Math.Cos( radians );
		float xx = x * x, yy = y * y, zz = z * z;
		var m = new Matrix3x4();
		m[0, 0] = xx + (1 - xx) * c;
		m[1, 0] = x * y * (1 - c) + z * s;
		m[2, 0] = z * x * (1 - c) - y * s;
		m[0, 1] = x * y * (1 - c) - z * s;
		m[1, 1] = yy + (1 - yy) * c;
		m[2, 1] = y * z * (1 - c) + x * s;
		m[0, 2] = z * x * (1 - c) + y * s;
		m[1, 2] = y * z * (1 - c) - x * s;
		m[2, 2] = zz + (1 - zz) * c;
		return m;
	}

	/// <summary>Angle:RotateAroundAxis(axis, degrees): the angle's matrix rotated about the axis.</summary>
	public static Ang RotateAroundAxis( Ang a, Vec3 axis, double degrees ) =>
		MatrixAngles( ConcatTransforms( RotationAboutAxis( axis, degrees ), AngleMatrix( a ) ) ).Angle;

	/// <summary>LerpVector(delta, start, finish) (GMod Lua): clamps delta, then start + (finish - start) * delta.</summary>
	public static Vec3 LerpVector( double delta, Vec3 start, Vec3 finish )
	{
		if ( delta > 1 ) return finish;
		if ( delta < 0 ) return start;
		return Add( start, Mul( Sub( finish, start ), delta ) );
	}

	/// <summary>math.QuadraticBezier(r, StartPos, MiddlePos, EndPos) (GMod Lua, vector arithmetic).</summary>
	public static Vec3 QuadraticBezier( double r, Vec3 start, Vec3 middle, Vec3 end )
	{
		double r2 = r * r;
		double r1 = 1 - r;
		double r12 = r1 * r1;
		return Add( Add( Mul( start, r12 ), Mul( middle, 2 * r1 * r ) ), Mul( end, r2 ) );
	}

	/// <summary>math.CubicBezier(r, StartPos, StartTangent, EndTangent, EndPos) (GMod Lua).</summary>
	public static Vec3 CubicBezier( double r, Vec3 start, Vec3 t1, Vec3 t2, Vec3 end )
	{
		double r2 = r * r, r3 = r2 * r;
		double r1 = 1 - r, r12 = r1 * r1, r13 = r12 * r1;
		return Add( Add( Add( Mul( start, r13 ), Mul( t1, 3 * r12 * r ) ), Mul( t2, 3 * r1 * r2 ) ), Mul( end, r3 ) );
	}
}

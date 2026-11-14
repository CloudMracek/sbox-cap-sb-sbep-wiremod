using System;
using Wire.Gates;
using static Wire.SourceMath;

namespace Wire.E2.Lib;

/// <summary>
/// core/quaternion.lua. Quaternions are { r, i, j, k } tables (double[4], mutable through indexset);
/// vectors and angles involved are GMod's float userdata.
/// </summary>
public static class QuaternionLib
{
	static double N( object? v ) => (double)v!;
	static double[] Q( object? v ) => (double[])v!;
	static Vec3 V( object? v ) => (Vec3)v!;
	static double B( bool b ) => b ? 1.0 : 0.0;
	static double[] Q4( double a, double b, double c, double d ) => new[] { a, b, c, d };

	const double Deg2Rad = Math.PI / 180;
	const double Rad2Deg = 180 / Math.PI;

	/// <summary>The debugger format (also toString): components above 0.0005 in magnitude, rounded to 3 decimals.</summary>
	public static string Format( double[] value )
	{
		static string R( double x ) => Lua.Num( G.Round( x * 1000 ) / 1000 );
		string dbginfo = "";
		if ( Math.Abs( value[0] ) > 0.0005 ) dbginfo = R( value[0] );
		bool rIsNumber = dbginfo != ""; // r is a number, never equal to ""
		foreach ( var (idx, suffix) in new[] { (1, "i"), (2, "j"), (3, "k") } )
		{
			if ( Math.Abs( value[idx] ) > 0.0005 )
			{
				string part = R( value[idx] );
				if ( !part.StartsWith( '-' ) && (dbginfo != "" || rIsNumber) ) part = "+" + part;
				dbginfo += part + suffix;
			}
		}
		return dbginfo == "" ? "0" : dbginfo;
	}

	static double[] Qmul( double[] l, double[] r ) => Q4(
		l[0] * r[0] - l[1] * r[1] - l[2] * r[2] - l[3] * r[3],
		l[0] * r[1] + l[1] * r[0] + l[2] * r[3] - l[3] * r[2],
		l[0] * r[2] + l[2] * r[0] + l[3] * r[1] - l[1] * r[3],
		l[0] * r[3] + l[3] * r[0] + l[1] * r[2] - l[2] * r[1] );

	static double[] Qexp( double[] q )
	{
		double m = Math.Sqrt( q[1] * q[1] + q[2] * q[2] + q[3] * q[3] );
		double u1 = 0, u2 = 0, u3 = 0;
		if ( m != 0 ) { u1 = q[1] * Math.Sin( m ) / m; u2 = q[2] * Math.Sin( m ) / m; u3 = q[3] * Math.Sin( m ) / m; }
		double r = Math.Exp( q[0] );
		return Q4( r * Math.Cos( m ), r * u1, r * u2, r * u3 );
	}

	static double[] Qlog( double[] q )
	{
		double l = Math.Sqrt( q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3] );
		if ( l == 0 ) return Q4( -1e+100, 0, 0, 0 );
		double u0 = q[0] / l, u1 = q[1] / l, u2 = q[2] / l, u3 = q[3] / l;
		double a = Math.Acos( u0 );
		double m = Math.Sqrt( u1 * u1 + u2 * u2 + u3 * u3 );
		if ( Math.Abs( m ) > 0 ) return Q4( Math.Log( l ), a * u1 / m, a * u2 / m, a * u3 / m );
		return Q4( Math.Log( l ), 0, 0, 0 );
	}

	static double QDot( double[] a, double[] b ) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3];

	static double[] QGetNormalized( double[] q )
	{
		double len = Math.Sqrt( q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3] );
		return Q4( q[0] / len, q[1] / len, q[2] / len, q[3] / len );
	}

	static void QNormalize( double[] q )
	{
		double len = Math.Sqrt( q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3] );
		q[0] /= len; q[1] /= len; q[2] /= len; q[3] /= len;
	}

	/// <summary>qmul(qy, qmul(qp, qr)) of the half angles.</summary>
	static double[] FromPYR( double p, double y, double r )
	{
		p = p * Deg2Rad * 0.5;
		y = y * Deg2Rad * 0.5;
		r = r * Deg2Rad * 0.5;
		var qr = Q4( Math.Cos( r ), Math.Sin( r ), 0, 0 );
		var qp = Q4( Math.Cos( p ), 0, Math.Sin( p ), 0 );
		var qy = Q4( Math.Cos( y ), 0, 0, Math.Sin( y ) );
		return Qmul( qy, Qmul( qp, qr ) );
	}

	/// <summary>x:Angle() with p/y moved to (-180, 180] (stored back into the float Angle), and the roll from y.</summary>
	static (double P, double Y, double Roll) AxesToAngle( Vec3 x, Vec3 y )
	{
		var ang = VectorAngles( x );
		double p = ang.P, yaw = ang.Y;
		if ( p > 180 ) p = F( p - 360 );
		if ( yaw > 180 ) yaw = F( yaw - 360 );
		var yyaw = Rotate( Vec( 0, 1, 0 ), Ang( 0, yaw, 0 ) );
		double roll = Math.Acos( G.Clamp( Dot( y, yyaw ), -1, 1 ) ) * Rad2Deg;
		return (p, yaw, roll);
	}

	public static void Register( E2Registry r )
	{
		r.RegisterType( "quaternion", "q", () => new double[4], typeCheck: v => v is not double[] a || a.Length != 4 );

		r.SetCost( 1 );
		r.Def( "quaternion quat()", ( s, a, t ) => Q4( 0, 0, 0, 0 ) );
		r.Def( "quaternion quat(real)", ( s, a, t ) => Q4( N( a[0] ), 0, 0, 0 ) );
		r.Def( "quaternion quat(complex c)", ( s, a, t ) => { var c = Q( a[0] ); return Q4( c[0], c[1], 0, 0 ); } );
		r.Def( "quaternion quat(vector imag)", ( s, a, t ) => { var v = V( a[0] ); return Q4( 0, v.X, v.Y, v.Z ); } );
		r.Def( "quaternion quat(real, i, j, k)", ( s, a, t ) => Q4( N( a[0] ), N( a[1] ), N( a[2] ), N( a[3] ) ) );

		r.SetCost( 6 );
		r.Def( "quaternion quat(angle ang)", ( s, a, t ) => { var g = (Ang)a[0]!; return FromPYR( g.P, g.Y, g.R ); } );

		r.SetCost( 15 );
		r.Def( "quaternion quat(vector forward, vector up)", ( s, a, t ) =>
		{
			var fw = V( a[0] ); var up = V( a[1] );
			var x = Vec( fw.X, fw.Y, fw.Z );
			var z = Vec( up.X, up.Y, up.Z );
			var y = Normalized( Cross( z, x ) ); // up x forward = left
			var (p, yaw, roll) = AxesToAngle( x, y );
			if ( y.Z < 0 ) roll = -roll;
			return FromPYR( p, yaw, roll );
		} );
		r.Def( "quaternion quat(entity ent)", ( s, a, t ) =>
		{
			var e = ColorLib.Ent( a[0] );
			if ( e == null || !e.IsValid ) return Q4( 0, 0, 0, 0 );
			var g = e.GetAngles();
			return FromPYR( g.P, g.Y, g.R );
		} );

		r.SetCost( 1 );
		r.Def( "quaternion qi()", ( s, a, t ) => Q4( 0, 1, 0, 0 ) );
		r.Def( "quaternion qi(n)", ( s, a, t ) => Q4( 0, N( a[0] ), 0, 0 ) );
		r.Def( "quaternion qj()", ( s, a, t ) => Q4( 0, 0, 1, 0 ) );
		r.Def( "quaternion qj(n)", ( s, a, t ) => Q4( 0, 0, N( a[0] ), 0 ) );
		r.Def( "quaternion qk()", ( s, a, t ) => Q4( 0, 0, 0, 1 ) );
		r.Def( "quaternion qk(n)", ( s, a, t ) => Q4( 0, 0, 0, N( a[0] ) ) );

		r.SetCost( 4 );
		r.Def( "quaternion operator_neg(quaternion q)", ( s, a, t ) => { var q = Q( a[0] ); return Q4( -q[0], -q[1], -q[2], -q[3] ); } );
		r.Def( "quaternion operator+(quaternion lhs, quaternion rhs)", ( s, a, t ) => { var l = Q( a[0] ); var q = Q( a[1] ); return Q4( l[0] + q[0], l[1] + q[1], l[2] + q[2], l[3] + q[3] ); } );
		r.Def( "quaternion operator+(number lhs, quaternion rhs)", ( s, a, t ) => { var q = Q( a[1] ); return Q4( N( a[0] ) + q[0], q[1], q[2], q[3] ); } );
		r.Def( "quaternion operator+(quaternion lhs, number rhs)", ( s, a, t ) => { var l = Q( a[0] ); return Q4( l[0] + N( a[1] ), l[1], l[2], l[3] ); } );
		r.Def( "quaternion operator+(complex lhs, quaternion rhs)", ( s, a, t ) => { var c = Q( a[0] ); var q = Q( a[1] ); return Q4( c[0] + q[0], c[1] + q[1], q[2], q[3] ); } );
		r.Def( "quaternion operator+(quaternion lhs, complex rhs)", ( s, a, t ) => { var l = Q( a[0] ); var c = Q( a[1] ); return Q4( l[0] + c[0], l[1] + c[1], l[2], l[3] ); } );
		r.Def( "quaternion operator-(quaternion lhs, quaternion rhs)", ( s, a, t ) => { var l = Q( a[0] ); var q = Q( a[1] ); return Q4( l[0] - q[0], l[1] - q[1], l[2] - q[2], l[3] - q[3] ); } );
		r.Def( "quaternion operator-(number lhs, quaternion rhs)", ( s, a, t ) => { var q = Q( a[1] ); return Q4( N( a[0] ) - q[0], -q[1], -q[2], -q[3] ); } );
		r.Def( "quaternion operator-(quaternion lhs, number rhs)", ( s, a, t ) => { var l = Q( a[0] ); return Q4( l[0] - N( a[1] ), l[1], l[2], l[3] ); } );
		r.Def( "quaternion operator-(complex lhs, quaternion rhs)", ( s, a, t ) => { var c = Q( a[0] ); var q = Q( a[1] ); return Q4( c[0] - q[0], c[1] - q[1], -q[2], -q[3] ); } );
		r.Def( "quaternion operator-(quaternion lhs, complex rhs)", ( s, a, t ) => { var l = Q( a[0] ); var c = Q( a[1] ); return Q4( l[0] - c[0], l[1] - c[1], l[2], l[3] ); } );
		r.Def( "quaternion operator*(lhs, quaternion rhs)", ( s, a, t ) => { var n = N( a[0] ); var q = Q( a[1] ); return Q4( n * q[0], n * q[1], n * q[2], n * q[3] ); } );
		r.Def( "quaternion operator*(quaternion lhs, rhs)", ( s, a, t ) => { var l = Q( a[0] ); var n = N( a[1] ); return Q4( l[0] * n, l[1] * n, l[2] * n, l[3] * n ); } );

		r.SetCost( 6 );
		r.Def( "quaternion operator*(complex lhs, quaternion rhs)", ( s, a, t ) =>
		{
			var l = Q( a[0] ); var q = Q( a[1] );
			return Q4( l[0] * q[0] - l[1] * q[1], l[0] * q[1] + l[1] * q[0], l[0] * q[2] - l[1] * q[3], l[0] * q[3] + l[1] * q[2] );
		} );
		r.Def( "quaternion operator*(quaternion lhs, complex rhs)", ( s, a, t ) =>
		{
			var l = Q( a[0] ); var c = Q( a[1] );
			return Q4( l[0] * c[0] - l[1] * c[1], l[0] * c[1] + l[1] * c[0], l[2] * c[0] + l[3] * c[1], l[3] * c[0] - l[2] * c[1] );
		} );

		r.SetCost( 9 );
		r.Def( "quaternion operator*(quaternion lhs, quaternion rhs)", ( s, a, t ) => Qmul( Q( a[0] ), Q( a[1] ) ) );
		r.Def( "quaternion operator*(quaternion lhs, vector rhs)", ( s, a, t ) =>
		{
			var l = Q( a[0] ); var v = V( a[1] );
			double r2 = v.X, r3 = v.Y, r4 = v.Z;
			return Q4( -l[1] * r2 - l[2] * r3 - l[3] * r4, l[0] * r2 + l[2] * r4 - l[3] * r3, l[0] * r3 + l[3] * r2 - l[1] * r4, l[0] * r4 + l[1] * r3 - l[2] * r2 );
		} );
		r.Def( "quaternion operator*(vector lhs, quaternion rhs)", ( s, a, t ) =>
		{
			var v = V( a[0] ); var q = Q( a[1] );
			double l2 = v.X, l3 = v.Y, l4 = v.Z;
			return Q4( -l2 * q[1] - l3 * q[2] - l4 * q[3], l2 * q[0] + l3 * q[3] - l4 * q[2], l3 * q[0] + l4 * q[1] - l2 * q[3], l4 * q[0] + l2 * q[2] - l3 * q[1] );
		} );
		r.Def( "quaternion operator/(quaternion lhs, number rhs)", ( s, a, t ) => { var l = Q( a[0] ); var n = N( a[1] ); return Q4( l[0] / n, l[1] / n, l[2] / n, l[3] / n ); } );
		r.Def( "quaternion operator/(number lhs, quaternion rhs)", ( s, a, t ) =>
		{
			var n = N( a[0] ); var q = Q( a[1] );
			double l = q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3];
			return Q4( (n * q[0]) / l, (-n * q[1]) / l, (-n * q[2]) / l, (-n * q[3]) / l );
		} );
		r.Def( "quaternion operator/(quaternion lhs, complex rhs)", ( s, a, t ) =>
		{
			var q = Q( a[0] ); var c = Q( a[1] );
			double l = c[0] * c[0] + c[1] * c[1];
			return Q4( (q[0] * c[0] + q[1] * c[1]) / l, (-q[0] * c[1] + q[1] * c[0]) / l, (q[2] * c[0] - q[3] * c[1]) / l, (q[3] * c[0] + q[2] * c[1]) / l );
		} );
		r.Def( "quaternion operator/(complex lhs, quaternion rhs)", ( s, a, t ) =>
		{
			var c = Q( a[0] ); var q = Q( a[1] );
			double l = q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3];
			return Q4( (c[0] * q[0] + c[1] * q[1]) / l, (-c[0] * q[1] + c[1] * q[0]) / l, (-c[0] * q[2] + c[1] * q[3]) / l, (-c[0] * q[3] - c[1] * q[2]) / l );
		} );

		r.SetCost( 10 );
		r.Def( "quaternion operator/(quaternion lhs, quaternion rhs)", ( s, a, t ) =>
		{
			var x = Q( a[0] ); var q = Q( a[1] );
			double l = q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3];
			return Q4(
				(x[0] * q[0] + x[1] * q[1] + x[2] * q[2] + x[3] * q[3]) / l,
				(-x[0] * q[1] + x[1] * q[0] - x[2] * q[3] + x[3] * q[2]) / l,
				(-x[0] * q[2] + x[2] * q[0] - x[3] * q[1] + x[1] * q[3]) / l,
				(-x[0] * q[3] + x[3] * q[0] - x[1] * q[2] + x[2] * q[1]) / l );
		} );

		r.SetCost( 4 );
		r.Def( "quaternion operator^(number lhs, quaternion rhs)", ( s, a, t ) =>
		{
			double n = N( a[0] ); var q = Q( a[1] );
			if ( n == 0 ) return Q4( 0, 0, 0, 0 );
			double l = Math.Log( n );
			return Qexp( Q4( l * q[0], l * q[1], l * q[2], l * q[3] ) );
		} );
		r.Def( "quaternion operator^(quaternion lhs, number rhs)", ( s, a, t ) =>
		{
			var l = Qlog( Q( a[0] ) ); double n = N( a[1] );
			return Qexp( Q4( l[0] * n, l[1] * n, l[2] * n, l[3] * n ) );
		} );

		// this[Wire.Gmod.math.Round(math.Clamp(index, 1, 4))]
		r.RegisterOperator( "indexget", "qn", "n", ( s, a, t ) => Q( a[0] )[(int)G.Round( G.Clamp( N( a[1] ), 1, 4 ) ) - 1] );
		r.RegisterOperator( "indexset", "qnn", "", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			q[(int)G.Round( G.Clamp( N( a[1] ), 1, 4 ) ) - 1] = N( a[2] );
			s.GlobalScope.Vclk.Add( q );
			return null;
		} );

		r.SetCost( 6 );
		r.Def( "number operator==(quaternion lhs, quaternion rhs)", ( s, a, t ) =>
		{
			var l = Q( a[0] ); var q = Q( a[1] );
			return B( l[0] == q[0] && l[1] == q[1] && l[2] == q[2] && l[3] == q[3] );
		} );

		r.SetCost( 4 );
		r.Def( "number abs(quaternion q)", ( s, a, t ) => { var q = Q( a[0] ); return Math.Sqrt( q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3] ); } );
		r.Def( "quaternion conj(quaternion q)", ( s, a, t ) => { var q = Q( a[0] ); return Q4( q[0], -q[1], -q[2], -q[3] ); } );
		r.Def( "quaternion inv(quaternion q)", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			double l = q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3];
			if ( l == 0 ) return Q4( 0, 0, 0, 0 );
			return Q4( q[0] / l, -q[1] / l, -q[2] / l, -q[3] / l );
		} );

		r.SetCost( 1 );
		r.Def( "number quaternion:real()", ( s, a, t ) => Q( a[0] )[0] );
		r.Def( "number quaternion:i()", ( s, a, t ) => Q( a[0] )[1] );
		r.Def( "number quaternion:j()", ( s, a, t ) => Q( a[0] )[2] );
		r.Def( "number quaternion:k()", ( s, a, t ) => Q( a[0] )[3] );

		r.SetCost( 7 );
		r.Def( "quaternion exp(quaternion q)", ( s, a, t ) => Qexp( Q( a[0] ) ) );
		r.Def( "quaternion log(quaternion q)", ( s, a, t ) => Qlog( Q( a[0] ) ) );

		r.SetCost( 2 );
		r.Def( "quaternion qMod(quaternion q)", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			return q[0] < 0 ? Q4( -q[0], -q[1], -q[2], -q[3] ) : Q4( q[0], q[1], q[2], q[3] );
		} );

		r.SetCost( 13 );
		r.Def( "quaternion slerp(quaternion q0, quaternion q1, number t)", ( s, a, t ) =>
		{
			var q0 = Q( a[0] ); var q1 = Q( a[1] ); double tt = N( a[2] );
			double dot = QDot( q0, q1 );
			if ( dot < 0 )
			{
				q1 = Q4( -q1[0], -q1[1], -q1[2], -q1[3] );
				dot = -dot;
			}
			if ( dot > 0.9995 )
			{
				var lerped = Q4( q0[0] + tt * (q1[0] - q0[0]), q0[1] + tt * (q1[1] - q0[1]), q0[2] + tt * (q1[2] - q0[2]), q0[3] + tt * (q1[3] - q0[3]) );
				QNormalize( lerped );
				return lerped;
			}
			double theta0 = Math.Acos( dot );
			double theta = theta0 * tt;
			double sinTheta = Math.Sin( theta ), sinTheta0 = Math.Sin( theta0 );
			double s0 = Math.Cos( theta ) - dot * sinTheta / sinTheta0;
			double s1 = sinTheta / sinTheta0;
			var slerped = Q4( q0[0] * s0 + q1[0] * s1, q0[1] * s0 + q1[1] * s1, q0[2] * s0 + q1[2] * s1, q0[3] * s0 + q1[3] * s1 );
			QNormalize( slerped );
			return slerped;
		} );
		r.Def( "quaternion nlerp(quaternion q0, quaternion q1, number t)", ( s, a, t ) =>
		{
			var q0 = Q( a[0] ); var q1 = Q( a[1] ); double tt = N( a[2] );
			double t1 = 1 - tt;
			double[] q2 = QDot( q0, q1 ) < 0
				? Q4( q0[0] * t1 - q1[0] * tt, q0[1] * t1 - q1[1] * tt, q0[2] * t1 - q1[2] * tt, q0[3] * t1 - q1[3] * tt )
				: Q4( q0[0] * t1 + q1[0] * tt, q0[1] * t1 + q1[1] * tt, q0[2] * t1 + q1[2] * tt, q0[3] * t1 + q1[3] * tt );
			QNormalize( q2 );
			return q2;
		} );

		r.SetCost( 7 );
		r.Def( "vector quaternion:forward()", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			double t3 = q[2] * 2, t4 = q[3] * 2;
			return Vec( q[0] * q[0] + q[1] * q[1] - q[2] * q[2] - q[3] * q[3], t3 * q[1] + t4 * q[0], t4 * q[1] - t3 * q[0] );
		} );
		r.Def( "vector quaternion:right()", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			double t2 = q[1] * 2, t3 = q[2] * 2, t4 = q[3] * 2;
			return Vec( t4 * q[0] - t2 * q[2], q[1] * q[1] - q[0] * q[0] + q[3] * q[3] - q[2] * q[2], -t2 * q[0] - t3 * q[3] );
		} );
		r.Def( "vector quaternion:up()", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			double t2 = q[1] * 2, t3 = q[2] * 2;
			return Vec( t3 * q[0] + t2 * q[3], t3 * q[3] - t2 * q[0], q[0] * q[0] - q[1] * q[1] - q[2] * q[2] + q[3] * q[3] );
		} );

		r.SetCost( 9 );
		r.Def( "quaternion qRotation(vector axis, ang)", ( s, a, t ) =>
		{
			var v = V( a[0] );
			var ax = Normalized( Vec( v.X, v.Y, v.Z ) );
			double ang2 = N( a[1] ) * Deg2Rad * 0.5;
			return Q4( Math.Cos( ang2 ), ax.X * Math.Sin( ang2 ), ax.Y * Math.Sin( ang2 ), ax.Z * Math.Sin( ang2 ) );
		} );
		r.Def( "quaternion qRotation(vector rv1)", ( s, a, t ) =>
		{
			var v = V( a[0] );
			double angSquared = v.X * v.X + v.Y * v.Y + v.Z * v.Z;
			if ( angSquared == 0 ) return Q4( 1, 0, 0, 0 );
			double len = Math.Sqrt( angSquared );
			double ang = Lua.Mod( len + 180, 360 ) - 180;
			double ang2 = ang * Deg2Rad * 0.5;
			double sang2len = Math.Sin( ang2 ) / len;
			return Q4( Math.Cos( ang2 ), v.X * sang2len, v.Y * sang2len, v.Z * sang2len );
		} );
		r.Def( "number rotationAngle(quaternion q)", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			double l2 = q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3];
			if ( l2 == 0 ) return 0.0;
			double l = Math.Sqrt( l2 );
			double ang = 2 * Math.Acos( G.Clamp( q[0] / l, -1, 1 ) ) * Rad2Deg;
			if ( ang > 180 ) ang = ang - 360;
			return ang;
		} );
		r.Def( "vector rotationAxis(quaternion q)", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			double m2 = q[1] * q[1] + q[2] * q[2] + q[3] * q[3];
			if ( m2 == 0 ) return Vec( 0, 0, 1 );
			double m = Math.Sqrt( m2 );
			return Vec( q[1] / m, q[2] / m, q[3] / m );
		} );
		r.Def( "vector rotationVector(quaternion q)", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			double l2 = q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3];
			double m2 = Lua.Max( q[1] * q[1] + q[2] * q[2] + q[3] * q[3], 0 );
			if ( l2 == 0 || m2 == 0 ) return Vec( 0, 0, 0 );
			double sc = 2 * Math.Acos( G.Clamp( q[0] / Math.Sqrt( l2 ), -1, 1 ) ) * Rad2Deg;
			if ( sc > 180 ) sc = sc - 360;
			sc = sc / Math.Sqrt( m2 );
			return Vec( q[1] * sc, q[2] * sc, q[3] * sc );
		} );

		r.SetCost( 3 );
		r.Def( "vector vec(quaternion q)", ( s, a, t ) => { var q = Q( a[0] ); return Vec( q[1], q[2], q[3] ); } );

		r.SetCost( 15 );
		r.Def( "matrix matrix(quaternion q)", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			double w = q[0], x = q[1], y = q[2], z = q[3];
			return new[]
			{
				1 - 2 * y * y - 2 * z * z, 2 * x * y - 2 * z * w, 2 * x * z + 2 * y * w,
				2 * x * y + 2 * z * w, 1 - 2 * x * x - 2 * z * z, 2 * y * z - 2 * x * w,
				2 * x * z - 2 * y * w, 2 * y * z + 2 * x * w, 1 - 2 * x * x - 2 * y * y,
			};
		} );
		r.Def( "angle quaternion:toAngle()", ( s, a, t ) =>
		{
			var q = Q( a[0] );
			double l = Math.Sqrt( q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3] );
			if ( l == 0 ) return Ang( 0, 0, 0 );
			double q1 = q[0] / l, q2 = q[1] / l, q3 = q[2] / l, q4 = q[3] / l;
			var x = Vec( q1 * q1 + q2 * q2 - q3 * q3 - q4 * q4, 2 * q3 * q2 + 2 * q4 * q1, 2 * q4 * q2 - 2 * q3 * q1 );
			var y = Vec( 2 * q2 * q3 - 2 * q4 * q1, q1 * q1 - q2 * q2 + q3 * q3 - q4 * q4, 2 * q2 * q1 + 2 * q3 * q4 );
			var (p, yaw, roll) = AxesToAngle( x, y );
			double dot = q2 * q1 + q3 * q4;
			if ( dot < 0 ) roll = -roll;
			return Ang( p, yaw, roll );
		} );
		r.Def( "quaternion quaternion:normalized()", ( s, a, t ) => QGetNormalized( Q( a[0] ) ) );
		r.Def( "number quaternion:dot(quaternion q1)", ( s, a, t ) => QDot( Q( a[0] ), Q( a[1] ) ) );

		r.Def( "string toString(quaternion q)", ( s, a, t ) => Format( Q( a[0] ) ) );
		r.Def( "string quaternion:toString()", ( s, a, t ) => Format( Q( a[0] ) ) );
	}
}

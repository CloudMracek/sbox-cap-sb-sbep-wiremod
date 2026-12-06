using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What lua/entities/gmod_wire_cameracontroller.lua calls and the other shim files do not have: FLIR, AddOriginToPVS, LerpAngle,
// Entity:LocalEyeAngles and the rotating VMatrix (Matrix():SetAngles / Rotate / GetAngles / GetInverseTR / *).

/// <summary>FLIR.start(ply) / FLIR.stop(ply) of the FLIR addon (lua/flir.lua): the infrared view of a player. The engine layer's player does the view.</summary>
public static class FLIR
{
	public static void start( Entity? ply ) { if ( ply?.Backing is IGamePlayer p ) GmodWorld.Current.Game.SetFlir( p, true ); }
	public static void stop( Entity? ply ) { if ( ply?.Backing is IGamePlayer p ) GmodWorld.Current.Game.SetFlir( p, false ); }
}

public static partial class Gmod
{
	/// <summary>AddOriginToPVS(pos): the position is sent to the player whose SetupPlayerVisibility hook runs (the shim collects them in <see cref="GmodWorld.PvsOrigins"/>).</summary>
	public static void AddOriginToPVS( Vec3 pos ) => GmodWorld.Current.PvsOrigins.Add( pos );

	/// <summary>
	/// LerpAngle(ratio, from, to): the spherical interpolation of the two angles as quaternions (AngleQuaternion, QuaternionSlerp, QuaternionAngles of the Source
	/// mathlib). GAP: written from the SDK, not compared with the engine's.
	/// </summary>
	public static Ang LerpAngle( double ratio, Ang from, Ang to )
	{
		var p = AngleQuaternion( from );
		var q = AngleQuaternion( to );
		return QuaternionAngles( QuaternionSlerp( p, q, (float)ratio ) );
	}

	static float[] AngleQuaternion( Ang a )
	{
		var hy = (float)a.Y * 0.5f * MathF.PI / 180f; float sy = MathF.Sin( hy ), cy = MathF.Cos( hy );
		var hp = (float)a.P * 0.5f * MathF.PI / 180f; float sp = MathF.Sin( hp ), cp = MathF.Cos( hp );
		var hr = (float)a.R * 0.5f * MathF.PI / 180f; float sr = MathF.Sin( hr ), cr = MathF.Cos( hr );
		float srXcp = sr * cp, crXsp = cr * sp;
		float crXcp = cr * cp, srXsp = sr * sp;
		return new[] { srXcp * cy - crXsp * sy, crXsp * cy + srXcp * sy, crXcp * sy - srXsp * cy, crXcp * cy + srXsp * sy };
	}

	static float[] QuaternionSlerp( float[] p, float[] q, float t )
	{
		var qt = new float[4];
		// QuaternionAlign(p, q, qt)
		float a = 0, b = 0;
		for ( var i = 0; i < 4; i++ ) { a += (p[i] - q[i]) * (p[i] - q[i]); b += (p[i] + q[i]) * (p[i] + q[i]); }
		if ( a > b ) { for ( var i = 0; i < 4; i++ ) qt[i] = -q[i]; }
		else { for ( var i = 0; i < 4; i++ ) qt[i] = q[i]; }

		var cosom = p[0] * qt[0] + p[1] * qt[1] + p[2] * qt[2] + p[3] * qt[3];
		float sclp, sclq;
		var r = new float[4];
		if ( (1.0f + cosom) > 0.000001f )
		{
			if ( (1.0f - cosom) > 0.000001f )
			{
				var omega = MathF.Acos( cosom );
				var sinom = MathF.Sin( omega );
				sclp = MathF.Sin( (1.0f - t) * omega ) / sinom;
				sclq = MathF.Sin( t * omega ) / sinom;
			}
			else
			{
				sclp = 1.0f - t;
				sclq = t;
			}
			for ( var i = 0; i < 4; i++ ) r[i] = sclp * p[i] + sclq * qt[i];
		}
		else
		{
			qt[0] = -q[1]; qt[1] = q[0]; qt[2] = -q[3]; qt[3] = q[2];
			sclp = MathF.Sin( (1.0f - t) * MathF.PI * 0.5f );
			sclq = MathF.Sin( t * MathF.PI * 0.5f );
			for ( var i = 0; i < 3; i++ ) r[i] = sclp * p[i] + sclq * qt[i];
			r[3] = qt[3]; // the SDK leaves the fourth component of qt as it was
		}
		return r;
	}

	static Ang QuaternionAngles( float[] q )
	{
		var m = new SourceMath.Matrix3x4();
		m[0, 0] = 1.0f - 2.0f * q[1] * q[1] - 2.0f * q[2] * q[2];
		m[1, 0] = 2.0f * q[0] * q[1] + 2.0f * q[3] * q[2];
		m[2, 0] = 2.0f * q[0] * q[2] - 2.0f * q[3] * q[1];
		m[0, 1] = 2.0f * q[0] * q[1] - 2.0f * q[3] * q[2];
		m[1, 1] = 1.0f - 2.0f * q[0] * q[0] - 2.0f * q[2] * q[2];
		m[2, 1] = 2.0f * q[1] * q[2] + 2.0f * q[3] * q[0];
		m[0, 2] = 2.0f * q[0] * q[2] + 2.0f * q[3] * q[1];
		m[1, 2] = 2.0f * q[1] * q[2] - 2.0f * q[3] * q[0];
		m[2, 2] = 1.0f - 2.0f * q[0] * q[0] - 2.0f * q[1] * q[1];
		return SourceMath.MatrixAngles( m ).Angle;
	}
}

public static partial class GmodConst
{
	/// <summary>CONTENTS_SLIME and CONTENTS_WATER (MASK_WATER = CONTENTS_WATER | CONTENTS_MOVEABLE | CONTENTS_SLIME is in GateExtrasShim).</summary>
	public const int CONTENTS_SLIME = 0x10, CONTENTS_WATER = 0x20;
}

public partial class Entity
{
	/// <summary>Player:LocalEyeAngles(): the view angles relative to the vehicle the player sits in.</summary>
	public Ang LocalEyeAngles() => AsPlayer?.LocalEyeAngles() ?? GetAngles();
}

public sealed partial class Matrix
{
	/// <summary>The rotation and translation of the matrix (identity until SetAngles / Rotate), next to the scale and translation the other shim files keep.</summary>
	public SourceMath.Matrix3x4 M = SourceMath.AngleMatrix( Ang.Zero );

	/// <summary>VMatrix:SetAngles(ang): the rotation part of the matrix, the translation stays.</summary>
	public void SetAngles( Ang a )
	{
		var rot = SourceMath.AngleMatrix( a );
		for ( var i = 0; i < 3; i++ ) for ( var j = 0; j < 3; j++ ) M[i, j] = rot[i, j];
	}
	/// <summary>VMatrix:GetAngles().</summary>
	public Ang GetAngles() => SourceMath.MatrixAngles( M ).Angle;
	/// <summary>VMatrix:Rotate(ang): the matrix times the rotation (the rotation is applied in the matrix's own frame).</summary>
	public void Rotate( Ang a ) => M = SourceMath.ConcatTransforms( M, SourceMath.AngleMatrix( a ) );
	/// <summary>VMatrix:GetInverseTR(): the inverse of a matrix made of rotation and translation only.</summary>
	public Matrix GetInverseTR() => new() { M = SourceMath.MatrixInvert( M ) };
	/// <summary>VMatrix * VMatrix.</summary>
	public static Matrix operator *( Matrix a, Matrix b ) => new() { M = SourceMath.ConcatTransforms( a.M, b.M ) };
}

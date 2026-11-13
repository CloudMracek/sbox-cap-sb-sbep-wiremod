using System;

namespace Wire.Cap.Weapons;

public enum TurretShot { Bolt, Bullet }

/// <summary>Per-class numbers of the sg_turret_* entities (sg_turret_*.lua).</summary>
public sealed record TurretParams( double Speed, double DownClamp, double UpClamp, TurretShot Shot, double BoltSize, double MinCooldown, double MaxCooldown, double Damage );

/// <summary>
/// The aiming and firing logic shared by sg_turret_base and its children: the barrel approaches the target by Speed degrees a tick,
/// pitch limited to the class clamps; Fire and Active together release a shot, then the turret waits out a random cooldown.
/// Angles are Source style (pitch positive looks down).
/// </summary>
public sealed class TurretSim
{
	public static TurretParams? ParamsOf( string cls ) => cls switch
	{
		"sg_turret_destsmall" => new( 0.5, -35, 0, TurretShot.Bolt, 10, 0.8, 1.2, 0 ),
		"sg_turret_destmed" => new( 0.5, -35, -10, TurretShot.Bolt, 15, 1.0, 1.6, 0 ),
		"sg_turret_destmain" => new( 0.2, -20, 0, TurretShot.Bolt, 20, 1.8, 2.4, 0 ),
		"sg_turret_tollan" => new( 0.25, -60, 0, TurretShot.Bolt, 30, 2.0, 4.0, 0 ),
		"sg_turret_shiprail" => new( 0.5, -50, -5, TurretShot.Bullet, 0, 0.02, 0.03, 10 ),
		"sg_turret_daedalus" => new( 0.5, 0, 60, TurretShot.Bullet, 0, 0.03, 0.03, 10 ),
		_ => null,
	};

	public readonly TurretParams P;
	public double Pitch = -25, Yaw;
	public bool Fire, Active;
	public Vec3? TargetVector;
	public object? TargetEntity;
	public double NextShot;
	public int Shots;

	public TurretSim( TurretParams p ) { P = p; }

	public static double Norm180( double a ) { a %= 360; if ( a > 180 ) a -= 360; if ( a < -180 ) a += 360; return a; }

	/// <summary>math.ApproachAngle: step from <paramref name="cur"/> toward <paramref name="target"/> by at most <paramref name="speed"/> over the short way round.</summary>
	public static double Approach( double cur, double target, double speed )
	{
		var d = Norm180( target - cur );
		return cur + Math.Clamp( d, -Math.Abs( speed ), Math.Abs( speed ) );
	}

	public static (double Pitch, double Yaw) AnglesTo( Vec3 from, Vec3 to )
	{
		var d = to - from;
		var h = Math.Sqrt( d.X * d.X + d.Y * d.Y );
		return ( -Math.Atan2( d.Z, h ) * 180 / Math.PI, Math.Atan2( d.Y, d.X ) * 180 / Math.PI );
	}

	public Vec3 Forward()
	{
		var p = Pitch * Math.PI / 180; var y = Yaw * Math.PI / 180;
		return new Vec3( Math.Cos( p ) * Math.Cos( y ), Math.Cos( p ) * Math.Sin( y ), -Math.Sin( p ) );
	}

	/// <summary>One think: track the target. Returns true when the aim has reached it within a degree.</summary>
	public bool Track( Vec3 pos, Vec3 target )
	{
		var (tp, ty) = AnglesTo( pos, target );
		tp = Math.Clamp( tp, P.DownClamp, P.UpClamp );
		Pitch = Math.Clamp( Approach( Pitch, tp, P.Speed ), P.DownClamp, P.UpClamp );
		Yaw = Norm180( Approach( Yaw, ty, P.Speed ) );
		return Math.Abs( Norm180( ty - Yaw ) ) < 1 && Math.Abs( tp - Pitch ) < 1;
	}

	public bool Ready( double now ) => Active && Fire && now >= NextShot;

	public void Fired( double now, double rand01 )
	{
		Shots++;
		NextShot = now + P.MinCooldown + (P.MaxCooldown - P.MinCooldown) * rand01;
	}
}

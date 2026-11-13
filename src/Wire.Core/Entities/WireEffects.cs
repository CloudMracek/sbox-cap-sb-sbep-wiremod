using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>One "effects/spark" particle of the jump effects (the values the Lua passes to the ParticleEmitter).</summary>
public sealed record SparkParticle( Vec3 Position, Vec3 Velocity, double DieTime, double StartAlpha, double EndAlpha, double StartSize, double EndSize, double Roll );

/// <summary>effects/jump_in and effects/jump_out: sparks flying between the entity's bounds and the jump point. The client draws them.</summary>
public static class WireJumpEffects
{
	public const string JumpIn = "jump_in", JumpOut = "jump_out", Material = "effects/spark";

	/// <summary>Lua's `for i = 0, n` runs n + 1 times.</summary>
	public static int Count( double boundingRadius ) => (int)Math.Floor( Math.Clamp( boundingRadius * 2, 10, 500 ) ) + 1;

	/// <summary>jump_in: sparks start at the origin and fly out to random points inside the bounds (emitter at origin).</summary>
	public static List<SparkParticle> In( Vec3 low, Vec3 high, Vec3 origin, double boundingRadius, Func<double, double, double> rand )
	{
		var list = new List<SparkParticle>();
		for ( int i = 0, n = Count( boundingRadius ); i < n; i++ )
		{
			var velocity = new Vec3( rand( low.X, high.X ), rand( low.Y, high.Y ), rand( low.Z, high.Z ) ) - origin;
			velocity *= 6;
			var die = rand( 0.1, 0.4 );
			var end = rand( 200, 255 );
			list.Add( new SparkParticle( origin, velocity, die, 0, end, 0, 20, rand( 0, 360 ) ) );
		}
		return list;
	}

	/// <summary>jump_out: sparks start at random points inside the bounds (emitter at the entity) and fly to the origin.</summary>
	public static List<SparkParticle> Out( Vec3 low, Vec3 high, Vec3 origin, double boundingRadius, Func<double, double, double> rand )
	{
		var list = new List<SparkParticle>();
		for ( int i = 0, n = Count( boundingRadius ); i < n; i++ )
		{
			var position = new Vec3( rand( low.X, high.X ), rand( low.Y, high.Y ), rand( low.Z, high.Z ) );
			var velocity = (origin - position) * 6;
			var die = rand( 0.1, 0.3 );
			var start = rand( 200, 255 );
			list.Add( new SparkParticle( position, velocity, die, start, 0, 20, 0, rand( 0, 360 ) ) );
		}
		return list;
	}
}

/// <summary>effects/thruster_ring: an expanding, fading ring that drifts along its normal.</summary>
public sealed class ThrusterRingEffect
{
	public const string Name = "thruster_ring", Material = "effects/select_ring";

	public Vec3 Pos;
	public readonly Vec3 Normal;
	public double Size = 16, Alpha = 255;
	public readonly double GrowthRate;

	public ThrusterRingEffect( Vec3 origin, Vec3 normal, double magnitude )
	{
		Pos = origin + normal * 2;
		Normal = normal;
		GrowthRate = magnitude;
	}

	/// <summary>EFFECT:Think: false once the ring has faded out.</summary>
	public bool Think( double frameTime )
	{
		var speed = frameTime * 2;
		var alpha = Alpha - 250 * speed;
		if ( alpha <= 0 ) return false;

		Alpha = alpha;
		Size += (255 - alpha) * GrowthRate;
		Pos += Normal * (speed * 128);
		return true;
	}

	/// <summary>The Render colour: Color(random(10, 100), random(100, 220), random(240, 255), Alpha).</summary>
	public WireColor Color( Func<int, int, int> random ) => new( random( 10, 100 ), random( 100, 220 ), random( 240, 255 ), Alpha );
}

/// <summary>One flame particle of the warp core breach (ParticleEmitter:Add with the Set* values the Lua gives it).</summary>
public sealed record FlameParticle( int Sprite, Vec3 Position, Vec3 Velocity, double DieTime, double StartAlpha, double StartSize, double EndSize, double Roll, double RollDelta, WireColor Color );

/// <summary>
/// effects/warpcore_breach (Spacebuild): a blue fireball with a shockwave ring that expands for 7.6 seconds. The particle values are
/// ported; the glow sprites and the refraction ring are drawn by the client from <see cref="GAlpha"/>, <see cref="GSize"/>, <see cref="Size"/> and <see cref="Refract"/>.
/// </summary>
public sealed class WarpcoreBreachEffect
{
	public const string Name = "warpcore_breach", GlowMaterial = "sprites/redglow2", RefractMaterial = "refract_ring", FlameMaterial = "particles/flamelet";

	public Vec3 Position;
	public readonly double TimeLeft, CloudHeight, SplodeDist = 700, BlastSpeed = 3500, MinSplodeTime, MaxSplodeTime;
	public double GAlpha = 254, GSize = 100, Refract, Size = 24;
	public readonly Vec3 GroundPos, VecAng;
	/// <summary>The particles of the Init plumes, then of every shock ring step.</summary>
	public readonly List<FlameParticle> Particles = new();
	readonly Func<double, double, double> rand;

	/// <param name="origin">data:GetOrigin()</param>
	/// <param name="scale">data:GetScale(): the cloud height</param>
	/// <param name="curTime">CurTime()</param>
	/// <param name="rand">math.Rand(min, max); math.random(a, b) is a floored integer draw on the same source</param>
	public WarpcoreBreachEffect( Vec3 origin, double scale, double curTime, Func<double, double, double> rand )
	{
		this.rand = rand;
		Position = new Vec3( origin.X, origin.Y, origin.Z + 4 );
		TimeLeft = curTime + 7.6;
		CloudHeight = scale;
		MinSplodeTime = curTime + CloudHeight / BlastSpeed;
		MaxSplodeTime = curTime + 6;
		GroundPos = Position - new Vec3( 0, 0, CloudHeight );

		// moving fire plumes
		for ( int i = 1; i <= 26; i++ )
		{
			var vecang = VectorRand() * 8;
			var spawnpos = Position + vecang * 64;
			for ( int k = 5; k <= 26; k++ )
				Particles.Add( Flame( spawnpos - vecang * (9 * k), vecang * rand( -80, -100 ), rand( 8, 16 ), k, new WireColor( 20, Random( 20, 60 ), Random( 100, 255 ) ) ) );
		}

		// central fire plumes
		for ( int i = 1; i <= 26; i++ )
		{
			var vecang = VectorRand() * 8;
			var spawnpos = Position + vecang * 256;
			for ( int k = 5; k <= 26; k++ )
				Particles.Add( Flame( spawnpos - vecang * (9 * k), vecang * rand( 2, 3 ), rand( 4, 12 ), k, new WireColor( 100, Random( 100, 128 ), Random( 230, 255 ) ) ) );
		}
		VecAng = VectorRand();
	}

	Vec3 VectorRand() => new( rand( -1, 1 ), rand( -1, 1 ), rand( -1, 1 ) );
	int Random( int lo, int hi ) => (int)Math.Floor( rand( lo, hi + 1 ) );

	FlameParticle Flame( Vec3 pos, Vec3 vel, double die, double sizeMul, WireColor color )
		=> new( Random( 1, 5 ), pos, vel, die, rand( 230, 250 ), sizeMul * rand( 13, 15 ), sizeMul * rand( 17, 19 ), rand( 20, 80 ), Random( -1, 1 ), color );

	/// <summary>EFFECT:Think: false once the effect is over (the emitter is finished); otherwise the glow fades and the shock ring grows.</summary>
	public bool Think( double frameTime, double curTime )
	{
		double timeleft = TimeLeft - curTime;
		if ( timeleft <= 0 ) return false;

		GAlpha -= 10.5 * frameTime;
		GSize -= 0.12 * timeleft * frameTime;
		Size += 1200 * frameTime;
		Refract += 1.3 * frameTime;

		// shock ring
		if ( Size < 8000 )
		{
			double spawndist = Size, numPuffs = spawndist / 80;
			var ang = SourceMath.VectorAngles( VecAng );
			double sp = Math.Sin( ang.P * Math.PI / 180 ), cp = Math.Cos( ang.P * Math.PI / 180 );
			double sy = Math.Sin( ang.Y * Math.PI / 180 ), cy = Math.Cos( ang.Y * Math.PI / 180 );
			var forward = new Vec3( cp * cy, cp * sy, -sp );
			var up = new Vec3( sp * cy, sp * sy, cp );
			var side = up.Cross( forward );
			double step = 360 / numPuffs, rot = 0;
			for ( int i = 1; i <= (int)Math.Floor( numPuffs ); i++ )
			{
				rot += step; // ang:RotateAroundAxis(ang:Up(), 360 / NumPuffs)
				double r = rot * Math.PI / 180;
				var newang = forward * Math.Cos( r ) + side * Math.Sin( r );
				Particles.Add( new FlameParticle( Random( 1, 5 ), Position + newang * spawndist, Vec3.Zero, 2, rand( 230, 250 ), 20 * rand( 13, 15 ), rand( 17, 19 ), rand( 20, 80 ), Random( -1, 1 ),
					new WireColor( 20, Random( 20, 60 ), Random( 100, 255 ) ) ) );
			}
		}
		return true;
	}
}

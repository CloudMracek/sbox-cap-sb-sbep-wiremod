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

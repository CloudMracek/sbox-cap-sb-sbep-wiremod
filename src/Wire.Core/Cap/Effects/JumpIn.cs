using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/jump_in.lua (Wiremod, the Jumper's arrival): the sparks that fly from the origin to the box of the entity.</summary>
public sealed class JumpIn : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "jump_in", () => new JumpIn() );

	public override void Init( EffectData data )
	{
		var entity = data.GetEntity();
		if ( entity == null || !entity.IsValid() ) return;

		var (low, high) = entity.WorldSpaceAABB();
		var origin = data.GetOrigin();

		var emitter = new ParticleEmitter( origin );

		for ( double i = 0; i <= math.Clamp( entity.BoundingRadius() * 2, 10, 500 ); i++ )
		{
			var particle = emitter.Add( "effects/spark", origin );

			if ( particle != null )
			{
				var velocity = Vector( math.Rand( low.X, high.X ), math.Rand( low.Y, high.Y ), math.Rand( low.Z, high.Z ) );
				velocity = velocity - origin; // velocity:Sub(origin)
				velocity = velocity * 6; // velocity:Mul(6)

				particle.SetVelocity( velocity );
				particle.SetLifeTime( 0 );
				particle.SetDieTime( math.Rand( 0.1, 0.4 ) );
				particle.SetStartAlpha( 0 );
				particle.SetEndAlpha( math.Rand( 200, 255 ) );
				particle.SetStartSize( 0 );
				particle.SetEndSize( 20 );
				particle.SetRoll( math.Rand( 0, 360 ) );
				particle.SetRollDelta( 0 );
			}
		}

		emitter.Finish();
	}

	public override bool Think()
	{
		return false;
	}

	public override void Render()
	{
	}
}

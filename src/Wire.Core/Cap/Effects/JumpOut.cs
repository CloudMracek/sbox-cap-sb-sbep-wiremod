using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/jump_out.lua (Wiremod, the Jumper's departure): the sparks that fly from the box of the entity to the origin.</summary>
public sealed class JumpOut : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "jump_out", () => new JumpOut() );

	public override void Init( EffectData data )
	{
		var entity = data.GetEntity();
		if ( entity == null || !entity.IsValid() ) return;

		var (low, high) = entity.WorldSpaceAABB();
		var origin = data.GetOrigin();

		var emitter = new ParticleEmitter( entity.GetPos() );

		for ( double i = 0; i <= math.Clamp( entity.BoundingRadius() * 2, 10, 500 ); i++ )
		{
			var position = Vector( math.Rand( low.X, high.X ), math.Rand( low.Y, high.Y ), math.Rand( low.Z, high.Z ) );
			var particle = emitter.Add( "effects/spark", position );

			if ( particle != null )
			{
				position = -1 * position; // position:Negate()
				position = position + origin; // position:Add(origin)
				position = position * 6; // position:Mul(6)

				particle.SetVelocity( position );
				particle.SetLifeTime( 0 );
				particle.SetDieTime( math.Rand( 0.1, 0.3 ) );
				particle.SetStartAlpha( math.Rand( 200, 255 ) );
				particle.SetEndAlpha( 0 );
				particle.SetStartSize( 20 );
				particle.SetEndSize( 0 );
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

using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/effect_hit_fnp90.lua: the smoke and the muzzleflash sprites of an FN P90 impact.</summary>
public sealed class EffectHitFnp90 : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "effect_hit_fnp90", () => new EffectHitFnp90() );

	public override void Init( EffectData data )
	{
		var vOffset = data.GetOrigin();

		var emitter = ParticleEmitter( vOffset );

		for ( var i = 0; i <= 3; i++ )
		{
			var particle = emitter.Add( "particle/particle_smokegrenade", vOffset );

			particle.SetVelocity( data.GetNormal() * ( 200 * i ) + 8 * VectorRand() );
			particle.SetAirResistance( 400 );

			particle.SetDieTime( math.Rand( 0.5, 1.0 ) );

			particle.SetStartAlpha( math.Rand( 50, 150 ) );
			particle.SetEndAlpha( math.Rand( 0, 5 ) );

			particle.SetStartSize( math.Rand( 5, 9 ) );
			particle.SetEndSize( math.Rand( 35, 55 ) );

			particle.SetRoll( math.Rand( -25, 25 ) );
			particle.SetRollDelta( math.Rand( -0.05, 0.05 ) );

			particle.SetColor( 120, 120, 120 );
		}

		for ( var i = 1; i <= 2; i++ )
		{
			var particle = emitter.Add( "effects/muzzleflash" + math.random( 1, 4 ), vOffset );

			particle.SetVelocity( 100 * data.GetNormal() );
			particle.SetAirResistance( 200 );

			particle.SetDieTime( 0.18 );

			particle.SetStartAlpha( 160 );
			particle.SetEndAlpha( 0 );

			particle.SetStartSize( 3 * i );
			particle.SetEndSize( 1 * i );

			particle.SetRoll( math.Rand( 180, 480 ) );
			particle.SetRollDelta( math.Rand( -1, 1 ) );

			particle.SetColor( 255, 255, 255 );
		}

		/*local particle = emitter:Add( "sprites/heatwave", vOffset )

			particle:SetVelocity( 80 * data:GetNormal() + 20 * VectorRand() )
			particle:SetAirResistance( 200 )

			particle:SetDieTime( math.Rand(0.2, 0.25) )

			particle:SetStartSize( math.random(15,20) )
			particle:SetEndSize( 3 )


			particle:SetRoll( math.Rand(180,480) )
			particle:SetRollDelta( math.Rand(-1,1) )*/

		//emitter:Finish()
	}

	public override bool Think()
	{
		return false;
	}

	public override void Render()
	{
	}
}

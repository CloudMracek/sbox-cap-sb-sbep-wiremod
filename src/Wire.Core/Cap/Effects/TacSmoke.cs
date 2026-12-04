using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/tac_smoke.lua: the big smoke cloud of the tac bomb.</summary>
public sealed class TacSmoke : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "tac_smoke", () => new TacSmoke() );

	//Initial effect
	public override void Init( EffectData data )
	{
		var NumParticles = 64;
		var emitter = ParticleEmitter( data.GetOrigin() );
		for ( var i = 0; i <= NumParticles; i++ )
		{
			var Pos = ( data.GetOrigin() + Vector( math.Rand( -32, 32 ), math.Rand( -32, 32 ), math.Rand( -32, 32 ) ) + Vector( 0, 0, 42 ) );
			var particle = emitter.Add( "particle/particle_smokegrenade", Pos );
			if ( particle != null )
			{
				particle.SetVelocity( VectorRand() * math.Rand( 1920, 2142 ) );
				particle.SetLifeTime( 0 );
				particle.SetDieTime( math.Rand( 12, 14 ) );
				double rand = math.random( 242, 255 );
				if ( math.random( 1, 12 ) == 12 ) rand = math.random( 210, 232 );
				particle.SetColor( rand, rand, rand );
				particle.SetStartAlpha( math.Rand( 142, 162 ) );
				particle.SetEndAlpha( 0 );
				var Size = math.Rand( 112, 132 );
				particle.SetStartSize( Size );
				particle.SetEndSize( Size );
				particle.SetRoll( math.Rand( -360, 360 ) );
				particle.SetRollDelta( math.Rand( -0.21, 0.21 ) );
				particle.SetAirResistance( math.Rand( 520, 620 ) );
				particle.SetGravity( Vector( 0, 0, math.Rand( -32, -64 ) ) );
				particle.SetCollide( true );
				particle.SetBounce( 0.42 );
				particle.SetLighting( true ); // SetLighting(1)
			}
		}
		//emitter:Finish()
	}

	//Not used
	public override bool Think()
	{
		return false;
	}

	//Not used
	public override void Render()
	{
	}
}

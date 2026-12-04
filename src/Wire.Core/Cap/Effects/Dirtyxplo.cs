using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/dirtyxplo.lua: the dirty explosion (black sparks that leave smoke trails, grey smoke and the orange fire cloud).</summary>
public sealed class Dirtyxplo : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "dirtyxplo", () => new Dirtyxplo() );

	/*---------------------------------------------------------
	   Initializes the effect. The data is a table of data
	   which was passed from the server.
	---------------------------------------------------------*/
	public override void Init( EffectData data )
	{
		var vOffset = data.GetOrigin();
		var vNorm = data.GetStart();
		var NumParticles = 32;

		var emitter = ParticleEmitter( vOffset );
		if ( emitter == null ) return;
		for ( var i = 0; i <= NumParticles; i++ )
		{
			var particle = emitter.Add( "particle/particle_smokegrenade", vOffset );
			if ( particle != null )
			{
				var Vec = vNorm + VectorRand();
				particle.SetVelocity( Vector( Vec.X, Vec.Y, math.Rand( 0.5, 2 ) ) * 1500 );

				particle.SetLifeTime( 0 );
				particle.SetDieTime( 0.75 );

				particle.SetStartAlpha( 0 );
				particle.SetEndAlpha( 0 );

				particle.SetStartSize( 5 );
				particle.SetEndSize( 5 );

				particle.SetColor( 0, 0, 0 );

				//particle:SetRoll( math.Rand(0, 360) )
				//particle:SetRollDelta( math.Rand(-200, 200) )

				particle.SetAirResistance( 120 );

				particle.SetGravity( Vector( 0, 0, -1000 ) );

				particle.SetCollide( true );
				particle.SetBounce( 0.5 );
				particle.SetThinkFunction( ParticleThink );
				particle.SetNextThink( CurTime() + 0.1 );
			}

			var particle2 = emitter.Add( "particles/smokey", vOffset );
			if ( particle2 != null )
			{
				var Vec2 = VectorRand();
				particle2.SetVelocity( Vector( Vec2.X, Vec2.Y, math.Rand( 0.1, 1.5 ) ) * 1200 );

				particle2.SetLifeTime( 0 );
				particle2.SetDieTime( 6 );

				particle2.SetStartAlpha( 250 );
				particle2.SetEndAlpha( 0 );

				particle2.SetStartSize( 150 );
				particle2.SetEndSize( 200 );

				particle2.SetColor( 150, 150, 140 );

				//particle2:SetRoll( math.Rand(0, 360) )
				//particle2:SetRollDelta( math.Rand(-200, 200) )

				particle2.SetAirResistance( 250 );

				particle2.SetGravity( Vector( 100, 100, -80 ) );

				particle2.SetLighting( true );
				particle2.SetCollide( true );
				particle2.SetBounce( 0.5 );
			}

			var particle3 = emitter.Add( "particle/particle_smokegrenade", vOffset );
			if ( particle3 != null )
			{
				var Vec3_ = VectorRand();
				particle3.SetVelocity( Vector( Vec3_.X, Vec3_.Y, math.Rand( 0.05, 1.5 ) ) * 500 );

				particle3.SetLifeTime( 0 );
				particle3.SetDieTime( 3 );

				particle3.SetStartAlpha( 255 );
				particle3.SetEndAlpha( 0 );

				particle3.SetStartSize( 100 );
				particle3.SetEndSize( 120 );

				particle3.SetColor( 255, 80, 20 );
				particle3.SetRoll( math.Rand( 0, 360 ) );
				particle3.SetRollDelta( math.Rand( -2, 2 ) );

				particle3.SetAirResistance( 150 );

				particle3.SetGravity( Vector( math.Rand( -200, 200 ), math.Rand( -200, 200 ), 400 ) );
				particle3.SetCollide( true );
				particle3.SetBounce( 1 );
			}

			var particle4 = emitter.Add( "effects/fire_cloud1", vOffset );
			if ( particle4 != null )
			{
				var Vec4 = VectorRand();
				particle4.SetVelocity( Vector( Vec4.X, Vec4.Y, math.Rand( 0.05, 1.5 ) ) * 500 );

				particle4.SetLifeTime( 0 );
				particle4.SetDieTime( 3 );

				particle4.SetStartAlpha( 255 );
				particle4.SetEndAlpha( 0 );

				particle4.SetStartSize( 100 );
				particle4.SetEndSize( 120 );

				particle4.SetColor( 255, 80, 20 );
				particle4.SetRoll( math.Rand( 0, 360 ) );
				particle4.SetRollDelta( math.Rand( -2, 2 ) );

				particle4.SetAirResistance( 150 );

				particle4.SetGravity( Vector( math.Rand( -200, 200 ), math.Rand( -200, 200 ), 400 ) );
				particle4.SetCollide( true );
				particle4.SetBounce( 1 );
			}
		}

		//emitter:Finish()
	}

	/*---------------------------------------------------------
	   THINK
	---------------------------------------------------------*/
	public override bool Think()
	{
		return false;
	}

	/// <summary>function ParticleThink(part): a global of the Lua file, the think function of the black sparks.</summary>
	public static void ParticleThink( Wire.Gmod.Particle part )
	{
		if ( part.Time != null && part.Time == CurTime() ) { part.SetNextThink( CurTime() + 0.1 ); return; }
		part.Time = CurTime();

		if ( part.GetLifeTime() > 0.18 )
		{
			var vOffset = part.GetPos();
			var emitter = ParticleEmitter( vOffset );

			if ( emitter == null ) return;
			var particle = emitter.Add( "particles/smokey", vOffset );

			if ( particle != null )
			{
				particle.SetLifeTime( 0 );
				particle.SetDieTime( 3.5 - part.GetLifeTime() * 2 );

				particle.SetStartAlpha( 150 );
				particle.SetEndAlpha( 0 );

				particle.SetStartSize( ( 90 - ( part.GetLifeTime() * 100 ) ) / 2 );
				particle.SetEndSize( 100 - ( part.GetLifeTime() * 100 ) );

				particle.SetColor( 150, 150, 140 );

				particle.SetRoll( math.Rand( -0.5, 0.5 ) );
				particle.SetRollDelta( math.Rand( -0.5, 0.5 ) );

				particle.SetAirResistance( 250 );

				particle.SetGravity( Vector( 200, 200, -100 ) );

				particle.SetLighting( true );
				particle.SetCollide( true );
				particle.SetBounce( 0.5 );
			}
			//emitter:Finish()
		}

		part.SetNextThink( CurTime() + 0.1 );
	}

	/*---------------------------------------------------------
	   Draw the effect
	---------------------------------------------------------*/
	public override void Render()
	{
	}
}

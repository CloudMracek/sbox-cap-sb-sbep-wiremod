using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/unstable_zap_explosion.lua: the black sparks and the smoke of an unstable zap explosion.</summary>
public sealed class UnstableZapExplosion : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "unstable_zap_explosion", () => new UnstableZapExplosion() );

	// local Emit = ParticleEmitter(Vector())
	static Wire.Gmod.ParticleEmitter? Emit;
	Vec3 Pos;

	public override void Init( EffectData data )
	{
		Emit ??= ParticleEmitter( new Vec3( 0, 0, 0 ) );
		Pos = data.GetOrigin();
		for ( var i = 0; i <= 20; i++ )
		{
			var part1 = Emit.Add( "particle/particle_smokegrenade", Pos );
			if ( part1 != null )
			{
				part1.SetVelocity( VectorRand() * 1500 );
				part1.SetLifeTime( 0 );
				part1.SetDieTime( 0.75 );
				part1.SetStartAlpha( 0 );
				part1.SetEndAlpha( 0 );
				part1.SetStartSize( 5 );
				part1.SetEndSize( 5 );
				part1.SetColor( 0, 0, 0 );
				part1.SetAirResistance( 120 );
				part1.SetGravity( new Vec3( 0, 0, -1000 ) );
				part1.SetCollide( true );
				part1.SetBounce( 0.5 );
				part1.SetThinkFunction( PartThink );
				part1.SetNextThink( CurTime() + 0.1 );
			}
		}
		for ( var i = 0; i <= 15; i++ )
		{
			var part2 = Emit.Add( "particles/smokey", Pos );
			if ( part2 != null )
			{
				part2.SetVelocity( VectorRand() * 1200 );
				part2.SetLifeTime( 0 );
				part2.SetDieTime( 6 );
				part2.SetStartAlpha( 250 );
				part2.SetEndAlpha( 0 );
				part2.SetStartSize( 200 );
				part2.SetEndSize( 250 );
				part2.SetColor( 150, 150, 140 );
				part2.SetAirResistance( 250 );
				part2.SetGravity( new Vec3( 100, 100, -80 ) );
				part2.SetLighting( true );
				part2.SetCollide( false );
				part2.SetBounce( 0 );
			}
		}
	}

	public override bool Think()
	{
		return false;
	}

	/// <summary>function PartThink(part): a global of the Lua file, the think function of the black sparks.</summary>
	public static void PartThink( Wire.Gmod.Particle part )
	{
		if ( part.GetLifeTime() > 0.18 )
		{
			var Pos = part.GetPos();
			var Life = part.GetLifeTime();
			if ( Emit == null ) return;
			var part3 = Emit.Add( "particles/smokey", Pos );
			if ( part3 != null )
			{
				part3.SetVelocity( new Vec3( 0, 0, 0 ) );
				part3.SetLifeTime( 0 );
				part3.SetDieTime( Life + 5.25 );
				part3.SetStartAlpha( 150 );
				part3.SetEndAlpha( 0 );
				part3.SetStartSize( 45 - Life * 50 );
				part3.SetEndSize( 100 - Life * 100 );
				part3.SetColor( 150, 150, 140 );
				part3.SetAirResistance( 250 );
				part3.SetGravity( new Vec3( 100, 100, -80 ) );
				part3.SetLighting( true );
				part3.SetCollide( true );
				part3.SetBounce( 0.5 );
			}
		}
		part.SetNextThink( CurTime() + 0.1 );
	}

	public override void Render()
	{
	}
}

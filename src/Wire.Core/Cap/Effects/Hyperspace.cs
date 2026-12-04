using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/hyperspace.lua: a swarm of particles flying along a vector field (test effect, it prints to the console).</summary>
public sealed class Hyperspace : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "hyperspace", () => new Hyperspace() );

	double InitTime, Time, Rel;
	Wire.Gmod.ParticleEmitter? Emit;
	List<Wire.Gmod.Particle> Parts = new();

	public override void Init( EffectData data )
	{
		InitTime = CurTime(); // self.Init = CurTime()
		Time = InitTime;
		Rel = 0;
		Emit = ParticleEmitter( Vector( 1, 1, 1 ) );

		Parts = new();
	}

	public override bool Think()
	{
		Time = CurTime();
		Rel = Time - InitTime;
		if ( Rel > 10 ) return false;

		var num = Parts.Count;

		Msg( "Num Particles" + num + "\n" );

		for ( var i = num + 1; i <= num + 10; i++ )
		{
			var ang = math.random() * 2 * math.pi;
			var p = Emit!.Add( "particle/MultiPurpose", Vector( 2000, 1000 + math.sin( ang ) * 1000, 1000 + math.cos( ang ) * 1000 ) );
			Parts.Add( p ); // self.Parts[i] = ...
			p.SetVelocity( Vector( 1, 1, 1 ) );
			p.SetGravity( Vector( 0, 0, 0 ) );
			p.SetDieTime( 10 );
			p.SetStartAlpha( 255 );
			p.SetEndAlpha( 0 );
			p.SetStartSize( 30 );
			p.SetEndSize( 30 );
			p.SetColor( 200, 200, 255 );
		}

		for ( var i = 1; i <= num + 10; i++ )
		{
			var part = Parts[i - 1];
			var p = ( part.GetPos() - Vector( 1000, 1000, 1000 ) ) / 100;

			if ( p.X < -10 || p.X > 10 || p.Y < -10 || p.Y > 10 || p.Z < -10 || p.Z > 10 )
			{
				part.SetDieTime( 0 );
				Msg( "Culled Particle \n" );
			}

			part.SetVelocity( 100 * Vector( -3,
							-p.Z + 0.1 * p.Y * ( Math.Pow( p.X, 2 ) - Math.Pow( p.Y, 2 ) - Math.Pow( p.Z, 2 ) ),
							p.Y + 0.1 * p.Z * ( p.X * Math.Abs( p.X ) - Math.Pow( p.Y, 2 ) - Math.Pow( p.Z, 2 ) )
						)
			);

		}

		return true;
	}

	public override void Render()
	{

	}
}

using System;
using Wire.Cap.Horizon;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/stargate_kawoosh.lua (Stargate Kawoosh for GarrysMod10, Copyright (C) 2007-2008 Zup &amp; aVoN): the vortex of smoke particles when a gate opens.</summary>
public sealed class StargateKawoosh : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "stargate_kawoosh", () => new StargateKawoosh() );

	string Smoke = "";
	KawooshDataTable Data = null!;

	//################### Init @aVoN
	public override void Init( EffectData data )
	{
		var e = data.GetEntity();
		if ( !( IsValid( e ) ) ) return;
		var mdl = e!.GetModel();
		if ( !( mdl != null && mdl != "" && mdl != "models/error.mdl" ) ) return; // Stops crashing ppl
		var pos = e.GetPos();
		Entity.SetPos( pos );
		Entity.SetParent( e );
		var Universe = util.tobool( math.Round( data.GetRadius() ) );
		var eh = (EventHorizonShared)e; // e.KawooshTypes of shared.lua, which the client entity includes too
		var KawooshData = eh.KawooshTypes[eh.KawooshTypesFX[(int)math.Round( data.GetMagnitude() )]].KawooshData;
		if ( StarGate.VisualsMisc( "cl_kawoosh_material", true ) )
		{
			Smoke = "particle/Smoke01_L" + ( Universe ? "_U" : "" );
		}
		else
		{
			Smoke = "particle/Smoke01_G";
		}
		/*self.Data = {
			Time=1.6, -- Time to draw the vortex
			Size=4, -- Base or startsize
			GrowCoefficient=3.5, -- Size multiplier, how much bigger particles at the end of the kawoosh are compaired to the base
			Length=500, --Units long? 385.826 inches/second is gravity
			Density=500, -- Amount of particles
			Radius=55, --Radius of the kawooshes cyclinder... how "fat" the kawoosh is overall.. if that makes any sense
			Roll=0, --Roll, how much roll each particle has at start
			RollS=1.0, --Roll Speed
		}*/
		Data = KawooshData;
		var emitter = ParticleEmitter( pos );
		var ang = e.GetAngles(); ang = ang with { P = ang.P + 90 };
		var startsize = Data.Size * ( ( Math.Pow( Data.GrowCoefficient, 1.5 ) - 1 ) * Data.Density / Data.Density + 1 );
		var forward = e.GetForward();
		var mul = 2 / Data.Time; // Multiplies the velocity and gravity of the particles if we change the speed
		//################### Add out particles
		for ( var i = 0; i <= Data.Density; i++ )
		{
			var ParticleDensity = i / Data.Density;
			var rad = math.rad( math.Rand( 0, 360 ) );
			var radius = math.Rand( 0, Data.Radius );
			var origin = radius * Vector( math.sin( rad ), math.cos( rad ), 0 );
			origin = origin.Rotate( ang ); //The angle dosn't seem right as it goes flat when the gate is faceing up and tilted to the side.
			//The GetForward bit in here makes the end of the kawoosh come to a cone like point, giveing it a more rounded look instead of a flat end
			var particle = emitter.Add( Smoke, origin + pos - forward * ( i * ( radius - Data.Radius ) / Data.Density ) );
			if ( particle != null )
			{
				particle.SetDieTime( Data.Time + 0.05 );
				particle.SetStartAlpha( 255 );
				particle.SetEndAlpha( 0 );
				particle.SetStartSize( startsize );
				particle.SetEndSize( Data.Size * ( ParticleDensity * ( Math.Pow( Data.GrowCoefficient, 2.2 ) - 1 ) + 1 ) );
				particle.SetRoll( math.Rand( -1 * Data.Roll, Data.Roll ) ); //The starting rolled angle
				particle.SetRollDelta( math.Rand( -1 * Data.RollS, Data.RollS ) ); //How fast it rolls
				particle.SetGravity( -1 * forward * Data.Length * ParticleDensity * mul );
				particle.SetVelocity( forward * Data.Length * ParticleDensity );
				if ( Universe )
				{
					particle.SetColor( 209, 218, 234 );
				}
				else
				{
					particle.SetColor( 180, 225, 255 );
				}
				//180,225,255
				//200,235,255 to light
			}
		}
		//emitter:Finish();
		// Fixes drawing issues
		var offset = Vector( 1, 1, 1 ) * 512;
		Entity.SetRenderBounds( -1 * offset, offset );
	}

	public override bool Think() { return false; } // Make it die instantly
	public override void Render() { }
}

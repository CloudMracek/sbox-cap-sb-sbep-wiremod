using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/red_tracer.lua: a red tracer line with sparks at its end.</summary>
public sealed class RedTracer : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "red_tracer", () => new RedTracer() );

	public static MaterialRef Mat = Material( "effects/spark" );

	Vec3 StartPos, EndPos, Dir;
	double TracerTime, Length, DieTime;

	/*---------------------------------------------------------
	   Init( data table )
	---------------------------------------------------------*/
	public override void Init( EffectData data )
	{
		StartPos = data.GetStart();
		EndPos = data.GetOrigin();
		Dir = EndPos - StartPos;
		Entity.SetRenderBoundsWS( StartPos, EndPos );
		TracerTime = math.Rand( 0.2, 0.3 );
		Length = math.Rand( 0.1, 0.15 );
		// Die when it reaches its target
		DieTime = CurTime() + TracerTime;
	}

	/*---------------------------------------------------------
	   THINK
	---------------------------------------------------------*/
	public override bool Think()
	{
		if ( CurTime() > DieTime )
		{
			// Awesome End Sparks
			var effectdata = new EffectData();
			effectdata.SetOrigin( EndPos + Dir.GetNormalized() * -2 );
			effectdata.SetNormal( Dir.GetNormalized() * -3 );
			effectdata.SetMagnitude( 2 );
			effectdata.SetScale( 3 );
			effectdata.SetRadius( 6 );
			util.Effect( "Sparks", effectdata );
			return false;
		}
		return true;
	}

	/*---------------------------------------------------------
	   Draw the effect
	---------------------------------------------------------*/
	public override void Render()
	{
		var fDelta = ( DieTime - CurTime() ) / TracerTime;
		fDelta = Math.Pow( math.Clamp( fDelta, 0, 1 ), 0.5 );
		render.SetMaterial( Mat );
		var sinWave = math.sin( fDelta * math.pi );
		render.DrawBeam( EndPos - Dir * ( fDelta - sinWave * Length ),
						 EndPos - Dir * ( fDelta + sinWave * Length ),
						 2 + sinWave * 16,
						 1,
						 0,
						 GmodLib.Color( 255, 0, 0, 255 ) );
	}
}

using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Ramps;

/// <summary>lua/effects/icarus_zap.lua (Copyright 2012 by AlexALX): the short blue lightning of the Icarus ramp.</summary>
public sealed class IcarusZap : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "icarus_zap", () => new IcarusZap() );

	static readonly MaterialRef matBeam = Material( "sprites/bluelaser1" );

	Entity? Parent;
	double Created, LifeTime, Length;
	Vec3 StartPos, EndPos, AimVector, Rand;
	WireColor Col;

	public override void Init( EffectData data )
	{
		var e = data.GetEntity();
		Parent = e;
		Created = CurTime();
		LifeTime = 0.15;
		StartPos = data.GetOrigin();
		EndPos = data.GetStart();
		Length = StartPos.Distance( EndPos );
		AimVector = SourceMath.Normalized( EndPos - StartPos );
		var offset = new Vec3( 1, 1, 1 ) * 50;
		Entity.SetRenderBounds( offset * -1, offset );
		Rand = VectorRand() * 4;
		timer.Simple( 0.05, () => { if ( IsValid( this ) ) { Rand = Rand * 0.5; } } );
		var rnd = math.random( 50, 75 );
		Col = GmodLib.Color( rnd, rnd, 255, 255 );
		sound.Play( Sound( "ambient/energy/spark" + math.random( 1, 4 ) + ".wav" ), EndPos, 67, math.random( 90, 110 ) );
	}

	public override bool Think()
	{
		return CurTime() - Created < LifeTime;
	}

	public override void Render()
	{
		render.SetMaterial( matBeam );
		for ( var i = 1; i <= 2; i++ )
		{
			render.StartBeam( 4 );
			render.AddBeam( StartPos, 8, 1, Col );

			var increment = Length / 12;

			render.AddBeam( StartPos + AimVector * 4 * increment + Rand, 6, 1, Col );
			render.AddBeam( StartPos + AimVector * 8 * increment + Rand * ( -1 ), 6, 1, Col );

			render.AddBeam( EndPos, 6, 1, Col );
			render.EndBeam();
		}
		/* hm looks badly
		if (math.random(0,10)==1) then
			local fx = EffectData()
			fx:SetOrigin(self.EndPos)
			fx:SetNormal( Vector(0,0,0) )
			fx:SetMagnitude( 1 )
			fx:SetScale( 1 )
			fx:SetRadius( 1 )
		 	util.Effect("sparks", fx)
	 	end*/
	}
}

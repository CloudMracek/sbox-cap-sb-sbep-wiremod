using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>lua/effects/bullet_tracer.lua (Trace effect, Copyright (C) 2010 Madman07): the orange / blue bullet beam that flies from the start to the end and then raises Energy_hit.</summary>
public sealed class BulletTracer : EffectBase
{
	public static MaterialRef BulletOC = Material( "effects/bullet_orange" );
	public static MaterialRef BulletBC = Material( "effects/bullet_blue" );

	public static void Load( GmodWorld w ) => w.RegisterEffect( "bullet_tracer", () => new BulletTracer() );

	// EFFECT.BulletO / EFFECT.BulletB
	MaterialRef BulletO = BulletOC, BulletB = BulletBC;
	Vec3 StartPos, EndPos, Dir;
	double Smoke, Type, LifeTime, MaxLenght, Size, Beam, Lenght, Speed;
	bool Killme;
	MaterialRef Mat = BulletBC;
	Ang Col;

	public override void Init( EffectData data )
	{
		StartPos = data.GetStart();
		EndPos = data.GetOrigin();
		Smoke = math.ceil( data.GetMagnitude() );
		Type = math.ceil( data.GetRadius() );
		Dir = SourceMath.Normalized( EndPos - StartPos );
		LifeTime = CurTime() + 4;
		Killme = false;

		MaxLenght = SourceMath.Distance( StartPos, EndPos );

		if ( Type == 1 )
		{
			Mat = BulletO;
			Col = new Ang( 235, 215, 128 );
		}
		else
		{
			Mat = BulletB;
			Col = new Ang( 100, 95, 220 );
		}

		Size = 20;
		Beam = 80;
		Lenght = 0;
		Speed = 500;

		Entity.SetRenderBounds( new Vec3( 1, 1, 1 ) * -10000000, new Vec3( 1, 1, 1 ) * 10000000 );
	}

	public override bool Think()
	{
		if ( CurTime() > LifeTime ) return false;
		if ( Killme == true || Lenght > MaxLenght )
		{
			if ( Smoke == 1 )
			{
				var effectdata = new EffectData();
				effectdata.SetStart( EndPos );
				effectdata.SetOrigin( EndPos );
				effectdata.SetMagnitude( Smoke );
				effectdata.SetScale( 1 );
				effectdata.SetAngles( Col );
				util.Effect( "Energy_hit", effectdata );
			}
			return false;
		}
		return true;
	}

	public override void Render()
	{
		var newstart = StartPos + Dir * ( Lenght - 2 * Beam );
		var newend = StartPos + Dir * ( Lenght + 2 * Beam );
		Lenght = Lenght + Speed;

		Entity.SetRenderBoundsWS( newstart, newend );

		render.SetMaterial( Mat );
		render.DrawBeam(
			newstart,
			newend,
			Size,
			1,
			0,
			GmodLib.Color( 255, 255, 255 )
		);

		// local dlight = DynamicLight(0)
		// dlight.Pos = Pos
		// dlight.r = Col.r
		// dlight.g = Col.g
		// dlight.b = .Colb
		// dlight.Brightness = 100
		// dlight.Size = 50
		// dlight.Decay = dlight.Size * 5
		// dlight.DieTime = CurTime() + 0.2
	}
}

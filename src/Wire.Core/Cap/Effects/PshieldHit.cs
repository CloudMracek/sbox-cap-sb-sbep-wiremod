using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/pshield_hit.lua: the refracting flash on the personal shield where it was hit.</summary>
public sealed class PshieldHit : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "pshield_hit", () => new PshieldHit() );

	static readonly MaterialRef mat = MakeMat();
	static MaterialRef MakeMat() { var m = Material( "refract_ring" ); m.SetInt( "$nocull", 1 ); return m; }

	Entity Entity1 = null!;
	Vec3 StartPos;
	Vec3 Aim;
	Vec3 Pos;
	double InitTime;
	double Time;
	double Rel;

	public override void Init( EffectData data )
	{
		Entity1 = data.GetEntity()!;
		StartPos = StarGate.GetEntityCentre( Entity1 )!.Value;

		var pos = data.GetOrigin();
		Aim = ( pos - StartPos ).GetNormalized();
		Pos = Aim * 0.7;
		Pos = Pos with { X = Pos.X * 0.5 };
		Pos = Pos with { Y = Pos.Y * 0.5 };
		Pos = Pos + StartPos;

		Entity.SetModel( "models/zup/shields/200_shield.mdl" ); // Model(...)
		var m = Matrix();
		m.Scale( Vector( 0.5, 0.5, 1 ) * 0.6 );
		Entity.EnableMatrix( "RenderMultiply", m );
		Entity.SetPos( StartPos );
		Entity.SetRenderBounds( Vector( 1, 1, 1 ) * -10000, Vector( 1, 1, 1 ) * 10000 );

		InitTime = CurTime();
		Time = InitTime;
		Rel = 0;
	}

	public override bool Think()
	{
		if ( Rel > 0.5 ) return false;

		Time = CurTime();
		Rel = Time - InitTime;
		StartPos = StarGate.GetEntityCentre( Entity1 )!.Value;
		Entity.SetPos( StartPos );

		return true;
	}

	public override void Render()
	{
		var mul = math.sin( Rel * 3 );

		render.SetMaterial( mat );
		mat.SetFloat( "$refractamount", mul * 0.2 );

		render.DrawQuadEasy( Pos, Aim, mul * 50, mul * 50 );

		Entity.DrawModel();
	}
}

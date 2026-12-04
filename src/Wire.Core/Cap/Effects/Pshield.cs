using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/pshield.lua: the personal shield engaging / disengaging (refracting sprites and the scaled shield model).</summary>
public sealed class Pshield : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "pshield", () => new Pshield() );

	static readonly MaterialRef mat = MakeMat();
	static MaterialRef MakeMat() { var m = Material( "refract_ring" ); m.SetInt( "$ignorez", 1 ); return m; }

	Entity Entity1 = null!;
	Vec3 StartPos;
	double Engaging;
	// self.Init = CurTime() overwrites the Init method on the instance; the field is called InitTime
	double InitTime;
	double Time;
	double Rel;

	public override void Init( EffectData data )
	{
		Entity1 = data.GetEntity()!;
		StartPos = StarGate.GetEntityCentre( Entity1 )!.Value;
		Engaging = data.GetScale();
		InitTime = CurTime();
		Time = InitTime;
		Rel = 0;

		Entity.SetModel( "models/zup/shields/200_shield.mdl" ); // Model(...)
		Entity.SetPos( StartPos );
		Entity.SetRenderBounds( Vector( 1, 1, 1 ) * -10000, Vector( 1, 1, 1 ) * 10000 );
	}

	public override bool Think()
	{
		if ( !Entity1.IsValid() ) return false;
		if ( Rel > 1 ) return false;

		StartPos = StarGate.GetEntityCentre( Entity1 )!.Value;
		Entity.SetPos( StartPos );
		Time = CurTime();
		Rel = Time - InitTime;

		return true;
	}

	public override void Render()
	{
		render.SetMaterial( mat );
		mat.SetFloat( "$refractamount", math.sin( Rel * 3 ) * 0.2 );

		for ( var i = 0; i <= 3; i++ )
		{
			var size = math.sin( Rel * 5 + i ) * 160;
			render.DrawSprite( StartPos, size * 0.5, size );
		}

		var m = Matrix();
		if ( Engaging == 1 )
		{
			m.Scale( Rel * 0.7 * Vector( 0.5, 0.5, 1 ) );
		}
		else
		{
			m.Scale( ( 1 - Rel ) * 0.7 * Vector( 0.5, 0.5, 1 ) );
		}
		Entity.EnableMatrix( "RenderMultiply", m );

		Entity.DrawModel();
	}
}

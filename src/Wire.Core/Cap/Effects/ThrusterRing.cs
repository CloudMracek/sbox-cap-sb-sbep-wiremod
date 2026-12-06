using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/thruster_ring.lua (Wiremod): the expanding ring a thruster blows out along its normal.</summary>
public sealed class ThrusterRing : EffectBase
{
	public static MaterialRef Ring = Material( "effects/select_ring" );

	public static void Load( GmodWorld w ) => w.RegisterEffect( "thruster_ring", () => new ThrusterRing() );

	double Size;
	Vec3 Normal;
	double Alpha;
	double GrowthRate;

	public override void Init( EffectData data )
	{
		SetCollisionBounds( Vector( -16, -16, -16 ), Vector( 16, 16, 16 ) );

		var origin = data.GetOrigin();
		var normal = data.GetNormal();
		SetPos( origin + normal * 2 );

		Size = 16;
		Normal = normal;
		Alpha = 255;
		GrowthRate = data.GetMagnitude();
	}

	public override bool Think()
	{
		var speed = FrameTime() * 2;
		var alpha = Alpha - 250 * speed;
		if ( alpha <= 0 ) return false;

		Alpha = alpha;
		Size = Size + ( 255 - alpha ) * GrowthRate;
		SetPos( GetPos() + Normal * ( speed * 128 ) );

		return true;
	}

	public override void Render()
	{
		render.SetMaterial( Ring );
		render.DrawQuadEasy( GetPos(), Normal, Size, Size, GmodLib.Color( math.random( 10, 100 ), math.random( 100, 220 ), math.random( 240, 255 ), Alpha ) );
	}
}

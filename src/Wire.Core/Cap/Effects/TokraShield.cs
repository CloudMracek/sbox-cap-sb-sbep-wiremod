using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/tokra_shield.lua (Tokra Shield flash effect, Copyright (C) 2011 Madman07).</summary>
public sealed class TokraShield : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "tokra_shield", () => new TokraShield() );

	public static MaterialRef Materiala = Material( "effects/shielda" );
	public static MaterialRef Materialb = Material( "effects/shieldb" );

	double Length;
	Entity Parent = null!;
	bool Draw;

	public override void Init( EffectData data )
	{
		var e = data.GetEntity()!;
		Length = data.GetScale();
		Entity.SetModel( "models/Madman07/tokra_shield/shield.mdl" ); // Model(...)
		Entity.SetPos( e.GetPos() );
		Entity.SetAngles( e.GetAngles() );
		Entity.SetColor( GmodLib.Color( 170, 185, 255, 140 ) );
		Entity.SetRenderBounds( -Vector( 1, 1, 1 ) * 100000000, Vector( 1, 1, 1 ) * 100000000 );
		Parent = e;
		Draw = true;
	}

	public override bool Think()
	{
		if ( Parent.GetNetworkedBool( "Kill", false ) )
		{
			Draw = false;
			return false;
		}
		return true;
	}

	public override void Render()
	{
		if ( Draw )
		{
			render.MaterialOverride( Materiala );
			//self.Entity:SetModelScale(Vector(2*self.Length,1,1));
			var mat = Matrix();
			mat.Scale( Vector( 2 * Length, 1, 1 ) );
			Entity.EnableMatrix( "RenderMultiply", mat );
			Entity.DrawModel();
			render.MaterialOverride( Materialb );
			mat = Matrix();
			mat.Scale( Vector( 2 * Length, 1, 1 ) );
			Entity.EnableMatrix( "RenderMultiply", mat );
			Entity.DrawModel();
			render.MaterialOverride( null );
		}
	}
}

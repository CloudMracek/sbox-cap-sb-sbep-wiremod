using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/old_propspawn.lua: the old prop spawn effect (refraction and light material over the model).</summary>
public sealed class OldPropspawn : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "old_propspawn", () => new OldPropspawn() );

	static readonly MaterialRef matRefract = Material( "models/spawn_effect" );
	static readonly MaterialRef matLight = Material( "models/spawn_effect2" );

	double Time;
	double LifeTime;
	Entity? ParentEntity;

	/*---------------------------------------------------------
	   Initializes the effect. The data is a table of data
	   which was passed from the server.
	---------------------------------------------------------*/
	public override void Init( EffectData data )
	{
		// This is how long the spawn effect
		// takes from start to finish.
		Time = 1.5;
		LifeTime = CurTime() + Time;

		var ent = data.GetEntity();
		if ( ent == null || !ent.IsValid() ) return; // if ( ent == NULL ) then return end

		ParentEntity = ent;
		SetModel( ent.GetModel() );
		SetPos( ent.GetPos() );
		SetAngles( ent.GetAngles() );
		SetParent( ent );
	}

	/*---------------------------------------------------------
	   THINK
	   Returning false makes the entity die
	---------------------------------------------------------*/
	public override bool Think()
	{
		if ( ParentEntity == null || !ParentEntity.IsValid() ) return false;

		var PPos = ParentEntity.GetPos();
		SetPos( PPos + ( EyePos() - PPos ).GetNormal() );

		return ( LifeTime > CurTime() );
	}

	/*---------------------------------------------------------
	   Draw the effect
	---------------------------------------------------------*/
	public override void Render()
	{
		// What fraction towards finishing are we at
		var Fraction = ( LifeTime - CurTime() ) / Time;
		var ColFrac = ( Fraction - 0.5 ) * 2;

		Fraction = math.Clamp( Fraction, 0, 1 );
		ColFrac = math.Clamp( ColFrac, 0, 1 );

		// Change our model's alpha so the texture will fade out
		SetColor( Color( 255, 255, 255, 1 + 254 * ( ColFrac ) ) );

		// Place the camera a tiny bit closer to the entity.
		// It will draw a big bigger and we will skip any z buffer problems
		var EyeNormal = GetPos() - EyePos();
		var Distance = EyeNormal.Length;
		EyeNormal = EyeNormal.GetNormalized();

		var Pos = EyePos() + EyeNormal * Distance * 0.01;

		// Start the new 3d camera position
		cam.Start3D( Pos, EyeAngles() );

		// Draw our model with the Light material
		// This is the underlying blue effect and it doubles as the DX7 only effect
		if ( ColFrac > 0 )
		{
			render.MaterialOverride( matLight );
			DrawModel();
			render.MaterialOverride( null ); // render.MaterialOverride( 0 )
		}

		// If our card is DX8 or above draw the refraction effect
		if ( render.GetDXLevel() >= 80 )
		{
			// Update the refraction texture with whatever is drawn right now
			render.UpdateRefractTexture();

			matRefract.SetFloat( "$refractamount", Fraction * 0.1 );
			// Draw model with refraction texture
			render.MaterialOverride( matRefract );
			DrawModel();
			render.MaterialOverride( null ); // render.MaterialOverride( 0 )
		}

		// Set the camera back to how it was
		cam.End3D();
	}
}

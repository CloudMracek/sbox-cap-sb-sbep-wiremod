using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/mcd_spawn.lua: the flash of light when the molecular construction device spawns something.</summary>
public sealed class McdSpawn : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "mcd_spawn", () => new McdSpawn() );

	public static MaterialRef matLight = Material( "sprites/light_ignorez" );

	Vec3 Pos;
	double Alpha, Number;
	bool Up;

	public override void Init( EffectData data )
	{
		var size = 200;
		Entity.SetCollisionBounds( Vector( -size, -size, -size ), Vector( size, size, size ) );

		Pos = data.GetOrigin();

		Alpha = 1;

		Up = true;

		Number = CurTime() + math.random( 100, 200 );
	}

	public override bool Think()
	{
		var dlight = DynamicLight( (int)Number ); // DynamicLight(self.Number): the index is a whole number
		if ( dlight != null )
		{
			dlight.Pos = GetPos();
			dlight.R = 250;
			dlight.G = 211;
			dlight.B = 169;
			dlight.Brightness = 10;
			dlight.Decay = 5;
			dlight.Size = 150;
			dlight.DieTime = CurTime() + 1;
		}

		//local speed = FrameTime()
		if ( Up )
		{
			Alpha = Alpha + 15;
			if ( Alpha > 350 )
			{
				Up = false;
			}
		}
		else
		{
			Alpha = Alpha - 10;
		}
		if ( Alpha < 0 ) return false;
		return true;
	}

	public override void Render()
	{
		render.SetMaterial( matLight );
		render.DrawSprite( Pos, 200, 200, GmodLib.Color( 244, 247, 172, math.Clamp( Alpha, 0, 255 ) ) );
	}
}

using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/arthur_cloak_light.lua (Arthur's Mantle Light, Copyright (C) 2010 Madman07): the flash of light when the mantle is put on, a screen flash for the wearer.</summary>
public sealed class ArthurCloakLight : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public static MaterialRef BearingSprite = Material( " " );

	public static void Load( GmodWorld w )
	{
		BearingSprite = StarGate.MaterialFromVMT(
			"BearingSprite",
			"""
			"Sprite"
			{
				"$spriteorientation" "vp_parallel"
				"$spriteorigin" "[ 0.50 0.50 ]"
				"$basetexture" "sprites/glow04"
				"$spriterendermode" 5
			}
			""" );
		w.RegisterEffect( "arthur_cloak_light", () => new ArthurCloakLight() );
	}

	Entity? Parent;
	double Created, LifeTime;

	public override void Init( EffectData data )
	{
		Parent = data.GetEntity();
		if ( !IsValid( Parent ) ) return;
		Created = CurTime();
		LifeTime = 1.7;
		var offset = 500 * Vector( 1, 1, 1 );
		Parent!.SetRenderBounds( -1 * offset, offset );
		var dynlight = DynamicLight( (int)math.Rand( 0, 1000 ) ); // DynamicLight(math.Rand(0,1000)): the index is a whole number
		dynlight.Pos = Parent.GetPos() + Parent.GetUp() * 2;
		dynlight.Size = 500;
		dynlight.Decay = 500;
		dynlight.R = 255;
		dynlight.G = 255;
		dynlight.B = 255;
		dynlight.DieTime = CurTime() + 5;
	}

	public override bool Think()
	{
		return CurTime() - Created < LifeTime;
	}

	public override void Render()
	{
		if ( !IsValid( Parent ) ) return;
		var multiply = ( CurTime() - Created ) / LifeTime;
		var time = CurTime() - Created;
		if ( multiply > 0 )
		{
			if ( Parent!.IsPlayer() )
			{
				if ( LocalPlayer() == Parent )
				{
					double size = 0;
					if ( time < 0.8 )
					{
						size = time;
					}
					else
					{
						size = ( 1.7 - time );
					}
					var tab = new System.Collections.Generic.Dictionary<string, double>();
					tab["$pp_colour_addr"] = 0;
					tab["$pp_colour_addg"] = 0;
					tab["$pp_colour_addb"] = 0;
					tab["$pp_colour_brightness"] = size / 2;
					tab["$pp_colour_contrast"] = 1 + size / 2;
					tab["$pp_colour_colour"] = 1;
					tab["$pp_colour_mulr"] = 1;
					tab["$pp_colour_mulg"] = 1;
					tab["$pp_colour_mulb"] = 1;
					DrawColorModify( tab );
				}
			}
			else
			{
				var pos = Parent.GetPos() + Entity.GetUp() * 2;
				double size = 0;
				if ( time < 0.8 )
				{
					size = time * 400;
				}
				else
				{
					size = ( 1.7 - time ) * 400;
				}
				render.SetMaterial( BearingSprite );
				render.DrawSprite( pos, size, size, GmodLib.Color( 255, 255, 255 ) );
			}
		}
	}
}

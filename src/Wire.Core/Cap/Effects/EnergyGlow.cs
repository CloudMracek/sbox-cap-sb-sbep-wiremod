using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/energy_glow.lua (Energy Glow, Copyright (C) 2011 Madman07): the glow sprite of an energy weapon, fading in and out.</summary>
public sealed class EnergyGlow : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public static MaterialRef GlowMat = Material( "sprites/portalglow" );
	public static MaterialRef GlowMat2 = Material( "sprites/light_ignorez" );
	public static MaterialRef GlowMat3 = Material( " " );

	public static void Load( GmodWorld w )
	{
		GlowMat3 = StarGate.MaterialFromVMT(
			"EnergyGlowRed",
			"""
			"UnLitGeneric"
			{
				"$basetexture"		"sprites/redglow2"
				"$spriteorientation" "vp_parallel"
				"$spriteorigin" "[ 0.50 0.50 ]"
				"$additive" 1
				"$ignorez" 1
				"$illumfactor" 7
				"$spriterendermode" 9
			}
			""" );
		w.RegisterEffect( "energy_glow", () => new EnergyGlow() );
	}

	Vec3 LocalPos, LastPos;
	Entity? Parent;
	WireColor Color;
	double Size, LifeTime, GlowScale;

	public override void Init( EffectData data )
	{
		LocalPos = data.GetStart();
		Parent = data.GetEntity();
		var color = data.GetAngles();
		Color = GmodLib.Color( 255, 200, 120 );
		if ( color != Angle( 0, 0, 0 ) )
		{
			Color = GmodLib.Color( color.P, color.Y, color.R );
		}
		Size = data.GetScale();
		LifeTime = CurTime() + data.GetMagnitude();

		GlowScale = 0;
		if ( IsValid( Parent ) ) LastPos = Parent!.LocalToWorld( LocalPos );
		else LastPos = Vector( 0, 0, 0 );
		Entity.SetRenderBounds( -1 * Vector( 1, 1, 1 ) * 100000, Vector( 1, 1, 1 ) * 100000 );
	}

	public override bool Think()
	{
		if ( !IsValid( Parent ) || LifeTime < CurTime() )
		{
			GlowScale = math.Clamp( GlowScale - 0.04, 0, 1 );
			if ( GlowScale < 0.03 ) Remove();
		}
		else
		{
			GlowScale = math.Clamp( GlowScale + 0.04, 0, 1 );

			var dynlight = DynamicLight( (int)math.Rand( 0, 1000 ) ); // DynamicLight(math.Rand(0,1000)): the index is a whole number
			dynlight.Pos = LastPos;
			dynlight.Size = Size;
			dynlight.Decay = Size;
			dynlight.R = Color.R;
			dynlight.G = Color.G;
			dynlight.B = Color.B;
			dynlight.DieTime = CurTime() + 0.2;
		}
		return true;
	}

	public override void Render()
	{
		if ( IsValid( Parent ) )
		{
			LastPos = Parent!.LocalToWorld( LocalPos );
		}
		render.SetMaterial( GlowMat );
		render.DrawSprite( LastPos, GlowScale * Size * 5, GlowScale * Size * 5, Color );
		render.DrawSprite( LastPos, GlowScale * Size * 3, GlowScale * Size * 3, GmodLib.Color( 255, 255, 255 ) );

		render.SetMaterial( GlowMat2 );
		render.DrawSprite( LastPos, GlowScale * Size * 3, GlowScale * Size * 3, Color );
		render.SetMaterial( GlowMat3 );
		render.DrawSprite( LastPos, GlowScale * Size * 2, GlowScale * Size * 2, Color );
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/ag3_beams.lua (AG3 Beams, Copyright (C) 2011 Madman07): the beams from the AG3 satellites to their target.</summary>
public sealed class Ag3Beams : EffectBase
{
	public static MaterialRef Line = Material( "effects/beam_orange" );
	public static MaterialRef Sprite = Material( "effects/sprite_orange" );
	public static MaterialRef Glow = Material( "sprites/portalglow" );

	public static void Load( GmodWorld w ) => w.RegisterEffect( "ag3_beams", () => new Ag3Beams() );

	Entity? Main;
	Vec3 Target;
	double LifeTime, Size, GlowScale;
	Entity?[] Satellite = Array.Empty<Entity?>();
	bool ShouldDrawBeam;

	public override void Init( EffectData data )
	{
		Main = data.GetEntity();
		Target = data.GetStart();
		LifeTime = CurTime() + 2.7;
		Size = 40;

		Satellite = new Entity?[]
		{
			Main,
			Main!.GetNetworkedEntity( "Sat1", Main ),
			Main.GetNWEntity( "Sat2", Main ),
			Main.GetNWEntity( "Sat3", Main ),
			Main.GetNWEntity( "Sat4", Main ),
			Main.GetNWEntity( "Sat5", Main ),
		};

		SetRenderBounds( -10000000 * Vector( 1, 1, 1 ), 10000000 * Vector( 1, 1, 1 ) );
		ShouldDrawBeam = true;
		GlowScale = 0;

	}

	public override bool Think()
	{
		if ( !IsValid( Main ) || LifeTime < CurTime() )
		{
			ShouldDrawBeam = false;
		}
		if ( ShouldDrawBeam )
		{
			GlowScale = math.Clamp( GlowScale + 0.02, 0, 1 );
		}
		else
		{
			GlowScale = math.Clamp( GlowScale - 0.02, 0, 1 );
			if ( GlowScale < 0.03 ) Remove();
		}
		return true;
	}

	public override void Render()
	{
		foreach ( var sat in Satellite )
		{
			if ( !IsValid( sat ) ) continue;
			var data = sat!.GetAttachment( sat.LookupAttachment( "Fire" ) );
			var pos = data != null ? data.Pos : sat.GetPos() + sat.GetForward() * 20; // if (not (data and data.Pos)) then data.Pos = sat:GetPos() + sat:GetForward()*20 end

			if ( ShouldDrawBeam )
			{
				render.SetMaterial( Line );
				render.DrawBeam( pos, Target, Size, 0, 1, GmodLib.Color( 255, 255, 255, 255 ) );

				render.SetMaterial( Sprite );
				render.DrawSprite( pos, Size, Size, GmodLib.Color( 255, 255, 255, 255 ) );
				render.DrawSprite( pos, Size + 20, Size + 20, GmodLib.Color( 255, 255, 255, 255 ) );
			}

			render.SetMaterial( Glow );
			render.DrawSprite( pos, GlowScale * Size * 3, GlowScale * Size * 3, GmodLib.Color( 255, 255, 255, 255 ) );
			render.DrawSprite( pos, GlowScale * Size * 5, GlowScale * Size * 5, GmodLib.Color( 240, 200, 120, 255 ) );

		}

		if ( ShouldDrawBeam )
		{
			render.SetMaterial( Sprite );
			render.DrawSprite( Target, Size, Size, GmodLib.Color( 255, 255, 255, 255 ) );
			render.DrawSprite( Target, Size + 20, Size + 20, GmodLib.Color( 255, 255, 255, 255 ) );
		}

		render.SetMaterial( Glow );
		render.DrawSprite( Target, GlowScale * Size * 2, GlowScale * Size * 2, GmodLib.Color( 255, 255, 255, 255 ) );
		render.DrawSprite( Target, GlowScale * Size * 4, GlowScale * Size * 4, GmodLib.Color( 240, 200, 120, 255 ) );
	}
}

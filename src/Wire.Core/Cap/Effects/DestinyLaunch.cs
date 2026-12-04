using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/destiny_launch.lua (Destiny Launch, Copyright (C) 2010 Madman07): the glow and smoke along the launch path of the Destiny shuttle.</summary>
public sealed class DestinyLaunch : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "destiny_launch", () => new DestinyLaunch() );

	Vec3 Start, Normal;
	double Size;
	WireColor Color;

	public override void Init( EffectData data )
	{
		Start = data.GetStart();
		Normal = data.GetNormal();
		Entity.SetRenderBoundsWS( Start, Start );

		Size = 20;

		var pos = data.GetOrigin();
		var e = data.GetEntity();
		var vel = Vector( 0, 0, 0 );
		if ( e != null && e.IsValid() )
		{
			vel = e.GetVelocity();
		}
		var color = data.GetAngles();
		Color = GmodLib.Color( 255, 200, 120 );
		if ( color != Angle( 0, 0, 0 ) )
		{
			Color = GmodLib.Color( color.P, color.Y, color.R );
		}
		var norm = data.GetNormal();
		var em = ParticleEmitter( pos );

		for ( var i = -5; i <= 16; i++ )
		{
			var pt2 = em.Add( "sprites/gmdm_pickups/light", pos + Normal * 5 * i );
			pt2.SetDieTime( 1 );
			pt2.SetStartAlpha( 15 );
			pt2.SetEndAlpha( 0 );
			pt2.SetStartSize( 40 );
			pt2.SetEndSize( 40 );
			pt2.SetColor( Color.R, Color.G, Color.B );
		}
		for ( var i = 17; i <= 25; i++ )
		{
			var pt2 = em.Add( "sprites/gmdm_pickups/light", pos + Normal * 5 * i );
			pt2.SetDieTime( 1 );
			pt2.SetStartAlpha( 15 - i * 0.6 );
			pt2.SetEndAlpha( 0 );
			pt2.SetStartSize( 40 );
			pt2.SetEndSize( 40 );
			pt2.SetColor( Color.R, Color.G, Color.B );
		}
		for ( var i = -2; i <= 15; i++ )
		{
			var pt = em.Add( "particles/smokey", pos + Normal * 10 * i );
			pt.SetDieTime( 5 );
			pt.SetStartAlpha( 20 );
			pt.SetStartSize( 20 );
			pt.SetEndSize( 20 );
			pt.SetRoll( 0 );
			pt.SetColor( 150, 150, 150 );

			var dynlight = DynamicLight( 0 );
			dynlight.Pos = pos + Normal * 25 * i;
			dynlight.Size = 300;
			dynlight.Decay = 300;
			dynlight.R = Color.R;
			dynlight.G = Color.G;
			dynlight.B = Color.B;
			dynlight.DieTime = CurTime() + 0.1;
		}

		//em:Finish();

	}

	public override bool Think() { return false; } // damn you madman with true it never remove it
	public override void Render() { }
}

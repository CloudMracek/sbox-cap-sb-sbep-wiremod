using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/unstable.lua: the unstable event horizon of an overloaded gate (pinch, glow, shockwave, ripple and the random Unstable_Zap bolts).</summary>
public sealed class Unstable : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end

	static readonly MaterialRef matRefract = Material( "refract_ring" );
	static readonly MaterialRef matPinch = Material( "particle/warp1_warp" );
	static readonly MaterialRef matRipple = Material( "particle/warp_ripple" );
	// local matLight = {}: matLight.one / matLight.two
	static readonly MaterialRef matLightOne = Material( "sprites/light_ignorez" );
	static MaterialRef matLightTwo = Material( " " );

	public static void Load( GmodWorld w )
	{
		matLightTwo = StarGate.MaterialFromVMT(
			"UnstableGlow",
			"""
			"UnLitGeneric"
			{
				"$basetexture"		"sprites/redglow2"
				"$spriteorientation" "vp_parallel"
				"$spriteorigin" "[ 0.50 0.50 ]"
				"$additive" 1
				"$ignorez" 1
				"$illumfactor" 8
				"$spriterendermode" 9
			}
			""" );

		// for _,mat in pairs(matLight) do
		foreach ( var mat in new[] { matLightOne, matLightTwo } )
		{
			mat.SetInt( "$spriterendermode", 9 );
			mat.SetInt( "$ignorez", 1 );
			mat.SetInt( "$illumfactor", 8 );
		}
		w.RegisterEffect( "unstable", () => new Unstable() );
	}

	Entity? EntityO;
	Entity? EntityG;
	Vec3 StartPos;
	Entity? EntityE;
	PixVis Visibilty = null!;
	double InitTime; // self.Init = CurTime() (renamed: it would hide the Init function)
	double Time;
	double Rel;
	Vec3? AimVector;

	public override void Init( EffectData data )
	{
		EntityO = data.GetEntity(); // Give the overloader that is firing
		if ( !IsValid( EntityO ) ) return;
		EntityG = EntityO!.GetNetworkedEntity( "remoteGate", (Entity?)null );
		StartPos = StarGate.GetEntityCentre( EntityG )!.Value;
		EntityE = StarGate.FindEntInsideSphere( StartPos, 10, "event_horizon" ).FirstOrDefault();
		Visibilty = util.GetPixelVisibleHandle();
		InitTime = CurTime();
		Time = InitTime;
		Rel = 0;
		AimVector = Vector( 0, 0, 0 );

		SpawnLightning();

		Entity.SetRenderBounds( Vector( 1, 1, 1 ) * -1000000, Vector( 1, 1, 1 ) * 1000000 );
	}

	public override bool Think()
	{
		if ( !( EntityG != null && EntityG.IsValid() ) ) return false; // return (nil)

		if ( Rel > 30 )
		{
			return false;
		}

		Time = CurTime();
		Rel = Time - InitTime;
		StartPos = StarGate.GetEntityCentre( EntityG )!.Value;
		AimVector = EntityG.GetForward();

		return true;
	}

	public void SpawnLightning()
	{
		var fx = new EffectData();
		fx.SetOrigin( StartPos );
		fx.SetStart( StarGate.ShieldTrace(
			StartPos,
			VectorRand().GetNormal() * 2000,
			new List<Entity?> { EntityG, EntityE }
		).HitPos );

		util.Effect( "Unstable_Zap", fx );

		timer.Simple( math.Rand( 0.7, 1.3 ), () => { SpawnLightning(); } ); // if self.SpawnLightning then ... (always true)
	}

	public override void Render()
	{
		if ( AimVector == null ) return;
		var ANGLE = AimVector.Value.Angle();
		var fw = ANGLE.Forward();
		var up = ANGLE.Up();
		var ri = ANGLE.Right();

		if ( util.PixelVisible( StartPos, Rel * 96, Visibilty ) > 0.1 )
		{
			render.SetMaterial( matPinch );
			matPinch.SetFloat( "$refractamount", Math.Sin( Rel / 2 ) * 0.2 );
			render.UpdateRefractTexture();
			render.DrawQuadEasy( StartPos + fw, fw, 200, 200 );
			render.DrawQuadEasy( StartPos - fw * 3, -1 * fw, 200, 200 );
			render.SetMaterial( matLightOne );
			render.DrawSprite( StartPos, Rel * 80, Rel * 96, Color( 255, 255, 255, 255 ) );
			render.SetMaterial( matLightTwo );
			render.DrawSprite( StartPos, Rel * 96, Rel * 48, Color( 255, 255, 255, 255 ) );
		}

		if ( Rel < 5 ) // The shockwave
		{
			var ringrad = Rel * 5000;
			render.SetMaterial( matRefract );
			matRefract.SetFloat( "$refractamount", 0.2 );
			render.UpdateRefractTexture();
			render.DrawSprite( StartPos, ringrad, ringrad, Color( 255, 255, 255, 255 ) );
		}

		if ( Rel > 27 )
		{
			var rel = Rel - 27;

			render.SetMaterial( matRipple );
			matRipple.SetFloat( "$refractamount", Math.Sin( rel * 2 ) * 0.16 );
			render.UpdateRefractTexture();
			render.DrawSprite( StartPos, rel * 490, rel * 490, Color( 255, 255, 255, rel * 85 ) );
		}
	}
}

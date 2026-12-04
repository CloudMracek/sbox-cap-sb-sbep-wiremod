using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/oneillbeam.lua (Energy Laser ONeill, Copyright (C) 2011 Madman07): the beam of the O'Neill's gate weapon, from the remote ring to the first thing it hits.</summary>
public sealed class Oneillbeam : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public static MaterialRef GlowMat = Material( "sprites/portalglow" );
	public static MaterialRef GlowMat2 = Material( "sprites/light_ignorez" );
	public static MaterialRef GlowMat3 = Material( " " );
	public static MaterialRef BeamMat = Material( "effects/laser_beam" );
	public static MaterialRef RefractBeam = Material( "models/shadertest/predator" );

	public static void Load( GmodWorld w )
	{
		GlowMat3 = StarGate.MaterialFromVMT(
			"ONeillBeamGlow",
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

		GlowMat2.SetInt( "$spriterendermode", 9 );
		GlowMat2.SetInt( "$ignorez", 1 );
		GlowMat2.SetInt( "$illumfactor", 7 );
		w.RegisterEffect( "oneillbeam", () => new Oneillbeam() );
	}

	Vec3 StartPos, AimVector;
	Entity? TargetEnt, Parent;
	double Length;
	bool Draw;
	TraceRes? StargateTrace;

	public override void Init( EffectData data )
	{
		StartPos = data.GetOrigin();
		TargetEnt = StarGate.FindEntInsideSphere( StartPos, 10, "ring_base_*" ).FirstOrDefault(); // Remote Gate
		Parent = data.GetEntity();
		StartPos = StarGate.GetEntityCentre( Parent )!.Value;
		Length = 256;
		if ( TargetEnt == null ) return; // the Lua indexes nil here (self.TargetEnt:GetUp()) and the effect errors out
		AimVector = TargetEnt.GetUp();
		Draw = false;

		Entity.SetRenderBounds( -1 * Vector( 1, 1, 1 ) * 100000000000, Vector( 1, 1, 1 ) * 100000000000 );
	}

	public override bool Think()
	{
		if ( !( IsValid( Parent ) && IsValid( TargetEnt ) ) ) return false;
		StartPos = StarGate.GetEntityCentre( TargetEnt )!.Value;
		AimVector = TargetEnt!.GetUp();
		StargateTrace = StarGate.Trace.New( StartPos + AimVector * 5, AimVector * 1000000000, new Entity?[] { Parent } ); // {self.Parent, self.Target}: self.Target is nil
		Draw = true;
		Entity.SetRenderBoundsWS( StartPos, StargateTrace.HitPos );
		return true;
	}

	public override void Render()
	{
		if ( Draw )
		{
			var texcoor = CurTime() * -7;
			render.SetMaterial( RefractBeam );
			render.DrawBeam( StartPos, StargateTrace!.HitPos, 75, texcoor, texcoor + Length / 256 );
			render.SetMaterial( BeamMat );
			render.DrawBeam( StartPos, StargateTrace.HitPos, 90, texcoor, texcoor + Length / 256 );
			render.DrawBeam( StartPos, StargateTrace.HitPos, 120, texcoor, texcoor + Length / 256, GmodLib.Color( 0, 0, 255, 150 ) );

			var pos = StartPos + AimVector * 4;
			if ( StarGate.LOSVector( EyePos(), pos, new Entity?[] { GetViewEntity(), Parent }, 10 ) )
			{
				render.SetMaterial( GlowMat2 );
				render.DrawQuadEasy( pos, AimVector, 900, 900 );
				render.SetMaterial( GlowMat3 );
				render.DrawQuadEasy( pos, AimVector, 1000, 1000, GmodLib.Color( 0, 0, 255, 150 ) );
			}

			pos = StargateTrace.HitPos - AimVector * 5;
			if ( StarGate.LOSVector( EyePos(), pos, new Entity?[] { GetViewEntity(), Parent }, 10 ) )
			{
				render.SetMaterial( GlowMat2 );
				render.DrawSprite( pos, 900, 900 );
				render.SetMaterial( GlowMat3 );
				render.DrawSprite( pos, 1000, 1000, GmodLib.Color( 0, 0, 255, 150 ) );
			}
		}
	}
}

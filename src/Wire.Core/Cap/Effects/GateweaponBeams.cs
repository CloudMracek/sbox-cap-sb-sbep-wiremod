using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/gateweapon_beams.lua: the inbound beam of the asuran gate weapon at the remote gate (glow, beams and the small beams from the emitters).</summary>
public sealed class GateweaponBeams : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	static readonly MaterialRef GlowMat = Material( "sprites/portalglow" );
	static readonly MaterialRef GlowMat2 = Material( "sprites/light_ignorez" );
	static MaterialRef GlowMat3 = Material( " " );

	static readonly MaterialRef BeamMat = Material( "effects/laser_beam" );
	static readonly MaterialRef RefractBeam = Material( "models/shadertest/predator" );

	public static void Load( GmodWorld w )
	{
		GlowMat3 = StarGate.MaterialFromVMT(
			"GateWeapGlowIn",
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
		w.RegisterEffect( "gateweapon_beams", () => new GateweaponBeams() );
	}

	// self.Parent.GetLocalGate / GetEmitterPos / GetSubBeamPos / GetInboundBeam are the methods of the asuran_gate_weapon
	Wire.Cap.Weapons.AsuranGateWeapon? Parent;
	Entity? EH;
	Entity? Beam;
	Vec3 MainStart;
	Vec3 EndPos;
	Vec3[]? SmallBeamStart;
	bool ShouldDrawBeam;
	double? GlowScale;
	double[]? Size;
	double Length;
	Vec3 AimVector;

	public override void Init( EffectData data )
	{
		var parent = data.GetEntity();
		// self.Parent.GetLocalGate==nil: only the asuran gate weapon has it
		Parent = parent as Wire.Cap.Weapons.AsuranGateWeapon;
		if ( !IsValid( Parent ) || Parent == null || !IsValid( Parent.GetLocalGate() ) ) return;
		EH = StarGate.FindEntInsideSphere( Parent.GetLocalGate()!.GetPos(), 10, "event_horizon" ).FirstOrDefault(); // Remote Gate
		if ( !IsValid( EH ) ) return;
		Beam = Parent.GetInboundBeam();
		Parent["BeamEffect"] = this;

		MainStart = Parent.GetEmitterPos();
		EndPos = StarGate.GetEntityCentre( EH )!.Value;

		SmallBeamStart = new[]
		{
			MainStart,
			MainStart,
			MainStart,
			MainStart,
		};

		ShouldDrawBeam = true;
		GlowScale = 0;
		Size = new double[] { 10, 40 };
		Length = 256;
		AimVector = EH!.GetForward();

		Entity.SetRenderBoundsWS( MainStart, EndPos );
	}

	public override bool Think()
	{
		if ( !IsValid( Parent ) ) return false;
		if ( GlowScale == null ) return false;
		if ( !IsValid( Beam ) )
		{
			ShouldDrawBeam = false;
		}
		if ( ShouldDrawBeam )
		{
			GlowScale = math.Clamp( GlowScale.Value + 0.03, 0, 1 );
		}
		else
		{
			GlowScale = math.Clamp( GlowScale.Value - 0.03, 0, 1 );
			if ( GlowScale < 0.04 ) { Remove(); }
		}

		if ( IsValid( Parent ) )
		{
			MainStart = Parent!.GetEmitterPos();
			SmallBeamStart = new[]
			{
				Parent.GetSubBeamPos( 1 ),
				Parent.GetSubBeamPos( 2 ),
				Parent.GetSubBeamPos( 3 ),
				Parent.GetSubBeamPos( 4 ),
			};
		}
		if ( IsValid( EH ) )
		{
			EndPos = StarGate.GetEntityCentre( EH )!.Value;
			AimVector = EH!.GetForward();
		}

		if ( StarGate.VisualsWeapons( "cl_asuran_dynlights" ) )
		{
			var dlight = DynamicLight( EntIndex() );
			dlight.Pos = EndPos;
			dlight.R = 255;
			dlight.G = 50;
			dlight.B = 50;
			dlight.Brightness = 5.47;
			dlight.Decay = 250;
			dlight.Size = 750;
			dlight.DieTime = CurTime() + 0.2;
		}

		Entity.SetRenderBoundsWS( MainStart, EndPos );
		return true;
	}

	public override void Render()
	{
		if ( !IsValid( Parent ) ) return; // return false
		var texcoor = CurTime() * -7;

		if ( ShouldDrawBeam )
		{
			render.SetMaterial( GlowMat );
			render.DrawSprite( MainStart, 200, 200, Color( 255, 50, 50, 255 ) );
			render.DrawSprite( MainStart, 150, 150, Color( 255, 255, 255, 255 ) );

			render.SetMaterial( RefractBeam );
			render.DrawBeam( MainStart, EndPos, 20, texcoor, texcoor + Length / 256 );
			render.SetMaterial( BeamMat );
			render.DrawBeam( MainStart, EndPos, 35, texcoor, texcoor + Length / 256 );
			render.DrawBeam( MainStart, EndPos, 50, texcoor, texcoor + Length / 256, Color( 255, 50, 50, 150 ) );

			var pos = EndPos + AimVector * 4;
			if ( StarGate.LOSVector( EyePos(), pos, new Entity?[] { GetViewEntity(), EH }, 10 ) )
			{
				render.SetMaterial( GlowMat2 );
				render.DrawQuadEasy( pos, AimVector, 400, 400 );
				render.SetMaterial( GlowMat3 );
				render.DrawQuadEasy( pos, AimVector, 450, 450 );
			}
		}

		if ( StarGate.LOSVector( EyePos(), MainStart, new Entity?[] { GetViewEntity() }, 10 ) )
		{
			render.SetMaterial( GlowMat2 );
			render.DrawSprite( MainStart, 25, 25, Color( 255, 50, 50, 255 ) );
			render.SetMaterial( GlowMat3 );
			render.DrawSprite( MainStart, 25, 25, Color( 255, 50, 50, 255 ) );
		}

		if ( StarGate.VisualsWeapons( "cl_asuran_laser" ) )
		{
			foreach ( var startbeam in SmallBeamStart! )
			{
				if ( ShouldDrawBeam )
				{
					render.SetMaterial( RefractBeam );
					render.DrawBeam( EndPos, startbeam, 5, texcoor, texcoor + Length / 256 );
					render.SetMaterial( BeamMat );
					render.DrawBeam( EndPos, startbeam, 10, texcoor, texcoor + Length / 256 );
					render.DrawBeam( EndPos, startbeam, 15, texcoor, texcoor + Length / 256, Color( 255, 50, 50, 150 ) );

					render.SetMaterial( GlowMat );
					render.DrawSprite( startbeam, 60, 60, Color( 255, 50, 50, 255 ) );
					render.DrawSprite( startbeam, 45, 45, Color( 255, 255, 255, 255 ) );
				}

				if ( StarGate.LOSVector( EyePos(), startbeam, new Entity?[] { GetViewEntity() }, 10 ) )
				{
					render.SetMaterial( GlowMat2 );
					render.DrawSprite( startbeam, 30, 30, Color( 255, 50, 50, 255 ) );
					render.SetMaterial( GlowMat3 );
					render.DrawSprite( startbeam, 30, 30, Color( 255, 50, 5, 255 ) ); // sic: the Lua has 05
				}
			}
		}
	}
}

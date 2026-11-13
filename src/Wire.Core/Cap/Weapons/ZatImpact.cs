using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>lua/effects/zat_impact.lua (Zat-Impact for GarrysMod10, Copyright (C) 2007 aVoN): the blue overlay on the hit prop, the sound and the light.</summary>
public sealed class ZatImpact : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end

	// The old Material can't use alpha-shading anymore. Seems to be a problem with the engine update and UnlitTwoTexture shaders
	//EFFECT.Material1 = Material("models/props_combine/portalball001_sheet");
	// This is a reduced shader - Does not look like exactly like the one before, but much much better than with no alpha shading
	public static readonly MaterialRef Material1 = StarGate.MaterialFromVMT(
		"ZatFineOverlay",
		"""
		"UnLitGeneric"
		{
			"$basetexture" "models/props_combine/portalball001b_sheet"
		 	"$model" 1
			"$nocull" "1"
			"$additive" "1"

			"Proxies"
			{
				"TextureScroll"
				{
					"texturescrollvar" "$basetexturetransform"
					"texturescrollrate" -.2
					"texturescrollangle" 60
				}
			}
		}
		""" );
	public static MaterialRef Material2 = Material( " " );

	public static void Load( GmodWorld w )
	{
		Material2 = StarGate.MaterialCopy( "ZatHit", "models/alyx/emptool_glow" );
		w.RegisterEffect( "zat_impact", () => new ZatImpact() );
	}

	double LifeTime;
	WireColor Color;
	double Scale;
	Entity? Target;
	double Created;
	bool draw;

	//################### Init @aVoN
	public override void Init( EffectData data )
	{
		LifeTime = 1.5;
		var pos = data.GetOrigin();
		var p = LocalPlayer();
		var lastHitPos = p["LastZatHitPos"] as Vec3? ?? new Vec3( 0, 0, 0 );
		var lastSound = p["LastZatSound"] as double? ?? 0;
		if ( ( lastHitPos - pos ).Length > 200 || lastSound + LifeTime < CurTime() )
		{
			sound.Play( "zat/zat_hit.mp3", pos, 90, math.random( 90, 110 ) );
			p["LastZatHitPos"] = pos;
			p["LastZatSound"] = CurTime();
		}
		// ######################## Dynamic light
		if ( StarGate.VisualsWeapons( "cl_zat_dynlights" ) )
		{
			var dynlight = DynamicLight( 0 );
			dynlight.Pos = data.GetOrigin();
			dynlight.Size = 400;
			dynlight.Decay = 300;
			dynlight.R = 40;
			dynlight.G = 142;
			dynlight.B = 255;
			dynlight.DieTime = CurTime() + LifeTime + 3;
		}
		if ( !StarGate.VisualsWeapons( "cl_zat_hiteffect" ) ) return;
		var e = data.GetEntity();
		// The way I'm using the effect does not work on any ragdoll-related stuff like NPCs,Players or Ragdolls. And NO, I don't know a solution
		if ( !IsValid( e ) || e!.IsPlayer() || e.IsNPC() || e.GetClass() == "prop_ragdoll" ) return;
		var mdl = e.GetModel();
		if ( mdl == "" || mdl == "models/error.mdl" ) return;
		Entity.SetModel( mdl );
		Entity.SetAngles( e.GetAngles() );
		Entity.SetPos( e.GetPos() );
		Entity.SetParent( e );
		Color = e.GetColor();
		Scale = math.Clamp( 40 / data.GetScale(), 0.03, 1 );
		Color = Color with { A = 255 * Scale };
		Target = e;
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
		Entity.SetColor( Color );
		Created = CurTime();
		draw = true;
	}

	//################### Render the tracer @aVoN
	public override void Render()
	{
		if ( !( Target != null && Target.IsValid() ) ) draw = false;
		if ( !draw || Created + LifeTime < CurTime() ) return;
		var multiply = Scale * ( Created + LifeTime - CurTime() ) / LifeTime;
		Color = Color with { A = 255 * multiply };
		Entity.SetColor( Color );
		// Draw first mat overlay
		render.MaterialOverride( Material1 );
		Entity.DrawModel();
		//if(not self.Target.Dissolve) then -- Reactivated. This has been added because the disintegration effect made it flickering for no reason. Solution was to remove alpha fading in the disint. effect
		// Second materail overlay
		render.MaterialOverride( Material2 );
		Entity.DrawModel();
		//end
		// Undo overlay
		render.MaterialOverride( null );
	}

	//################### Think @aVoN
	public override bool Think()
	{
		return draw && Created + LifeTime > CurTime();
	}
}

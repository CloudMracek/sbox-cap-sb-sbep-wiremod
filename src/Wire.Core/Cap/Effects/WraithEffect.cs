using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/wraith_effect.lua (Wraith bomb effect based on Zat-Impact for GarrysMod10, Copyright (C) 2007 aVoN, assassin21): the overlay on the hit prop.</summary>
public sealed class WraithEffect : EffectBase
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
		w.RegisterEffect( "wraith_effect", () => new WraithEffect() );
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
		LifeTime = 2;
		var pos = data.GetOrigin();
		var p = LocalPlayer();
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

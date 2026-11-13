using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>lua/effects/zat_disintegrate.lua (Zat-Disintegrate for GarrysMod10, Copyright (C) 2007 aVoN): the refracting, fading model of a disintegrated prop.</summary>
public sealed class ZatDisintegrate : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialCopy==nil) then return end
	public static MaterialRef Material = GmodLib.Material( " " );

	public static void Load( GmodWorld w )
	{
		Material = StarGate.MaterialCopy( "ZatDisintegrate", "models/shadertest/predator" );
		w.RegisterEffect( "zat_disintegrate", () => new ZatDisintegrate() );
	}

	bool NoShader, DissolveEffect, draw;
	WireColor Color;
	Entity? Target;
	double Created, LifeTime;

	//################### Init @aVoN
	public override void Init( EffectData data )
	{
		var e = data.GetEntity();
		if ( !IsValid( e ) ) return;
		var mdl = e!.GetModel();
		if ( mdl == "" || mdl == "models/error.mdl" ) return;
		if ( e.GetClass() == "prop_ragdoll" ) NoShader = true;
		Entity.SetModel( mdl );
		Entity.SetAngles( e.GetAngles() );
		Entity.SetPos( e.GetPos() );
		Entity.SetParent( e );
		Color = e.GetColor();
		Color = Color with { A = 255 };
		Target = e;
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
		//e:SetKeyValue("rendermode",2); -- Seems to throw errrors when a SENT
		Entity.SetColor( Color );
		Created = CurTime();
		LifeTime = data.GetScale();
		DissolveEffect = StarGate.VisualsWeapons( "cl_zat_dissolveeffect" );
		e["Dissolve"] = true; // Tell the hit effect to stop drawing one material overlay
		draw = true;
	}

	//################### Think @aVoN
	public override bool Think()
	{
		return draw && Created + LifeTime > CurTime();
	}

	//################### Render the model and make it invisible/fading @aVoN
	public override void Render()
	{
		if ( !draw || Created + LifeTime < CurTime() ) return;
		var multiply = ( Created + LifeTime - CurTime() ) / LifeTime;
		Color = Color with { A = 255 * multiply };
		if ( NoShader )
		{
			if ( Target!.IsValid() )
				Target.SetColor( Color );
		}
		else
		{
			// Needs to be deactivated or it will make the shot flickering ugly! Look for more in zat_hit
			//self.Entity:SetColor(self.Color);
			//self.Entity:DrawModel();
			if ( DissolveEffect )
			{
				Material.SetFloat( "$refractamount", multiply );
				render.UpdateScreenEffectTexture();
				render.MaterialOverride( Material );
				Entity.DrawModel();
				render.MaterialOverride( null );
			}
		}
	}
}

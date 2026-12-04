using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/eventhorizon_stabilize.lua (Event Horizon Stabilize Effect for GarrysMod10, Copyright (C) 2007 aVoN): the fade of the horizon while it stabilizes.</summary>
public sealed class EventhorizonStabilize : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "eventhorizon_stabilize", () => new EventhorizonStabilize() );

	MaterialRef Material1 = Material( "zup/stargate/eventhorizon_establish" ); // EFFECT.Material

	double LifeTime, FadeTime, Spawned, LastMul;
	Entity? Parent;
	bool Draw, Main;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		if ( !StarGate.VisualsMisc( "cl_stargate_effects", true ) ) return;
		var e = data.GetEntity();
		if ( !( e != null && e.IsValid() ) ) return;
		var mdl = e.GetModel();
		if ( !( mdl != null && mdl != "" && mdl != "models/error.mdl" ) ) return; // Stops crashing ppl
		if ( Material1.GetName() == "___error" ) return; // Also fixed ppl crashing
		Entity.SetModel( mdl );
		Entity.SetPos( data.GetOrigin() );
		Entity.SetAngles( e.GetAngles() );
		Entity.SetParent( e );
		LifeTime = data.GetScale(); // How long does the effect last?
		FadeTime = math.Clamp( 0.7, 0, LifeTime ); // How long does the effect need to fade out?
		Spawned = CurTime();
		LastMul = 0;
		Parent = e;
		SetRenderBounds( Vector( 1, 1, 1 ) * -1024, Vector( 1, 1, 1 ) * 1024 );
		Draw = true;
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
		Main = util.tobool( data.GetRadius() );
		if ( Main )
		{
			e["CurrentHorizonEffect"] = Entity;
		}
		else
		{
			e["CurrentHorizonEffect2"] = Entity;
		}
	}

	//################# Think @aVoN
	public override bool Think()
	{
		var valid = Draw && ( Spawned + LifeTime ) > CurTime();
		if ( !valid && IsValid( Parent ) && Parent is Wire.Cap.Horizon.EventHorizonCl h && Main )
		{
			h.SetAlpha( 255 ); // May fix that bug where the EH gets opened and stays "half invisible"
			//self.Parent.AllowBacksideDrawing = true; -- This tells the "EH-Backside" only to draw at 150
		}
		return valid;
	}

	//################# Render @aVoN
	public override void Render()
	{
		if ( Draw && !( Parent != null && Parent.IsValid() && ( Main && Parent["CurrentHorizonEffect"] == Entity || !Main && Parent["CurrentHorizonEffect2"] == Entity ) ) )
		{
			Draw = false;
			return;
		}
		if ( !Draw ) return; // Stops crashing ppl

		if ( Material1.GetName() != "zup/stargate/eventhorizon_establish" )
		{
			Material1 = Material( "zup/stargate/eventhorizon_establish" );
		}

		double mul = 1;
		var diff = LifeTime - FadeTime;
		if ( diff + Spawned < CurTime() )
		{
			mul = 1 - math.Clamp( ( CurTime() - ( Spawned + diff ) ) / FadeTime, 0, 1 );
		}
		// Start the horizon's ripple effect
		if ( Main && LastMul > mul )
		{
			Parent!["DrawRipple"] = true;
		}
		LastMul = mul;

		Entity.SetColor( GmodLib.Color( 255, 255, 255, mul * 130 ) );
		// This is a workaround. It will regulated the alpha of the EH to go "down" to it's "Maximum Limit". So from the front it stays at 255, but from the back it will go down from 255 to 150 slowly so it doesnt look so sloppy from behind
		if ( Main && IsValid( Parent ) && Parent is Wire.Cap.Horizon.EventHorizonCl h )
		{
			h.SetAlpha( math.Clamp( mul * 350, 150, 255 ), true );
		}
		render.MaterialOverride( Material1 );
		Entity.DrawModel();
		render.MaterialOverride( null ); // render.MaterialOverride(0)
	}
}

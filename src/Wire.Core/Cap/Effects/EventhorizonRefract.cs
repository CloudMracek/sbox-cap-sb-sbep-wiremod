using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/eventhorizon_refract.lua (Event Horizon Refract Effect for GarrysMod10, Copyright (C) 2007 aVoN): the optional refracting ripple of the event horizon.</summary>
public sealed class EventhorizonRefract : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "eventhorizon_refract", () => new EventhorizonRefract() );

	// WHY I ADDED THIS.
	// Well some people dislike the event horizon beeing non-refractable. But I added this for purpose due to several problems I got with refract (aka. Clipping Bugs).
	// So people can turn on this now clientside if they wish to.
	// And the othere reason, why this is in effect form is, the SENT needs to have ENT.RenderGroup = RENDERGROUP_OPAQUE enabled, or it will also do a clipping bug.
	// Now, the effect is the only thing which can start clipping but not the event horizon. Further more, you can turn off the event horizon's refract so nobody is losing anything

	MaterialRef Material1 = Material( "zup/stargate/effect_03" ); // EFFECT.Material

	double Created, Delay, Refract;
	double? Started;
	Entity? Parent;
	bool Draw, OneTimeActivated;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		if ( !StarGate.VisualsMisc( "cl_stargate_ripple" ) ) return;
		var e = data.GetEntity();
		if ( !( e != null && e.IsValid() ) ) return;
		var mdl = e.GetModel();
		if ( !( mdl != null && mdl != "" && mdl != "models/error.mdl" ) ) return; // Stops crashing ppl
		if ( Material1.GetName() == "___error" ) return; // Also fixed ppl crashing
		Entity.SetModel( mdl );
		Entity.SetPos( e.GetPos() );
		Entity.SetAngles( e.GetAngles() );
		Entity.SetParent( e );
		Created = CurTime();
		Delay = 0.6;
		Refract = 0;
		Parent = e;
		Draw = true;
		OneTimeActivated = false;
		SetRenderBounds( Vector( 1, 1, 1 ) * -1024, Vector( 1, 1, 1 ) * 1024 );
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
	}

	//################# Think @aVoN
	public override bool Think() { return Draw; }

	//################# Render @aVoN
	public override void Render()
	{
		if ( Draw && !IsValid( Parent ) )
		{
			Draw = false;
			return;
		}
		if ( !Draw ) return; // Stops crashing ppl
		if ( Lua.Truthy( Parent!["DrawRipple"] ) ) // Controlled by the other effects like "opening" and "closing"
		{
			if ( Parent is Wire.Cap.Horizon.EventHorizonCl h && h.AllowBacksideDrawing )
			{
				h.SetAlpha( 255 ); // Fix up that the EH disappears sometimes
			}
			var dx = render.GetDXLevel();
			if ( dx >= 80 )
			{
				double multiplier = 1;
				if ( dx == 80 || dx == 81 ) multiplier = 0.2; // Fix for DX8 users, because there, the shader looks ugly
				// Fade in the effect
				if ( Refract < 1 )
				{
					Started = Started ?? CurTime();
					Refract = math.Clamp( ( CurTime() - Started.Value ) / Delay, 0, 1 );
				}
				var dist = ( Entity.GetPos() - LocalPlayer().GetPos() ).Length;
				Material1.SetFloat( "$refractamount", multiplier * Refract * 0.01 * math.Clamp( 500 / dist, 1, 5 ) );
				render.UpdateScreenEffectTexture(); // Necessary for shaders or they can't get drawn (like the refract)
				render.UpdateRefractTexture(); // Fixes issues with RTCam on the event horizon
				render.MaterialOverride( Material1 );
				Entity.DrawModel();
				render.MaterialOverride( null ); // render.MaterialOverride(0)
				OneTimeActivated = true;
			}
		}
		else if ( Parent!["DrawRipple"] == null )
		{
			// Well, the effect which initilize the ripple havent done this because we actually weren't in their FieldOfView- So do workaround here (Nobody will mention this, trust me)
			if ( !OneTimeActivated && Created + 2 < CurTime() )
			{
				OneTimeActivated = true; // Don't do this activation twice
				Parent["DrawRipple"] = true;
				Refract = 1; // Start with instant ripple!
			}
		}
	}
}

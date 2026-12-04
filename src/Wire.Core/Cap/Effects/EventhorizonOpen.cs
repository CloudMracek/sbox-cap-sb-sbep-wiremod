using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/eventhorizon_open.lua (Event Horizon Open Effect for GarrysMod10, Copyright (C) 2007 aVoN): the white fade and the reversed collapse animation when the horizon opens.</summary>
public sealed class EventhorizonOpen : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "eventhorizon_open", () => new EventhorizonOpen() );

	MaterialRef Material1 = Material( "zup/stargate/eventhorizon_establish" ); // EFFECT.Material
	// Taken from the collapse effect. Looks also cool on opening sequence
	MaterialRef Collapse = Material( "zup/stargate/eh_closing" ); // Thanks to flyboi who sent me this good material! (We will play it reversed!)

	double Angle, LifeTime, Delay, EffDelay, Spawned, FrameRate, FrameEnd, Size;
	double? StartedCollapse;
	Entity? Parent;
	bool Draw;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		if ( !StarGate.VisualsMisc( "cl_stargate_effects", true ) ) return;
		var e = data.GetEntity();
		if ( !( e != null && e.IsValid() ) ) return;
		var mdl = e.GetModel();
		if ( !( mdl != null && mdl != "" && mdl != "models/error.mdl" ) ) return; // Stops crashing ppl
		if ( Material1.GetName() == "___error" ) return; // Also fixed ppl crashing
		if ( Collapse.GetName() == "___error" ) return; // Also fixed ppl crashing
		Angle = math.Rand( -20, 20 ); // Random angle for the collapse effect
		Entity.SetModel( mdl );
		Entity.SetPos( e.GetPos() );
		Entity.SetAngles( e.GetAngles() );
		Entity.SetParent( e );
		LifeTime = data.GetScale(); // How long does the effect last?
		Entity.SetColor( GmodLib.Color( 255, 255, 255, 1 ) ); // Make us nearly invisible (but not completely or it wont be drawn!)

		var g = math.Round( data.GetRadius() );
		Delay = 0.5;
		EffDelay = 0.16;
		if ( g == 1 )
		{
			Delay = 1.26;
			EffDelay = 0.76;
		}
		Spawned = CurTime();
		Parent = e;
		e["CurrentHorizonEffect"] = Entity;
		FrameRate = 25; // This is for the collapse effect
		FrameEnd = 17; // The last frame of the animated texture above
		Size = e.BoundingRadius() * 1.4; // The "Collapse's" size
		SetRenderBounds( Vector( 1, 1, 1 ) * -1024, Vector( 1, 1, 1 ) * 1024 );
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
		Draw = true;
	}

	//################# Think @aVoN
	public override bool Think() { return Draw && ( Spawned + LifeTime ) > CurTime(); }

	//################# Render @aVoN
	public override void Render()
	{
		if ( Draw && !( Parent != null && Parent.IsValid() && Parent["CurrentHorizonEffect"] == Entity ) )
		{
			Draw = false;
			return;
		}
		if ( !Draw ) return; // Stops crashing ppl
		//if(CurTime()-self.Spawned < self.Delay/3) then return end;

		// test fix for client crash
		if ( Collapse.GetName() != "zup/stargate/eh_closing" )
		{
			Collapse = Material( "zup/stargate/eh_closing" );
		}
		if ( Material1.GetName() != "zup/stargate/eventhorizon_establish" )
		{
			Material1 = Material( "zup/stargate/eventhorizon_establish" );
		}

		StartedCollapse = StartedCollapse ?? CurTime() + EffDelay;
		var frame = Math.Floor( ( CurTime() - StartedCollapse.Value ) * FrameRate );
		var frm = FrameEnd - frame; // fix for crash
		if ( frame <= FrameEnd && Collapse.GetName() == "zup/stargate/eh_closing" && frm >= 0 && frm <= 17 )
		{
			var pos = Entity.GetPos();
			var normal = Entity.GetForward();
			// Took me 3 hours to figure out how to manually animate a texture. Well, that's the solution
			Collapse.SetInt( "$frame", (int)( FrameEnd - frame ) );
			render.SetMaterial( Collapse );
			render.DrawQuadEasy( pos, normal, Size, Size, GmodLib.Color( 255, 255, 255, 255 ), Angle ); // Draw from the front
			render.DrawQuadEasy( pos, -1 * normal, Size, Size, GmodLib.Color( 255, 255, 255, 255 ), -1 * Angle ); // Draw from the back
		}
		if ( CurTime() - Spawned < Delay ) return;
		//IT MUST NEVER BE 0 OR IT WILL INSTANTLY STOP DRAWING! I HATE VALVE (or maybe garry?) IMPLEMENTING THIS SHIT! (maybe added for resource saving? who KNOWs!)
		var mul = math.Clamp( ( CurTime() - Spawned - Delay ) / ( LifeTime - Delay ), 0, 1 );
		if ( mul > 0 )
		{
			Entity.SetColor( GmodLib.Color( 255, 255, 255, math.Clamp( mul * 130, 1, 130 ) ) );
			render.MaterialOverride( Material1 );
			Entity.DrawModel();
			render.MaterialOverride( null ); // render.MaterialOverride(0)
			// Not cutting this down somewhere makes the following effects UGLY white. Don't ask em why.
			/*if(mul < 0.8) then
				if(self.Parent and self.Parent:IsValid()) then
					self.Parent:SetAlpha(math.Clamp(mul*50,1,100));
				end
			end */
			// don't know what this should do, but in gmod13 it create bug
		}
	}
}

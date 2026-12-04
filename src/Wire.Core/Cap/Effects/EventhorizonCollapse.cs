using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/eventhorizon_collapse.lua (Event Horizon Collapse Effect for GarrysMod10, Copyright (C) 2007 aVoN): the white fade and the closing animation when the horizon collapses.</summary>
public sealed class EventhorizonCollapse : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "eventhorizon_collapse", () => new EventhorizonCollapse() );

	MaterialRef Material1 = Material( "zup/stargate/eventhorizon_establish" ); // Normal "white" overlay
	MaterialRef Collapse = Material( "zup/stargate/eh_closing" ); // Thanks to flyboi who sent me this good material!

	double Angle, FrameRate, FrameEnd, LifeTime, Spawned, LastMul, Size;
	double? StartedCollapse;
	Entity? Parent;
	bool? Draw; // true, false or nil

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
		Angle = math.Rand( -20, 20 );
		Entity.SetModel( mdl );
		Entity.SetPos( e.GetPos() );
		Entity.SetAngles( e.GetAngles() );
		Entity.SetParent( e );
		Entity.SetColor( GmodLib.Color( 255, 255, 255, 1 ) );
		//################# For hhe collapse effect
		FrameRate = 25; // This is for the collapse effect
		FrameEnd = 17; // The last frame of the animated texture above
		LifeTime = 3.3;
		Spawned = CurTime();
		Parent = e;
		LastMul = 0;
		Size = e.BoundingRadius() * 1.4; // The "Collapse's" size
		SetRenderBounds( Vector( 1, 1, 1 ) * -1024, Vector( 1, 1, 1 ) * 1024 );
		e["CurrentHorizonEffect"] = Entity;
		Draw = true;
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
	}

	//################# Think @aVoN
	public override bool Think()
	{
		if ( !( Draw == true && ( Spawned + LifeTime ) > CurTime() ) )
		{
			if ( IsValid( Parent ) )
			{
				Parent!.SetNoDraw( true ); // Stop drawing the EH if the animation exited (but maybe the Render hook hasnt been run)
			}
			return false;
		}
		return true;
	}

	//################# Render @aVoN
	public override void Render()
	{
		if ( !( Parent != null && Parent.IsValid() && Parent["CurrentHorizonEffect"] == Entity ) )
		{
			Draw = null;
			return;
		}
		if ( Draw != true ) return; // Stops crashing ppl

		// test fix for client crash
		if ( Collapse.GetName() != "zup/stargate/eh_closing" )
		{
			Collapse = Material( "zup/stargate/eh_closing" );
		}
		if ( Material1.GetName() != "zup/stargate/eventhorizon_establish" )
		{
			Material1 = Material( "zup/stargate/eventhorizon_establish" );
		}

		if ( Parent is Wire.Cap.Horizon.EventHorizonCl h ) h.AllowBacksideDrawing = false; else Parent["AllowBacksideDrawing"] = null; // Disable backside drawing! (self.Parent.AllowBacksideDrawing = nil)
		var mul = math.sin( math.pi * ( CurTime() - Spawned ) / LifeTime );
		if ( mul > 0 )
		{
			double pow = 10;
			if ( LastMul > mul || StartedCollapse != null )
			{
				Parent["DrawRipple"] = false; // stop ripple effect if enabled before
				Parent.SetNoDraw( true );
				pow = 70; // Makes it much much faster disappear than it appeared!
				// Lets start the real "collapse effect". The other is only the white fade
				// Really big thank's to flyboi who sent me this cool material:
				StartedCollapse = StartedCollapse ?? CurTime();
				var frame = Math.Floor( ( CurTime() - StartedCollapse.Value ) * FrameRate );
				if ( frame <= FrameEnd && Collapse.GetName() == "zup/stargate/eh_closing" && frame >= 0 && frame <= 17 )
				{
					( Parent as Wire.Cap.Horizon.EventHorizonCl )?.SetAlpha( 1 ); // If we are drawing the closing animation: Make the EH at low alpha!
					Entity.SetColor( GmodLib.Color( 255, 255, 255, 255 ) );
					var pos = Entity.GetPos();
					var normal = Entity.GetForward();
					// Took me 3 hours to figure out how to manually animate a texture. Well, that's the solution
					Collapse.SetInt( "$frame", (int)frame );
					render.SetMaterial( Collapse );
					render.DrawQuadEasy( pos, normal, Size, Size, GmodLib.Color( 255, 255, 255, 255 ), Angle ); // Draw from the front
					render.DrawQuadEasy( pos, -1 * normal, Size, Size, GmodLib.Color( 255, 255, 255, 255 ), -1 * Angle ); // Draw from the back
					render.MaterialOverride( null );
				}
				else
				{
					Parent.SetNoDraw( true );
					Draw = false;
					return;
				}
			}
			else
			{
				if ( IsValid( Parent ) )
				{
					( Parent as Wire.Cap.Horizon.EventHorizonCl )?.SetAlpha( math.Clamp( 255 * Math.Pow( 1 - Math.Pow( mul, pow ), 0.4 ), 1, 255 ) );
				}
				Entity.SetColor( GmodLib.Color( 185, 185, 205, math.Clamp( Math.Pow( mul, pow ) * 255, 1, 255 ) ) );
				render.MaterialOverride( Material1 );
				Entity.DrawModel();
				render.MaterialOverride( null );
			}
			LastMul = mul;
		}
	}
}

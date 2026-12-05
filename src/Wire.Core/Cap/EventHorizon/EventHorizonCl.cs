using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Horizon;

/*
	Eventhorizon SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/entities/event_horizon/cl_init.lua).
*/

/// <summary>lua/entities/event_horizon/cl_init.lua, registered as "event_horizon#cl".</summary>
public sealed class EventHorizonCl : EventHorizonShared
{
	// include("shared.lua"); include("modules/bullets.lua"); include("modules/collision.lua");  (EventHorizonShared, the base class / EventHorizonCollision)

	/// <summary>ENT.RenderGroup: This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!</summary>
	public int RenderGroup = RENDERGROUP_BOTH;
	public string PrintName = "";

	public EventHorizonCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			PrintName = SGLanguage.GetMessage( "event_horizon" );
			language.Add( "event_horizon", SGLanguage.GetMessage( "event_horizon" ) );
		}
	}

	public static void Register( GmodWorld w ) { }

	public Entity? Target;
	public double Brightness, NextLight;
	public double? MaxAlpha;
	public bool AllowBacksideDrawing;

	//################# Think @aVoN
	public override bool Think()
	{
		//###### Update the clientside self.Target (Necessary for the ENT:GetTeleportedVector function, if used clientside)
		Target = GetNetworkedEntity( "Target" ) ?? this;
		//###### Clientside lights, yeah! Can be toggled by clients this causes much less lag when deactivated. Method below is from Catdaemon's harvester
		if ( !StarGate.VisualsMisc( "cl_stargate_dynlights" ) ) return false;
		if ( !GetNWBool( "activate_lights", false ) ) return false;
		Brightness = math.Clamp( Brightness + FrameTime() * 10, 0, 1 ); // Make the light fade in!
		if ( NextLight < CurTime() ) // Fixes a crashing bug, which spawns more and more lights all over the time until the clientside "overflowed blubb" message appears
		{
			NextLight = CurTime() + 0.001;
			var dlight = DynamicLight( EntIndex() );
			if ( dlight != null )
			{
				dlight.Pos = GetPos() + GetForward() * 50;
				if ( GetNWBool( "LightCustom", false ) )
				{
					var col = GetColor(); //GetNWVector("LightColor")
					dlight.r = col.R * 0.3;
					dlight.g = col.G * 0.3;
					dlight.b = col.B * 0.3;
				}
				else if ( GetNWBool( "LightSync", false ) )
				{
					var r = GetNWVector( "LightColR" );
					var rand = math.random( r.X, r.Y );
					dlight.r = rand;
					dlight.g = rand;
					dlight.b = rand;
				}
				else
				{
					Vec3 r = GetNWVector( "LightColR" ), g = GetNWVector( "LightColG" ), b = GetNWVector( "LightColB" );
					dlight.r = math.random( r.X, r.Y );
					dlight.g = math.random( g.X, g.Y );
					dlight.b = math.random( b.X, b.Y );
				}
				dlight.Brightness = Brightness;
				dlight.Decay = math.random( 300, 350 );
				dlight.Size = math.random( 700, 750 );
				dlight.DieTime = CurTime() + 1;
			}
		}
		return false;
	}

	//################# Draw (for the EH being translucent from behind) @aVoN
	public override void Draw()
	{
		DrawModel(); // self.BaseClass.Draw(self)
		var alpha = GetColor().A;
		//if((LocalPlayer():GetShootPos()-self.Entity:GetPos()):DotProduct(self.Entity:GetForward()) < 0) then -- Behind
		if ( ( Gmod.Gmod.EyePos() - GetPos() ).Dot( GetForward() ) < 0 )
		{
			alpha = (int)math.Clamp( alpha, 1, 150 );
			// We are looking from behind on the gate
		}
		else if ( alpha == 150 )
		{
			alpha = 255;
		}
		MaxAlpha = alpha;
		var color = GetColor();
		// Just set the alpha if we aren't initializing it, or it will look ugly from behind
		if ( !AllowBacksideDrawing )
		{
			if ( GetNWBool( "AllowBacksideDrawing", false ) )
			{
				color = color with { A = 255 };
				SetColor( color ); // fix for invisible eh
			}
			AllowBacksideDrawing = GetNWBool( "AllowBacksideDrawing", false );
		}
		if ( AllowBacksideDrawing ) // This is getting set by the "eventhorizon_stabilize" effect
		{
			color = color with { A = alpha }; //math.Clamp(alpha,0,color.a)
			SetColor( color );
		}
	}

	//################# Sets the alpha of the gate and  @aVoN
	public void SetAlpha( double? alpha, bool min = false )
	{
		var col = GetColor();
		if ( min )
		{
			SetColor( Color( col.R, col.G, col.B, math.Clamp( alpha ?? 1, MaxAlpha ?? 1, 255 ) ) );
		}
		else
		{
			SetColor( Color( col.R, col.G, col.B, math.Clamp( alpha ?? 1, 1, MaxAlpha ?? 255 ) ) );
		}
	}

	//################# Draw teleport effect when entering/exiting the gate (somewhat inspired from catdaemon's Rings, LOL) @aVoN & Catdaemon

	static double? started; // When did we started the effect?

	static readonly Dictionary<int, MaterialRef> mat_Overlay = new();
	static readonly string[] mats = { "effects/tp_eyefx/3tpeyefx_.vtf", "effects/tp_eyefx/2tpeyefx_.vtf", "effects/tp_eyefx/tpeyefx_.vtf" };

	/// <summary>The file level of cl_init.lua: the CalcView / HUDPaint hooks and the usermessage hooks.</summary>
	public static void Register()
	{
		if ( FileExists( "materials/VGUI/weapons/event_horizon_killicon.vmt" ) )
		{
			killicon.Add( "event_horizon", "VGUI/weapons/event_horizon_killicon", Color( 255, 255, 255 ) );
		}

		//################# FOV changing @aVoN
		hook.Add( "CalcView", "StarGate.CalcView.TeleportEffect",
			a =>
			{
				var pos = (Vec3)a[1]!; var ang = (Ang)a[2]!; var fov = Convert.ToDouble( a[3] );
				if ( started == null ) return null;
				var time = CurTime() - started.Value;
				var mul = 1 + Math.Cos( math.Clamp( time, 0, 1 ) * 2 * Math.PI ) * 0.2; // Will do the job in 1/4 second
				if ( mul < 1 || time > 0.25 )
				{
					started = null;
					return null;
				}
				return new CalcViewTable { origin = pos, angles = ang, fov = fov * mul };
			}
		);

		//################# White flash @aVoN
		//local Material1 = StarGate.MaterialCopy("StargateEnterBlur","bluredges");
		//local Material2 = StarGate.MaterialCopy("StargateEnterFizzle","effects/tp_eyefx/tpeye3");
		hook.Add( "HUDPaint", "StarGate.HUDPaint.TeleportEffect",
			a =>
			{
				if ( started == null ) return null;
				var time = CurTime() - started.Value;
				var mul = Math.Cos( math.Clamp( time, 0, 1 ) * 2 * Math.PI ); // Will do the job in 1/4 second
				if ( mul < 0 || time > 0.25 )
				{
					started = null;
					return null;
				}
				surface.SetDrawColor( 255, 255, 255, mul * 255 );
				surface.DrawRect( 0, 0, ScrW(), ScrH() );
				return null;
			}
		);

		//################# Start the FOV changed @aVoN
		usermessage.Hook( "StarGate.CalcView.TeleportEffectStart",
			um =>
			{
				started = CurTime();
			}
		);

		//########### All this handle's model clipping @RononDex
		usermessage.Hook( "StarGate.EventHorizon.ClipStart", um =>
		{
			var dir = um.ReadShort();
			var e = um.ReadEntity();
			var target = um.ReadEntity();
			if ( !( IsValid( e ) && IsValid( target ) ) ) return;
			var norm = target!.GetForward() * dir;
			e!["dir"] = (double)dir;
			e.SetRenderClipPlaneEnabled( true );
			e.SetRenderClipPlane( norm, norm.Dot( target.GetPos() ) );
		} );

		usermessage.Hook( "StarGate.EventHorizon.ClipStop", um =>
		{
			var e = um.ReadEntity();
			if ( !IsValid( e ) ) return;
			e!["dir"] = null;
			e.SetRenderClipPlaneEnabled( false );
		} );

		usermessage.Hook( "StarGate.EventHorizon.PlayerKill", um =>
		{
			var e = um.ReadEntity();
			if ( !IsValid( e ) ) return;
			GAMEMODE.AddDeathNotice( "#event_horizon", -1, "event_horizon", e!.Name(), e.Team() );
		} );

		usermessage.Hook( "StarGate.EventHorizon.SecretStart", um =>
		{
			started = CurTime();
			var e = LocalPlayer();
			e.EmitSound( "stargate/travel.mp3" );
			var rnd = math.random( 1, 3 );
			hook.Add( "EntityEmitSound", "Stargate.EH.Secret", _ => false );
			hook.Add( "PlayerBindPress", "Stargate.EH.Secret", _ => true );
			//timer.Create("Stargate.EH.Secret",0.1,1,function()
			hook.Add( "PostRender", "Stargate.EH.Secret", _ =>
			{
				if ( !mat_Overlay.ContainsKey( rnd ) )
				{
					//mat_Overlay = Material( "effects/tp_eyefx/tpeye3" )
					mat_Overlay[rnd] = StarGate.MaterialFromVMT(
						"SGTeleportSecret" + rnd,
						"\"UnLitGeneric\"\n\t\t\t\t{\n\t\t\t\t\t\"$basetexture\"\t\t" + mats[rnd - 1] + "\n" +
						@"					""$nocull"" 1
					""$additive""0
					""$vertexalpha"" 1
					""$vertexcolor"" 1
					""Proxies""
					{
						""AnimatedTexture""
						{
							""animatedtexturevar"" ""$basetexture""
							""animatedtextureframenumvar"" ""$frame""
							""animatedtextureframerate"" 23
						}
					}
				}" );
				}

				if ( !mat_Overlay.ContainsKey( rnd ) ) return null;

				render.UpdateScreenEffectTexture();

				render.SetMaterial( mat_Overlay[rnd] );
				render.DrawScreenQuad();
				return true;
			} );
			//end)
		} );

		usermessage.Hook( "StarGate.EventHorizon.SecretReset", um =>
		{
			var e = LocalPlayer();
			hook.Remove( "PostRender", "Stargate.EH.Secret" );
			hook.Remove( "EntityEmitSound", "Stargate.EH.Secret" );
			hook.Remove( "PlayerBindPress", "Stargate.EH.Secret" );
			hook.Remove( "RenderScreenspaceEffects", "Stargate.EH.Secret" );
			e["SGSecretEffect"] = false;
			started = CurTime();
		} );

		usermessage.Hook( "StarGate.EventHorizon.SecretOut", um =>
		{
			var e = LocalPlayer();
			hook.Remove( "PostRender", "Stargate.EH.Secret" );
			hook.Remove( "EntityEmitSound", "Stargate.EH.Secret" );
			hook.Remove( "PlayerBindPress", "Stargate.EH.Secret" );
			started = CurTime();

			var rnd = math.random( 1, 10 );

			if ( e["SGSecretEffect"] is true )
			{
				hook.Remove( "RenderScreenspaceEffects", "Stargate.EH.Secret" );
				e["SGSecretEffect"] = false;
			}
			else
			{
				e["SGSecretEffect"] = true;

				hook.Add( "RenderScreenspaceEffects", "Stargate.EH.Secret", _ =>
				{
					if ( rnd == 1 )
					{
						DrawSharpen( 5, 5.2 );
					}
					else if ( rnd == 2 )
					{
						DrawSharpen( 5, 5.2 );
						DrawTexturize( 1, Material( "pp/texturize/rainbow.png" ) );
					}
					else if ( rnd == 3 )
					{
						DrawSharpen( 5, 5.2 );
						DrawTexturize( 0.05, Material( "none_mat_lol" ) ); // haha black purple world :D
					}
					else if ( rnd == 4 )
					{
						DrawSharpen( 5, 5.2 );
						DrawMaterialOverlay( "effects/strider_pinch_dudv", 0.1 );
					}
					else if ( rnd == 5 )
					{
						DrawTexturize( 1, Material( "pp/texturize/rainbow.png" ) );
						DrawSobel( 0.11 );
						DrawTexturize( 1, Material( "pp/texturize/rainbow.png" ) );
					}
					else if ( rnd == 6 )
					{
						DrawTexturize( 1, Material( "pp/texturize/rainbow.png" ) );
						DrawMaterialOverlay( "effects/water_warp01", 0.15 );
					}
					else if ( rnd == 7 )
					{
						DrawTexturize( 1, Material( "pp/texturize/rainbow.png" ) );
						DrawTexturize( 1, Material( "pp/texturize/pattern1.png" ) );
					}
					else if ( rnd == 8 )
					{
						DrawTexturize( 1, Material( "pp/texturize/rainbow.png" ) );
						DrawMaterialOverlay( "models/props_lab/tank_glass001", -0.1 );
					}
					else if ( rnd == 9 )
					{
						DrawTexturize( 1, Material( "pp/texturize/pattern1.png" ) );
						DrawMaterialOverlay( "models/props_lab/tank_glass001", 0.1 );
					}
					else if ( rnd == 10 )
					{
						DrawTexturize( 1, Material( "pp/texturize/lines.png" ) );
						DrawSharpen( 2, 5.2 );
					}
					return true;
				} );
			}
		} );

		usermessage.Hook( "StarGate.EventHorizon.SecretStop", um =>
		{
			var e = LocalPlayer();
			hook.Remove( "PostRender", "Stargate.EH.Secret" );
			hook.Remove( "EntityEmitSound", "Stargate.EH.Secret" );
			hook.Remove( "PlayerBindPress", "Stargate.EH.Secret" );
			hook.Remove( "RenderScreenspaceEffects", "Stargate.EH.Secret" );
			e["SGSecretEffect"] = false;
		} );
	}
}

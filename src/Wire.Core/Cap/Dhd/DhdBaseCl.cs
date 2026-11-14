using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Dhd;

/*
	DHD SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/entities/dhd_base/cl_init.lua).
*/

/// <summary>lua/entities/dhd_base/cl_init.lua (client part of ENT.Base = "dhd_base"; include("shared.lua") is <see cref="DhdBaseCommon"/>).</summary>
public abstract class DhdBaseCl : DhdBaseCommon
{
	protected override bool CLIENT => true;

	public const int RenderGroup = RENDERGROUP_BOTH; // This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!
	// Damn u aVoN. It need to be setted to BOTH. I spend many hours on trying to fix Z-index issue. @Mad

	public WireColor ChevronColor = Wire.Gmod.Gmod.Color( 200, 150, 150 );

	/// <summary>self.StartedBlinking</summary>
	double? StartedBlinking;

	/// <summary>The file level of cl_init.lua: surface.CreateFont and the hooks, made once per world by <see cref="DhdClasses.Register"/>.</summary>
	internal static void RegisterCl()
	{
		var font = new Dictionary<string, object?>
		{
			["font"] = "Calibri",
			["size"] = 65.0,
			["weight"] = 400.0,
			["antialias"] = true,
			["additive"] = true,
		};
		surface.CreateFont( "DHD_font", font );

		/*
		-- ugly workaround
		local properties_HaloThink = properties.HaloThink;
		properties.HaloThink = function()
			if (!IsValid(LocalPlayer())) then return end
			local ent = properties.GetHovered(LocalPlayer():EyePos(), LocalPlayer():GetAimVector())
			if (!IsValid( ent ) or ent.IsDHD) then return end
			properties_HaloThink();
		end    */

		hook.Add( "OnGamemodeLoaded", "FixDHDHalos", a =>
		{
			hook.Add( "PreDrawHalos", "PropertiesHover", b =>
			{
				// GAP: the context menu (vgui.GetHoveredPanel, g_ContextMenu, properties.GetHovered, halo.Add) is the engine layer's; the Lua is
				//   if ( vgui.GetHoveredPanel() != vgui.GetWorldPanel() && vgui.GetHoveredPanel() != g_ContextMenu ) then return end
				//   local ent = properties.GetHovered( EyePos(), LocalPlayer():GetAimVector() )
				//   if ( !IsValid( ent ) or ent.IsDHD) then return end
				//   local c = Color( 255, 255, 255, 255 )
				//   c.r = 200 + math.sin( RealTime() * 50 ) * 55; c.g = 200 + math.sin( RealTime() * 20 ) * 55; c.b = 200 + math.cos( RealTime() * 60 ) * 55
				//   halo.Add( { ent }, c, 2, 2, 2, true, false )
				ClientDraw.Log( "hook PreDrawHalos PropertiesHover (properties.GetHovered / halo.Add)" );
				return null;
			} );
			return null;
		} );

		// fix for content menu not opens sometimes without halo effect somewhy.
		hook.Add( "GUIMousePressed", "StarGate.DHD.GUIMousePressed", a =>
		{
			var ply = LocalPlayer();
			if ( !IsValid( ply ) ) return null;
			// GAP: input.IsButtonDown(MOUSE_RIGHT), properties.GetHovered and properties.OpenEntityMenu are the engine layer's; the Lua is
			//   if ( input.IsButtonDown(MOUSE_RIGHT)) then
			//     local hovered = properties.GetHovered( ply:EyePos(), ply:GetAimVector() )
			//     if ( IsValid( hovered ) and hovered.IsDHD ) then properties.OpenEntityMenu(hovered.Entity,hovered) end
			//   end
			ClientDraw.Log( "hook GUIMousePressed StarGate.DHD.GUIMousePressed (properties.OpenEntityMenu)" );
			return null;
		} );

		// fix for attack when press left mouse button on dhd
		hook.Add( "PreventScreenClicks", "StarGate.DHD.PropertiesPreventClicks", a =>
		{
			var ply = LocalPlayer();
			if ( !IsValid( ply ) ) return null;
			// GAP: input.IsButtonDown(MOUSE_LEFT) and properties.GetHovered; the Lua is
			//   if ( input.IsButtonDown( MOUSE_LEFT ) ) then
			//     local hovered = properties.GetHovered( ply:EyePos(), ply:GetAimVector() )
			//     if ( IsValid( hovered ) and hovered.IsDHD ) then return true end
			//   end
			ClientDraw.Log( "hook PreventScreenClicks StarGate.DHD.PropertiesPreventClicks (properties.GetHovered)" );
			return null;
		} );
	}

	//################# Draw @aVoN
	public override void Draw()
	{
		if ( !IsValid( this ) ) return;
		DrawModel();
		if ( !StarGate.VisualsMisc( "cl_dhd_letters", true ) ) return;
		if ( GetNetworkedInt( "DHD_LETTERS", 0 ) <= 0 ) return;
		if ( GetNetworkedBool( "DisGlyphs", false ) ) return;
		if ( IsCityDHD && !GetNetworkedBool( "HasEnergy", false ) ) return;
		if ( GetNetworkedBool( "Destroyed", false ) ) return;
		if ( GetNetworkedBool( "Disabled", false ) ) return;

		var a = GetAngles();
		// ################# Get the chevrons
		var address = StarGateCfg.TrimExplode( GetNetworkedString( "ADDRESS" ), "," ).ToList();

		Dictionary<string, Vec3> ChevronPositions;
		if ( IsCityDHD )
		{
			if ( GetNetworkedBool( "SG_GROUP_SYSTEM" ) )
			{
				ChevronPositions2 = ChevronPositionsGroup2;
			}
			else
			{
				ChevronPositions2 = ChevronPositionsGalaxy2;
			}
			ChevronPositions = ChevronPositions2!;
		}
		else
		{
			if ( GetNetworkedBool( "SG_GROUP_SYSTEM" ) )
			{
				this.ChevronPositions = ChevronPositionsGroup;
			}
			else
			{
				this.ChevronPositions = ChevronPositionsGalaxy;
			}
			ChevronPositions = this.ChevronPositions;
		}


		var buttonsmode = GetNetworkedBool( "ButtonsMode", false );

		// ################# Draw keyboard - Idea of how to use the cam3D2D stuff comes from Night-Eagles Computer SENT. Thank god, you coded it ;)
		string? btn = null;
		if ( ( LocalPlayer().GetShootPos() - LocalToWorld( ChevronPositions["DIAL"] ) ).Length <= 90 )
		{
			btn = GetCurrentButton( LocalPlayer() );
		}
		var count = address.Count;
		// Draw near buttons
		double button_angle = 20; // Maximum distant-angle of a button to get drawn - High value = massive (clientside)lags, because the SENT will calculate vector/matrix multiplication - and this is very CPU heavy
		if ( IsCityDHD ) button_angle = 30;
		var btns = new List<DhdButton>();
		if ( !GetNetworkedBool( "Busy", false )/* and not self.Entity:GetNetworkedBool("CITYBUSY",false)*/ )
		{
			if ( ( btn != null && btn != "DIAL" ) && ( buttonsmode || !address.Contains( "DIAL" ) ) )
			{
				btns = GetCurrentButton( LocalPlayer(), button_angle );
			}
		}
		// ################# Lower the alpha for buttons when 6 are dialled to make the user clear to press chevron 7 now
		double alpha = 60;
		if ( IsCityDHD ) alpha = 180;
		if ( !buttonsmode && count >= 6 )
		{
			if ( IsCityDHD )
			{
				alpha = 60;
				if ( !address.Contains( "#" ) )
				{
					btns.Add( new DhdButton( "#", 0 ) );
				}
			}
			else
			{
				alpha = 20;
				if ( count >= 6 && count <= 8 && !address.Contains( "#" ) && !address.Contains( "DIAL" ) )
				{
					btns.Add( new DhdButton( "#", 0 ) );
				}
			}
		}
		foreach ( var v in address )
		{
			if ( v != "" && v != "DIAL" && !v.Contains( ',' ) )
			{
				btns.Add( new DhdButton( v, 0 ) ); // button=tonumber(v) or v: the buttons are strings here
			}
		}
		// ################# Draw buttons
		var candialg = GetNetworkedInt( "CANDIAL_GROUP_DHD" );
		var allowed_symbols = 9;
		if ( !IsCityDHD && ( candialg == 0 || GetNetworkedBool( "Locale" ) == true ) )
		{
			allowed_symbols = 7;
		}
		foreach ( var v in btns )
		{
			if ( ChevronPositions.ContainsKey( v.button ) )
			{
				if ( v.button != "DIAL" && v.button != "IRIS" )
				{
					if ( buttonsmode && !GetNWBool( "DisableBtns" ) || !buttonsmode && count < allowed_symbols || address.Contains( v.button ) )
					{
						var a2 = GetAngles();
						var vc = new Vec3( 0, 0, 1 );
						if ( IsConceptDHD ) vc = new Vec3( 0, 0, -1 );
						if ( IsCityDHD ) vc = new Vec3( 0, 0, -0.1 );
						var p = LocalToWorld( ChevronPositions[v.button] - vc ); // Position of chevron
						var d = LocalToWorld( ChevronPositions[v.button] - ChevronPositions["DIAL"] ) - GetPos(); // Direction from the DHD's center to the chevron
						// Yaw Rotate, or the buttons face to the wrong direction
						a2 = SourceMath.RotateAroundAxis( a2, GetUp(), 90 );
						if ( !IsCityDHD )
						{
							// Pitch angle - Make the buttons face better to the surface
							if ( IsConceptDHD )
							{
								a2 = SourceMath.RotateAroundAxis( a2, GetRight(), -45 ); // Correct little pitch for texturesurface
							}
							else
							{
								var pitch = GetForward().Dot( SourceMath.Normalized( d ) );
								a2 = SourceMath.RotateAroundAxis( a2, GetRight(), -15 * pitch ); // Correct little pitch for texturesurface
							}
						}
						// Fading color for the buttons pendent from their distance
						var color = Wire.Gmod.Gmod.Color( 255, 255, 255, alpha * ( 1 - v.angle / button_angle ) );
						// When 6 buttons are dialled, highligh chevron 7 white. Furthermore the alpha (watch above) is lowered from 255 to 100 for all other buttons, so even noobs will find out, to press chevron 7
						if ( address.Contains( v.button ) )
						{
							color = Wire.Gmod.Gmod.Color( 255, 255, 255, 60 );
							if ( IsCityDHD ) color = color with { A = 180 };
						}
						if ( IsCityDHD ) allowed_symbols = 8;
						// ################# Highlight current button aimed at orange or gray when already dialled
						if ( v.button == btn && ( buttonsmode || count <= allowed_symbols ) )
						{
							if ( count < allowed_symbols || buttonsmode || IsCityDHD && ( v.button == "#" || v.button == "@" ) )
							{
								var sel = false;
								if ( address.Contains( btn! ) )
								{
									sel = true;
								}
								// ################# Button already dialled - Make it white
								if ( sel )
								{
									color = Wire.Gmod.Gmod.Color( 255, 255, 255, 60 );
									if ( IsCityDHD ) color = color with { A = 180 };
								}
								else
								{
									double brightness = 55;
									var c = StarGateCfg.TrimExplode( Color["chevron"] + " 80", " " ).Select( x => double.Parse( x, System.Globalization.CultureInfo.InvariantCulture ) ).ToArray();
									if ( IsCityDHD ) c[3] = 180;
									c[0] = c[0] + brightness;
									c[1] = c[1] + brightness;
									c[2] = c[2] + brightness;
									color = Wire.Gmod.Gmod.Color( c[0], c[1], c[2], c[3] );
								}
							}
						}
						// ################# Make C7 blink!
						if ( !buttonsmode && count >= 6 && count <= 8 && !address.Contains( "#" ) )
						{
							if ( v.button == "#" )
							{
								StartedBlinking = StartedBlinking ?? CurTime();
								color = color with { A = Math.Clamp( 255 * ( 1 + Math.Cos( ( CurTime() - StartedBlinking.Value ) * Math.PI ) ) / 2, 20, 120 ) };
							}
						}
						else
						{
							StartedBlinking = null;
						}
						// ################# Draw the buttons
						d = SourceMath.Normalized( d );
						cam.Start3D2D( p + d * 0.5, a2, .05 );
						draw.SimpleText( v.button, "DHD_font", 0, 0, color, 1, 1 );
						cam.End3D2D();
					}
				}
				else if ( v.button == "IRIS" )
				{
					var a2 = GetAngles();
					var vc = new Vec3( 0, 0, -0.1 );
					var p = LocalToWorld( ChevronPositions[v.button] - vc ); // Position of chevron
					var d = LocalToWorld( ChevronPositions[v.button] - ChevronPositions["DIAL"] ) - GetPos(); // Direction from the DHD's center to the chevron
					a2 = SourceMath.RotateAroundAxis( a2, GetUp(), 90 );
					d = SourceMath.Normalized( d );
					var color = Wire.Gmod.Gmod.Color( 255, 255, 255, 180 );
					cam.Start3D2D( p + d * 0.5, a2, .05 );
					draw.SimpleText( v.button, "DHD_font", 0, 0, color, 1, 1 );
					cam.End3D2D();
				}
			}
		}
	}
}

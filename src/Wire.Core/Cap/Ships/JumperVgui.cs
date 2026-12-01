using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>lua/stargate/vgui/jumper.lua: the "JumperHUD" panel (the pilot's indicators, from aVoN) and the "JumperLSD" panel (the life signs display, RononDex).</summary>
public static class JumperVgui
{
	public static void Register()
	{
		// jumperhud.lua
		var w = ScrW() * 0.99;
		surface.CreateFont( "JumperFont", new Dictionary<string, object?> { ["font"] = "Default", ["size"] = (w / 1024) * 30, ["weight"] = 400.0, ["antialias"] = true, ["additive"] = false } );
		surface.CreateFont( "CenterHud", new Dictionary<string, object?> { ["font"] = "Default", ["size"] = (w / 1024) * 20, ["weight"] = 400.0, ["antialias"] = true, ["additive"] = false } );
		vgui.Register( "JumperHUD", () => new JumperHUD(), "Panel" );
		// jumperlsd.lua
		vgui.Register( "JumperLSD", () => new JumperLSD(), "Panel" );
	}
}

/// <summary>The Data table of the HUD (PANEL.Data).</summary>
public sealed class JumperHudData
{
	public bool CanShoot = true, CanShield = true, CantCloak, Cloaked, Engine = true;
	public double? Health = 500;
	public double Drones;
}

public sealed class JumperHUD : Panel
{
	// local w, h, x, y, num: file level locals of jumper.lua (shared by every instance)
	static double w = ScrW() * 0.99;
	static double h = (w / 4096) * 512 * (3.0 / 4);
	static readonly double x = ScrW() / 4 * 0;
	static readonly double y = ScrH() / 4 * 3.5;
	static readonly int HUD = surface.GetTextureID( "VGUI/HUD/puddle_jumper/J_hud" );
	static readonly WireColor GREEN = Color( 0, 255, 0, 255 );
	static readonly WireColor RED = Color( 255, 0, 0, 255 );
	static readonly WireColor WHITE = Color( 255, 255, 255, 255 );
	static double num = 3.5;

	public JumperHudData Data = new();
	public bool Active;

	public override void Init()
	{
		Data = new JumperHudData
		{
			CanShoot = true,
			CanShield = true,
			CantCloak = false,
			Cloaked = false,
			Engine = true,
			Health = 500,
			Drones = 0,
		};
		w = ScrW() * 0.99;
		h = (w / 4096) * 512 * (3.0 / 4);
		// font.size = (w/1024)*30  (the font table was already given to surface.CreateFont: the assignment has no effect there either)
		SetSize( w, h );
		SetPos( x, y );
		SetVisible( false );
	}

	public override void OnThink()
	{
		var p = LocalPlayer();
		double alpha = 255;
		var Jumper = p.GetNetworkedEntity( "jumper", null );
		if ( !Wire.Gmod.Gmod.IsValid( Jumper ) ) alpha = 0; // Should never happen!
		num = math.Approach( num, alpha, 10 );
		SetAlpha( num );
		if ( num == 0 ) Deactivate();
		if ( alpha == 0 ) return; // Do not update. Just fade out
	}

	public override void DoPaint( double pw, double ph )
	{
		if ( !Active ) return;

		surface.SetTexture( HUD ); // Print the texture to the screen
		surface.SetDrawColor( 255, 255, 255, 255 ); // Colour of the HUD
		surface.DrawTexturedRect( 0, 0, w, h ); // Position, Size

		var Ccolor = GREEN; // Cloak Status Colour
		var Wcolor = GREEN; // Weapon Status Colour
		var Scolour = GREEN; // Shield Status Colour
		var Ecolor = GREEN; // Engine Status Colour

		if ( Data.CantCloak ) Ccolor = RED; // Cloak damaged
		if ( !Data.CanShoot ) Wcolor = RED; //Weapons damaged
		if ( !Data.CanShield )
		{
			if ( !Data.Cloaked )
			{
				Scolour = RED;
			}
		}
		if ( !Data.Engine ) Ecolor = RED; // Engine Damaged

		double multiply = 0;
		if ( ScrH() == 768 && ScrW() == 1024 )
		{
			multiply = 5;
		}
		else if ( ScrW() == 1920 && ScrH() == 1080 )
		{
			multiply = -15;
		}
		else if ( ScrH() == 900 )
		{
			multiply = -10;
		}

		surface.SetFont( "CenterHud" );
		surface.SetTextPos( ScrW() / 4 * 1.92, 65 - multiply );
		surface.SetTextColor( Ecolor );
		surface.DrawText( "Engine" );

		surface.SetTextPos( ScrW() / 4 * 1.57, 30 - multiply );
		surface.SetTextColor( Ccolor );
		surface.DrawText( "Cloak" );

		surface.SetTextPos( ScrW() / 4 * 2.27, 30 - multiply );
		surface.SetTextColor( Wcolor );
		surface.DrawText( "Weapons" );

		surface.SetTextPos( ScrW() / 4 * 1.92, 25 - multiply );
		surface.SetTextColor( Scolour );
		surface.DrawText( "Shield" );

		surface.SetFont( "JumperFont" );
		surface.SetTextPos( ScrW() / 4 * 0.6, 35 - multiply );
		surface.SetTextColor( WHITE );
		if ( Data.Health == null ) return;
		surface.DrawText( "Hull: " + Lua.Num( math.Round( Data.Health.Value / 5 ) ) + "%" );

		surface.SetFont( "JumperFont" );
		surface.SetTextPos( ScrW() / 4 * 2.95, 35 - multiply );
		surface.SetTextColor( WHITE );
		surface.DrawText( Lua.Num( Data.Drones ) + "/" + Lua.Num( 6 - Data.Drones ) );
	}

	//################# Activate Panel @aVoN
	public void Activate()
	{
		if ( !Active )
		{
			SetVisible( true ); // Calling SetVisible all the time causes heavy CPU Load
			Active = true;
		}
	}

	//################# Deactivate Panel @aVoN
	public void Deactivate()
	{
		if ( Active )
		{
			SetVisible( false ); // Calling SetVisible all the time causes heavy CPU Load
			Active = false;
		}
	}
}

public sealed class JumperLSD : Panel
{
	// local LSD, dot, x, y, sX, sY, gX, gY, vX, vY, s, gate: file level locals of jumper.lua
	static readonly int dot = surface.GetTextureID( "Markjaw/LSD/dot" );
	static double x, y;
	static double sX, sY;
	static double gX, gY;
	static string s = "";
	static string gate = "";

	public bool GroupSystem;
	public bool Active;

	public override void Init()
	{
		SetSize( ScrW(), ScrH() );
		SetPos( 0, 0 );
		SetVisible( false );
		GroupSystem = false;
	}

	public override void DoPaint( double pw, double ph )
	{
		var Jumper = LocalPlayer().GetNetworkedEntity( "jumper", null )!;
		var Pilot = LocalPlayer().GetNetworkedEntity( "JPilot", null );
		var viewpoint = Jumper.GetPos() + Jumper.GetForward() * 75 + Jumper.GetUp() * 25;
		foreach ( var v in ents.FindInCone( viewpoint, Jumper.GetForward(), 10000, 60 ) )
		{
			var pos = (Jumper.GetPos() - v.GetPos()).Length;
			if ( v.IsNPC() || v.IsPlayer() )
			{
				if ( LocalPlayer() != v )
				{
					var vpos = v.GetPos() + Vector( 0, 0, 20 );
					var screen = vpos.ToScreen();
					x = screen.x;
					y = screen.y;
					if ( v.IsPlayer() )
					{
						s = v.GetName();
					}
					else if ( v.IsNPC() )
					{
						s = v.GetClass();
						s = gmstring.Replace( s, "npc_", "" );
						s = s.ToUpperInvariant();
					}

					surface.SetTexture( dot );

					if ( pos < 10000 )
					{
						surface.DrawTexturedRect( x - 16, y - 16, 32, 32 );
						surface.SetFont( "Default" );
						surface.SetTextPos( x + 20, y - 20 );
						surface.SetTextColor( Color( 255, 0, 0, 255 ) );
						surface.DrawText( s );
						surface.SetTextPos( x + 20, y );
						surface.DrawText( Lua.Num( v.Health() ) + "%" );
					}
				}
			}
			else if ( v is Wire.Cap.Stargate.StargateBaseCl sg && sg.IsStargate )
			{
				var spos = v.GetPos();
				var toScreen = spos.ToScreen();
				sX = toScreen.x;
				sY = toScreen.y;
				gate = sg.PrintName ?? v.GetClass();
				if ( pos < 2500 )
				{
					surface.SetFont( "Default" );
					surface.SetTextPos( sX + 60, sY - 60 - (pos / 75) );
					surface.SetTextColor( Color( 255, 0, 0, 255 ) );
					surface.DrawText( gate );
					surface.SetTextPos( sX + 60, sY - 45 - (pos / 75) );
					surface.DrawText( SGLanguage.GetMessage( "stargate_vgui_name" ) + " " + sg.GetGateName() );
					surface.SetTextPos( sX + 60, sY - 30 - (pos / 75) );
					surface.DrawText( SGLanguage.GetMessage( "stargate_vgui_address" ) + " " + sg.GetGateAddress() );
					double posy = 15;
					if ( GroupSystem && !(sg is Wire.Cap.Supergate.StargateSupergateCl) )
					{
						posy = 0;
						surface.SetTextPos( sX + 60, sY - 15 - (pos / 75) );
						if ( v.GetClass() == "stargate_universe" )
						{
							surface.DrawText( SGLanguage.GetMessage( "stargate_vgui_type" ) + " " + sg.GetGateGroup() );
						}
						else
						{
							surface.DrawText( SGLanguage.GetMessage( "stargate_vgui_group" ) + " " + sg.GetGateGroup() );
						}
					}
					if ( sg.GetDialledAddress() != "" )
					{
						surface.SetTextPos( sX + 60, sY - posy - (pos / 75) );
						if ( sg.GetDialledAddress().Contains( '?' ) )
						{
							surface.DrawText( SGLanguage.GetMessage( "jumper_hud_dial" ) + " " + new string( '*', sg.GetDialledAddress().Length ) );
						}
						else
						{
							surface.DrawText( SGLanguage.GetMessage( "jumper_hud_dial" ) + " " + sg.GetDialledAddress() );
						}
					}
				}
				else
				{
					var gpos = v.GetPos();
					var tScreen = gpos.ToScreen();
					gX = tScreen.x;
					gY = tScreen.y;
					draw.WordBox( 4, gX, gY, gate, "Default", Color( 0, 0, 255, 127.5 ), Color( 255, 0, 0, 255 ) );
				}
			}
			/*elseif(v.IsSGVehicle) then ... (commented out in the Lua) */
		}
	}

	//################# Activate Panel @aVoN
	public void Activate()
	{
		if ( !Active )
		{
			GroupSystem = util.tobool( StarGate.GroupSystem );
			SetVisible( true ); // Calling SetVisible all the time causes heavy CPU Load
			Active = true;
		}
	}

	//################# Deactivate Panel @aVoN
	public void Deactivate()
	{
		if ( Active )
		{
			SetVisible( false ); // Calling SetVisible all the time causes heavy CPU Load
			Active = false;
		}
	}
}

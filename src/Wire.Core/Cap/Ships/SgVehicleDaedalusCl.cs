using System;
using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_daedalus/cl_init.lua (BC-304 "Daedalus", Madman07): the CLIENT block (keybinder "Daedalus", engine sound, the BC304 HUD, the
/// engine effects and the CalcView). ENT.Base = "base_anim".
/// GAPS: ENT.RenderGroup is not modelled; the surface / draw calls are recorded for the engine layer (ClientDraw); the S&amp;box models carry no
/// attachments, so Effects returns at once as the Lua does when GetAttachment gives nothing.
/// </summary>
public class SgVehicleDaedalusCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string Category = "Stargate Carter Addon Pack: Ships";
	public static string PrintName = "BC-304 Daedalus";

	// local KBD: a file local of the client's Lua state, so one per world
	static StarGateKeyBoard KBD { get => (StarGateKeyBoard)GmodWorld.Current.Wire.Globals["sg_vehicle_daedalus#cl.KBD"]; set => GmodWorld.Current.Wire.Globals["sg_vehicle_daedalus#cl.KBD"] = value; }

	// local BreachWarning ... WepBar = surface.GetTextureID("VGUI/HUD/BC304_HUD/...")
	static int BreachWarning, MainHud_left, MainHud_right, WeaponsHud_middle, WeaponsHud_left, WeaponsHud_right, OnOff, PHSBar, SubBar, WepBar;

	static bool Pressed = false;

	public string Vehicle = "";
	public StarGateKeyBoard? KBDI; // self.KBD
	public Wire.Gmod.ParticleEmitter FXEmitter = null!;
	public CSoundPatch EngineSound = null!;
	public bool EngineSoundActive;
	public Vec3[] AttLastPos = new Vec3[11];

	/// <summary>The file level part of the client block, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_ships_cat" ) ?? Category;
		PrintName = SGLanguage.GetMessage( "entity_daedalus" ) ?? PrintName;
		// end

		// if (StarGate==nil or StarGate.KeyBoard==nil or StarGate.KeyBoard.New==nil) then return end

		KBD = new StarGateKeyBoard().New( "Daedalus" );
		KBD.SetDefaultKey( "FWD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+forward" ) ?? "W" ); // Forward
		KBD.SetDefaultKey( "LEFT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveleft" ) ?? "A" ); // Move Left
		KBD.SetDefaultKey( "RIGHT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveright" ) ?? "D" ); // Move Right
		KBD.SetDefaultKey( "BACK", StarGateKeyBoard.BINDS.GetValueOrDefault( "+back" ) ?? "S" ); // Go backwards
		KBD.SetDefaultKey( "UP", StarGateKeyBoard.BINDS.GetValueOrDefault( "+jump" ) ?? "SPACE" ); // Strafe Up
		KBD.SetDefaultKey( "DOWN", StarGateKeyBoard.BINDS.GetValueOrDefault( "+duck" ) ?? "CTRL" ); // Strafe Down
		KBD.SetDefaultKey( "SPD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+speed" ) ?? "SHIFT" ); // Speed Up

		KBD.SetDefaultKey( "FIRE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack" ) ?? "MOUSE1" ); // Fire railgun
		KBD.SetDefaultKey( "FIRE2", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack2" ) ?? "MOUSE2" ); // Fire asgard
		KBD.SetDefaultKey( "MODE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+reload" ) ?? "R" ); // Target mode

		KBD.SetDefaultKey( "EXIT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+use" ) ?? "E" ); // Exit

		// rockets
		for ( var i = 1; i <= 8; i++ )
		{
			KBD.SetDefaultKey( i.ToString(), StarGateKeyBoard.BINDS.GetValueOrDefault( "slot" + i ) ?? i.ToString() );
		}

		//require("datastream")

		// ENT.RenderGroup = RENDERGROUP_BOTH;   (GAP: RenderGroup is not modelled)

		BreachWarning = surface.GetTextureID( "VGUI/HUD/BC304_HUD/breachwarning" );
		MainHud_left = surface.GetTextureID( "VGUI/HUD/BC304_HUD/mainhud_left" );
		MainHud_right = surface.GetTextureID( "VGUI/HUD/BC304_HUD/mainhud_right" );
		WeaponsHud_middle = surface.GetTextureID( "VGUI/HUD/BC304_HUD/weaponshud_middle" );
		WeaponsHud_left = surface.GetTextureID( "VGUI/HUD/BC304_HUD/weaponshud_left" );
		WeaponsHud_right = surface.GetTextureID( "VGUI/HUD/BC304_HUD/weaponshud_right" );
		OnOff = surface.GetTextureID( "VGUI/HUD/BC304_HUD/on_off_button" );
		PHSBar = surface.GetTextureID( "VGUI/HUD/BC304_HUD/power_hull_shield_bar" );
		SubBar = surface.GetTextureID( "VGUI/HUD/BC304_HUD/sublightengine_bar" );
		WepBar = surface.GetTextureID( "VGUI/HUD/BC304_HUD/weapons_bar" );

		Pressed = false;

		w.Register( "sg_vehicle_daedalus#cl", () => new SgVehicleDaedalusCl() );

		surface.CreateFont( "DaedalusFont", new Dictionary<string, object?> { ["font"] = "Default", ["size"] = ScreenScale( 6 ), ["weight"] = 1000.0, ["antialias"] = true, ["additive"] = false } );

		hook.Add( "HUDPaint", "DaedalusHUD", a => { DaedalusHUD(); return null; } );
		hook.Add( "CalcView", "SGDaedalusCalcView", a => SGDaedalusCalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, Convert.ToDouble( a[3] ) ) );
	}

	// LocalPlayer().<field> of the Lua: a number the client sets on the player (nil reads as 0 here)
	static double PNum( string k ) => Convert.ToDouble( LocalPlayer()[k] ?? 0.0 );

	public override void Initialize()
	{
		Vehicle = "Daedalus";
		KBDI = KBDI ?? KBD.CreateInstance( this );

		//self:SetShouldDrawInViewMode( true );
		FXEmitter = new Wire.Gmod.ParticleEmitter( GetPos() );
		LocalPlayer()["ViewMode"] = 0.0;
		LocalPlayer()["RailgunEnable"] = 0.0;
		LocalPlayer()["HUDEnable"] = true;
		EngineSound = CreateSound( this, Sound( "ships/cargo_ship_interor_idle.wav" ) );

		// FIRE_RING.PCF: fire_ring_01, smoke_oily_01; FIREFLOW.PCF: bonfire; FLAMETHROWERTEST.PCF: flame; PrecacheParticleSystem("fire_ring_01")   (commented out in the Lua)

		AttLastPos = new Vec3[11]; // [1]..[10] = Vector(0,0,0)
		for ( var i = 1; i <= 10; i++ ) AttLastPos[i] = Vector( 0, 0, 0 );
	}

	// local function KeyPress() ... hook.Add("Think","Daedalus_Rockets",KeyPress)   (inside a /* */ block comment in the Lua)

	public override bool Think()
	{
		// local att = {"ELB", ...}; ParticleEffectAttach("fire_ring_01", PATTACH_POINT_FOLLOW, ...)   (commented out in the Lua)

		var p = LocalPlayer();
		var IsDriver = (p.GetNetworkedEntity( Vehicle, null ) == this);

		if ( IsDriver )
		{
			KBDI!.SetActive( true );
		}
		else
		{
			KBDI!.SetActive( false );
		}

		LocalPlayer()["ViewMode"] = (double)GetNetworkedInt( "ViewMode" );
		LocalPlayer()["Sublight"] = (double)GetNetworkedInt( "Sublight" );
		LocalPlayer()["Hull"] = (double)GetNetworkedInt( "Hull" );
		LocalPlayer()["Shield"] = (double)GetNetworkedInt( "Shield" );
		LocalPlayer()["Power"] = (double)GetNetworkedInt( "Power" );
		LocalPlayer()["Hangar"] = (double)GetNetworkedInt( "Hangar" );
		LocalPlayer()["PowerSource"] = (double)GetNetworkedInt( "PowerSource" );
		LocalPlayer()["ShieldStatus"] = (double)GetNetworkedInt( "ShieldStatus" );
		LocalPlayer()["Hyperdrive"] = (double)GetNetworkedInt( "Hyperdrive" );
		LocalPlayer()["Warning"] = 0.0;

		// the input.IsKeyDown(KEY_0 / KEY_1 / KEY_2 / KEY_3 / KEY_9 / KEY_H / KEY_X) -> RunConsoleCommand("Daedalus_...") block   (commented out in the Lua)

		if ( Pressed == true ) { timer.Simple( 1, () => { Pressed = false; } ); }

		StartSound();
		EngineSound.ChangePitch( 100 + PNum( "Sublight" ) / 10, 0 );
		return false;
	}

	public void StartSound()
	{
		if ( !EngineSoundActive )
		{
			EngineSound.PlayEx( 1, 100 );
			//self.EngineSound:SetSoundLevel(100);
			//self.EngineSound:ChangePitch(0);
			EngineSoundActive = true;
		}
	}

	public override void OnRemove()
	{
		if ( EngineSound != null )
		{
			EngineSound.Stop();
		}
	}

	public override void Draw()
	{
		DrawModel();
		Effects();
	}

	public static void DaedalusHUD()
	{
		var ply = LocalPlayer();
		var self = ply.GetNetworkedEntity( "ScriptedVehicle", null );
		var vehicle = ply.GetNWEntity( "Daedalus" );

		if ( self != null && self.IsValid() && vehicle != null && vehicle.IsValid() && LocalPlayer()["HUDEnable"] is true )
		{
			surface.SetTexture( MainHud_left );
			surface.SetDrawColor( 255, 255, 255, 255 );
			surface.DrawTexturedRect( 0, ScrH() - 512, 256, 512 );

			surface.SetTexture( MainHud_right );
			surface.SetDrawColor( 255, 255, 255, 255 );
			surface.DrawTexturedRect( ScrW() - 256, ScrH() - 512, 256, 512 );

			if ( PNum( "ViewMode" ) > 0 )
			{
				surface.SetTexture( WeaponsHud_middle );
				surface.SetDrawColor( 255, 255, 255, 255 );
				surface.DrawTexturedRect( ScrW() / 2 - 256, 0, 512, 64 );

				surface.SetTexture( WeaponsHud_left );
				surface.SetDrawColor( 255, 255, 255, 255 );
				surface.DrawTexturedRect( 0, 0, 256, 64 );

				surface.SetTexture( WeaponsHud_right );
				surface.SetDrawColor( 255, 255, 255, 255 );
				surface.DrawTexturedRect( ScrW() - 256, 0, 256, 64 );

				var yy = 55;
				surface.SetTexture( WepBar );
				surface.SetDrawColor( 255, 255, 255, 255 );

				surface.DrawTexturedRect( 20, yy, 8, 8 );
				surface.DrawTexturedRect( 70, yy, 8, 8 );
				surface.DrawTexturedRect( 100, yy, 8, 8 );
				surface.DrawTexturedRect( 150, yy, 8, 8 );
				surface.DrawTexturedRect( 180, yy, 8, 8 );
				surface.DrawTexturedRect( 220, yy, 8, 8 );

				surface.DrawTexturedRect( ScrW() / 2 + 70, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 + 60, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 + 50, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 + 40, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 + 30, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 + 20, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 - 20, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 - 30, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 - 40, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 - 50, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 - 60, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() / 2 - 70, yy, 8, 8 );

				surface.DrawTexturedRect( ScrW() - 20, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() - 70, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() - 100, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() - 150, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() - 180, yy, 8, 8 );
				surface.DrawTexturedRect( ScrW() - 220, yy, 8, 8 );
			}

			if ( PNum( "Hull" ) < 20 )
			{
				if ( PNum( "Warning" ) == 0 )
				{
					LocalPlayer()["Warning"] = 1.0;
					timer.Simple( 0.5, () => { LocalPlayer()["Warning"] = 2.0; } );
				}
				else if ( PNum( "Warning" ) == 2 )
				{
					LocalPlayer()["Warning"] = 1.0;
					timer.Simple( 0.5, () => { LocalPlayer()["Warning"] = 0.0; } );
					surface.SetTexture( BreachWarning );
					surface.SetDrawColor( 255, 255, 255, 255 );
					surface.DrawTexturedRect( (ScrW() - 512) / 2, (ScrH() - 128) / 2, 512, 128 );
				}
			}

			if ( PNum( "ShieldStatus" ) == 1 )
			{
				surface.SetTexture( OnOff );
				surface.SetDrawColor( 255, 255, 255, 255 );
				surface.DrawTexturedRect( ScrW() - 70, ScrH() - 90, 8, 8 );
			}
			else
			{
				surface.SetTexture( OnOff );
				surface.SetDrawColor( 255, 255, 255, 255 );
				surface.DrawTexturedRect( ScrW() - 40, ScrH() - 90, 8, 8 );
			}

			if ( PNum( "PowerSource" ) == 1 )
			{
				draw.DrawText( "ZPM", "DaedalusFont", 120, ScrH() - 90, Color( 255, 255, 255, 255 ), 1 );
			}
			else
			{
				draw.DrawText( "Naquadah", "DaedalusFont", 120, ScrH() - 90, Color( 255, 255, 255, 255 ), 1 );
			}

			for ( var i = 1; i <= 10; i++ )
			{
				if ( PNum( "Sublight" ) > (i * 10) )
				{
					surface.SetTexture( SubBar );
					surface.SetDrawColor( 255, 255, 255, 255 );
					surface.DrawTexturedRect( ScrW() - 93, ScrH() - 145 - i * 12, 45, 7 );
				}
			}
			if ( PNum( "Sublight" ) == -10 )
			{
				surface.SetTexture( SubBar );
				surface.SetDrawColor( 255, 255, 255, 255 );
				surface.DrawTexturedRect( ScrW() - 93, ScrH() - 135, 45, 7 );
			}

			for ( var i = 1; i <= 15; i++ )
			{
				if ( PNum( "Hull" ) > (i * 6.5) )
				{
					surface.SetTexture( PHSBar );
					surface.SetDrawColor( 255, 255, 255, 255 );
					surface.DrawTexturedRect( 141 - i * 8, ScrH() - 158, 5, 20 );
				}
			}
			for ( var i = 1; i <= 18; i++ )
			{
				if ( PNum( "Power" ) > (i * 5.5) )
				{
					surface.SetTexture( PHSBar );
					surface.SetDrawColor( 255, 255, 255, 255 );
					surface.DrawTexturedRect( 15 + i * 8, ScrH() - 48, 5, 26 );
				}
				if ( PNum( "Shield" ) > (i * 5.5) )
				{
					surface.SetTexture( PHSBar );
					surface.SetDrawColor( 255, 255, 255, 255 );
					surface.DrawTexturedRect( ScrW() - 195 + i * 9.25, ScrH() - 48, 6, 26 );
				}
			}
		}
	}

	public void Effects()
	{
		// local pos = {}; pos[1..10] = GetPos() + GetForward()*.. + GetRight()*.. + GetUp()*..   (commented out in the Lua)
		var size = new double[11];

		// Big Engines
		size[1] = 120;
		size[2] = 120;
		// Medium Engines
		size[3] = 80;
		size[4] = 80;
		size[5] = 80;
		size[6] = 80;
		// Small Engines
		size[7] = 40;
		size[8] = 40;
		size[9] = 40;
		size[10] = 40;

		var att = new[]
		{
			"ELB",
			"ERB",
			"ELM1",
			"ELM2",
			"ERM1",
			"ERM2",
			"ELS1",
			"ELS2",
			"ERS1",
			"ERS2"
		};

		var roll = math.Rand( -90, 90 );
		var normal = (GetForward() * -1).GetNormalized();
		var velocity = GetVelocity();
		var FWD = GetForward();

		for ( var i = 1; i <= 10; i++ )
		{
			var data = GetAttachment( LookupAttachment( att[i - 1] ) );
			if ( data == null ) return; // if not (data and data.Pos) then return end

			var velo = (data.Pos - AttLastPos[i]) * 75;
			AttLastPos[i] = data.Pos;

			// local dynlight = DynamicLight(i*5); ... left = self.FXEmitter:Add("sprites/orangecore1",data.Pos); ...   (commented out in the Lua)

			// if(StarGate.Visuals("cl_F302_sprites")) then   (commented out in the Lua)
			var aftbrn = FXEmitter.Add( "effects/fire_cloud1", data.Pos );
			aftbrn.SetVelocity( velo - 300 * FWD );
			aftbrn.SetDieTime( 0.1 );
			aftbrn.SetStartAlpha( 255 );
			aftbrn.SetEndAlpha( 100 );
			aftbrn.SetStartSize( size[i] / 2 );
			aftbrn.SetEndSize( size[i] );
			aftbrn.SetColor( math.Rand( 220, 255 ), math.Rand( 220, 255 ), 185 );
			aftbrn.SetRoll( roll );

			var aftbrn2 = FXEmitter.Add( "sprites/orangecore1", data.Pos );
			aftbrn2.SetVelocity( velo - 300 * FWD );
			aftbrn2.SetDieTime( 0.1 );
			aftbrn2.SetStartAlpha( 255 );
			aftbrn2.SetEndAlpha( 100 );
			aftbrn2.SetStartSize( size[i] / 2 );
			aftbrn2.SetEndSize( size[i] );
			aftbrn2.SetColor( math.Rand( 220, 255 ), math.Rand( 220, 255 ), 185 );
			aftbrn2.SetRoll( roll );
			// end

			// if(StarGate.Visuals("cl_F302_heatwave")) then ... sprites/heatwave ... end   (commented out in the Lua)
		}

		//self.FXEmitter:Finish();

		// local pos2 = {} ... DynamicLight(i*5+100) for four lights   (commented out in the Lua)
	}

	static CalcViewTable? SGDaedalusCalcView( Entity Player, Vec3 Origin, Ang Angles, double FieldOfView )
	{
		var view = new CalcViewTable();
		var pos = Vector( 0, 0, 0 );
		var face = Angle( 0, 0, 0 );
		var self = LocalPlayer().GetNetworkedEntity( "ScriptedVehicle", null );

		if ( IsValid( self ) && self!.GetClass() == "sg_vehicle_daedalus" )
		{
			if ( PNum( "ViewMode" ) == 0 )
			{
				pos = self.GetPos() + self.GetUp() * 600 + Player.GetAimVector().GetNormalized() * -5000;
				face = ((self.GetPos() + Vector( 0, 0, 100 )) - pos).Angle();
			}
			else if ( PNum( "ViewMode" ) == 1 )
			{
				pos = self.GetPos() - self.GetUp() * 500;
				face = (Player.GetAimVector()).Angle();
			}
			else
			{
				pos = self.GetPos() + self.GetUp() * 1000;
				face = (Player.GetAimVector()).Angle();
			}

			view.origin = pos;
			view.angles = face;

			return view;
		}
		return null;
	}
}

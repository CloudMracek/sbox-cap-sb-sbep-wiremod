using System;
using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/sg_vehicle_f302/cl_init.lua: the CLIENT block (keybinder "F302", CalcView, thruster / boost / smoke effects, the HUD). ENT.Base = "sg_vehicle_base".</summary>
public class SgVehicleF302Cl : SgVehicleBaseCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string Category = "Stargate Carter Addon Pack: Ships";
	public static string PrintName = "F-302";
	public bool ViewOverride = true; // ENT.ViewOverride = true;

	// local KBD: a file local of the client's Lua state, so one per world (a static was shared by every world)
	static StarGateKeyBoard KBD { get => (StarGateKeyBoard)GmodWorld.Current.Wire.Globals["sg_vehicle_f302#cl.KBD"]; set => GmodWorld.Current.Wire.Globals["sg_vehicle_f302#cl.KBD"] = value; }

	/// <summary>The file locals of the HUD (MISSILE_COLOUR, TURRET_COLOUR, ENGINE_COLOUR, num, mnum, enum, hnum), one set per world.</summary>
	sealed class HudState
	{
		public WireColor MISSILE_COLOUR = Color( 0, 255, 0, 255 ), TURRET_COLOUR = Color( 0, 255, 0, 255 ), ENGINE_COLOUR = Color( 0, 0, 255, 255 );
		public double num = 0, mnum = ScrH() / 4 * 3.5, enum_ = ScrH() / 4 * 3.2, hnum = ScrH() / 4 * 3;
	}
	static HudState Hud
	{
		get
		{
			var g = GmodWorld.Current.Wire.Globals;
			if ( !g.TryGetValue( "sg_vehicle_f302#cl.Hud", out var h ) ) g["sg_vehicle_f302#cl.Hud"] = h = new HudState();
			return (HudState)h!;
		}
	}

	static readonly string[] ATTACHMENTS = { "EngineR", "EngineL" };
	static readonly Vec3 UP = Vector( 0, 0, 50 );

	/// <summary>self.KBD of the entity.</summary>
	public StarGateKeyBoard? KBDI;
	public double NextPress;
	public bool FPV, HideHUD;

	/// <summary>The file level part of the client block, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_ships_cat" ) ?? Category;
		PrintName = SGLanguage.GetMessage( "entity_f302" ) ?? PrintName;
		// end
		// ENT.RenderGroup = RENDERGROUP_BOTH   (GAP: RenderGroup is not modelled)

		// if (StarGate==nil or StarGate.KeyBoard==nil or StarGate.KeyBoard.New==nil) then return end

		//########## Keybinder stuff
		KBD = new StarGateKeyBoard().New( "F302" );
		//Navigation
		KBD.SetDefaultKey( "FWD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+forward" ) ?? "W" ); // Forward
		KBD.SetDefaultKey( "SPD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+speed" ) ?? "SHIFT" ); //  Boost
		//Roll
		KBD.SetDefaultKey( "RL", "MWHEELDOWN" ); // Roll left
		KBD.SetDefaultKey( "RR", "MWHEELUP" ); // Roll right
		KBD.SetDefaultKey( "RROLL", "MOUSE3" ); // Reset Roll
		//Attack
		KBD.SetDefaultKey( "FIRE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack" ) ?? "MOUSE1" ); // Fire missiles
		KBD.SetDefaultKey( "TRACK", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack2" ) ?? "MOUSE2" ); // Track missiles
		//Special Actions
		KBD.SetDefaultKey( "CHGATK", "R" ); //  Toggle Bullets and Missiles
		KBD.SetDefaultKey( "WHEELS", StarGateKeyBoard.BINDS.GetValueOrDefault( "+duck" ) ?? "CTRL" );
		KBD.SetDefaultKey( "FLARES", "ALT" );
		KBD.SetDefaultKey( "EJECT", "2" );
		KBD.SetDefaultKey( "BRAKE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+jump" ) ?? "SPACE" );
		KBD.SetDefaultKey( "BOOST", "B" );
		KBD.SetDefaultKey( "COCKPIT", "3" );
		KBD.SetDefaultKey( "WINCH", "4" );
		//View
		KBD.SetDefaultKey( "Z+", "UPARROW" );
		KBD.SetDefaultKey( "Z-", "DOWNARROW" );
		KBD.SetDefaultKey( "A+", "LEFTARROW" );
		KBD.SetDefaultKey( "A-", "RIGHTARROW" );
		KBD.SetDefaultKey( "FPV", "1" );
		KBD.SetDefaultKey( "HIDE", "H" );

		KBD.SetDefaultKey( "BOOM", "BACKSPACE" );
		KBD.SetDefaultKey( "EXIT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+use" ) ?? "E" );

		var sw = ScrW() * 0.99;
		surface.CreateFont( "F302Font", new Dictionary<string, object?> { ["font"] = "Default", ["size"] = (sw / 1024) * 60, ["weight"] = 400.0, ["antialias"] = true, ["additive"] = false } );
		surface.CreateFont( "MainF302Font", new Dictionary<string, object?> { ["font"] = "Default", ["size"] = (sw / 1024) * 50, ["weight"] = 150.0, ["antialias"] = true, ["additive"] = false } );

		w.Register( "sg_vehicle_f302#cl", () => new SgVehicleF302Cl() );

		hook.Add( "CalcView", "SGF302CalcView", a => SGF302CalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, Convert.ToDouble( a[3] ) ) );
		usermessage.Hook( "302Data", SetData );
		hook.Add( "HUDPaint", "F302HUD", a => { F302Hud(); return null; } );
	}

	public SgVehicleF302Cl()
	{
		// ENT.Sounds = { Engine = Sound("f302/f302_Engine.wav") }
		EngineSoundPath = Sound( "f302/f302_Engine.wav" );
	}

	public override void Initialize()
	{
		base.Initialize();
		LocalPlayer()["Missiles"] = 0;
		Dist = -850;
		UDist = 250;
		NextPress = CurTime();
		KBDI = KBDI ?? KBD.CreateInstance( this );
		Vehicle = "F302";
	}

	// function SGF302CalcView(...) is a global of the Lua state
	public static CalcViewTable? SGF302CalcView( Entity Player, Vec3 Origin, Ang Angles, double FieldOfView )
	{
		var view = new CalcViewTable();

		var p = LocalPlayer();
		var self = p.GetNetworkedEntity( "ScriptedVehicle", null );
		var pass302 = p.GetNetworkedEntity( "302Seat", null );
		var Passenger = p.GetNetworkedBool( "302Passenger", false );

		if ( IsValid( self ) && self!.GetClass() == "sg_vehicle_f302" )
		{
			var f = (SgVehicleF302Cl)self;
			if ( !f.FPV )
			{
				var pos = self.GetPos() + self.GetUp() * f.UDist + LocalPlayer().GetAimVector().GetNormalized() * f.Dist;
				var face = ((self.GetPos() + Vector( 0, 0, 100 )) - pos).Angle();
				view.origin = pos;
				view.angles = face;
			}
			else
			{
				var pos = self.GetPos() + self.GetForward() * 130 + self.GetUp() * 40;
				var angle = self.GetAngles();
				view.origin = pos;
				view.angles = angle;
			}
			return view;
		}
		else if ( Passenger )
		{
			if ( IsValid( pass302 ) )
			{
				if ( pass302!.GetThirdPersonMode() )
				{
					var pos = pass302.GetPos() + pass302.GetUp() * 250 + LocalPlayer().GetAimVector().GetNormalized() * -850;
					var face = ((pass302.GetPos() + Vector( 0, 0, 100 )) - pos).Angle();
					view.origin = pos;
					view.angles = face;
					view.fov = null;
					return view;
				}
			}
		}
		return null;
	}

	//######## Thruster effect @ RononDex
	public void Effects( bool b )
	{
		var p = LocalPlayer();
		if ( !b ) return;
		var f302 = p.GetNetworkedEntity( "ScriptedVehicle", null );
		var roll = math.Rand( -90, 90 );
		var normal = (GetForward() * -1).GetNormalized();
		var Boost = GetNetworkedBool( "Boost" );
		bool drawfx;

		if ( Boost ) return;

		foreach ( var v in ATTACHMENTS )
		{
			var attach = GetAttachment( LookupAttachment( v ) );
			var pos = attach.Pos;

			if ( (f302 != null) && (f302.IsValid() && (f302 == this)) )
			{
				if ( v == "EngineR" && tobool( p["MissilesDisabled"] ) )
				{
					drawfx = false;
				}
				else
				{
					drawfx = true;
				}
				if ( (p.KeyDown( "F302", "FWD" )) && drawfx )
				{
					if ( StarGate.VisualsShips( "cl_F302_sprites" ) )
					{
						var aftbrn = FXEmitter.Add( "effects/fire_cloud1", pos );
						aftbrn.SetVelocity( normal * 2 );
						aftbrn.SetDieTime( 0.1 );
						aftbrn.SetStartAlpha( 255 );
						aftbrn.SetEndAlpha( 100 );
						aftbrn.SetStartSize( 30 );
						aftbrn.SetEndSize( 9 );
						aftbrn.SetColor( math.Rand( 220, 255 ), math.Rand( 220, 255 ), 185 );
						aftbrn.SetRoll( roll );

						var aftbrn2 = FXEmitter.Add( "sprites/orangecore1", pos );
						aftbrn2.SetVelocity( normal * 2 );
						aftbrn2.SetDieTime( 0.1 );
						aftbrn2.SetStartAlpha( 255 );
						aftbrn2.SetEndAlpha( 100 );
						aftbrn2.SetStartSize( 30 );
						aftbrn2.SetEndSize( 9 );
						aftbrn2.SetColor( math.Rand( 220, 255 ), math.Rand( 220, 255 ), 185 );
						aftbrn2.SetRoll( roll );
					}

					if ( StarGate.VisualsShips( "cl_F302_heatwave" ) )
					{
						var heatwv = FXEmitter.Add( "sprites/heatwave", pos );
						heatwv.SetVelocity( normal * 2 );
						heatwv.SetDieTime( 0.2 );
						heatwv.SetStartAlpha( 255 );
						heatwv.SetEndAlpha( 255 );
						heatwv.SetStartSize( 50 );
						heatwv.SetEndSize( 18 );
						heatwv.SetColor( 255, 255, 255 );
						heatwv.SetRoll( roll );
					}
				}
			}
		}
		//self.FXEmitter:Finish();
	}

	//########### The "Afterburner" effect @RononDex
	public void BoostFX( bool _ = false )
	{
		var pos = GetPos() + GetForward() * -230 + GetUp() * 10;
		var normal = (GetForward() * -1).GetNormalized();
		var roll = math.Rand( -90, 90 );
		var p = LocalPlayer();
		var f302 = p.GetNetworkedEntity( "ScriptedVehicle", null );
		var Boost = GetNWBool( "Boost" );

		if ( Boost )
		{
			var vel = f302!.GetVelocity();

			if ( StarGate.VisualsShips( "cl_F302_heatwave" ) )
			{
				var fx = FXEmitter.Add( "sprites/heatwave", pos );
				fx.SetVelocity( normal * 2 );
				fx.SetDieTime( 0.2 );
				fx.SetStartAlpha( 255 );
				fx.SetEndAlpha( 255 );
				fx.SetStartSize( 60 );
				fx.SetEndSize( 40 );
				fx.SetColor( 255, 255, 255 );
				fx.SetRoll( roll );
			}

			if ( StarGate.VisualsShips( "cl_F302_sprites" ) )
			{
				var fx2 = FXEmitter.Add( "effects/fire_cloud1", pos );
				fx2.SetVelocity( normal * 2 );
				fx2.SetDieTime( 0.3 );
				fx2.SetStartAlpha( 255 );
				fx2.SetEndAlpha( 255 );
				fx2.SetStartSize( 40 );
				fx2.SetEndSize( 25 );
				fx2.SetColor( math.Rand( 235, 255 ), math.Rand( 235, 255 ), 195 );
				fx2.SetRoll( roll );
			}
		}
	}

	public void Smoke( bool b )
	{
		var FWD = GetForward();
		var data = GetAttachment( LookupAttachment( "EngineR" ) );
		if ( !(data != null && data.Pos != null) ) return; // Old or no valid model - Don't draw!
		var pos = data.Pos;
		var p = LocalPlayer();
		var f302 = p.GetNetworkedEntity( "ScriptedVehicle", null );

		if ( b )
		{
			if ( IsValid( f302 ) && f302 == this )
			{
				var particle = FXEmitter.Add( "particles/smokey", pos );
				particle.SetVelocity( -100 * FWD + UP );
				particle.SetDieTime( 1 );
				particle.SetStartAlpha( 150 );
				particle.SetEndAlpha( 0 );
				particle.SetStartSize( 40 );
				particle.SetEndSize( 20 );
				particle.SetColor( 40, 40, 40 );
				particle.SetRoll( math.Rand( -90, 90 ) );

				//self.FXEmitter:Finish();
			}
		}
	}

	public override void Draw()
	{
		var p = LocalPlayer();
		var f302 = p.GetNetworkedEntity( "ScriptedVehicle", null );
		var Boost = GetNWBool( "Boost" );

		base.Draw();

		if ( WaterLevel() < 1 )
		{
			if ( !tobool( p["EngineDamaged"] ) )
			{
				if ( IsValid( f302 ) && (f302 == this) )
				{
					Effects( true );
				}
				else
				{
					Effects( false );
				}

				if ( (f302 != null) && (f302.IsValid()) )
				{
					if ( Boost )
					{
						BoostFX( true );
					}
					else
					{
						BoostFX( false );
					}
				}
			}
		}
		else
		{
			Effects( false );
		}

		if ( tobool( p["MissilesDisabled"] ) )
		{
			Smoke( true );
		}
		else
		{
			Smoke( false );
		}
	}

	static void SetData( UserMessage um )
	{
		var p = LocalPlayer();
		p["Missiles"] = um.ReadShort();
		p["MissilesDisabled"] = um.ReadBool();
		p["TurretsDisabled"] = um.ReadBool();
		p["EngineDamaged"] = um.ReadBool();
		p["Weapons"] = um.ReadString();
	}

	//############# HUD Stuff @RononDex
	static readonly WireColor GREEN = Color( 0, 255, 0, 255 );
	static readonly WireColor RED = Color( 255, 0, 0, 255 );
	static readonly WireColor BLUE = Color( 0, 0, 255, 255 );
	static readonly WireColor WHITE = Color( 255, 255, 255, 255 );
	static readonly int HUD = surface.GetTextureID( "VGUI/HUD/F302_HUD/F302_HUD" );

	static void F302Hud()
	{
		var hs = Hud;
		var w = ScrW();
		var h = ScrH();

		var p = LocalPlayer();
		var f302 = p.GetNWEntity( "F302" );
		var self = p.GetNetworkedEntity( "ScriptedVehicle", null );
		if ( !IsValid( self ) ) return;
		var health = math.Round( ((self!.GetNWInt( "health")) / 5.0) );
		var s = (SgVehicleF302Cl)self;
		if ( s.HideHUD ) return;

		if ( tobool( p["MissilesDisabled"] ) )
		{
			hs.MISSILE_COLOUR = RED;
		}

		if ( !tobool( p["MissilesDisabled"] ) )
		{
			if ( (p["Weapons"] as string) == "Missiles" )
			{
				hs.MISSILE_COLOUR = GREEN;
			}
			else
			{
				hs.MISSILE_COLOUR = WHITE;
			}
		}

		if ( !tobool( p["TurretsDisabled"] ) )
		{
			if ( (p["Weapons"] as string) == "Turrets" )
			{
				hs.TURRET_COLOUR = GREEN;
			}
			else
			{
				hs.TURRET_COLOUR = WHITE;
			}
		}

		if ( tobool( p["TurretsDisabled"] ) )
		{
			hs.TURRET_COLOUR = RED;
		}

		if ( tobool( p["EngineDamaged"] ) )
		{
			hs.ENGINE_COLOUR = RED;
		}

		if ( s.FPV )
		{
			hs.num = math.Approach( hs.num, h / 4 * -2.8, 10 );
			hs.mnum = math.Approach( hs.mnum, h / 4 * 0.70, 10 );
			hs.enum_ = math.Approach( hs.enum_, h / 4 * 0.4, 10 );
			hs.hnum = math.Approach( hs.hnum, h / 4 * 0.2, 10 );
		}
		else
		{
			hs.num = math.Approach( hs.num, 0, 10 );
			hs.mnum = math.Approach( hs.mnum, h / 4 * 3.5, 10 );
			hs.enum_ = math.Approach( hs.enum_, h / 4 * 3.2, 10 );
			hs.hnum = math.Approach( hs.hnum, h / 4 * 3, 10 );
		}

		if ( IsValid( f302 ) )
		{
			if ( f302 == self )
			{
				surface.SetTexture( HUD );
				surface.SetDrawColor( 255, 255, 255, 125 );
				surface.DrawTexturedRect( 0, hs.num, w, h );

				var missiles = Convert.ToInt32( p["Missiles"] ?? 0 );
				draw.DrawText( "Missiles", "MainF302Font", w / 4 * 1.5, hs.mnum, hs.MISSILE_COLOUR, 1 );
				draw.DrawText( "Turrets", "MainF302Font", w / 4 * 2.5, hs.mnum, hs.TURRET_COLOUR, 1 );
				draw.DrawText( "Engine", "MainF302Font", w / 4 * 2, hs.enum_, hs.ENGINE_COLOUR, 1 );
				draw.DrawText( "Hull:\n" + health + "%", "F302Font", w / 4 * 0.45, hs.hnum, WHITE, 1 );
				draw.DrawText( missiles + "/" + (4 - missiles), "F302Font", w / 4 * 3.55, hs.enum_, WHITE, 1 );
			}
		}
	}

	//######## Mainly Keyboard stuff @RononDex
	public override bool Think()
	{
		base.Think();

		var p = LocalPlayer();
		var f302 = p.GetNetworkedEntity( "ScriptedVehicle", null );

		if ( (IsValid( f302 )) && ((f302) == this) )
		{
			KBDI!.SetActive( true );
		}
		else
		{
			KBDI!.SetActive( false );
		}

		if ( (IsValid( f302 )) && ((f302) == this) )
		{
			if ( p.KeyDown( "F302", "Z+" ) )
			{
				Dist = Dist - 5;
			}
			else if ( p.KeyDown( "F302", "Z-" ) )
			{
				Dist = Dist + 5;
			}

			if ( p.KeyDown( "F302", "A+" ) )
			{
				UDist = UDist + 5;
			}
			else if ( p.KeyDown( "F302", "A-" ) )
			{
				UDist = UDist - 5;
			}

			if ( NextPress < CurTime() )
			{
				if ( p.KeyDown( Vehicle, "HIDE" ) )
				{
					if ( HideHUD )
					{
						HideHUD = false;
					}
					else
					{
						HideHUD = true;
					}
					NextPress = CurTime() + 1;
				}

				if ( p.KeyDown( Vehicle, "FPV" ) )
				{
					if ( FPV )
					{
						FPV = false;
					}
					else
					{
						FPV = true;
					}
					NextPress = CurTime() + 1;
				}
			}
		}
		return false;
	}
}

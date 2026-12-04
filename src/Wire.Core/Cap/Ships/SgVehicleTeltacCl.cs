using System;
using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/sg_vehicle_teltac.lua: the CLIENT block (keybinder "Teltak", the CalcView, the hyperdrive / cooldown / health HUD). ENT.Base = "sg_vehicle_base".</summary>
public class SgVehicleTeltacCl : SgVehicleBaseCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string Category = "Stargate Carter Addon Pack: Ships";
	public static string PrintName = "TelTak";

	public double EntHealth = 20000; // ENT.EntHealth = 20000; (shared)
	public bool ViewOverride = true; // ENT.ViewOverride = true;

	// local KBD / MaxCharge: file locals of the client's Lua state, so one per world (a static was shared by every world)
	static StarGateKeyBoard KBD { get => (StarGateKeyBoard)GmodWorld.Current.Wire.Globals["sg_vehicle_teltac#cl.KBD"]; set => GmodWorld.Current.Wire.Globals["sg_vehicle_teltac#cl.KBD"] = value; }
	static double MaxCharge { get => GmodWorld.Current.Wire.Globals.TryGetValue( "sg_vehicle_teltac#cl.MaxCharge", out var v ) ? (double)v : 0; set => GmodWorld.Current.Wire.Globals["sg_vehicle_teltac#cl.MaxCharge"] = value; }
	// local ChargeWidth / HealthWidth / CooldownWidth = 100
	static double ChargeWidth { get => GmodWorld.Current.Wire.Globals.TryGetValue( "sg_vehicle_teltac#cl.ChargeWidth", out var v ) ? (double)v : 100; set => GmodWorld.Current.Wire.Globals["sg_vehicle_teltac#cl.ChargeWidth"] = value; }
	static double HealthWidth { get => GmodWorld.Current.Wire.Globals.TryGetValue( "sg_vehicle_teltac#cl.HealthWidth", out var v ) ? (double)v : 100; set => GmodWorld.Current.Wire.Globals["sg_vehicle_teltac#cl.HealthWidth"] = value; }
	static double CooldownWidth { get => GmodWorld.Current.Wire.Globals.TryGetValue( "sg_vehicle_teltac#cl.CooldownWidth", out var v ) ? (double)v : 100; set => GmodWorld.Current.Wire.Globals["sg_vehicle_teltac#cl.CooldownWidth"] = value; }

	/// <summary>self.KBD of the entity.</summary>
	public StarGateKeyBoard? KBDI;
	public double NextPress;
	public int FPV;

	/// <summary>The file level part of the client block, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_ships_cat" ) ?? Category;
		PrintName = SGLanguage.GetMessage( "entity_teltak" ) ?? PrintName;
		// end

		// if (StarGate==nil or StarGate.KeyBoard==nil or StarGate.KeyBoard.New==nil) then return end

		//########## Keybinder stuff
		KBD = new StarGateKeyBoard().New( "Teltak" );
		//Navigation
		KBD.SetDefaultKey( "FWD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+forward" ) ?? "W" ); // Forward
		KBD.SetDefaultKey( "LEFT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveleft" ) ?? "A" ); // Forward
		KBD.SetDefaultKey( "RIGHT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveright" ) ?? "D" ); // Forward
		KBD.SetDefaultKey( "BACK", StarGateKeyBoard.BINDS.GetValueOrDefault( "+back" ) ?? "S" ); // Forward
		KBD.SetDefaultKey( "UP", StarGateKeyBoard.BINDS.GetValueOrDefault( "+jump" ) ?? "SPACE" ); // Forward
		KBD.SetDefaultKey( "DOWN", StarGateKeyBoard.BINDS.GetValueOrDefault( "+duck" ) ?? "CTRL" ); // Forward
		KBD.SetDefaultKey( "SPD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+speed" ) ?? "SHIFT" );
		KBD.SetDefaultKey( "LAND", "ENTER" );
		//Roll
		KBD.SetDefaultKey( "RL", "MWHEELDOWN" ); // Roll left
		KBD.SetDefaultKey( "RR", "MWHEELUP" ); // Roll right
		KBD.SetDefaultKey( "RROLL", "MOUSE3" ); // Reset Roll
		//Attack
		KBD.SetDefaultKey( "FIRE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack" ) ?? "MOUSE1" ); // Fire blasts
		//Special Actions
		KBD.SetDefaultKey( "RROLL", "MOUSE3" ); // Reset roll
		KBD.SetDefaultKey( "BOOM", "BACKSPACE" );
		KBD.SetDefaultKey( "CLOAK", "ALT" );
		KBD.SetDefaultKey( "DOOR", "2" );
		KBD.SetDefaultKey( "HYPERSPACE", "R" );

		//View
		KBD.SetDefaultKey( "Z+", "UPARROW" );
		KBD.SetDefaultKey( "Z-", "DOWNARROW" );
		KBD.SetDefaultKey( "A+", "LEFTARROW" );
		KBD.SetDefaultKey( "A-", "RIGHTARROW" );
		KBD.SetDefaultKey( "FPV", "1" );

		KBD.SetDefaultKey( "EXIT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+use" ) ?? "E" );

		w.Register( "sg_vehicle_teltac#cl", () => new SgVehicleTeltacCl() );

		hook.Add( "CalcView", "SGTeltakCalcView", a => SGTeltakCalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, Convert.ToDouble( a[3] ) ) );
		hook.Add( "HUDPaint", "TeltakHUD", a => { PrintHUD(); return null; } );
	}

	public SgVehicleTeltacCl()
	{
		// ENT.IsSGVehicleCustomView = true (shared)
		IsSGVehicleCustomView = true;
		// ENT.Sounds = { Engine = Sound("vehicles/AlkeshEngine.wav") }
		EngineSoundPath = Sound( "vehicles/AlkeshEngine.wav" );
	}

	public override void Initialize()
	{
		Dist = -1160;
		UDist = 450;
		KBDI = KBDI ?? KBD.CreateInstance( this );
		base.Initialize();
		Vehicle = "Teltak";
		NextPress = CurTime();
		FPV = 0;
		//MaxCharge = LocalPlayer():GetNWInt("MaxCharge") or 15000;
		MaxCharge = StarGateCfg.Get( "teltak", "jump_distance", 15000.0 );
	}

	static CalcViewTable? SGTeltakCalcView( Entity Player, Vec3 Origin, Ang Angles, double FieldOfView )
	{
		var view = new CalcViewTable();

		var p = LocalPlayer();
		var self = p.GetNetworkedEntity( "ScriptedVehicle", null );

		if ( IsValid( self ) && self!.GetClass() == "sg_vehicle_teltac" )
		{
			var t = (SgVehicleTeltacCl)self;
			if ( t.FPV == 0 )
			{
				var pos = t.GetPos() + t.GetUp() * t.UDist + LocalPlayer().GetAimVector().GetNormalized() * t.Dist;
				var face = ((t.GetPos() + Vector( 0, 0, 100 )) - pos).Angle();
				view.origin = pos;
				view.angles = face;
			}
			else if ( t.FPV == 1 )
			{
				var pos = t.GetPos() + t.GetForward() * 500 + t.GetUp() * 130 + t.GetRight() * 30;
				var angle = t.GetAngles();
				view.origin = pos;
				view.angles = angle;
			}
			else if ( t.FPV == 2 )
			{
				var pos = t.LocalToWorld( Vector( 0, 0, 10 ) );
				var angle = t.GetAngles() + Angle( 90, 0, 0 );
				view.origin = pos;
				view.angles = angle;
			}
			return view;
		}
		return null;
	}

	//######## Mainly Keyboard stuff @RononDex
	public override bool Think()
	{
		base.Think();

		var p = LocalPlayer();
		var vehicle = p.GetNetworkedEntity( "ScriptedVehicle", null );

		if ( vehicle != null && vehicle == this && IsValid( vehicle ) )
		{
			KBDI!.SetActive( true );
			StartClientsideSound( "Normal" );
		}
		else
		{
			KBDI!.SetActive( false );
			StopClientsideSound( "Normal" );
		}

		if ( vehicle != null && vehicle == this && IsValid( vehicle ) )
		{
			if ( p.KeyDown( Vehicle, "Z+" ) )
			{
				Dist = Dist - 5;
			}
			else if ( p.KeyDown( Vehicle, "Z-" ) )
			{
				Dist = Dist + 5;
			}

			if ( p.KeyDown( Vehicle, "A+" ) )
			{
				UDist = UDist + 5;
			}
			else if ( p.KeyDown( Vehicle, "A-" ) )
			{
				UDist = UDist - 5;
			}

			if ( p.KeyDown( Vehicle, "FPV" ) && NextPress < CurTime() )
			{
				if ( FPV == 2 ) FPV = 0;
				else
				{
					FPV = FPV + 1;
				}
				NextPress = CurTime() + 1;
			}
		}
		return false;
	}

	//########### All HUD Related stuff is below @ RononDex
	public static void PrintHUD()
	{
		// local hudpos = { hyperx = ScrW()/2, hypery = ScrH()/10*9, coolx = ScrW()/4*3, cooly = ScrH()/10*9, healthx = ScrW()/4, healthy = ScrH()/10*9 }
		var hudpos = new { hyperx = (ScrW() / 2), hypery = (ScrH() / 10 * 9), coolx = (ScrW() / 4 * 3), cooly = (ScrH() / 10 * 9), healthx = (ScrW() / 4), healthy = (ScrH() / 10 * 9) };

		var p = LocalPlayer();
		var self = p.GetNetworkedEntity( "ScriptedVehicle", null );
		var Charging = p.GetNWBool( "Charging" );
		var Teltak = p.GetNetworkedEntity( "Teltak" );

		var Charge = p.GetNWInt( "Charge" );
		var Cooldown = math.Round( p.GetNWInt( "BeamCooldown" ) );

		if ( IsValid( self ) )
		{
			if ( IsValid( Teltak ) && Teltak == self )
			{
				if ( Charging )
				{
					var charge = math.Round( Charge / MaxCharge * 100 );
					WireColor TextColour;
					if ( Charge >= (MaxCharge / 4) )
					{
						TextColour = Color( 0, 255, 0, 255 );
					}
					else
					{
						TextColour = Color( 255, 255, 255, 255 );
					}

					var HUDBox = draw.WordBox( 8, hudpos.hyperx - ChargeWidth / 2, hudpos.hypery, "Hyperdrive Charge: " + charge + "%", "ScoreboardText", Color( 50, 50, 75, 100 ), TextColour );
					ChargeWidth = HUDBox;
				}

				if ( Cooldown > 0 )
				{
					var CooldownBox = draw.WordBox( 8, hudpos.coolx - CooldownWidth / 2, hudpos.cooly, "Beam Cooldown: " + Cooldown + " seconds", "ScoreboardText", Color( 50, 50, 75, 100 ), Color( 255, 255, 255, 255 ) );
					CooldownWidth = CooldownBox;
				}

				var Health = math.Round( Teltak!.GetNWInt( "health" ) / ((SgVehicleTeltacCl)Teltak).EntHealth * 100 );
				var HealthBox = draw.WordBox( 8, hudpos.healthx - HealthWidth / 2, hudpos.healthy, "Health: " + Health + "%", "ScoreboardText", Color( 50, 50, 75, 100 ), Color( 255, 255, 255, 255 ) );
				HealthWidth = HealthBox;
			}
		}
	}
}

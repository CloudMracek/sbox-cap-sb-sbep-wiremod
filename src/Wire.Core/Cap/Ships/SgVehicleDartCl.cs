using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/sg_vehicle_dart.lua: the CLIENT block (keybinder "Dart", heat wave of the engine, camera keys). ENT.Base = "sg_vehicle_base".</summary>
public class SgVehicleDartCl : SgVehicleBaseCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string Category = "Stargate Carter Addon Pack: Ships";
	public static string PrintName = "Wraith Dart";

	// local KBD: a file local of the client's Lua state, so one per world (a static was shared by every world)
	static StarGateKeyBoard KBD { get => (StarGateKeyBoard)GmodWorld.Current.Wire.Globals["sg_vehicle_dart#cl.KBD"]; set => GmodWorld.Current.Wire.Globals["sg_vehicle_dart#cl.KBD"] = value; }

	/// <summary>self.KBD of the entity.</summary>
	public StarGateKeyBoard? KBDI;

	/// <summary>The file level part of the client block, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_ships_cat" ) ?? Category;
		PrintName = SGLanguage.GetMessage( "entity_dart" ) ?? PrintName;
		// end

		// if (StarGate==nil or StarGate.KeyBoard==nil or StarGate.KeyBoard.New==nil) then return end

		//########## Keybinder stuff
		KBD = new StarGateKeyBoard().New( "Dart" );
		//Navigation
		KBD.SetDefaultKey( "FWD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+forward" ) ?? "W" ); // Forward
		KBD.SetDefaultKey( "SPD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+speed" ) ?? "SHIFT" ); //  Boost
		KBD.SetDefaultKey( "UP", StarGateKeyBoard.BINDS.GetValueOrDefault( "+jump" ) ?? "SPACE" );
		KBD.SetDefaultKey( "DOWN", StarGateKeyBoard.BINDS.GetValueOrDefault( "+duck" ) ?? "CTRL" );
		KBD.SetDefaultKey( "LEFT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveleft" ) ?? "A" );
		KBD.SetDefaultKey( "RIGHT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveright" ) ?? "D" );
		//Roll
		KBD.SetDefaultKey( "RL", "MWHEELDOWN" ); // Roll left
		KBD.SetDefaultKey( "RR", "MWHEELUP" ); // Roll right
		KBD.SetDefaultKey( "RROLL", "MOUSE3" ); // Reset Roll
		//Attack
		KBD.SetDefaultKey( "FIRE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack" ) ?? "MOUSE1" ); // Fire
		//Special Actions
		KBD.SetDefaultKey( "SUCK", "C" ); //  Cull
		KBD.SetDefaultKey( "SPIT", "ALT" ); // UnCull
		KBD.SetDefaultKey( "DHD", "R" ); // DHD
		//View
		KBD.SetDefaultKey( "Z+", "UPARROW" );
		KBD.SetDefaultKey( "Z-", "DOWNARROW" );
		KBD.SetDefaultKey( "A+", "LEFTARROW" );
		KBD.SetDefaultKey( "A-", "RIGHTARROW" );

		KBD.SetDefaultKey( "BOOM", "BACKSPACE" );
		KBD.SetDefaultKey( "EXIT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+use" ) ?? "E" );

		w.Register( "sg_vehicle_dart#cl", () => new SgVehicleDartCl() );
	}

	public SgVehicleDartCl()
	{
		// ENT.Sounds = { Engine = Sound("vehicles/DartEngine.wav") }
		EngineSoundPath = Sound( "vehicles/DartEngine.wav" );
	}

	public override void Initialize()
	{
		base.Initialize();
		LocalPlayer()["Missiles"] = 0.0;
		Dist = -650;
		UDist = 190;
		KBDI = KBDI ?? KBD.CreateInstance( this );
		Vehicle = "Dart";
	}

	public void Effects()
	{
		var pos = GetPos() + GetForward() * -100 + GetUp() * 25;
		var data = GetAttachment( LookupAttachment( "Engine" ) ); //@Madman07
		if ( data == null ) return;

		var p = LocalPlayer();
		var dart = p.GetNetworkedEntity( "ScriptedVehicle", null );
		var roll = math.Rand( -90, 90 );
		var normal = (GetForward() * -1).GetNormalized();

		if ( dart != null && IsValid( dart ) && dart == this )
		{
			if ( StarGate.VisualsShips( "cl_dart_heatwave" ) )
			{
				var heatwv = FXEmitter.Add( "sprites/heatwave", data.Pos );
				heatwv.SetVelocity( normal * 2 );
				heatwv.SetDieTime( 0.2 );
				heatwv.SetStartAlpha( 255 );
				heatwv.SetEndAlpha( 255 );
				heatwv.SetStartSize( 50 );
				heatwv.SetEndSize( 18 );
				heatwv.SetColor( 0, 95, 155 );
				heatwv.SetRoll( roll );
			}
		}
		//self.FXEmitter:Finish()
	}

	public override void Draw()
	{
		var p = LocalPlayer();
		var dart = p.GetNetworkedEntity( "ScriptedVehicle", null );

		base.Draw();

		if ( dart != null && IsValid( dart ) )
		{
			if ( p.KeyDown( "Dart", "FWD" ) )
			{
				Effects(); // Effects(true)
			}
			else
			{
				Effects(); // Effects(false)
			}
		}
	}

	//######## Mainly Keyboard stuff @RononDex
	public override bool Think()
	{
		base.Think();

		var p = LocalPlayer();
		var dart = p.GetNetworkedEntity( "ScriptedVehicle", null );

		if ( dart != null && dart == this && IsValid( dart ) )
		{
			KBDI!.SetActive( true );
		}
		else
		{
			KBDI!.SetActive( false );
		}

		if ( dart != null && dart == this && IsValid( dart ) )
		{
			if ( p.KeyDown( "Dart", "Z+" ) )
			{
				Dist = Dist - 5;
			}
			else if ( p.KeyDown( "Dart", "Z-" ) )
			{
				Dist = Dist + 5;
			}

			if ( p.KeyDown( "Dart", "A+" ) )
			{
				UDist = UDist + 5;
			}
			else if ( p.KeyDown( "Dart", "A-" ) )
			{
				UDist = UDist - 5;
			}
		}
		return false;
	}
}

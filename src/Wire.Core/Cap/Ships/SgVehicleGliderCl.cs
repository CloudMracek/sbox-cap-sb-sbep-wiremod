using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/sg_vehicle_glider.lua: the CLIENT block (keybinder "DeathGlider", camera keys). ENT.Base = "sg_vehicle_base".</summary>
public class SgVehicleGliderCl : SgVehicleBaseCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string Category = "Stargate Carter Addon Pack: Ships";
	public static string PrintName = "Death Glider";

	// local KBD: a file local of the client's Lua state, so one per world (a static was shared by every world)
	static StarGateKeyBoard KBD { get => (StarGateKeyBoard)GmodWorld.Current.Wire.Globals["sg_vehicle_glider#cl.KBD"]; set => GmodWorld.Current.Wire.Globals["sg_vehicle_glider#cl.KBD"] = value; }

	/// <summary>self.KBD of the entity.</summary>
	public StarGateKeyBoard? KBDI;
	public bool FirstPerson;
	public double lastswitch, on1;

	/// <summary>The file level part of the client block, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_ships_cat" ) ?? Category;
		PrintName = SGLanguage.GetMessage( "entity_death_glider" ) ?? PrintName;
		// end

		// if (StarGate==nil or StarGate.KeyBoard==nil or StarGate.KeyBoard.New==nil) then return end

		//########## Keybinder stuff
		KBD = new StarGateKeyBoard().New( "DeathGlider" );
		//Navigation
		KBD.SetDefaultKey( "FWD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+forward" ) ?? "W" ); // Forward
		KBD.SetDefaultKey( "SPD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+speed" ) ?? "SHIFT" );
		//Roll
		KBD.SetDefaultKey( "RL", "MWHEELDOWN" ); // Roll left
		KBD.SetDefaultKey( "RR", "MWHEELUP" ); // Roll right
		KBD.SetDefaultKey( "RROLL", "MOUSE3" ); // Reset Roll
		//Attack
		KBD.SetDefaultKey( "FIRE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack" ) ?? "MOUSE1" ); // Fire blasts
		//Special Actions
		KBD.SetDefaultKey( "RROLL", "MOUSE3" ); // Reset roll
		KBD.SetDefaultKey( "BOOM", "BACKSPACE" );

		//View
		KBD.SetDefaultKey( "Z+", "UPARROW" );
		KBD.SetDefaultKey( "Z-", "DOWNARROW" );
		KBD.SetDefaultKey( "A+", "LEFTARROW" );
		KBD.SetDefaultKey( "A-", "RIGHTARROW" );
		KBD.SetDefaultKey( "VIEW", "1" );

		KBD.SetDefaultKey( "EXIT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+use" ) ?? "E" );

		w.Register( "sg_vehicle_glider#cl", () => new SgVehicleGliderCl() );
	}

	public SgVehicleGliderCl()
	{
		// ENT.RenderGroup = RENDERGROUP_BOTH   (GAP: RenderGroup is not modelled)
		// ENT.Sounds = { Engine = Sound("glider/deathglideridleoutside.wav") }
		EngineSoundPath = Sound( "glider/deathglideridleoutside.wav" );
	}

	public override void Initialize()
	{
		Dist = -850;
		UDist = 250;
		FirstPerson = false;
		lastswitch = CurTime();
		on1 = 0;
		KBDI = KBDI ?? KBD.CreateInstance( this );
		base.Initialize();
		Vehicle = "DeathGlider";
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
		}
		return false;
	}
}

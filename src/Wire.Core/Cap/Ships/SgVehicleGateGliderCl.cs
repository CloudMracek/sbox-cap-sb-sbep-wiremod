using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/sg_vehicle_gate_glider.lua: the CLIENT block (keybinder "GateGlider", camera keys). ENT.Base = "sg_vehicle_base".</summary>
public class SgVehicleGateGliderCl : SgVehicleBaseCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string Category = "Stargate Carter Addon Pack: Ships";
	public static string PrintName = "Gate Glider";

	// local KBD: a file local of the client's Lua state, so one per world (a static was shared by every world)
	static StarGateKeyBoard KBD { get => (StarGateKeyBoard)GmodWorld.Current.Wire.Globals["sg_vehicle_gate_glider#cl.KBD"]; set => GmodWorld.Current.Wire.Globals["sg_vehicle_gate_glider#cl.KBD"] = value; }

	/// <summary>self.KBD of the entity.</summary>
	public StarGateKeyBoard? KBDI;
	public bool FirstPerson;

	/// <summary>The file level part of the client block, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_ships_cat" ) ?? Category;
		PrintName = SGLanguage.GetMessage( "entity_gate_glider" ) ?? PrintName;
		// end
		// ENT.RenderGroup = RENDERGROUP_BOTH   (GAP: RenderGroup is not modelled)

		// if (StarGate==nil or StarGate.KeyBoard==nil or StarGate.KeyBoard.New==nil) then return end

		//########## Keybinder stuff
		KBD = new StarGateKeyBoard().New( "GateGlider" );
		//Navigation
		KBD.SetDefaultKey( "FWD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+forward" ) ?? "W" ); // Forward
		KBD.SetDefaultKey( "LEFT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveleft" ) ?? "A" );
		KBD.SetDefaultKey( "RIGHT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveright" ) ?? "D" );
		KBD.SetDefaultKey( "BACK", StarGateKeyBoard.BINDS.GetValueOrDefault( "+back" ) ?? "S" );
		KBD.SetDefaultKey( "UP", StarGateKeyBoard.BINDS.GetValueOrDefault( "+jump" ) ?? "SPACE" );
		KBD.SetDefaultKey( "DOWN", StarGateKeyBoard.BINDS.GetValueOrDefault( "+duck" ) ?? "CTRL" );
		KBD.SetDefaultKey( "SPD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+speed" ) ?? "SHIFT" );
		//Roll
		KBD.SetDefaultKey( "RL", "MWHEELDOWN" ); // Roll left
		KBD.SetDefaultKey( "RR", "MWHEELUP" ); // Roll right
		KBD.SetDefaultKey( "RROLL", "MOUSE3" ); // Reset Roll
		//Attack
		KBD.SetDefaultKey( "FIRE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack" ) ?? "MOUSE1" );
		KBD.SetDefaultKey( "TRACK", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack2" ) ?? "MOUSE2" );
		//Special Actions
		KBD.SetDefaultKey( "DHD", "R" );
		KBD.SetDefaultKey( "BOOM", "BACKSPACE" );
		//View
		KBD.SetDefaultKey( "VIEW", "1" );
		KBD.SetDefaultKey( "Z+", "UPARROW" );
		KBD.SetDefaultKey( "Z-", "DOWNARROW" );
		KBD.SetDefaultKey( "A+", "LEFTARROW" );
		KBD.SetDefaultKey( "A-", "RIGHTARROW" );

		KBD.SetDefaultKey( "EXIT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+use" ) ?? "E" );

		w.Register( "sg_vehicle_gate_glider#cl", () => new SgVehicleGateGliderCl() );
		// function SGGGCalcView(...) ... hook.Add("CalcView", "SGGGCalcView", SGGGCalcView)   (inside a --[[ ]] block comment in the Lua: dead code)
	}

	public SgVehicleGateGliderCl()
	{
		// ENT.Sounds = { Engine = Sound("glider/deathglideridleoutside.wav") }
		EngineSoundPath = Sound( "glider/deathglideridleoutside.wav" );
	}

	public override void Initialize()
	{
		base.Initialize();
		Dist = -750;
		UDist = 120;
		KBDI = KBDI ?? KBD.CreateInstance( this );
		FirstPerson = false;
		Vehicle = "GateGlider";
	}

	//######## Mainly Keyboard stuff @RononDex
	public override bool Think()
	{
		base.Think();

		var p = LocalPlayer();
		var GateGlider = p.GetNetworkedEntity( "ScriptedVehicle", null );

		if ( GateGlider != null && GateGlider == this && IsValid( GateGlider ) )
		{
			KBDI!.SetActive( true );
		}
		else
		{
			KBDI!.SetActive( false );
		}

		if ( GateGlider != null && GateGlider == this && IsValid( GateGlider ) )
		{
			if ( p.KeyDown( "GateGlider", "Z+" ) )
			{
				Dist = Dist - 5;
			}
			else if ( p.KeyDown( "GateGlider", "Z-" ) )
			{
				Dist = Dist + 5;
			}

			if ( p.KeyDown( "GateGlider", "VIEW" ) )
			{
				if ( FirstPerson )
				{
					FirstPerson = false;
				}
				else
				{
					FirstPerson = true;
				}
			}

			if ( p.KeyDown( "GateGlider", "A+" ) )
			{
				UDist = UDist + 5;
			}
			else if ( p.KeyDown( "GateGlider", "A-" ) )
			{
				UDist = UDist - 5;
			}
		}
		return false;
	}
}

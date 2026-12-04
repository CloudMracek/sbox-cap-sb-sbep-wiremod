using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/cap_console.lua (Madman07): the console of the CAP maps, its lamp lights while a player is near (or on a wire press).</summary>
public class CapConsole : Entity
{
	public string Base = "base_anim";
	public override string? Type => "anim";
	public string PrintName = "Cap Console";
	public string Author = "Madman07";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Cap Console";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: the module is always there)

	// AddCSLuaFile();

	public bool Pressed, Auto, Light;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Pressed = false;
		CreateWireInputs( "Disable Auto-mode", "Pressed", "Disable Use" );
		CreateWireOutputs( "Active" );
		Auto = true;
	}

	public override bool Think()
	{
		if ( !Auto ) return false;
		var ply = StarGate.FindPlayer( GetPos(), 400 );

		if ( ply && !Light )
		{
			Light = true;
			SetSkin( 1 );
		}
		else if ( !ply && Light )
		{
			Light = false;
			SetSkin( 0 );
		}

		NextThink( CurTime() + 0.5 );
		return true;
	}

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Pressed" )
		{
			PressConsole( util.tobool( value ) );
		}
		else if ( variable == "Disable Auto-mode" )
		{
			if ( Convert.ToDouble( value ?? 0 ) > 0 ) Auto = false;
			else Auto = true;
		}
	}

	public override void Use( Entity? activator )
	{
		if ( GetWire( "Disable Use", 0 ) > 0 ) return;
		PressConsole( !Pressed );
	}

	public void PressConsole( bool pressed )
	{
		if ( Auto ) return;
		if ( pressed )
		{
			Pressed = true;
			SetSkin( 1 );
			Light = true;
			SetWire( "Active", 1 );
		}
		else
		{
			Pressed = false;
			SetSkin( 0 );
			Light = true;
			SetWire( "Active", 0 );
		}
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "cap_console", () => new CapConsole() );
	}
}

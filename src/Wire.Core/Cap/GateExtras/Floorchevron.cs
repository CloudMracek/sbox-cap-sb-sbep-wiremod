using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.GateExtras;

/// <summary>lua/entities/floorchevron.lua (Llapp), the SERVER block: the floor chevron of the Universe gate. stargate_universe calls ENT:FloorChev(skin).</summary>
public class FloorchevronEntity : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Gate bearing";
	public string Author = "Llapp";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Gate bearing";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see GateExtrasClasses.Register)
	// AddCSLuaFile()

	public string[] Models =
	{
		"models/the_sniper_9/universe/stargate/floorchevron.mdl",
		"models/boba_Fett/ramps/sgu_ramp/floor_chev.mdl",
	};
	public string[] Materials =
	{
		"The_Sniper_9/Universe/Stargate/UniverseChevronOn.vmt",
		"The_Sniper_9/Universe/Stargate/UniverseChevronOff.vmt",
	};

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		//################# Set physic and entity properties
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.SetMass( 20 );
		}

		this["BearingMode"] = false;

		CreateWireInputs( "Bearing Mode" );
		CreateWireOutputs( "Activated" );
	}

	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Bearing Mode" )
		{
			if ( System.Convert.ToDouble( v ?? 0.0 ) > 0 )
				this["BearingMode"] = true;
			else
				this["BearingMode"] = false;
		}
	}

	public override void FloorChev( bool skin )
	{
		if ( skin )
		{
			// Lua compares the strings as they are (case sensitive), the shim's GetModel answers the path the Lua set
			if ( GetModel() == Models[0] )
				SetMaterial( Materials[0] );
			else
				Fire( "skin", 1 );
			SetWire( "Activated", true );
		}
		else
		{
			if ( GetModel() == Models[0] )
				SetMaterial( Materials[1] );
			else
				Fire( "skin", 2 );
			SetWire( "Activated", false );
		}
	}

	// end
}

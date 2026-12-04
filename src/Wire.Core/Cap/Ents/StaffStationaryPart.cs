using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/staff_stationary_part.lua (Madman07, AlexALX): the SERVER block.</summary>
public class StaffStationaryPartEntity : Entity
{
	/*
		Stationary Staff Weapon
		Copyright (C) 2010 Madman07, AlexALX
	*/

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Stationary Staff Weapon";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "Kill the Tau'ri!";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	/// <summary>self.Base (the Lua overwrites the class field Base with the entity that owns the part: ent1.Base = self.Entity).</summary>
	public Entity? Base_;

	//-----------------------------------INITIALISE----------------------------------

	public override void Initialize()
	{

		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetUseType( SIMPLE_USE );
		Base_ = Base_; // self.Base = self.Base or NULL;

		var phys = GetPhysicsObject();
		if ( IsValid( phys ) ) { phys!.EnableGravity( false ); phys.SetMass( 20 ); }

	}


	public override void Use( Entity? activator )
	{
		Base_!.Use( activator );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "staff_stationary_part", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		w.Register( "staff_stationary_part", () => new StaffStationaryPartEntity() );
	}
}

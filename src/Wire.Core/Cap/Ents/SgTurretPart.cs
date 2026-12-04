using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/sg_turret_part.lua (Madman07): SERVER and CLIENT blocks.</summary>
public class SgTurretPartEntity : Entity
{
	/*
		SG Turret Base Part
		Copyright (C) 2011 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Stargate Turret Part";
	public string Author = "Madman07";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false; ENT.AutomaticFrameAdvance = true

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Entity? Parent;
	public bool Anim;
	/// <summary>ent.Glow / ent.Time: the light parts of sg_turret_destmain carry them.</summary>
	public bool Glow;
	public double Time;

	public override void Initialize()
	{
		WantsTouch = true; // GAP: the shim raises StartTouch only for entities that ask
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		CreateWireInputs( "Fire [NORMAL]", "Active [NORMAL]", "Vector [VECTOR]", "Entity [ENTITY]" );

		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.Wake();
			phys.EnableGravity( false );
			construct.SetPhysProp( null, this, 0, null, GravityToggle: false );
		}

		Anim = false;
	}

	public override void TriggerInput( string variable, object? value )
	{
		if ( IsValid( Parent ) )
		{
			var p = (ISgTurretWire)Parent!;
			if ( variable == "Vector" ) p.WireVec = value;
			else if ( variable == "Entity" ) p.WireEnt = value;
			else if ( variable == "Fire" ) p.WireShoot = value;
			else if ( variable == "Active" ) p.WireActive = value;
		}
	}

	public override bool Think()
	{
		if ( Anim )
		{
			NextThink( CurTime() );
			return true;
		}
		return false;
	}

	public override void StartTouch( Entity ent )
	{
		if ( IsValid( Parent ) ) Parent!.StartTouch( ent );
	}

	public override void OnRemove()
	{
		if ( timer.Exists( EntIndex() + "Anim" ) ) timer.Destroy( EntIndex() + "Anim" );
	}

	public void DoAnim( double time, string name )
	{
		Anim = true;
		timer.Create( EntIndex() + "Anim", time, 1, () =>
		{
			Anim = false;
		} );

		var seq = LookupSequence( name );
		ResetSequence( seq );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_turret_part", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	// if CLIENT then
	// ENT.RenderGroup = RENDERGROUP_TRANSLUCENT   (GAP: the render group of the client model is the engine layer's)
	// end

	public static void Register( GmodWorld w ) => w.Register( "sg_turret_part", () => new SgTurretPartEntity() );
}

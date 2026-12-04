using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/sg_adrenaline_thrown.lua (Gmod4phun, AlexALX): the thrown adrenaline shot, SERVER and CLIENT blocks.</summary>
public class SgAdrenalineThrownEntity : Entity
{
	// ENT.Type = "anim"; ENT.Base = "base_entity"
	public string PrintName = "Adrenaline";
	public string Author = "Gmod4phun, AlexALX";

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: see GateExtrasClasses.Register)
	// AddCSLuaFile()

	public override void Initialize()
	{
		SetModel( "models/pg_props/pg_stargate/pg_shot.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		//self:SetCollisionGroup(COLLISION_GROUP_NONE)
		var phys = GetPhysicsObject();

		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
		}
	}

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ent = ents.Create( "sg_adrenaline_thrown" );
		ent.SetPos( tr.HitPos + tr.HitNormal * 16 );
		ent.Spawn();
		ent.Activate();

		return ent;
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmginfo )
	{
		//self:GetPhysicsObject():AddVelocity(dmginfo:GetDamageForce() * 0.1)
	}

	public override void Touch( Entity activator )
	{
		if ( activator.IsPlayer() && !IsValid( activator.GetWeapon( "sg_adrenaline" ) ) )
		{
			activator.Give( "sg_adrenaline" );
			activator.EmitSound( "items/ammo_pickup.wav", 100, 100 );
			Remove();
		}
	}

	public override void OnRemove()
	{
		// return false
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_adrenaline_thrown", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	/// <summary>The file body at load: scripted_ents.Register of "sg_adrenaline_thrown" and its client half.</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "sg_adrenaline_thrown", () => new SgAdrenalineThrownEntity { WantsTouch = true }, SgAdrenalineThrownEntity.SpawnFunction );
		w.Register( "sg_adrenaline_thrown#cl", () => new SgAdrenalineThrownCl() );
	}
}

/// <summary>lua/entities/sg_adrenaline_thrown.lua, the <c>if CLIENT then</c> block.</summary>
public class SgAdrenalineThrownCl : Entity
{
	public override void Initialize()
	{
	}

	public override void Draw()
	{
		DrawModel();
	}

	public override bool Think()
	{
		return false;
	}
}

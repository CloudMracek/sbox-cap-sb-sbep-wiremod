using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/ori_beam_cannon.lua (Madman07, Rafael De Jongh, PyroSpirit): SERVER block.</summary>
public class OriBeamCannonEntity : Entity
{
	/*
		Ori Beam Cannon
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Ori Beam Cannon";
	public string Author = "Madman07, Rafael De Jongh, PyroSpirit";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Shoot"] = "weapons/ori_beam.wav",
	};

	public bool CDSIgnore = true; // CDS Immunity
	public void gcbt_breakactions() { } public bool hasdamagecase = true; // GCombat invulnarability!

	public object? WireShoot;
	public object? WireEnt;
	public object? WireVec;
	public object? WireActive;

	public Entity? APC;
	public Entity? APCply;
	public Vec3 Target;
	public double Power;
	public double ChargingTime;
	public double energy_drain;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/Madman07/ori_main/ori_main.mdl" );

		SetName( "Ori Beam Cannon" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		if ( WireAddon )
		{
			CreateWireInputs( "Fire [NORMAL]", "Active [NORMAL]", "Vector [VECTOR]", "Entity [ENTITY]" );
			CreateWireOutputs( "Charged % [NORMAL]" );
		}

		WireShoot = null;
		WireEnt = null;
		WireVec = null;
		WireActive = null;

		APC = null;
		APCply = null;
		Target = new Vec3( 0, 0, 0 );
		Power = 0;

		var chargingTime = 8;
		ChargingTime = math.random( chargingTime - 2, chargingTime + 2 );

		AddResource( "energy", 2000 );
		energy_drain = 1000;
		WantsTouch = true; // ENT:StartTouch of the engine
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_ori_beam_max" ).GetInt();
		if ( ply.GetCount( "CAP_ori_beam" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ori_beam\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ent = ents.Create( "ori_beam_cannon" );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		ply.AddCount( "CAP_ori_beam", ent );
		return ent;
	}

	//-----------------------------------DIFFERENT CRAP----------------------------------

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Vector" ) WireVec = value;
		else if ( variable == "Entity" ) WireEnt = value;
		else if ( variable == "Fire" ) WireShoot = value;
		else if ( variable == "Active" ) WireActive = value;
	}

	public override void StartTouch( Entity ent )
	{
		if ( IsValid( ent ) && ent.IsVehicle() )
		{
			if ( APC != ent )
			{
				var ed = new EffectData();
				ed.SetEntity( ent );
				util.Effect( "old_propspawn", ed, true, true );
			}
			APC = ent;
		}
	}

	static bool IsOne( object? v ) => v is not null and not bool && Convert.ToDouble( v ) == 1; // value == 1 (a number only)

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		Power = math.Clamp( Power + 25 / ChargingTime, 0, 100 );
		Wire_TriggerOutput( this, "Charged %", Power );

		if ( IsValid( APC ) )
		{
			APCply = APC!.GetPassenger( 0 );
			if ( IsValid( APCply ) )
			{

				APCply!.CrosshairEnable();
				Target = APCply.GetEyeTrace().HitPos;

				if ( APCply.KeyDown( IN_ATTACK ) && ( Power == 100 ) )
				{
					Shoot();
				}
			}
		}
		else if ( IsOne( WireActive ) )
		{
			if ( IsOne( WireShoot ) && ( Power == 100 ) )
			{
				Shoot();
			}

			if ( WireEnt is Entity we && IsValid( we ) )
			{
				Target = we.LocalToWorld( we.OBBCenter() );
			}
			else if ( Lua.Truthy( WireVec ) )
			{
				Target = (Vec3)WireVec!;
			}
		}
		return false;
	}

	public void Shoot()
	{
		var energy = GetResource( "energy" );

		if ( energy > energy_drain || !StarGate.HasRD )
		{

			var FiringPos = GetPos() + GetUp() * 30;
			var ShootDir = SourceMath.Normalized( Target - FiringPos );
			var trace = util.TraceLine( new Trace { start = FiringPos, endpos = Target, ignoreworld = true } );

			if ( IsValid( trace.Entity ) && trace.Entity == this ) return;

			ConsumeResource( "energy", energy_drain );

			Power = 0;
			EmitSound( Sounds["Shoot"], 100, math.random( 98, 102 ) );

			var ent = ents.Create( "energy_beam2" );
			ent.Owner = this;
			ent.SetPos( FiringPos );
			ent.Spawn();
			ent.Activate();
			ent.SetOwner( this );
			ent.SetupEnergyBeam2( FiringPos, ShootDir, 1200, 1.5, "Ori" ); // ent:Setup(FiringPos, ShootDir, 1200, 1.5, "Ori") (GAP, see the shim)

			var glow = new EffectData();
			glow.SetEntity( this );
			glow.SetStart( new Vec3( 0, 0, 30 ) );
			glow.SetAngles( new Ang( 240, 200, 120 ) );
			glow.SetScale( 30 );
			glow.SetMagnitude( 1.5 );
			util.Effect( "energy_glow", glow );
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		if ( IsValid( this ) )
		{
			dupeInfo["EntityID"] = EntIndex();
		}
		if ( IsValid( APC ) )
		{
			dupeInfo["APCID"] = APC;
		}
		/*
		if WireAddon then
			dupeInfo.WireData = WireLib.BuildDupeInfo( self.Entity )
		end      */
		duplicator.StoreEntityModifier( this, "OriShipDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}
	// duplicator.RegisterEntityModifier( "OriShipDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_ori_beam_max" ).GetInt();
			if ( ply!.GetCount( "CAP_ori_beam" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ori_beam\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
		}

		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["OriShipDupeInfo"]!;

		// if dupeInfo.EntityID then self.Entity = CreatedEntities[ dupeInfo.EntityID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)
		if ( dupeInfo.TryGetValue( "APCID", out var apc ) && apc != null )
		{
			APC = apc as Entity;
		}
		/*
		if(Ent.EntityMods and Ent.EntityMods.AsgardDupeInfo.WireData) then
			WireLib.ApplyDupeInfo( ply, Ent, Ent.EntityMods.AsgardDupeInfo.WireData, function(id) return CreatedEntities[id] end)
		end         */

		if ( IsValid( ply ) )
		{
			ply!.AddCount( "CAP_ori_beam", this );
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "ori_beam_cannon", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end   (SERVER)

	// if CLIENT then  (SGLanguage: ENT.Category = entity_weapon_cat, ENT.PrintName = entity_ori_beam)

	/// <summary>The file body at load: scripted_ents.Register of "ori_beam_cannon".</summary>
	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_ori_beam_max", "2" ); // convars.lua {"Ori Beam Weapon", "ori_beam", 2}
		w.Register( "ori_beam_cannon", () => new OriBeamCannonEntity(), OriBeamCannonEntity.SpawnFunction );
	}
}

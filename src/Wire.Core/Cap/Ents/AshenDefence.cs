using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/ashen_defence.lua (Madman07, Rafael De Jongh): SERVER block.</summary>
public class AshenDefenceEntity : Entity
{
	/*
		Ashen Defence System
		Copyright (C) 2010 Madman07
	*/
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Ashen Defence System";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// ENT.RenderGroup = RENDERGROUP_BOTH
	// ENT.AutomaticFrameAdvance = true

	// if CLIENT then  (SGLanguage: ENT.Category = entity_weapon_cat, ENT.PrintName = entity_asgard_ashen_def)

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Shoot"] = "weapons/aschen_fire.wav",
	};

	public object? WireShoot;
	public object? WireEnt;
	public object? WireActive;
	public GameBullet Bullets = null!;
	public bool Destroyed;
	public double energy_drain;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/Madman07/ashen_defence/ashen_defence.mdl" );

		SetName( "Ashen Defence System" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
		}

		if ( WireAddon )
		{
			CreateWireInputs( "Fire [NORMAL]", "Active [NORMAL]", "Entity [ENTITY]" );
		}

		WireShoot = null;
		WireEnt = null;
		WireActive = null;

		Bullets = new GameBullet
		{
			Attacker = Backing,
			Spread = new Vec3( 0.01, 0.01, 0 ),
			Num = 1,
			Damage = 10,
			Force = 2,
			Tracer = 1,
		};

		SetMaxHealth( 100 );
		SetHealth( 100 );

		Destroyed = false;
		AddResource( "energy", 2000 );
		energy_drain = 500;
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		/*
		local PropLimit = GetConVar("CAP_ashen_max"):GetInt()
		if(ply:GetCount("CAP_ashen")+1 > PropLimit) then
			ply:SendLua("GAMEMODE:AddNotify(\"Ashen Defence System limit reached!\", NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )");
			return
		end
		*/
		var ent = ents.Create( "ashen_defence" );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		ply.AddCount( "CAP_ashen", ent );
		return ent;
	}

	//-----------------------------------DIFFERENT CRAP----------------------------------

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Entity" ) WireEnt = value;
		else if ( variable == "Fire" ) WireShoot = value;
		else if ( variable == "Active" ) WireActive = value;
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmginfo )
	{
		var health = Health();
		if ( !Destroyed )
		{
			health = health - dmginfo.GetDamage();
			SetHealth( health );

			if ( health < 1 )
			{
				Destroyed = true;

				var Effect = new EffectData();
				Effect.SetRadius( 20 );
				Effect.SetOrigin( GetPos() );
				Effect.SetStart( GetPos() );
				Effect.SetMagnitude( 100 );
				util.Effect( "Explosion", Effect );

				SetModel( "models/Madman07/ashen_defence/ashen_defence_gib.mdl" );
			}
		}
	}

	static bool IsOne( object? v ) => v is not null and not bool && Convert.ToDouble( v ) == 1; // value == 1 (a number only)

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		var energy = GetResource( "energy" );
		var en = StarGateCfg.Get( "ashen_defence", "req_energy", true );

		if ( energy > energy_drain || !StarGate.HasRD || !en )
		{
			if ( IsOne( WireActive ) && !Destroyed )
			{
				var Target = WireEnt as Entity;
				if ( IsValid( Target ) && ( Target!.IsPlayer() || Target.IsNPC() ) )
				{
					var ShootPos = GetPos() + GetUp() * 5;
					var ShootDir = SourceMath.Normalized( Target.LocalToWorld( Target.OBBCenter() ) - ShootPos );

					Bullets.Src = ShootPos;
					Bullets.Dir = ShootDir;

					var tracedata = new Trace
					{
						start = ShootPos,
						endpos = Target.GetPos(),
						filter = new List<Entity> { this },
					};
					var trace = util.TraceLine( tracedata );

					if ( IsValid( trace.Entity ) && ( trace.Entity == Target ) )
					{
						if ( IsOne( WireShoot ) )
						{
							if ( en )
							{
								ConsumeResource( "energy", energy_drain );
							}
							FireBullets( Bullets );
							EmitSound( Sounds["Shoot"], 90, math.random( 98, 102 ) );
							var fx = new EffectData();
							fx.SetStart( ShootPos );
							fx.SetOrigin( Target.LocalToWorld( Target.OBBCenter() ) );
							util.Effect( "red_tracer", fx );
							util.ScreenShake( GetPos(), 2, 2.5, 1, 300 );
						}
					}
				}
			}
		}

		NextThink( CurTime() + 0.5 );
		return true;
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		if ( IsValid( this ) )
		{
			dupeInfo["EntityID"] = EntIndex();
		}
		/*
		if WireAddon then
			dupeInfo.WireData = WireLib.BuildDupeInfo( self.Entity )
		end           */

		dupeInfo["Destroyed"] = Destroyed;

		duplicator.StoreEntityModifier( this, "AshenDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}
	// duplicator.RegisterEntityModifier( "AshenDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["AshenDupeInfo"]!;

		// if dupeInfo.EntityID then self.Entity = CreatedEntities[ dupeInfo.EntityID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)
		/*
		if(Ent.EntityMods and Ent.EntityMods.AshenDupeInfo.WireData) then
			WireLib.ApplyDupeInfo( ply, Ent, Ent.EntityMods.AshenDupeInfo.WireData, function(id) return CreatedEntities[id] end)
		end*/
		/*
		local PropLimit = GetConVar("CAP_ashen_max"):GetInt()
		if(ply:GetCount("CAP_ashen")+1 > PropLimit) then
			ply:SendLua("GAMEMODE:AddNotify(\"Ashen Defence System limit reached!\", NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )");
			self.Entity:Remove();
			return
		end
		*/
		Destroyed = Lua.Truthy( dupeInfo["Destroyed"] );
		if ( Destroyed ) SetModel( "models/Madman07/ashen_defence/ashen_defence_gib.mdl" );

		Owner = ply;
		//ply:AddCount("CAP_ashen", self.Entity)
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// end   (SERVER)

	/// <summary>The file body at load: scripted_ents.Register of "ashen_defence".</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "ashen_defence", () => new AshenDefenceEntity(), AshenDefenceEntity.SpawnFunction );
	}
}

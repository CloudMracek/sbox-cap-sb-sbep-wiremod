using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/sg_turret_tollan.lua (Madman07, Rafael De Jongh): SERVER block, ENT.Base = "sg_turret_base".</summary>
public class SgTurretTollanEntity : SgTurretBaseEntity
{
	/*
		Tollan Ion Cannon
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "sg_turret_base"
	public override string PrintName => "Ion Cannon";
	public new string Author = "Madman07, Rafael De Jongh";
	public new string Instructions = "Kill the Goa'uld!";
	public new string Contact = "madman097@gmail.com";
	public new string Category = "Stargate Carter Addon Pack: Weapons";
	public new string WireDebugName = "Ion Cannon";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public override string SoundShoot => "weapons/tollana_fire.wav";
	public override string SoundMove => "weapons/turret_move_loop.wav";
	public override double SoundDur => 0.2;

	public override string BaseModel => "models/Iziraider/ioncannon/ioncannon_stand.mdl";
	public override string TurnModel => "models/Iziraider/ioncannon/ioncannon_turn.mdl";
	public override string BarrelModel => "models/Iziraider/ioncannon/ioncannon_cann.mdl";
	public override Vec3 BarrelPos => new Vec3( 0, 0, 125 );
	public override Vec3 TurnPos => new Vec3( 0, 0, 22.5 );

	public override double DownClamp => -60;
	public override double UpClamp => 0;
	public override double Speed => 0.25;

	public override double energy_drain => 4000;
	public override double energy_setup => 8000;

	// ENT.Pitch = 0;

	//-----------------------------------SPAWN----------------------------------

	public override void Initialize()
	{
		WantsTouch = true; // GAP: the shim raises StartTouch only for entities that ask

		SetName( PrintName );
		SetModel( BaseModel );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		StartMotionController();

		CreateWireInputs( "Fire [NORMAL]", "Active [NORMAL]", "Vector [VECTOR]", "Entity [ENTITY]" );

		Yaw = 0;
		Pitch = -25;

		APC = null;
		APCply = null;
		WireActive = null;
		WireShoot = null;
		WireEnt = null;
		Target = new Vec3( 1, 1, 1 );

		AddResource( "energy", energy_setup );

		ShootingCann = 1;
		CanFire = true;
		SoundTime = CurTime() + SoundDur;

		Stand = this;
		var phys = Stand.GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.EnableMotion( false );
			phys.SetMass( 5000 );
		}

		//self:SpawnRest();
	}

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_ioncannon_max" ).GetInt();
		if ( ply.GetCount( "CAP_ioncannon" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_toll_ion\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360

		var ent = (SgTurretTollanEntity)ents.Create( "sg_turret_tollan" );
		ent.SetPos( tr.HitPos );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();

		ply.AddCount( "CAP_ioncannon", ent );
		ent.SpawnRest( ply );
		ent.Duped = true;
		return ent;
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		if ( IsValid( Turn ) )
		{
			dupeInfo["Turn"] = Turn!.EntIndex();
		}

		if ( IsValid( Cann ) )
		{
			dupeInfo["Cann"] = Cann!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "SGTurrBaseDupe", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = Ent.EntityMods.GetValueOrDefault( "SGTurrBaseDupe" ) as Dictionary<string, object?> ?? new Dictionary<string, object?>();

		if ( dupeInfo.ContainsKey( "Turn" ) )
		{
			Turn = Created( CreatedEntities, dupeInfo["Turn"] );
			( (SgTurretPartEntity)Turn! ).Parent = this;
		}

		if ( dupeInfo.ContainsKey( "Cann" ) )
		{
			Cann = Created( CreatedEntities, dupeInfo["Cann"] );
			( (SgTurretPartEntity)Cann! ).Parent = this;
		}

		if ( dupeInfo.ContainsKey( "EntID" ) )
		{
			// self.Entity = CreatedEntities[ dupeInfo.EntID ]
			// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)
		}

		Stand = this;
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_ioncannon_max" ).GetInt();
			if ( ply!.GetCount( "CAP_ioncannon" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_toll_ion\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_ioncannon", this );
		}

		Duped = true;
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_turret_tollan", StarGate.CAP_GmodDuplicator, "Data" ) end


	public override void OnRemove()
	{
		if ( IsValid( Stand ) ) Stand!.Remove();
		if ( IsValid( Turn ) ) Turn!.Remove();
		if ( IsValid( Cann ) ) Cann!.Remove();
	}

	//-----------------------------------SHOOT----------------------------------

	public override void Shoot()
	{
		var energy = GetResource( "energy", energy_drain );

		if ( energy > energy_drain || !StarGate.HasResourceDistribution )
		{
			ConsumeResource( "energy", energy_drain );

			CanFire = false;
			( (SgTurretPartEntity)Cann! ).DoAnim( 1, "Fire" );
			Cann.EmitSound( SoundShoot, 100, math.random( 90, 110 ) );

			var attach = new[] { "Fire1", "Fire2", "Fire3", "Fire4" };

			for ( var i = 1; i <= 4; i++ )
			{
				var data = Cann.GetAttachment( Cann.LookupAttachment( attach[i - 1] ) );
				if ( data == null ) return;

				var fx = new EffectData();
				fx.SetAngles( new Ang( math.random( 40, 60 ), math.random( 80, 100 ), math.random( 250, 255 ) ) );
				fx.SetStart( data.Pos - Cann.GetForward() * 10 );
				fx.SetOrigin( data.Pos - Cann.GetForward() * 10 );
				fx.SetScale( 1 );
				util.Effect( "Energy_glow", fx );
			}

			timer.Simple( 0.3, () =>
			{
				for ( var i = 1; i <= 4; i++ )
				{
					var data = Cann.GetAttachment( Cann.LookupAttachment( attach[i - 1] ) );
					if ( data == null ) return;

					var e = (EnergyPulse)ents.Create( "energy_pulse" );
					e.PrepareBullet( Cann.GetForward(), 10, 12000, 30, new List<Entity> { Cann, Turn!, Stand! } );
					e.SetPos( data.Pos );
					e.SetOwner( this );
					e.Owner = this;
					e.Spawn();
					e.Activate();
					e.SetColor( Color( math.random( 40, 60 ), math.random( 80, 100 ), math.random( 250, 255 ), 255 ) );
				}
			} );

			timer.Simple( math.random( 2, 4 ), () => { CanFire = true; } );
		}
	}

	// end

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_weapon_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_ion_cannon");
	// end
	// end

	public static new void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_ioncannon_max", "6" ); // convars.lua {"Tollana Ion Cannon", "ioncannon", 6}
		w.Register( "sg_turret_tollan", () => new SgTurretTollanEntity(), SgTurretTollanEntity.SpawnFunction );
	}
}

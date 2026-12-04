using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/sg_turret_destsmall.lua (Madman07, Rafael De Jongh): SERVER block, ENT.Base = "sg_turret_base".</summary>
public class SgTurretDestsmallEntity : SgTurretBaseEntity
{
	/*
		Destiny Turret
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "sg_turret_base"
	public override string PrintName => "Small Turret";
	public new string Author = "Madman07, Rafael De Jongh";
	public new string Instructions = "Kill the blue Aliens!";
	public new string Contact = "madman097@gmail.com";
	public new string Category = "Stargate Carter Addon Pack: Weapons";
	public new string WireDebugName = "Small Turret";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public override string SoundShoot => "weapons/dest_single.wav";
	public override string SoundMove => "weapons/turret_move_loop.wav";
	public override double SoundDur => 0.2;

	public override string BaseModel => "models/Madman07/small_cannon/small_stand.mdl";
	public override string TurnModel => "models/Madman07/small_cannon/small_turn.mdl";
	public override string BarrelModel => "models/Madman07/small_cannon/small_cann.mdl";
	public override Vec3 TurnPos => new Vec3( 0, 0, 6.5 );
	public override Vec3 BarrelPos => new Vec3( 0, 0, 16.5 );

	public override double DownClamp => -35;
	public override double UpClamp => 0;
	public override double Speed => 0.5;

	public override double energy_drain => 400;
	public override double energy_setup => 800;

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_destsmall_max" ).GetInt();
			if ( ply.GetCount( "CAP_destsmall" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dest_tur\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				return null;
			}
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360

		var ent = (SgTurretDestsmallEntity)ents.Create( "sg_turret_destsmall" );
		ent.SetPos( tr.HitPos );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();

		if ( IsValid( ply ) )
		{
			ply.AddCount( "CAP_destsmall", ent );
		}
		ent.SpawnRest( ply );
		ent.Duped = true;
		return ent;
	}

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

			var anim = new[] { "FireTop", "FireBottom" };
			var attach = new[] { "FireTop", "FireBottom" };

			CanFire = false;

			( (SgTurretPartEntity)Cann! ).DoAnim( 1, anim[ShootingCann - 1] );

			var data = Cann.GetAttachment( Cann.LookupAttachment( attach[ShootingCann - 1] ) );
			if ( data == null ) return;

			var fx = new EffectData();
			fx.SetAngles( new Ang( 255, 255, math.random( 75, 125 ) ) );
			fx.SetNormal( Cann.GetForward() );
			fx.SetOrigin( data.Pos );
			util.Effect( "Destiny_launch", fx );

			var e = (EnergyPulse)ents.Create( "energy_pulse" );
			e.PrepareBullet( Cann.GetForward(), 10, 12000, 10, new List<Entity> { Cann, Turn!, Stand! } );
			e.SetPos( data.Pos );
			e.SetOwner( this );
			e.Owner = this;
			e.Spawn();
			e.Activate();
			e.SetColor( Color( 255, 255, math.random( 75, 125 ), 255 ) );

			Cann.EmitSound( SoundShoot, 100, math.random( 95, 105 ) );
			util.ScreenShake( data.Pos, 2, 2.5, 1, 700 );

			ShootingCann = ShootingCann + 1;
			if ( ShootingCann == 3 ) ShootingCann = 1;

			timer.Simple( math.random( 8, 12 ) / 10.0, () => { CanFire = true; } );
		}
	}

	/*
	function ENT:PreEntityCopy()   (commented out in the Lua: "DestSmallDupeInfo" with the WireData of self.Console)
	*/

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
			var PropLimit = GetConVar( "CAP_destsmall_max" ).GetInt();
			if ( ply!.GetCount( "CAP_destsmall" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dest_tur\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_destsmall", this );
		}

		// local dupeInfo = Ent.EntityMods.DestSmallDupeInfo   (the WireData part of it is commented out in the Lua)

		Owner = ply;
		Duped = true;
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_turret_destsmall", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_weapon_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_dest_small");
	// end
	// end

	public static new void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_destsmall_max", "4" ); // convars.lua {"Destiny Small Turret", "destsmall", 4}
		w.Register( "sg_turret_destsmall", () => new SgTurretDestsmallEntity(), SgTurretDestsmallEntity.SpawnFunction );
	}
}

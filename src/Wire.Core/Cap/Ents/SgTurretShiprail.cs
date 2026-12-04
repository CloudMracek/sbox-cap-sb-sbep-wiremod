using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/sg_turret_shiprail.lua (Madman07, Rafael De Jongh): SERVER block, ENT.Base = "sg_turret_base".</summary>
public class SgTurretShiprailEntity : SgTurretBaseEntity
{
	/*
		Ship Railgun
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "sg_turret_base"
	public override string PrintName => "Ship Railgun";
	public new string Author = "Madman07, Rafael De Jongh";
	public new string Instructions = "";
	public new string Contact = "madman097@gmail.com";
	public new string Category = "Stargate Carter Addon Pack: Weapons";
	public new string WireDebugName = "Ship Railgun";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public override string SoundShoot => "weapons/railgun_shoot.wav";
	public override string SoundMove => "weapons/turret_move_loop.wav";
	public override double SoundDur => 0.2;

	public override string BaseModel => "models/Madman07/ship_rail/ship_stand.mdl";
	public override string TurnModel => "models/Madman07/ship_rail/ship_turn.mdl";
	public override string BarrelModel => "models/Madman07/ship_rail/ship_cann.mdl";
	public override Vec3 TurnPos => new Vec3( 0, 0, 22.75 );
	public override Vec3 BarrelPos => new Vec3( 0, 0, 16.5 );

	public override double DownClamp => -50;
	public override double UpClamp => -5;
	public override double Speed => 0.5;

	public override double energy_drain => 400;
	public override double energy_setup => 800;

	// ENT.Pitch = -25;   (Initialize sets it again)

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		// if ( !tr.HitPos ) then return end   (a TraceRes always has a HitPos)

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_shiprail_max" ).GetInt();
			if ( ply.GetCount( "CAP_shiprail" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ship_rail\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				return null;
			}
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360

		var ent = (SgTurretShiprailEntity)ents.Create( "sg_turret_shiprail" );
		ent.SetPos( tr.HitPos );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();

		if ( IsValid( ply ) )
		{
			ply.AddCount( "CAP_shiprail", ent );
		}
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
			var PropLimit = GetConVar( "CAP_shiprail_max" ).GetInt();
			if ( ply!.GetCount( "CAP_shiprail" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ship_rail\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_shiprail", this );
		}

		Duped = true;
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_turret_shiprail", StarGate.CAP_GmodDuplicator, "Data" ) end

	public override void OnRemove()
	{
		if ( IsValid( Stand ) ) Stand!.Remove();
		if ( IsValid( Turn ) ) Turn!.Remove();
		if ( IsValid( Cann ) ) Cann!.Remove();
	}


	public TraceRes StargateTrace = null!;

	//-----------------------------------SHOOT----------------------------------

	public override void Shoot()
	{
		var energy = GetResource( "energy", energy_drain );

		if ( energy > energy_drain || !StarGate.HasResourceDistribution )
		{
			ConsumeResource( "energy", energy_drain );

			CanFire = false;

			var seq = Cann!.LookupSequence( "Fire" );
			Cann.ResetSequence( seq );

			var data = Cann.GetAttachment( Cann.LookupAttachment( "Fire" ) );
			if ( data == null ) return;

			StargateTrace = StarGate.Trace.New( data.Pos + Cann.GetForward() * 100, Cann.GetPos() + Cann.GetForward() * 1e14, (Entity?)null ); // Lua: 2 arguments, no ignore

			var mat = StargateTrace.MatType;
			var smoke = 1;
			if ( StargateTrace.HitSky || ( mat == MAT_FLESH ) || ( mat == MAT_METAL ) || ( mat == MAT_GLASS ) ) smoke = 0;

			var fx = new EffectData();
			fx.SetStart( data.Pos );
			fx.SetOrigin( StargateTrace.HitPos );
			fx.SetMagnitude( smoke );
			fx.SetAngles( new Ang( 235, 215, 130 ) );
			fx.SetRadius( 1 );
			util.Effect( "Bullet_tracer", fx );

			var effectdata = new EffectData();
			effectdata.SetOrigin( data.Pos );
			effectdata.SetAngles( Cann.GetAngles() );
			effectdata.SetScale( 2 );
			util.Effect( "MuzzleEffect", effectdata );

			var damage = StarGateCfg.Get( "ship_railgun", "damage", 10.0 );

			var bullet = new GameBullet
			{
				Src = data.Pos,
				Attacker = Backing,
				Dir = Cann.GetForward(),
				Spread = new Vec3( 0.01, 0.01, 0 ),
				Num = 1,
				Damage = damage,
				Force = damage,
				Tracer = 0,
			};
			Cann.FireBullets( bullet );

			EmitSound( SoundShoot, 100, math.random( 98, 102 ) );
			util.ScreenShake( data.Pos, 1, 2.5, 0.5, 500 );

			var rand = math.random( 2, 3 ) / 100.0;
			timer.Simple( rand, () => { CanFire = true; } );
		}
	}

	// end

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_weapon_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_shiprail");
	// end
	// end

	public static new void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_shiprail_max", "6" ); // convars.lua {"Ship Railgun", "shiprail", 6}
		w.Register( "sg_turret_shiprail", () => new SgTurretShiprailEntity(), SgTurretShiprailEntity.SpawnFunction );
	}
}

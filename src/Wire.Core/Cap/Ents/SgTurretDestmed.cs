using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/sg_turret_destmed.lua (Madman07, Rafael De Jongh): SERVER block, ENT.Base = "base_anim" (it does not use sg_turret_base).</summary>
public class SgTurretDestmedEntity : Entity, ISgTurretWire
{
	/*
		Destiny Middle Turret
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Medium Turret";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "Kill the blue Aliens!";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Medium Turret";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Shoot"] = "weapons/dest_single.wav",
		["Move"] = "weapons/turret_move_loop.wav",
	};
	public double SoundDur = 0.2;

	public string BaseModel = "models/Madman07/middle_cannon/middle_stand.mdl";
	public string TurnModel = "models/Madman07/middle_cannon/middle_turn.mdl";
	public Vec3 TurnPos = new Vec3( 0, 0, 4.75 );

	public string BarrelModel = "models/Madman07/middle_cannon/middle_cann.mdl";

	public Vec3[] BarrelPos =
	{
		new Vec3( 0, 20, 20 ),
		new Vec3( 0, 0, 32 ),
		new Vec3( 0, -20, 20 ),
	};

	public double DownClamp = -35;
	public double UpClamp = -10;
	public double Speed = 0.5;

	public double energy_drain = 400;
	public double energy_setup = 800;

	public double Yaw, Pitch;
	public Entity? APC, APCply;
	public object? WireActive { get; set; }
	public object? WireShoot { get; set; }
	public object? WireEnt { get; set; }
	public object? WireVec { get; set; }
	public Vec3 Target;
	public int ShootingCann;
	public bool CanFire;
	public double SoundTime;
	public Entity? Stand, Turn, Cann1, Cann2, Cann3;
	public bool Duped;
	public PhysObj? StandPhys, TurnPhys, CannPhys1, CannPhys2, CannPhys3;

	static bool Is1( object? v ) => v is not null and not bool && System.Convert.ToDouble( v ) == 1;

	//-----------------------------------INITIALIZE----------------------------------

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
		ShootingCann = 1;

		AddResource( "energy", energy_setup );

		ShootingCann = 1;
		CanFire = true;
		SoundTime = CurTime() + SoundDur;

		Stand = this;
		var phys = Stand.GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.EnableMotion( false );
		}

		//self:SpawnRest();
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_destmedium_max" ).GetInt();
			if ( ply.GetCount( "CAP_destmedium" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dest_med\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				return null;
			}
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360

		var ent = (SgTurretDestmedEntity)ents.Create( "sg_turret_destmed" );
		ent.SetPos( tr.HitPos );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();

		if ( IsValid( ply ) )
		{
			ply.AddCount( "CAP_destmedium", ent );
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

		if ( IsValid( Cann1 ) )
		{
			dupeInfo["Cann1"] = Cann1!.EntIndex();
		}

		if ( IsValid( Cann2 ) )
		{
			dupeInfo["Cann2"] = Cann2!.EntIndex();
		}

		if ( IsValid( Cann3 ) )
		{
			dupeInfo["Cann3"] = Cann3!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "SGTurrBaseDupe", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = Ent.EntityMods.GetValueOrDefault( "SGTurrBaseDupe" ) as Dictionary<string, object?> ?? new Dictionary<string, object?>();

		if ( dupeInfo.ContainsKey( "Turn" ) )
		{
			Turn = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["Turn"] );
			( (SgTurretPartEntity)Turn! ).Parent = this;
		}

		if ( dupeInfo.ContainsKey( "Cann1" ) )
		{
			Cann1 = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["Cann1"] );
			( (SgTurretPartEntity)Cann1! ).Parent = this;
		}

		if ( dupeInfo.ContainsKey( "Cann2" ) )
		{
			Cann2 = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["Cann2"] );
			( (SgTurretPartEntity)Cann2! ).Parent = this;
		}

		if ( dupeInfo.ContainsKey( "Cann3" ) )
		{
			Cann3 = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["Cann3"] );
			( (SgTurretPartEntity)Cann3! ).Parent = this;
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
			var PropLimit = GetConVar( "CAP_destmedium_max" ).GetInt();
			if ( ply!.GetCount( "CAP_destmedium_max" ) + 1 > PropLimit ) // (sic: the count key of the Lua has the _max)
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dest_med\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_destmedium", this );
		}
		Duped = true;
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_turret_destmed", StarGate.CAP_GmodDuplicator, "Data" ) end

	//-----------------------------------SPAWN----------------------------------

	public void SpawnRest( Entity? p )
	{
		var ang = GetAngles();

		var pos = Stand!.LocalToWorld( TurnPos );
		var ent = (SgTurretPartEntity)ents.Create( "sg_turret_part" );
		ent.SetModel( TurnModel );
		ent.SetPos( pos );
		ent.SetAngles( ang );
		ent.Parent = this;
		ent.Spawn();
		ent.Activate();
		if ( CPPI && IsValid( p ) ) ent.CPPISetOwner( p );
		var turnaxis = constraint.Axis( ent, Stand, 0, 0, new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 10 ), 0, 0, 1000, 1 );
		turnaxis!.SetParent( Stand );
		Turn = ent;

		pos = Turn.LocalToWorld( BarrelPos[0] );
		ent = (SgTurretPartEntity)ents.Create( "sg_turret_part" );
		ent.SetModel( BarrelModel );
		ent.SetPos( pos );
		ent.SetAngles( ang - new Ang( Pitch, 180, 0 ) );
		ent.Parent = this;
		ent.Spawn();
		ent.Activate();
		if ( CPPI && IsValid( p ) ) ent.CPPISetOwner( p );
		var cann1axis = constraint.Axis( ent, Turn, 0, 0, new Vec3( -10, 70, 0 ), new Vec3( 10, 70, 0 ), 0, 0, 1000, 1 );
		cann1axis!.SetParent( Stand );
		Cann1 = ent;

		pos = Turn.LocalToWorld( BarrelPos[1] );
		ent = (SgTurretPartEntity)ents.Create( "sg_turret_part" );
		ent.SetModel( BarrelModel );
		ent.SetPos( pos );
		ent.SetAngles( ang - new Ang( Pitch, 180, 0 ) );
		ent.Parent = this;
		ent.Spawn();
		ent.Activate();
		if ( CPPI && IsValid( p ) ) ent.CPPISetOwner( p );
		var cann2axis = constraint.Axis( ent, Turn, 0, 0, new Vec3( -10, 60, 0 ), new Vec3( 10, 60, 0 ), 0, 0, 1000, 1 );
		cann2axis!.SetParent( Stand );
		Cann2 = ent;

		pos = Turn.LocalToWorld( BarrelPos[2] );
		ent = (SgTurretPartEntity)ents.Create( "sg_turret_part" );
		ent.SetModel( BarrelModel );
		ent.SetPos( pos );
		ent.SetAngles( ang - new Ang( Pitch, 180, 0 ) );
		ent.Parent = this;
		ent.Spawn();
		ent.Activate();
		if ( CPPI && IsValid( p ) ) ent.CPPISetOwner( p );
		var cann3axis = constraint.Axis( ent, Turn, 0, 0, new Vec3( -10, 70, 0 ), new Vec3( 10, 70, 0 ), 0, 0, 1000, 1 );
		cann3axis!.SetParent( Stand );
		Cann3 = ent;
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

	public override void OnRemove()
	{
		if ( IsValid( Stand ) ) Stand!.Remove();
		if ( IsValid( Turn ) ) Turn!.Remove();
		if ( IsValid( Cann1 ) ) Cann1!.Remove();
		if ( IsValid( Cann2 ) ) Cann2!.Remove();
		if ( IsValid( Cann3 ) ) Cann3!.Remove();
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		if ( !Duped ) return false;

		// abort, if no valid parts!
		if ( !( IsValid( Stand ) && IsValid( Turn ) && IsValid( Cann1 ) && IsValid( Cann2 ) && IsValid( Cann3 ) ) )
		{
			OnRemove();
			return false;
		}

		StandPhys = Stand!.GetPhysicsObject();
		TurnPhys = Turn!.GetPhysicsObject();
		CannPhys1 = Cann1!.GetPhysicsObject();
		CannPhys2 = Cann2!.GetPhysicsObject();
		CannPhys3 = Cann3!.GetPhysicsObject();

		if ( !( IsValid( StandPhys ) && IsValid( TurnPhys ) && IsValid( CannPhys1 ) && IsValid( CannPhys2 ) && IsValid( CannPhys3 ) ) ) return false;

		//physics can be frozen but cannot sleep!!
		TurnPhys!.Wake();
		StandPhys!.Wake();
		CannPhys1!.Wake();
		CannPhys2!.Wake();
		CannPhys3!.Wake();

		// get player in the chair
		if ( IsValid( APC ) )
		{
			APCply = APC!.GetPassenger( 0 );
			if ( IsValid( APCply ) )
			{
				APCply!.CrosshairEnable();
			}
		}
		return false;
	}

	//------------------------------PHYSIC----------------------------------

	/// <summary>The shim drives a motion controller through PhysicsSimulate; the Lua names it ENT:PhysicsUpdate(phys, deltatime).</summary>
	public override void PhysicsSimulate( PhysObj phys, double deltatime ) => PhysicsUpdate( phys, deltatime );

	public void PhysicsUpdate( PhysObj phys, double deltatime )
	{
		if ( !Duped ) return;

		// abort, if no valid parts!
		if ( !( IsValid( Stand ) && IsValid( Turn ) && IsValid( Cann1 ) && IsValid( Cann2 ) && IsValid( Cann3 ) ) )
		{
			OnRemove();
			return;
		}
		if ( !( IsValid( StandPhys ) && IsValid( TurnPhys ) && IsValid( CannPhys1 ) && IsValid( CannPhys2 ) && IsValid( CannPhys3 ) ) ) return;

		// calculate new angles for parts
		var newpitch = math.Clamp( Pitch, DownClamp, UpClamp );
		var CannAng = Stand!.LocalToWorldAngles( new Ang( -newpitch, 180 + Yaw, 0 ) );
		var TurnAng = Stand.LocalToWorldAngles( new Ang( 0, Yaw, 0 ) );

		Turn!.SetAngles( TurnAng );
		Cann1!.SetAngles( CannAng );
		Cann2!.SetAngles( CannAng );
		Cann3!.SetAngles( CannAng );

		// find a target
		Vec3? TargetPos = null;

		if ( IsValid( APCply ) )
		{
			TargetPos = APCply!.GetEyeTrace().HitPos;

			if ( APCply.KeyDown( IN_ATTACK ) )
			{
				if ( CanFire ) Shoot();
			}
		}
		else if ( Is1( WireActive ) )
		{
			if ( Is1( WireShoot ) )
			{
				if ( CanFire ) Shoot();
			}

			if ( WireEnt is Entity we && we.IsValid() )
			{
				TargetPos = we.LocalToWorld( we.OBBCenter() );
			}
			else if ( WireVec is Vec3 wv )
			{
				TargetPos = wv;
			}
		}

		// calculate local angles for target
		if ( TargetPos != null )
		{
			var world_oob = Cann2.LocalToWorld( Cann2.OBBCenter() );
			var ShootAngle = SourceMath.VectorAngles( TargetPos.Value - world_oob );
			ShootAngle = Stand.WorldToLocalAngles( ShootAngle );

			var new_p = math.NormalizeAngle( ShootAngle.P );
			var new_y = math.NormalizeAngle( ShootAngle.Y );

			if ( Pitch != new_p || Yaw != new_y )
			{
				if ( CurTime() > SoundTime )
				{
					SoundTime = CurTime() + SoundDur;
					//self.Entity:EmitSound(Sound(self.Sounds.Move),100,100);
				}
			}

			Pitch = math.ApproachAngle( Pitch, new_p, Speed );
			Yaw = math.ApproachAngle( Yaw, new_y, Speed );
		}
	}

	//-----------------------------------SHOOT----------------------------------

	public void Shoot()
	{
		var energy = GetResource( "energy", energy_drain );

		if ( energy > energy_drain || !StarGate.HasResourceDistribution )
		{
			ConsumeResource( "energy", energy_drain );

			var cannons = new[] { Cann1, Cann2, Cann3 };
			var cann = cannons[ShootingCann - 1];

			if ( !IsValid( cann ) ) return;
			CanFire = false;
			( (SgTurretPartEntity)cann! ).DoAnim( 1, "fire" );

			var data = cann.GetAttachment( cann.LookupAttachment( "FIRE" ) );
			if ( data == null ) return;

			var fx = new EffectData();
			fx.SetAngles( new Ang( 255, 255, math.random( 75, 125 ) ) );
			fx.SetNormal( -1 * cann.GetForward() );
			fx.SetOrigin( data.Pos );
			util.Effect( "Destiny_launch", fx );

			var e = (EnergyPulse)ents.Create( "energy_pulse" );
			e.PrepareBullet( -1 * cann.GetForward(), 10, 12000, 15, new List<Entity> { Cann1!, Cann2!, Cann3!, Turn!, Stand! } );
			e.SetPos( data.Pos );
			e.SetOwner( this );
			e.Owner = this;
			e.Spawn();
			e.Activate();
			e.SetColor( Color( 255, 255, math.random( 75, 125 ), 255 ) );

			cann.EmitSound( Sounds["Shoot"], 100, math.random( 95, 105 ) );
			util.ScreenShake( data.Pos, 2, 2.5, 1, 1000 );

			ShootingCann = ShootingCann + 1;
			if ( ShootingCann == 4 ) ShootingCann = 1;

			timer.Simple( math.random( 10, 16 ) / 10.0, () => { CanFire = true; } );
		}
	}

	// end

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_weapon_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_dest_med");
	// end
	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_destmedium_max", "2" ); // convars.lua {"Destiny Medium Turret", "destmedium", 2}
		w.Register( "sg_turret_destmed", () => new SgTurretDestmedEntity(), SgTurretDestmedEntity.SpawnFunction );
	}
}

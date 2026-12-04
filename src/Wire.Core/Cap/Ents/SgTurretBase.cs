using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/sg_turret_base.lua (Madman07): SERVER block. The children (sg_turret_destsmall, shiprail, tollan) set the constants
/// (ENT.Sounds, BaseModel, TurnModel, BarrelModel, TurnPos, BarrelPos, clamps, Speed, energy) and ENT:Shoot; in C# they are the virtual
/// members below.
/// </summary>
/// <summary>The wire members the parts write into (ent.Parent.WireVec ...): the base and the two children that do not derive from it.</summary>
public interface ISgTurretWire
{
	object? WireActive { get; set; }
	object? WireShoot { get; set; }
	object? WireEnt { get; set; }
	object? WireVec { get; set; }
}

public class SgTurretBaseEntity : Entity, ISgTurretWire
{
	/*
		SG Turret Base
		Copyright (C) 2011 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public virtual string PrintName => "Stargate Turret Base";
	public string Author = "";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Stargate Turret Base";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false; ENT.AutomaticFrameAdvance = true

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	// The constants of the children (ENT.Sounds.Shoot / Move, SoundDur, the models, the positions, the clamps, Speed, the energy)
	public virtual string SoundShoot => "";
	public virtual string SoundMove => "";
	public virtual double SoundDur => 0;
	public virtual string BaseModel => "";
	public virtual string TurnModel => "";
	public virtual string BarrelModel => "";
	public virtual Vec3 TurnPos => new Vec3( 0, 0, 0 );
	public virtual Vec3 BarrelPos => new Vec3( 0, 0, 0 );
	public virtual double DownClamp => 0;
	public virtual double UpClamp => 0;
	public virtual double Speed => 0;
	public virtual double energy_drain => 0;
	public virtual double energy_setup => 0;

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
	public Entity? Stand, Turn, Cann;
	public bool Duped;
	public PhysObj? StandPhys, TurnPhys, CannPhys;

	static bool Is1( object? v ) => v is not null and not bool && System.Convert.ToDouble( v ) == 1;

	/// <summary>The ENT:Shoot of the child.</summary>
	public virtual void Shoot() { }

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
		Target = new Vec3( 0, 0, 0 );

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

		Duped = false;

		//self:SpawnRest();
	}

	//-----------------------------------SPAWN----------------------------------

	public void SpawnRest( Entity? p )
	{
		var ang = GetAngles();

		var pos1 = Stand!.LocalToWorld( TurnPos );

		var ent = (SgTurretPartEntity)ents.Create( "sg_turret_part" );
		ent.SetModel( TurnModel );
		ent.SetPos( pos1 );
		ent.SetAngles( ang );
		ent.Parent = this;
		ent.Spawn();
		ent.Activate();
		if ( CPPI && IsValid( p ) ) ent.CPPISetOwner( p );
		var turnaxis = constraint.Axis( ent, Stand, 0, 0, new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 10 ), 0, 0, 1000, 1 );
		turnaxis!.SetParent( Stand );
		Turn = ent;

		var pos2 = Turn.LocalToWorld( BarrelPos );
		ent = (SgTurretPartEntity)ents.Create( "sg_turret_part" );
		ent.SetModel( BarrelModel );
		ent.SetPos( pos2 );
		ent.SetAngles( ang );
		ent.Parent = this;
		ent.Spawn();
		ent.Activate();
		if ( CPPI && IsValid( p ) ) ent.CPPISetOwner( p );
		var cannaxis = constraint.Axis( ent, Turn, 0, 0, ent.GetRight(), ent.GetRight(), 0, 0, 1000, 1 );
		cannaxis!.SetParent( Stand );
		Cann = ent;
		constraint.NoCollide( Turn, Stand, 0, 0 );
		constraint.NoCollide( Stand, Cann, 0, 0 );
		constraint.NoCollide( Turn, Cann, 0, 0 );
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

	/// <summary>CreatedEntities[id] of the duplicator.</summary>
	public static Entity? Created( object? CreatedEntities, object? id ) => CreatedEntities is IReadOnlyDictionary<int, Entity> d && id != null ? d.GetValueOrDefault( System.Convert.ToInt32( id ) ) : null;

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = Ent.EntityMods.GetValueOrDefault( "SGTurrBaseDupe" ) as Dictionary<string, object?> ?? new Dictionary<string, object?>();

		if ( dupeInfo.ContainsKey( "EntID" ) )
		{
			// self.Entity = CreatedEntities[ dupeInfo.EntID ]
			// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)
		}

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

		Stand = this;
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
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

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		if ( !Duped ) return false;

		// abort, if no valid parts!
		if ( !( IsValid( Stand ) && IsValid( Turn ) && IsValid( Cann ) ) )
		{
			OnRemove();
			return false;
		}

		StandPhys = Stand!.GetPhysicsObject();
		TurnPhys = Turn!.GetPhysicsObject();
		CannPhys = Cann!.GetPhysicsObject();

		if ( !( IsValid( StandPhys ) && IsValid( TurnPhys ) && IsValid( TurnPhys ) ) ) return false;

		//physics can be frozen but cannot sleep!!
		TurnPhys!.Wake();
		StandPhys!.Wake();
		CannPhys!.Wake();

		// get player in the chair

		if ( IsValid( APC ) )
		{
			APCply = APC!.GetPassenger( 0 );
			if ( IsValid( APCply ) )
			{
				APCply!.CrosshairEnable();
			}
		}
		else
		{
			APC = null;
			APCply = null;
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
		if ( !( IsValid( Stand ) && IsValid( Turn ) && IsValid( Cann ) ) )
		{
			OnRemove();
			return;
		}
		if ( !( IsValid( StandPhys ) && IsValid( TurnPhys ) && IsValid( CannPhys ) ) ) return;

		// calculate new angles for parts
		var newpitch = math.Clamp( Pitch, DownClamp, UpClamp );
		var CannAng = Stand!.LocalToWorldAngles( new Ang( newpitch, Yaw, 0 ) );
		var TurnAng = Stand.LocalToWorldAngles( new Ang( 0, Yaw, 0 ) );

		Turn!.SetAngles( TurnAng );
		Cann!.SetAngles( CannAng );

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
			var world_oob = Cann.LocalToWorld( Cann.OBBCenter() );
			var ShootAngle = SourceMath.VectorAngles( TargetPos.Value - world_oob );
			ShootAngle = Stand.WorldToLocalAngles( ShootAngle );

			var new_p = math.NormalizeAngle( ShootAngle.P );
			var new_y = math.NormalizeAngle( ShootAngle.Y );

			if ( Pitch != new_p || Yaw != new_y )
			{
				if ( CurTime() > SoundTime )
				{
					SoundTime = CurTime() + SoundDur;
					//self.Entity:EmitSound(Sound(self.Sounds.Move),100,100); missed file
				}
			}

			Pitch = math.ApproachAngle( Pitch, new_p, Speed );
			Yaw = math.ApproachAngle( Yaw, new_y, Speed );
		}
	}

	// end

	public static void Register( GmodWorld w ) => w.Register( "sg_turret_base", () => new SgTurretBaseEntity() );
}

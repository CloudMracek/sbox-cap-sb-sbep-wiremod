using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/sg_turret_destmain.lua (Madman07, Rafael De Jongh): SERVER block, ENT.Base = "base_anim" (it does not use sg_turret_base).</summary>
public class SgTurretDestmainEntity : Entity, ISgTurretWire
{
	/*
		Destiny Main Weapon
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Main Weapon";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "Kill the blue Aliens!";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Main Weapon";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Shoot"] = "weapons/dest_main_cannon.wav",
		["Shoot2"] = "weapons/dest_main_cannon2.wav",
		["Move"] = "weapons/turret_move_loop.wav",
	};
	public double SoundDur = 0.2;

	public string BaseModel = "models/Madman07/main_weapon/main_stand.mdl";
	public string TurnModel = "models/Madman07/main_weapon/main_turn.mdl";
	public Vec3 TurnPos = new Vec3( 0, 0, 17 );

	public string[] BarrelModel =
	{
		"models/Madman07/main_weapon/big_barrel.mdl",
		"models/Madman07/main_weapon/small_barrel.mdl",
	};

	public string[] BarrelModelLight =
	{
		"models/Madman07/main_weapon/big_barrel_light.mdl",
		"models/Madman07/main_weapon/small_barrel_light.mdl",
	};

	public Vec3[] BarrelPos =
	{
		new Vec3( -20, -60, 70 ),
		new Vec3( -20, 0, 70 ),
		new Vec3( -20, 60, 70 ),
		new Vec3( -20, 0, 144 ),
	};

	public bool SpawnLight = true;

	public double DownClamp = -20;
	public double UpClamp = -0;
	public double Speed = 0.2;

	public double energy_drain = 4000;
	public double energy_setup = 8000;

	public double Yaw, Pitch;
	public Entity?[] Lights = new Entity?[4];
	public Entity? APC, APCply;
	public object? WireActive { get; set; }
	public object? WireShoot { get; set; }
	public object? WireEnt { get; set; }
	public object? WireVec { get; set; }
	public Vec3 Target;
	public int ShootingCann;
	public bool CanFire;
	public double SoundTime;
	public Entity? Stand, Turn, Cann1, Cann2, Cann3, Cann4;
	public bool Duped;
	public PhysObj? StandPhys, TurnPhys, CannPhys1, CannPhys2, CannPhys3, CannPhys4;

	static bool Is1( object? v ) => v is not null and not bool && System.Convert.ToDouble( v ) == 1;

	//-----------------------------------INITIALISE----------------------------------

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
		Pitch = 0;
		Lights = new Entity?[4];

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
			phys.SetMass( 50000 );
		}

		//self:SpawnRest();

		timer.Create( EntIndex() + "Glow", 0, 0, () =>
		{
			foreach ( var v in Lights )
			{
				if ( IsValid( v ) )
				{
					var vp = (SgTurretPartEntity)v!;
					if ( vp.Glow )
					{
						var rel = ( CurTime() - vp.Time ) * 2;
						if ( rel > 1 )
						{
							rel = 2 - rel;
							if ( rel < 0 )
							{
								rel = 0;
								vp.Glow = false;
							}
						}
						vp.SetColor( Color( 255, 255, 255, rel * 255 ) );
					}
				}
			}
		} );
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_destmain_max" ).GetInt();
		if ( ply.GetCount( "CAP_destmain" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dest_main\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360;

		var ent = (SgTurretDestmainEntity)ents.Create( "sg_turret_destmain" );
		ent.SetPos( tr.HitPos );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		ply.AddCount( "CAP_destmain", ent );
		ent.Owner = ply;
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

		if ( IsValid( Cann4 ) )
		{
			dupeInfo["Cann4"] = Cann4!.EntIndex();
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

		if ( dupeInfo.ContainsKey( "Cann4" ) )
		{
			Cann4 = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["Cann4"] );
			( (SgTurretPartEntity)Cann4! ).Parent = this;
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
			var PropLimit = GetConVar( "CAP_destmain_max" ).GetInt();
			if ( ply!.GetCount( "CAP_destmain_max" ) + 1 > PropLimit ) // (sic: the count key of the Lua has the _max)
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dest_main\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				OnRemove();
				return;
			}
			ply.AddCount( "CAP_destmain_max", this );
		}
		Duped = true;
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_turret_destmain", StarGate.CAP_GmodDuplicator, "Data" ) end

	//-----------------------------------SPAWN----------------------------------

	/// <summary>One barrel of SpawnRest: the part, its model, its axis (the parent of the axis differs: the Turn).</summary>
	SgTurretPartEntity SpawnBarrel( Ang ang, Vec3 pos, string model, Entity? p )
	{
		var ent = (SgTurretPartEntity)ents.Create( "sg_turret_part" );
		ent.SetModel( model );
		ent.SetPos( pos );
		ent.SetAngles( ang - new Ang( Pitch, 180, 0 ) );
		ent.Parent = this;
		ent.Spawn();
		ent.Activate();
		if ( CPPI && IsValid( p ) ) ent.CPPISetOwner( p );
		var turnaxis = constraint.Axis( ent, Turn!, 0, 0, ent.GetRight() * 10, ent.GetRight() * ( -10 ), 0, 0, 1000, 1 );
		turnaxis!.SetParent( Turn );
		return ent;
	}

	/// <summary>One light of SpawnRest.</summary>
	SgTurretPartEntity SpawnLightPart( Ang ang, Vec3 pos, string model, Entity? cann, Entity? p )
	{
		var ent = (SgTurretPartEntity)ents.Create( "sg_turret_part" );
		ent.SetModel( model );
		ent.SetPos( pos );
		ent.SetAngles( ang - new Ang( Pitch, 180, 0 ) );
		ent.SetNotSolid( true );
		ent.Spawn();
		ent.Activate();
		ent.SetParent( cann );
		ent.SetRenderMode( RENDERMODE_TRANSALPHA );
		ent.Parent = this;
		if ( CPPI && IsValid( p ) ) ent.CPPISetOwner( p );
		return ent;
	}

	public void SpawnRest( Entity? p )
	{
		var ang = GetAngles();

		var pos = Stand!.LocalToWorld( TurnPos );
		var ent = (SgTurretPartEntity)ents.Create( "sg_turret_part" );
		ent.SetModel( TurnModel );
		ent.SetPos( pos );
		ent.SetAngles( ang + new Ang( 0, 180, 0 ) );
		ent.Parent = this;
		ent.Spawn();
		ent.Activate();
		if ( CPPI && IsValid( p ) ) ent.CPPISetOwner( p );
		var turnaxis = constraint.Axis( ent, Stand, 0, 0, new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 10 ), 0, 0, 1000, 1 );
		turnaxis!.SetParent( Stand );
		Turn = ent;

		pos = Turn.LocalToWorld( BarrelPos[0] );
		Cann1 = SpawnBarrel( ang, pos, BarrelModel[0], p );

		pos = Turn.LocalToWorld( BarrelPos[1] );
		Cann2 = SpawnBarrel( ang, pos, BarrelModel[0], p );

		pos = Turn.LocalToWorld( BarrelPos[2] );
		Cann3 = SpawnBarrel( ang, pos, BarrelModel[0], p );

		pos = Turn.LocalToWorld( BarrelPos[3] );
		Cann4 = SpawnBarrel( ang, pos, BarrelModel[1], p );

		//-- lights

		pos = Turn.LocalToWorld( BarrelPos[0] );
		ent = SpawnLightPart( ang, pos, BarrelModelLight[0], Cann1, p );
		Lights[0] = ent;
		ent.Glow = false;
		ent.SetColor( Color( 255, 255, 255, 0 ) );

		pos = Turn.LocalToWorld( BarrelPos[1] );
		ent = SpawnLightPart( ang, pos, BarrelModelLight[0], Cann2, p );
		Lights[1] = ent;
		ent.Glow = false;
		ent.SetColor( Color( 255, 255, 255, 0 ) );

		pos = Turn.LocalToWorld( BarrelPos[2] );
		ent = SpawnLightPart( ang, pos, BarrelModelLight[0], Cann3, p );
		Lights[2] = ent;
		ent.Glow = false;
		ent.SetColor( Color( 255, 255, 255, 0 ) );

		pos = Turn.LocalToWorld( BarrelPos[3] );
		ent = SpawnLightPart( ang, pos, BarrelModelLight[1], Cann4, p );
		Lights[3] = ent;
		ent.Glow = false;
		ent.SetColor( Color( 255, 255, 255, 0 ) );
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
		if ( timer.Exists( EntIndex() + "Glow" ) ) timer.Destroy( EntIndex() + "Glow" );
		if ( timer.Exists( EntIndex() + "Shoot" ) ) timer.Destroy( EntIndex() + "Shoot" );
		if ( timer.Exists( EntIndex() + "Anim" ) ) timer.Destroy( EntIndex() + "Anim" );
		if ( timer.Exists( EntIndex() + "CanFire" ) ) timer.Destroy( EntIndex() + "CanFire" );

		foreach ( var v in Lights )
		{
			if ( IsValid( v ) ) v!.Remove();
		}
		if ( IsValid( Turn ) ) Turn!.Remove();
		if ( IsValid( Cann1 ) ) Cann1!.Remove();
		if ( IsValid( Cann2 ) ) Cann2!.Remove();
		if ( IsValid( Cann3 ) ) Cann3!.Remove();
		if ( IsValid( Cann4 ) ) Cann4!.Remove();
		if ( IsValid( Stand ) ) Stand!.Remove();
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		if ( !Duped ) return false;

		// abort, if no valid parts!
		if ( !( IsValid( Stand ) && IsValid( Turn ) && IsValid( Cann1 ) && IsValid( Cann2 ) && IsValid( Cann3 ) && IsValid( Cann4 ) ) )
		{
			OnRemove();
			return false;
		}

		StandPhys = Stand!.GetPhysicsObject();
		TurnPhys = Turn!.GetPhysicsObject();
		CannPhys1 = Cann1!.GetPhysicsObject();
		CannPhys2 = Cann2!.GetPhysicsObject();
		CannPhys3 = Cann3!.GetPhysicsObject();
		CannPhys4 = Cann3.GetPhysicsObject(); // (sic: Cann3)

		foreach ( var v in Lights )
		{
			if ( !IsValid( v ) )
			{
				OnRemove();
				return false;
			}
		}
		if ( !( IsValid( StandPhys ) && IsValid( TurnPhys ) && IsValid( CannPhys1 ) && IsValid( CannPhys2 ) && IsValid( CannPhys3 ) && IsValid( CannPhys4 ) ) ) return false;

		//physics can be frozen but cannot sleep!!
		TurnPhys!.Wake();
		StandPhys!.Wake();
		CannPhys1!.Wake();
		CannPhys2!.Wake();
		CannPhys3!.Wake();
		CannPhys4!.Wake();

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
		if ( !( IsValid( Stand ) && IsValid( Turn ) && IsValid( Cann1 ) && IsValid( Cann2 ) && IsValid( Cann3 ) && IsValid( Cann4 ) ) )
		{
			OnRemove();
			return;
		}
		foreach ( var v in Lights )
		{
			if ( !IsValid( v ) )
			{
				OnRemove();
				return;
			}
		}
		if ( !( IsValid( StandPhys ) && IsValid( TurnPhys ) && IsValid( CannPhys1 ) && IsValid( CannPhys2 ) && IsValid( CannPhys3 ) && IsValid( CannPhys4 ) ) ) return;

		// calculate new angles for parts
		var newpitch = math.Clamp( Pitch, DownClamp, UpClamp );
		var CannAng = Stand!.LocalToWorldAngles( new Ang( -newpitch, Yaw + 180, 0 ) );
		var TurnAng = Stand.LocalToWorldAngles( new Ang( 0, Yaw + 180, 0 ) );

		Turn!.SetAngles( TurnAng );
		Cann1!.SetAngles( CannAng );
		Cann2!.SetAngles( CannAng );
		Cann3!.SetAngles( CannAng );
		Cann4!.SetAngles( CannAng );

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

			var cannons = new[] { Cann1, Cann2, Cann3, Cann4 };
			var cann = cannons[ShootingCann - 1];

			if ( !IsValid( cann ) ) return;
			var light = (SgTurretPartEntity)Lights[ShootingCann - 1]!;
			light.Time = CurTime();
			light.Glow = true;

			CanFire = false;

			timer.Create( EntIndex() + "Shoot", 0.5, 1, () =>
			{
				light.DoAnim( 0.5, "fire" );
				( (SgTurretPartEntity)cann! ).DoAnim( 0.5, "fire" );

				var data = cann.GetAttachment( cann.LookupAttachment( "Fire" ) );
				if ( data == null ) return;

				var e = (EnergyPulse)ents.Create( "energy_pulse" );
				// the Lua table starts with self.Cann, which this entity never sets (nil): the table keeps the other six
				e.PrepareBullet( -1 * cann.GetForward(), 10, 12000, 20, new List<Entity> { Cann2!, Cann3!, Cann4!, Stand!, Turn!, Turn! } );
				e.SetPos( data.Pos );
				e.SetOwner( this );
				e.Owner = this;
				e.Spawn();
				e.Activate();
				e.SetColor( Color( 255, 255, math.random( 75, 125 ), 255 ) );

				if ( ShootingCann == 4 ) cann.EmitSound( Sounds["Shoot2"], 100, math.random( 95, 105 ) );
				else cann.EmitSound( Sounds["Shoot"], 100, math.random( 95, 105 ) );

				util.ScreenShake( data.Pos, 2, 2.5, 1, 1500 );

				ShootingCann = ShootingCann + 1;
				if ( ShootingCann == 5 ) ShootingCann = 1;

				timer.Create( EntIndex() + "CanFire", math.random( 18, 24 ) / 10.0, 1, () => { CanFire = true; } );
			} );
		}
	}

	// end

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_weapon_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_dest_main");
	// end
	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_destmain_max", "1" ); // convars.lua {"Destiny MainWeapon", "destmain", 1}
		w.Register( "sg_turret_destmain", () => new SgTurretDestmainEntity(), SgTurretDestmainEntity.SpawnFunction );
	}
}

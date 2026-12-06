using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_f302/shared.lua + lua/entities/sg_vehicle_f302/init.lua (F302 for GarrysMod 10, Copyright (C) 2009-2010 RononDex): the F-302. ENT.Type = "vehicle", ENT.Base = "sg_vehicle_base".
/// The client half (cl_init.lua) is <see cref="SgVehicleF302Cl"/>.
/// GAPS: SetNetworkedInt takes an int in the shim (the fractional damage / 5 is truncated); prop_dynamic animations (Fire("setanimation")) and the prisoner pod seat are the engine layer's;
/// the duplicator is the engine layer's.
/// </summary>
public class SgVehicleF302 : SgVehicleBase, IDroneParent
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ---- shared.lua ----
	// ENT.Type = "vehicle"
	// ENT.Base = "sg_vehicle_base"
	public new string PrintName = "F-302";
	public new string Author = "RononDex, Madman, Rafael De Jongh";
	public string Contact = "";
	public string Purpose = "";
	public string Instructions = "";
	// list.Set("CAP.Entity", ENT.PrintName, ENT);   (done by Register)
	public bool IsSGVehicleCustomView = true;

	// ---- init.lua ----
	//if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the module is always there)
	//AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua");

	static readonly Vec3 COCKPIT_POS = Vector( 141.6306, 1.0832, -17.1564 );

	// ENT.Model = Model("models/Madman07/F302/body.mdl");   (set in the constructor: the base Initialize reads it)
	public bool Gibs = true;
	public static readonly Dictionary<string, string> GibTable = new() // ENT.GibTable
	{
		["Cockpit"] = "models/Madman07/F302/cocpit.mdl",
		["Rocket"] = "models/Madman07/F302/missile.mdl",
		["Seat1"] = "models/Madman07/F302/seat1.mdl",
		["Seat2"] = "models/Madman07/F302/seat2.mdl",
		["Wheels"] = "models/Madman07/F302/wheels.mdl",
	};

	public bool F302 = true; // Needed for the turrets, as i use the turrets for the destiny shuttle aswell but just change the effect

	public static class SoundsT
	{
		public static readonly string Startup = Sound( "f302/f302_startup.wav" );
		public static readonly string Fly = Sound( "f302/f302_Engine.wav" );
		public static readonly string Missile = Sound( "f302/Missile_Shoot_Small.wav" );
		public static readonly string Stop = Sound( "JetStop.wav" );
	}

	// self.* members written by the Lua
	public double On, MissileMaxVel, MissileCount, MaxMissiles, MissilesFired, NextFire;
	public double TrackTime = 0;
	public bool Liftoff, CanBoost, Bullets, Missile, MissileMade, MissileDisable, TurretDisabled, EngineDamaged, Track, PositionSet, EyeTrack;
	public bool CockpitOpen, WheelsOpen, PoppedFlares, Ejecting;
	public string WeaponType = "";
	public Vec3 Target;
	public Dictionary<Entity, bool> Missiles = new();
	public Entity?[] M = new Entity?[5]; // self.M1 .. self.M4
	public Turret302? Turret, Turret2;
	public Entity? Wheels, Cockpit, CockpitAnim, RocketClamps, WheelsAnim, PilotSeat, PassengerSeat;
	public PhysObj? Phys, WheelPhys;
	public F302NextUse NextUse = new();

	// the interface of the launcher the drone reads (self.Parent: TrackTime, Track, Target, ...); a missile only reads these and its own Missiles / MissileCount
	double IDroneParent.TrackTime => TrackTime;
	bool IDroneParent.Track => Track;
	Vec3 IDroneParent.Target => Target;
	Dictionary<Entity, bool> IDroneParent.Drones => Missiles;
	int IDroneParent.DroneCount { get => (int)MissileCount; set => MissileCount = value; }

	public SgVehicleF302()
	{
		Model = "models/Madman07/F302/body.mdl"; // ENT.Model
	}

	public static Entity? SpawnFunction( Entity p, TraceRes tr ) //######## Pretty useless unless we can spawn it @RononDex
	{
		if ( !tr.HitWorld ) return null;

		var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
		if ( p.GetCount( "CAP_ships" ) + 1 > PropLimit )
		{
			p.SendLua( "GAMEMODE:AddNotify(\"Ships limit reached!\", NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var e = (SgVehicleF302)ents.Create( "sg_vehicle_f302" );
		e.SetPos( tr.HitPos + Vector( 0, 0, 115 ) );
		e.SetAngles( Angle( 0, p.GetAimVector().Angle().Y, 0 ) );
		e.Spawn();
		e.Activate();
		e.CockpitSpawn( p ); // Spawn the cockpit
		e.SpawnSeats( p ); // Spawn the seats
		e.SpawnRocketClamps( null, p ); // Spawn the rocket clamps
		e.SpawnMissile(); // Spawn the missile props
		e.Turrets( p ); // Spawn turrets
		e.SpawnWheels( null, p );
		e.SetWire( "Health", e.GetNetworkedInt( "health" ) );
		p.AddCount( "CAP_ships", e );
		return e;
	}

	public void HangarSpawn( Entity? p )
	{
		CockpitSpawn( p ); // Spawn the cockpit
		SpawnSeats( p ); // Spawn the seats
		SpawnRocketClamps( null, p ); // Spawn the rocket clamps
		SpawnMissile(); // Spawn the missile props
		Turrets( p ); // Spawn turrets
		SpawnWheels( null, p );
	}

	public override void Initialize() //######## What happens when it first spawns(Set Model, Physics etc.) @RononDex
	{
		SetModel( Model );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedInt( "health", 500 );

		Roll = 0;
		On = 0;
		SetUseType( SIMPLE_USE );
		Vehicle = "F302";
		WeaponType = "Turrets";
		CanUse = false;
		Liftoff = true;
		StartMotionController();

		base.Initialize();

		CanBoost = true;

		NextUse = new F302NextUse();

		//######## Weapon Vars
		Bullets = true;
		TrackTime = 1000000;
		MissileMaxVel = 10000000;
		Missiles = new();
		MissileCount = 0;
		MaxMissiles = (4);
		MissilesFired = 0;
		CreateWireInputs( "X", "Y", "Z" );
		Target = Vector( 0, 0, 0 );
		NextFire = CurTime();

		//######### Flight Vars
		Accel = new SgVehicleAccel();
		Accel.FWD = 0;
		Accel.RIGHT = 0;
		Accel.UP = 0;
		ForwardSpeed = 1500;
		BackwardSpeed = 0;
		UpSpeed = 0;
		MaxSpeed = 2500;
		RightSpeed = 0;
		Accel.SpeedForward = 7;
		Accel.SpeedRight = 0;
		Accel.SpeedUp = 0;
		RollSpeed = 5;
		Hover = false; // F302's don't hover...
		GoesRight = false;
		GoesUp = false;
		CanRoll = true;
		CreateWireOutputs( "Health" );

		ShouldRotorwash = true;

		Phys = GetPhysicsObject();
		if ( Phys.IsValid() )
		{
			Phys.Wake();
			Phys.SetMass( 400 );
		}
	}

	/// <summary>self.RollSpeed: the base table has none, every vehicle sets its own.</summary>
	public double RollSpeed;

	public override void Bang( Entity? p = null )
	{
		base.Bang();

		var velocity = GetVelocity();
		foreach ( var v in GibTable.Values )
		{
			var model = v;
			var k = ents.Create( "prop_physics" );
			k.SetPos( GetPos() );
			k.SetAngles( GetAngles() );
			k.SetModel( model );
			k.PhysicsInit( SOLID_VPHYSICS );
			k.SetMoveType( MOVETYPE_VPHYSICS );
			k.SetSolid( SOLID_VPHYSICS );
			k.SetCollisionGroup( COLLISION_GROUP_WORLD );
			k.Activate();
			k.Spawn();
			k.GetPhysicsObject().SetVelocity( velocity * 1000 + VectorRand() * 40000 );
			k.GetPhysicsObject().ApplyForceCenter( velocity * 1000 + VectorRand() * 40000 );
			k.Fire( "Kill", "", 10 );
		}
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg ) //########## F302's aren't invincible are they? @RononDex
	{
		var health = GetNetworkedInt( "health" ) - (dmg.GetDamage() / 5);
		SetNetworkedInt( "health", (int)health ); // Sets heath(Takes away damage from health)
		SetWire( "Health", health );

		if ( (health) <= 250 )
		{
			MissileDisable = true; // Disable Missiles
			Bullets = true;
		}

		if ( (health) <= 200 )
		{
			TurretDisabled = true; // Disable Turrets
		}

		if ( (health) <= 125 )
		{
			EngineDamaged = true;
			ForwardSpeed = 0;

			MaxSpeed = 0;
		}

		if ( (health) <= 0 )
		{
			Bang(); // Go boom
		}
	}

	public override void OnRemove()
	{
		base.OnRemove();
		if ( IsValid( Turret ) )
		{
			Turret!.Firing = false;
		}
		if ( IsValid( Turret2 ) )
		{
			Turret2!.Firing = false;
		}
		if ( IsValid( Wheels ) )
		{
			Wheels!.Remove();
		}
		if ( IsValid( Cockpit ) )
		{
			Cockpit!.Remove();
		}
		if ( IsValid( CockpitAnim ) )
		{
			CockpitAnim!.Remove();
		}
		if ( IsValid( RocketClamps ) )
		{
			RocketClamps!.Remove();
		}
		if ( IsValid( WheelsAnim ) )
		{
			WheelsAnim!.Remove();
		}
	}

	public override void Use( Entity? p )
	{
		base.Use( p );
		if ( Inflight ) return;

		var pos = WorldToLocal( p!.GetPos() ) - COCKPIT_POS;

		if ( NextUse.Use < CurTime() )
		{
			if ( (pos.X > -100 && pos.X < 100) && (pos.Y > -120 && pos.Y < 120) && (pos.Z > -100 && pos.Z < 100) )
			{
				if ( !CockpitOpen )
				{
					if ( IsValid( CockpitAnim ) )
					{
						ToggleCockpit();
					}
				}
				else
				{
					CanUse = true;
					Enter( p );
				}
			}
			else
			{
				CanUse = false;
				ToggleCockpit();
			}
			NextUse.Use = CurTime() + 1;
		}
	}

	public void ToggleCockpit()
	{
		if ( NextUse.Cockpit < CurTime() )
		{
			if ( IsValid( CockpitAnim ) )
			{
				if ( !CockpitOpen )
				{
					CockpitAnim!.Fire( "setanimation", "open", 0 );
					timer.Simple( 1, () => { if ( IsValid( this ) ) { CockpitOpen = true; } } );
					Cockpit!["CollisionGroup"] = Cockpit.GetCollisionGroup();
					Cockpit.SetCollisionGroup( 10 /* COLLISION_GROUP_IN_VEHICLE */ );
				}
				else
				{
					CockpitAnim!.Fire( "setanimation", "close", 0 );
					timer.Simple( 1, () => { if ( IsValid( this ) ) { CockpitOpen = false; } } );
					if ( Truthy( Cockpit!["CollisionGroup"] ) ) { Cockpit.SetCollisionGroup( Convert.ToInt32( Cockpit["CollisionGroup"] ) ); }
				}
			}
			NextUse.Cockpit = CurTime() + 1;
		}
	}

	public override void Enter( Entity p )
	{
		base.Enter( p );
		CanUse = false;
		if ( CockpitOpen && IsValid( CockpitAnim ) )
		{
			ToggleCockpit();
		}
		CockpitOpen = false;
	}

	public override void Exit( bool kill = false )
	{
		base.Exit( kill );
		if ( !CockpitOpen )
		{
			ToggleCockpit();
		}
	}

	public override bool Think() //####### Now let me think... @RononDex
	{
		ExitPos = GetPos() + GetForward() * 100 + GetRight() * -100 + GetUp() * 25;

		if ( WaterLevel() > 0 )
		{
			ForwardSpeed = 0;
			MaxSpeed = 0;
		}
		else
		{
			if ( !(EngineDamaged) )
			{
				ForwardSpeed = 1500;
				MaxSpeed = 2500;
			}
		}

		if ( IsValid( Pilot ) )
		{
			umsg.Start( "302Data", Pilot );
			umsg.Short( (int)MissileCount );
			umsg.Bool( MissileDisable );
			umsg.Bool( TurretDisabled );
			umsg.Bool( EngineDamaged );
			umsg.String( WeaponType );
			umsg.End();
		}
		else
		{
			if ( IsValid( Turret ) )
			{
				Turret!.Firing = false;
			}
			if ( IsValid( Turret2 ) )
			{
				Turret2!.Firing = false;
			}
		}

		base.Think();

		if ( IsValid( Pilot ) && Bullets && !Missile )
		{
			if ( Inflight && IsValid( Turret ) && IsValid( Turret2 ) )
			{
				if ( (Pilot!.KeyDown( Vehicle, "FIRE" )) && (!(TurretDisabled)) )
				{
					Turret!.Firing = true;
					Turret2!.Firing = true;
				}
				else
				{
					Turret!.Firing = false;
					Turret2!.Firing = false;
				}
			}
		}

		if ( Inflight )
		{
			if ( IsValid( Pilot ) )
			{
				if ( Pilot!.KeyDown( Vehicle, "BOOST" ) )
				{
					if ( NextUse.Boost < CurTime() )
					{
						if ( !Boost && CanBoost )
						{
							Boost = true;
							CanBoost = false;
							SetNWBool( "Boost", true );
							timer.Simple( 5, () =>
							{
								Boost = false;
								SetNWBool( "Boost", false );
							} );
							timer.Simple( 30, () =>
							{
								CanBoost = true;
							} );
						}
						NextUse.Boost = CurTime() + 1;
					}
				}
			}
		}

		if ( Inflight )
		{
			if ( IsValid( Pilot ) && Pilot!.KeyDown( Vehicle, "FIRE" ) && Missile )
			{
				if ( NextFire < CurTime() )
				{
					FireMissiles();
					NextFire = CurTime() + 0.5;
				}
			}
		}

		if ( MissileCount == 0 )
		{
			if ( IsValid( this ) )
			{
				if ( !(MissileMade) )
				{
					SpawnMissile();
				}
			}
		}

		if ( Inflight && IsValid( Pilot ) )
		{
			if ( Pilot!.KeyDown( Vehicle, "CHGATK" ) && NextUse.Change < CurTime() )
			{
				if ( !(Bullets) && (Missile) )
				{
					if ( !TurretDisabled )
					{
						Bullets = true;
						WeaponType = "Turrets";
						Missile = false;
					}
				}
				else
				{
					if ( !(MissileDisable) )
					{
						if ( IsValid( Turret ) && Turret!.Firing ) return false;
						Bullets = false;
						WeaponType = "Missiles";
						Missile = true;
					}
				}
				NextUse.Change = CurTime() + 1;
			}

			if ( Pilot.KeyDown( Vehicle, "TRACK" ) )
			{
				Track = true;
			}
			else
			{
				Track = false;
			}

			if ( Pilot.KeyDown( Vehicle, "WHEELS" ) && tobool( Wheels!["CanDoAnim"] ) && NextUse.Wheels < CurTime() )
			{
				ToggleWheels();
				NextUse.Wheels = CurTime() + 1;
			}

			if ( Pilot.KeyDown( Vehicle, "EJECT" ) )
			{
				EjectorSeat();
			}

			if ( !(PoppedFlares) && IsValid( Pilot ) )
			{
				if ( Pilot.KeyDown( Vehicle, "FLARES" ) )
				{
					Flares();
				}
			}
			if ( Accel.FWD > 200 )
			{
				if ( CockpitOpen )
				{
					ToggleCockpit();
				}
			}
			else
			{
				if ( IsValid( Pilot ) && Pilot.KeyDown( Vehicle, "COCKPIT" ) )
				{
					ToggleCockpit();
				}
			}
		}

		if ( Inflight )
		{
			NextThink( CurTime() );
			return true;
		}
		return false;
	}

	public void FireMissiles()
	{
		if ( (Missile) && ((MissileCount) < 4) )
		{
			if ( Inflight )
			{
				if ( !(MissileDisable) )
				{
					if ( (MissileCount) < (MaxMissiles) && MissileMade )
					{
						if ( On == 0 )
						{
							On = 1;
							if ( IsValid( M[1] ) )
							{
								FireMissile( M[1]!.GetPos() );
								if ( (M[1] != null) && (M[1]!.IsValid()) )
								{
									M[1]!.Remove();
								}
							}
						}
						else if ( On == 1 )
						{
							On = 2;
							if ( IsValid( M[2] ) )
							{
								FireMissile( M[2]!.GetPos() );
								if ( (M[2] != null) && (M[2]!.IsValid()) )
								{
									M[2]!.Remove();
								}
							}
						}
						else if ( On == 2 )
						{
							On = 3;
							if ( IsValid( M[3] ) )
							{
								FireMissile( M[3]!.GetPos() );
								if ( (M[3] != null) && (M[3]!.IsValid()) )
								{
									M[3]!.Remove();
								}
							}
						}
						else if ( On == 3 )
						{
							On = 0;
							if ( IsValid( M[4] ) )
							{
								FireMissile( M[4]!.GetPos() );
								if ( (M[4] != null) && (M[4]!.IsValid()) )
								{
									M[4]!.Remove();
								}
							}
							MissileMade = false;
						}
					}
				}
			}
		}
	}

	//######### Pop some flares to stop being destroyed @RononDex
	public void Flares()
	{
		var e = ents.Create( "prop_physics" );
		e.SetModel( "models/props_junk/PopCan01a.mdl" );
		e.SetPos( GetPos() + GetForward() * -1250 );
		e.Spawn();
		e.Activate();
		e.GetPhysicsObject().EnableMotion( false );

		var fx = new EffectData();
		fx.SetOrigin( e.GetPos() );
		util.Effect( "RPGShotDown", fx );

		foreach ( var v in ents.FindInSphere( e.GetPos(), 1500 ) )
		{
			if ( IsValid( v ) )
			{
				if ( v.GetClass() == ("drone") ) // ("drone" or "302missile") is just "drone" in Lua
				{
					var FX = new EffectData();
					FX.SetOrigin( v.GetPos() );
					util.Effect( "dirtyxplo", FX );
					v.EmitSound( "jumper/JumperExplosion.mp3", 100, math.random( 90, 110 ) );
					v.Remove();
				}
			}
		}
		PoppedFlares = true;
		e.Remove();
		timer.Simple( 3, () =>
		{
			PoppedFlares = false;
		} );
	}

	public void ToggleWheels()
	{
		if ( WheelsOpen )
		{
			WheelsAnim!.Fire( "setanimation", "close", 0 );
			WheelsOpen = false;
			WheelPhys!.EnableCollisions( false );
			WheelPhys.SetMass( 1 );
			Phys!.SetMass( 10000 );
			Wheels!.SetParent( this );
		}
		else
		{
			WheelsAnim!.Fire( "setanimation", "open", 0 );
			WheelsOpen = true;
			WheelPhys!.EnableCollisions( true );
			WheelPhys.SetMass( 10000 );
			Phys!.SetMass( 400 );
			Roll = 0;
			Wheels!.SetParent();
			Liftoff = true;
		}
	}

	public void EjectorSeat()
	{
		if ( IsValid( Pilot ) )
		{
			if ( Inflight )
			{
				var e = ents.Create( "prop_vehicle_prisoner_pod" );
				e.SetModel( "models/nova/airboat_seat.mdl" );
				e.SetPos( PilotSeat!.GetPos() + GetUp() * 75 );
				e.SetAngles( GetAngles() );
				e.Spawn();
				e.Activate();
				e.SetColor( Color( 255, 255, 255, 0 ) );
				e.SetRenderMode( RENDERMODE_TRANSALPHA );
				e["IsF302Seat"] = true;

				var p = ents.Create( "prop_physics" );
				p.SetModel( GibTable["Seat1"] );
				p.SetPos( e.GetPos() + e.GetForward() * -95 + e.GetUp() * -17.5 );
				p.SetAngles( e.GetAngles() + Angle( 0, 90, 0 ) );
				p.Spawn();
				p.Activate();
				p.SetParent( e );

				PilotSeat.Remove();
				Cockpit!.SetParent();
				Cockpit.GetPhysicsObject().ApplyForceCenter( VectorRand() * 40000 + GetUp() * GetVelocity().Length * 5000 );
				var pilot = Pilot!;
				Exit();
				pilot.EnterVehicle( e );
				e.GetPhysicsObject().ApplyForceCenter( GetPos() + GetUp() * 50000 );
				Ejecting = true;

				timer.Simple( 3, () =>
				{
					if ( IsValid( this ) ) { Bang(); }
				} );
			}
		}
	}

	//################## Removes the ejector seat when you get out. @RononDex
	static object? F302EjecterSeatExit( object?[] a )
	{
		var p = a[0] as Entity;
		var v = a[1] as Entity;
		if ( IsValid( p != null ? v : null ) ) // IsValid(p and v)
		{
			if ( tobool( v!["IsF302Seat"] ) )
			{
				v.Remove();
			}
		}
		return null;
	}

	public void FireMissile( Vec3 pos ) //########### Missile firing stuff @RononDex
	{
		var e = ents.Create( "302missile" );
		e["Parent"] = this;
		e.SetPos( pos );
		e.SetAngles( GetAngles() );
		e.Spawn();
		e.Activate();
		e.SetVelocity( GetVelocity() * MissileMaxVel );
		e.Owner = Owner;
		e.SetCollisionGroup( COLLISION_GROUP_PROJECTILE );
		e.SetOwner( this );
		constraint.NoCollide( e, this, 0, 0 );
		e.EmitSound( SoundsT.Missile, 100, 100 );
		MissileCount = MissileCount + 1;
		Missiles[e] = true;
	}

	public void ShowOutput() // Dummy function for missiles
	{
	}
	void IDroneParent.ShowOutput() => ShowOutput();

	public override void TriggerInput( string k, object? v ) //######### Wire Inputs @ RononDex
	{
		if ( !EyeTrack && k == "X" )
		{
			PositionSet = true;
			Target = new Vec3( Convert.ToDouble( v ), Target.Y, Target.Z );
		}
		else if ( !EyeTrack && k == "Y" )
		{
			PositionSet = true;
			Target = new Vec3( Target.X, Convert.ToDouble( v ), Target.Z );
		}
		else if ( !EyeTrack && k == "Z" )
		{
			PositionSet = true;
			Target = new Vec3( Target.X, Target.Y, Convert.ToDouble( v ) );
		}
	}

	public void SpawnMissile() //############### Spawn Missile Props @RononDex
	{
		if ( !IsValid( RocketClamps ) ) return;
		var pos = GetPos() + GetUp() * -40;

		var m1 = ents.Create( "prop_physics" );
		m1.SetModel( GibTable["Rocket"] );
		m1.SetPos( RocketClamps!.GetAttachment( RocketClamps.LookupAttachment( "Rocket4" ) ).Pos );
		m1.Spawn();
		m1.Activate();
		m1.SetParent( this );
		m1.SetAngles( GetAngles() );

		M[1] = m1;
		M[1]!.SetSolid( SOLID_NONE );

		var m2 = ents.Create( "prop_physics" );
		m2.SetModel( GibTable["Rocket"] );
		m2.SetPos( RocketClamps.GetAttachment( RocketClamps.LookupAttachment( "Rocket1" ) ).Pos );
		m2.Spawn();
		m2.Activate();
		m2.SetParent( this );
		m2.SetAngles( GetAngles() );
		M[2] = m2;
		M[2]!.SetSolid( SOLID_NONE );

		var m3 = ents.Create( "prop_physics" );
		m3.SetModel( GibTable["Rocket"] );
		m3.SetPos( RocketClamps.GetAttachment( RocketClamps.LookupAttachment( "Rocket3" ) ).Pos );
		m3.Spawn();
		m3.Activate();
		m3.SetParent( this );
		m3.SetAngles( GetAngles() );
		M[3] = m3;
		M[3]!.SetSolid( SOLID_NONE );

		var m4 = ents.Create( "prop_physics" );
		m4.SetModel( GibTable["Rocket"] );
		m4.SetPos( RocketClamps.GetAttachment( RocketClamps.LookupAttachment( "Rocket2" ) ).Pos );
		m4.Spawn();
		m4.Activate();
		m4.SetParent( this );
		m4.SetAngles( GetAngles() );
		M[4] = m4;
		M[4]!.SetSolid( SOLID_NONE );

		MissileMade = true;
	}

	public void Turrets( Entity? p ) //####### Spawn the turret entities @RononDex
	{
		var pos = GetPos() + GetUp() * -10 + GetForward() * 50;

		if ( IsValid( this ) )
		{
			var e = (Turret302)ents.Create( "302turret" );
			e.SetPos( GetAttachment( LookupAttachment( "TurretL" ) ).Pos );
			e.SetAngles( GetAngles() );
			e.Spawn();
			e.Activate();
			e.SetParent( this );
			e.SetOwner( this );
			e.Turret = 1;
			e.Parent = this;
			Turret = e;
			if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );

			var e2 = (Turret302)ents.Create( "302turret" );
			e2.SetPos( GetAttachment( LookupAttachment( "TurretR" ) ).Pos );
			e2.SetAngles( GetAngles() );
			e2.Spawn();
			e2.Activate();
			e2.SetParent( this );
			e2.SetOwner( this );
			e2.Turret = 2;
			e2.Parent = this;
			Turret2 = e2;
			if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! ); // (sic) the Lua sets the owner of e again, not e2
		}
	}

	public void CockpitSpawn( Entity? p )
	{
		if ( IsValid( Cockpit != null ? CockpitAnim : Cockpit ) ) return; // IsValid(self.Cockpit and self.CockpitAnim)

		var e = ents.Create( "prop_physics" );
		e.SetModel( GibTable["Cockpit"] );
		e.SetPos( GetPos() );
		e.SetAngles( GetAngles() );
		e.Spawn();
		e.Activate();
		e.SetParent( this );
		e.SetRenderMode( RENDERMODE_NONE ); // Makes it invisible
		e.SetColor( Color( 255, 255, 255, 0 ) ); //Just in case...
		Cockpit = e;
		e["CanDoAnim"] = true;
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );

		e = ents.Create( "prop_dynamic" );
		e.SetModel( GibTable["Cockpit"] );
		e.SetParent( this );
		e.SetAngles( GetAngles() );
		e.SetPos( GetPos() );
		e.Spawn();
		e.Activate();
		e.SetKeyValue( "MinAnimTime", "0" );
		e.SetKeyValue( "MaxAnimTime", "8" );
		CockpitAnim = e;
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );
	}

	public void SpawnRocketClamps( Entity? ent, Entity? p )
	{
		var e = ent ?? ents.Create( "prop_physics" );
		e.SetModel( "models/Madman07/F302/rocket_clamp.mdl" );
		e.SetPos( GetPos() );
		e.SetAngles( GetAngles() );
		e.SetParent( this );
		e.SetMoveType( MOVETYPE_VPHYSICS );
		e.Spawn();
		e.Activate();
		if ( ent == null )
		{
			constraint.Weld( this, e, 0, 0, 0, true );
		}
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );
		RocketClamps = e;
	}

	public void SpawnSeats( Entity? p )
	{
		var pilotseat = ents.Create( "prop_physics" );
		pilotseat.SetModel( GibTable["Seat1"] );
		pilotseat.SetPos( GetPos() );
		pilotseat.SetAngles( GetAngles() );
		pilotseat.Spawn();
		pilotseat.Activate();
		pilotseat.SetParent( this );
		PilotSeat = pilotseat;
		if ( CPPI && IsValid( p ) && pilotseat.CPPISetOwner != null ) pilotseat.CPPISetOwner( p! );

		var passseat = ents.Create( "prop_physics" );
		passseat.SetModel( GibTable["Seat2"] );
		passseat.SetPos( GetPos() );
		passseat.SetAngles( GetAngles() );
		passseat.Spawn();
		passseat.Activate();
		passseat.SetParent( this );
		PassengerSeat = passseat;
		if ( CPPI && IsValid( p ) && passseat.CPPISetOwner != null ) passseat.CPPISetOwner( p! );

		var e = ents.Create( "prop_vehicle_prisoner_pod" );
		e.SetModel( "models/nova/airboat_seat.mdl" );
		e.SetRenderMode( RENDERMODE_TRANSALPHA );
		e.SetColor( Color( 255, 255, 255, 0 ) );
		e.SetPos( GetPos() + GetForward() * 95 + GetUp() * 10 );
		e.SetAngles( GetAngles() + Angle( 0, -90, 0 ) );
		e.Spawn();
		e.Activate();
		e.SetParent( this );
		e.SetCameraDistance( 850 );
		e["IsF302Seat"] = true;
		e["F302"] = this;
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );
	}

	public void SpawnWheels( Entity? ent, Entity? p )
	{
		var e = ent ?? ents.Create( "prop_physics" );
		e.SetModel( GibTable["Wheels"] );
		e.SetPos( GetPos() );
		e.SetAngles( GetAngles() );
		e.Spawn();
		e.GetPhysicsObject().SetMass( 5000 );
		e.Activate();
		e.SetOwner( this );
		e.SetRenderMode( RENDERMODE_NONE );
		e.DrawShadow( false );
		if ( CPPI && IsValid( p ) && e.CPPISetOwner != null ) e.CPPISetOwner( p! );

		WheelPhys = e.GetPhysicsObject();

		if ( ent == null )
		{
			constraint.Weld( e, this, 0, 0, 0, true );
		}

		e["CanDoAnim"] = true;
		WheelsOpen = true;
		Wheels = e;

		e = ents.Create( "prop_dynamic" );
		e.SetModel( GibTable["Wheels"] );
		e.SetParent( this );
		e.SetAngles( GetAngles() );
		e.SetPos( GetPos() );
		e.Spawn();
		e.Activate();
		e.SetKeyValue( "MinAnimTime", "0" );
		e.SetKeyValue( "MaxAnimTime", "0" );
		WheelsAnim = e;

		e.Fire( "setanimation", "open", 0 );
		e.SetKeyValue( "MaxAnimTime", "8" );
	}

	public override void PhysicsSimulate( PhysObj phys, double deltatime )
	{
		base.PhysicsSimulate( phys, deltatime );

		if ( IsValid( Pilot ) ) // IsValid(self and self.Pilot)
		{
			if ( NextUse.Brake < CurTime() )
			{
				if ( Pilot!.KeyDown( Vehicle, "BRAKE" ) )
				{
					Accel.FWD = 1;
					Pilot.SetEyeAngles( Angle( Pilot.EyeAngles().P, Pilot.EyeAngles().Y + 180, Pilot.EyeAngles().R ) );
					timer.Simple( 0.5, () =>
					{
						AirBrake = true;
					} );
					timer.Simple( 3, () =>
					{
						AirBrake = false;
					} );
				}
				NextUse.Brake = CurTime() + 1;
			}

			if ( Boost )
			{
				Accel.FWD = 4500;
			}
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new F302DupeInfo();

		if ( IsValid( Wheels ) )
		{
			dupeInfo.Wheels = Wheels!.EntIndex();
		}

		if ( IsValid( RocketClamps ) )
		{
			dupeInfo.RocketClamps = RocketClamps!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "F302DupeInfo", dupeInfo );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var created = (Dictionary<int, Entity>)CreatedEntities!;
		var dupeInfo = (F302DupeInfo)Ent.EntityMods["F302DupeInfo"]!;

		if ( dupeInfo.Wheels != null )
		{
			Wheels = created.GetValueOrDefault( dupeInfo.Wheels.Value );
		}

		if ( dupeInfo.RocketClamps != null )
		{
			RocketClamps = created.GetValueOrDefault( dupeInfo.RocketClamps.Value );
		}

		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
			if ( ply!.GetCount( "CAP_ships" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_ships", Ent );
		}

		CockpitSpawn( null ); // Spawn the cockpit
		SpawnSeats( null ); // Spawn the seats
		SpawnRocketClamps( RocketClamps, ply ); // Spawn the rocket clamps
		SpawnMissile(); // Spawn the missile props
		Turrets( null ); // Spawn turrets
		SpawnWheels( Wheels, ply );
	}

	static object? JumperSeatExit( object?[] a )
	{
		var p = a[0] as Entity;
		var v = a[1] as Entity;
		if ( IsValid( p ) && IsValid( v ) )
		{
			if ( tobool( v!["IsF302Seat"] ) )
			{
				var F302 = v["F302"] as Entity;
				p!.SetNetworkedBool( "302Passenger", false );
				p.SetNWEntity( "302Passenger", null );
				p.SetNetworkedEntity( "302Seat", null );
				if ( !IsValid( F302 ) ) return null;
				p.SetPos( F302!.GetPos() + F302.GetForward() * 100 + F302.GetRight() * 100 + F302.GetUp() * 25 );
			}
		}
		return null;
	}

	static object? JumperSeatEnter( object?[] a )
	{
		var p = a[0] as Entity;
		var v = a[1] as Entity;
		if ( IsValid( v ) )
		{
			if ( IsValid( p ) && p!.IsPlayer() )
			{
				if ( tobool( v!["IsF302Seat"] ) )
				{
					p.SetNetworkedEntity( "302Seat", v );
					p.SetNetworkedEntity( "302Passenger", v.GetParent() );
					p.SetNetworkedBool( "302Passenger", true );
				}
			}
		}
		return null;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_vehicle_f302", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	public static void Register( GmodWorld w )
	{
		w.Enter();
		list.Set( "CAP.Entity", "F-302", "sg_vehicle_f302" );
		Turret302.Register( w );
		Missile302.Register( w );
		w.Register( "sg_vehicle_f302", () => new SgVehicleF302(), SpawnFunction );
		hook.Add( "PlayerLeaveVehicle", "F302EjecterSeatExit", F302EjecterSeatExit );
		hook.Add( "PlayerLeaveVehicle", "JumperSeatExit", JumperSeatExit );
		hook.Add( "PlayerEnteredVehicle", "JumperSeatEnter", JumperSeatEnter );
		SgVehicleF302Cl.Load( w );
	}
}

/// <summary>ENT.NextUse of the F-302.</summary>
public sealed class F302NextUse
{
	public double Boost = CurTime(), Brake = CurTime(), Use = CurTime(), Wheels = CurTime(), Change = CurTime(), Cockpit = CurTime();
}

/// <summary>The table the F-302 stores with duplicator.StoreEntityModifier(self, "F302DupeInfo", ...).</summary>
public sealed class F302DupeInfo
{
	public int? Wheels, RocketClamps;
}

using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>What the Lua drone reads of the entity that launched it (self.Parent: TrackTime, Track, Target, Drones, DroneCount, ShowOutput).</summary>
public interface IDroneParent
{
	double TrackTime { get; }
	bool Track { get; }
	Vec3 Target { get; }
	Dictionary<Entity, bool> Drones { get; }
	int DroneCount { get; set; }
	void ShowOutput();
}

/// <summary>
/// lua/entities/drone.lua (Drone for GarrysMod10, Copyright (C) 2007 Zup, aVoN): the wired drone, server part. ENT.Type = "anim", ENT.Base = "base_anim".
/// The client part (Draw, Think, the flyby sound) is <see cref="DroneCl"/>.
/// GAP: the physics body of the drone is the kinematic body of <see cref="Entity.SimulateBody"/> (see ShimSwep.cs); the trail is util.SpriteTrail (see ShimDrone.cs).
/// </summary>
public class Drone : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string PrintName = "Wired Drone";
	public string Author = "Zup";
	public bool Spawnable = false, AdminSpawnable = false;
	public bool CAP_NotSave = true;
	public bool DoNotDuplicate = true;

	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end
	// AddCSLuaFile();

	public Drone()
	{
		this["Untouchable"] = true;
		this["IgnoreTouch"] = true;
		this["NoAutoClose"] = true; // Will not cause an autoclose event on the stargates!
		this["CDSIgnore"] = true; // CDS Immunity
		// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
		this["hasdamagecase"] = true;
	}

	// ---- self.* members ----
	/// <summary>self.Parent, self.CurrentVelocity and self.CannonVeloctiy are written by the launcher (e["Parent"] = ...) between ents.Create and Spawn / after it: they are table fields.</summary>
	protected IDroneParent? Parent => this["Parent"] as IDroneParent;
	protected Entity? ParentEntity => this["Parent"] as Entity;
	protected double CurrentVelocity { get => Convert.ToDouble( this["CurrentVelocity"] ?? 0.0 ); set => this["CurrentVelocity"] = value; }
	protected Vec3? CannonVeloctiy => this["CannonVeloctiy"] as Vec3?;

	protected Vec3 LastPosition, Direction;
	protected double TrackTime, Fuel, MaxVelocity, Created, Randomness, TrackStart, AntiRandomness, Radius, Damage, LastPhysicsUpdate;
	protected bool CanTrack;
	protected Entity? Trail;
	protected bool physicsUpdateDummy, startTouchDummy; // self.PhysicsUpdate = function() end; self.StartTouch = function() end

	//################# SENT CODE ###############

	//################# Init @Zup
	public override void Initialize()
	{
		SetModel( "models/zup/drone/drone.mdl" );
		SetMaterial( "Zup/drone/drone_on.vmt" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetCollisionGroup( COLLISION_GROUP_PROJECTILE ); // Makes drones not to collide with each other (= saves resources)
		//self.Entity:SetSolid(SOLID_VPHYSICS); -- Do not need?
		DrawShadow( false );
		LastPosition = GetPos();
		TrackTime = CurTime() + Parent!.TrackTime;
		Fuel = StarGateCfg.Get( "drone", "distance", 20000.0 );
		CurrentVelocity = 500;
		MaxVelocity = StarGateCfg.Get( "drone", "maxspeed", 6000.0 );
		Created = CurTime();
		// Defines, how "curvey" the drone will fly. This makes them not all flying the same route (looks actually to artificial)
		Randomness = math.random( 3, 9 ) / 10.0;
		// And this defines, if a drone is able to start tracking 0.5 or 1.5 seconds after it got launcher
		TrackStart = math.random( 5, 15 ) / 10.0;
		AntiRandomness = 1 - Randomness;
		// Damage system
		Radius = StarGateCfg.Get( "drone", "radius", 200.0 );
		Damage = StarGateCfg.Get( "drone", "damage", 150.0 );
		CanTrack = false;
		// Trail on the drone
		Trail = util.SpriteTrail( this, 0, Color( 255, 230, 100, 255 ), true, 20, 3, 0.15, 1.0 / 12, "sprites/smoke.vmt" );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 20 );
			phys.EnableGravity( false );
			phys.EnableDrag( false );
			phys.EnableCollisions( true );
		}
	}

	//################# Removes the trail @aVoN
	public virtual void RemoveTrail( bool unparent = false )
	{
		if ( Trail != null && IsValid( Trail ) )
		{
			SetNetworkedInt( "turn_off", (int)CurTime() ); // the networked int is truncated
			// Only do this when we are in SinglePlayer. In MultiPlayer i have seen the trails gowing into the sky near map-origin which was really ugly
			if ( unparent )
			{
				if ( game.SinglePlayer() )
				{
					Trail.SetParent();
					Trail.SetPos( GetPos() );
				}
				Trail.Fire( "kill", "", 1 ); // Kill trail
			}
			else
			{
				Trail.Remove();
			}
		}
	}

	//################# Calculate Physics for the drone @Zup & aVoN
	public override void PhysicsUpdate( PhysObj phys )
	{
		if ( physicsUpdateDummy ) return;
		var deltatime = PhysDeltaTime;
		var time = CurTime();
		if ( LastPhysicsUpdate + 0.07 >= time ) return;
		LastPhysicsUpdate = time;
		if ( Fuel > 0 && ( ParentEntity != null && IsValid( ParentEntity ) ) )
		{
			var pos = GetPos();
			if ( CurrentVelocity < MaxVelocity )
			{
				CurrentVelocity = math.Clamp( MaxVelocity * ( CurTime() - Created ) / TrackStart, CurrentVelocity, MaxVelocity );
				Direction = GetForward() * CurrentVelocity;
				// Allow tracking only after the drone reached a critical velocity
				if ( !CanTrack && Created + TrackStart * 0.7 <= CurTime() )
				{
					CanTrack = true;
				}
			}
			Fuel = Fuel - ( pos - LastPosition ).Length; // Take fuel accodring to the flown way
			if ( CanTrack && Parent!.Track && time < TrackTime )
			{
				// This makes it not to look so sloppy in curves
				var dir = Parent.Target - pos;
				var len = dir.Length;
				dir = dir.GetNormalized();
				if ( len > 250 )
				{
					Direction = ( dir * Randomness + GetVelocity().GetNormalized() * AntiRandomness ) * CurrentVelocity;
				}
				else
				{
					// We are really near the target. Do not fly around like an electron - Hit it!
					Direction = dir * CurrentVelocity;
					if ( len < 100 ) // Nearly at the prop's position. Instant explode (Failsafe, or when there is no prop, the drones would collide with each other and lag servers!)
					{
						StartTouch( game.GetWorld() );
					}
				}
				var t = new ShadowParams
				{
					SecondsToArrive = 1,
					Pos = pos + Direction,
					MaxAngular = 50000,
					MaxAngularDamp = 100,
					MaxSpeed = 1000000,
					MaxSpeedDamp = 10000,
					DampFactor = 0.2,
					TeleportDistance = 7000,
					Angle = dir.Angle(),
					DeltaTime = deltatime,
				};
				phys.ComputeShadowControl( t );
			}
			else if ( CurrentVelocity != MaxVelocity ) // We havent reached full velocity yet - So constanly add velocity
			{
				phys.SetVelocity( Direction );
			}
			LastPosition = pos;
		}
		else
		{
			// Turn the missile off
			var e = this;
			timer.Simple( 2,
				() =>
				{
					if ( e != null && IsValid( e ) )
					{
						e.SetMaterial( "Zup/drone/drone.vmt" );
					}
				}
			);
			RemoveTrail();
			// Remove it's count from the launcher
			OnRemove();
			// Make it falldown
			phys.EnableGravity( true );
			phys.EnableDrag( true );
			SetCollisionGroup( COLLISION_GROUP_DEBRIS ); // Only collide with world but not players
			// And when the drone does not collide (aka "Lost in space"), we will kill it in 30 seconds anyway
			timer.Create( "DroneDestroy" + EntIndex(), 30, 1,
				() =>
				{
					if ( e != null && IsValid( e ) )
					{
						e.Remove();
					}
				}
			);
			// Dummy to save resources
			physicsUpdateDummy = true;
		}
	}

	//################# What shall happen when we die? @aVoN
	public override void OnRemove()
	{
		var str = "DroneDestroy" + EntIndex();
		if ( timer.Exists( str ) )
		{
			timer.Destroy( str );
		}
		if ( ParentEntity != null && IsValid( ParentEntity ) )
		{
			if ( Parent!.Drones.TryGetValue( this, out var has ) && has ) // Only decrease, if we haven't already
			{
				Parent.DroneCount = Parent.DroneCount - 1; // Decrease count
				Parent.Drones.Remove( this );
				Parent.ShowOutput();
			}
		}
	}

	//################# The blast @aVoN
	public virtual void Blast( Vec3 pos )
	{
		var fx = new EffectData();
		fx.SetOrigin( pos );
		util.Effect( "HelicopterMegaBomb", fx, true, true );
		util.Effect( "Explosion", fx, true, true );
		var ( attacker, owner ) = StarGate.GetAttackerAndOwner( this );
		StarGate.BlastDamage( attacker, owner, pos, Radius, Damage );
	}

	//################# This is a remove function to avoid crashing when hitting the world @aVoN
	public virtual void StartRemoving( bool delay_deletion = false )
	{
		if ( delay_deletion )
		{
			RemoveTrail();
			// You ask, why a timer? This avoids ugly "Changing collision rules within a callback is likely to cause crashes!" spam in console. Don't ask me why this happens.
			// It also stops crashing
			SetNoDraw( true ); // Stop drawing us!
			var e = this;
			// Stop collision with us
			timer.Simple( 0.1,
				() =>
				{
					if ( e != null && IsValid( e ) )
					{
						e.SetCollisionGroup( COLLISION_GROUP_DEBRIS );
					}
				}
			);
			// Kill us
			timer.Simple( 2,
				() =>
				{
					if ( e != null && IsValid( e ) )
					{
						e.Remove(); // It's time kick ass and chew bubble gum. And your all out of gum
					}
				}
			);
		}
		else
		{
			// General deletion
			RemoveTrail( true );
			Remove();
		}
	}

	//################# What shall happen, when we collide? @Zup & aVoN
	public override void StartTouch( Entity e ) => StartTouch( e, false );

	public virtual void StartTouch( Entity? e, bool delay_deletion )
	{
		if ( startTouchDummy ) return;
		if ( e != null && tobool( e["IgnoreTouch"] ) ) return; // Gloabal for anyone, who want's to make his scripts "drone-passable"
		if ( e == ParentEntity ) return;
		if ( e != null && IsValid( e ) )
		{
			var cls = e.GetClass();
			if ( cls == "drone" ) return;
			if ( cls == "ivisgen_collision" ) return; // Catdaemons Cloaking Field - Never collide with this
			var phys = e.GetPhysicsObject();
			if ( !( phys != null && phys.IsValid() ) ) return; // Nothing "solid" or physical to collide
		}
		var vel = GetVelocity();
		if ( StarGate.CanTouch( CannonVeloctiy, GetVelocity(), Created ) )
		{
			var pos = GetPos();
			vel = vel.GetNormalized() * 512;
			// Like the staffweapon blasts, I don't want the drones to explode when they hit the sky
			var t = util.TraceLine( new Trace { start = pos - vel, endpos = pos + vel, filter = new List<Entity?> { this, Trail }.ConvertAll( x => x! ) } );
			// Define dummys: DO NOT CALL THE TOUCH OR THE PHYSICS AGAIN!
			physicsUpdateDummy = true;
			startTouchDummy = true;
			if ( t.HitSky ) { StartRemoving( delay_deletion ); return; }
			// Need to replace this with a better one!
			if ( e != null && Fuel > 0 && ( ParentEntity != null && IsValid( ParentEntity ) ) )
			{
				if ( !tobool( e["NoCollide"] ) || e.GetClass() == "worldspawn" ) Blast( pos ); // Do not explode on shields!
				StartRemoving( delay_deletion );
			}
			else
			{
				SetNWBool( "fade_out", true );
				// Kill after some time
				var ee = this;
				timer.Simple( 5,
					() =>
					{
						if ( ee != null && IsValid( ee ) )
						{
							Remove();
						}
					}
				);
			}
		}
	}

	public override void PhysicsCollide( CollisionData data, PhysObj physobj )
	{
		// Only and really only do this when he collides with the world
		if ( data != null && data.HitEntity != null && data.HitEntity.IsWorld() )
		{
			StartTouch( data.HitEntity, true );
		}
	}

	/// <summary>The file level part: the registration of the server and client classes, run once per world.</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "drone", () => new Drone() );
		w.Register( "drone#cl", () => new DroneCl() );
	}
}

/// <summary>lua/entities/drone.lua, the <c>if CLIENT then</c> half (aVoN): the glow sprite, the fade out and the flyby noise.</summary>
public class DroneCl : Entity
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public static readonly MaterialRef Glow = StarGate.MaterialFromVMT(
		"DroneSprite",
		"""
		"UnLitGeneric"
		{
			"$basetexture"		"sprites/light_glow01"
			"$nocull" 1
			"$additive" 1
			"$vertexalpha" 1
			"$vertexcolor" 1
		}
		""" );
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("drone",SGLanguage.GetMessage("drone_kill")); end
	// GAP: language.Add is the engine layer's job (the death notice text is SGLanguage.GetMessage("drone_kill")).

	protected double Created, Last, Size, Alpha;
	protected bool SizeSet, AlphaSet;

	//################### Init @aVoN
	public override void Initialize()
	{
		Created = CurTime();
	}

	//################# Draw @aVoN
	public override void Draw()
	{
		var pos = GetPos();
		if ( !SizeSet ) { Size = 60; SizeSet = true; }
		if ( !AlphaSet ) { Alpha = 255; AlphaSet = true; }
		var time = GetNetworkedInt( "turn_off", 0 );
		if ( time != 0 ) // Lua: GetNetworkedInt("turn_off",false) is a number once it was set (0 is truthy in Lua; the default false stands for 0 here)
		{
			// Drone turns off (But only, when the Trail has been removed before)
			if ( time + 1 < CurTime() )
			{
				Size = math.Clamp( ( 2 - CurTime() + ( time + 1 ) ) * 60, 0, 60 );
			}
		}
		if ( StarGate.VisualsWeapons( "cl_drone_glow" ) )
		{
			// The sprite on the drone
			render.SetMaterial( Glow );
			render.DrawSprite(
				GetPos(),
				Size, Size,
				Color( 255, 210, 100, 255 )
			);
		}
		// Drone has to fade out
		if ( GetNWBool( "fade_out" ) )
		{
			Alpha = math.Clamp( Alpha - FrameTime() * 80, 0, 255 );
			SetColor( Color( 255, 255, 255, Alpha ) );
		}
		DrawModel();
	}

	//################# Think (From StaffWeapon flyby code) @aVoN
	public override bool Think()
	{
		if ( GetNWBool( "turn_off" ) ) return false;
		// ######################## Flyby-noise
		if ( Last + 0.6 <= CurTime() && ( CurTime() - Created ) >= 0.05 )
		{
			var v = GetVelocity();
			var v_len = v.Length;
			var d = ( LocalPlayer().GetPos() - GetPos() );
			var d_len = d.Length;
			if ( d_len <= 700 )
			{
				Last = CurTime();
				// Vector math: Get the distance from the player orthogonally to the projectil's velocity vector
				var intensity = Math.Sqrt( 1 - Math.Pow( d.Dot( v ) / ( d_len * v_len ), 2 ) ) * d_len;
				EmitSound( Sound( "weapons/drone_flyby.mp3" ), 100 * ( 1 - intensity / 1000 ), math.random( 80, 120 ) );
			}
		}
		return false;
	}
}

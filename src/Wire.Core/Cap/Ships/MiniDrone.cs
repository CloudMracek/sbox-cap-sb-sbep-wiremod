using System;
using System.Collections.Generic;
using Wire.Cap.Shield;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/mini_drone.lua (ENT.Base = "drone", Author RononDex): the mini drone of the minidrone platform, server part. What the file does not define
/// (the table fields of the drone, Untouchable, IgnoreTouch) is the drone's; every function the file defines replaces the drone's.
/// </summary>
public class MiniDrone : Drone
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public new string PrintName = "Mini Drone";
	public new string Author = "RononDex";

	public new bool Spawnable = false, AdminSpawnable = false;

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	// ENT.CAP_NotSave = true; ENT.Untouchable = true; ENT.IgnoreTouch = true;   (the drone's constructor sets the same table fields)

	/// <summary>self.Ply: the player who launched the platform's drones (e.Ply = ply in minidrone_platform FireDrones).</summary>
	Entity? Ply => this["Ply"] as Entity;

	public override void Initialize()
	{
		SetModel( "models/miriam/minidrone/minidrone.mdl" );
		SetMaterial( "materials/miriam/minidrone/yellow_on.vmt" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetCollisionGroup( COLLISION_GROUP_PROJECTILE );
		DrawShadow( false );
		LastPosition = GetPos();
		TrackTime = CurTime() + 50;
		Fuel = StarGateCfg.Get( "mini_drone", "distance", 10000.0 );
		CurrentVelocity = 500;
		MaxVelocity = StarGateCfg.Get( "mini_drone", "maxspeed", 6000.0 ) / 6;
		Created = CurTime();
		Randomness = math.random( 6, 14 ) / 10.0;
		TrackStart = math.random( 5, 15 ) / 10.0;
		AntiRandomness = 1 - Randomness;
		Radius = StarGateCfg.Get( "drone", "radius", 200.0 ) / 4;
		Damage = StarGateCfg.Get( "drone", "damage", 150.0 ) / 2;
		CanTrack = false;
		Trail = util.SpriteTrail( this, 0, Color( 255, 230, 100, 255 ), true, 8, 2, 0.05, 1.0 / 12, "sprites/smoke.vmt" );
		var phys = GetPhysicsObject();
		if ( phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 20 );
			phys.EnableGravity( false );
			phys.EnableDrag( false );
			phys.EnableCollisions( true );
		}
	}

	//################# Removes the trail @aVoN
	public override void RemoveTrail( bool unparent = false )
	{
		if ( Trail != null && Trail.IsValid() )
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
		if ( Fuel > 0 )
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
			if ( CanTrack && time < TrackTime )
			{
				// This makes it not to look so sloppy in curves
				var dir = GetVelocity();
				if ( IsValid( Ply ) )
				{
					if ( Ply!["Target"] is Vec3 target )
					{
						dir = target - pos;
					}
				}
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
					if ( e != null && e.IsValid() )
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
					if ( e != null && e.IsValid() )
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
		if ( ParentEntity != null && ParentEntity.IsValid() )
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
	public void Blast( Vec3 pos, TraceRes tr )
	{
		// effect some why removed in new gmod, replace with old from normal drones
		// local fx = EffectData(); fx:SetOrigin( pos ); fx:SetNormal( tr.HitNormal ); util.Effect( "AR2Impact", fx );   (commented out in the Lua)

		var fx = new EffectData();
		fx.SetOrigin( pos );
		fx.SetNormal( tr.HitNormal );
		util.Effect( "Explosion", fx, true, true );
		util.Effect( "HelicopterMegaBomb", fx, true, true );

		fx = new EffectData();
		fx.SetScale( 1 );
		fx.SetOrigin( pos );
		fx.SetEntity( this );
		fx.SetAngles( new Ang( 255, 200, 120 ) );
		fx.SetRadius( 32 );
		util.Effect( "energy_muzzle", fx, true );

		var ( attacker, owner ) = StarGate.GetAttackerAndOwner( this );
		StarGate.BlastDamage( attacker, owner, pos, Radius, Damage );
	}

	//################# This is a remove function to avoid crashing when hitting the world @aVoN
	public override void StartRemoving( bool delay_deletion = false )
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
					if ( e != null && e.IsValid() )
					{
						e.SetCollisionGroup( COLLISION_GROUP_DEBRIS );
					}
				}
			);
			// Kill us
			timer.Simple( 2,
				() =>
				{
					if ( e != null && e.IsValid() )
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
	public override void StartTouch( Entity? e, bool delay_deletion )
	{
		if ( startTouchDummy ) return;
		if ( e != null && tobool( e["IgnoreTouch"] ) ) return; // Gloabal for anyone, who want's to make his scripts "drone-passable"
		if ( e == ParentEntity ) return;
		if ( e != null && e.IsValid() )
		{
			var cls = e.GetClass();
			if ( cls == "drone" || cls == "mini_drone" ) return;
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
			if ( e != null && Fuel > 0 )
			{
				if ( !( e is Wire.Cap.Shield.Shield || e is Cloaking ) ) { Blast( pos, t ); } // Do not explode on shields! (e.nocollide is the table of the shield and the cloaking)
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
						if ( ee != null && ee.IsValid() )
						{
							Remove();
						}
					}
				);
			}
		}
	}

	/// <summary>The file level part: the registration of the server and client classes, run once per world.</summary>
	public static new void Register( GmodWorld w )
	{
		w.Register( "mini_drone", () => new MiniDrone() );
		w.Register( "mini_drone#cl", () => new MiniDroneCl() );
	}
}

/// <summary>lua/entities/mini_drone.lua, the <c>if CLIENT then</c> half: the smaller glow sprite and fade out; the flyby Think is the drone's.</summary>
public class MiniDroneCl : DroneCl
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public new static readonly MaterialRef Glow = StarGate.MaterialFromVMT(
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
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("mini_drone",SGLanguage.GetMessage("mdrone_kill")); end
	// GAP: language.Add is the engine layer's job (the death notice text is SGLanguage.GetMessage("mdrone_kill")).

	public override void Initialize()
	{
		Created = CurTime();
	}

	// Draws model

	//################# Draw @aVoN
	public override void Draw()
	{
		var pos = GetPos();
		if ( !SizeSet ) { Size = 8; SizeSet = true; }
		if ( !AlphaSet ) { Alpha = 255; AlphaSet = true; }
		var time = GetNetworkedInt( "turn_off", 0 );
		if ( time != 0 ) // Lua: GetNetworkedInt("turn_off",false) is a number once it was set (0 is truthy in Lua; the default false stands for 0 here)
		{
			// Drone turns off (But only, when the Trail has been removed before)
			if ( time + 1 < CurTime() )
			{
				Size = math.Clamp( ( 2 - CurTime() + ( time + 1 ) ) * 8, 0, 8 );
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
}

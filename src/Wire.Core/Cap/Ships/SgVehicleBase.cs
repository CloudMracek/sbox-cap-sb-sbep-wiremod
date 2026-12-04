using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_base.lua (Stargate Vehicle base for GarrysMod10, RononDex): shared part and the SERVER block. ENT.Type = "vehicle", ENT.Base = "base_anim".
/// The vehicles derive from this class and set the flight vars in their Initialize. The CLIENT block is <see cref="SgVehicleBaseCl"/>.
/// GAPS: ENT:Think of the base is reached by the derived classes through base.Think(); Resource Distribution does not exist; the Teleport behaviour of "sg_vehicle_dart" is
/// not registered because the Lua table constructor starts with the global sg_vehicle_dart, which is nil (pairs skips it).
/// </summary>
public abstract class SgVehicleBase : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// Use the Stargate addon to add LS, RD and Wire support to this entity
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public bool HasRD = StarGate.HasResourceDistribution;
	public bool HasWire = true;

	public override string? Type => "vehicle";
	public string PrintName = "Stargate Vehicle Base";
	public string Author = "RononDex";
	public string Category = "Stargate Carter Addon Pack: Ships";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public bool IsSGVehicle = true;

	// ENT.NextExit = CurTime(); ... the fields of the base table every vehicle shares
	public double NextExit = CurTime();
	public double num = 0;
	public double num2 = 0;
	public double num3 = 0;
	public double Roll = 0;
	public SgVehicleAccel Accel = new();
	public bool CanUse = true;

	public List<string> WeaponsTable = new(); //Make the table for weapons out here, this when a player enters stores there weapons which we give back when they exit

	// the vars the derived classes set in their Initialize
	public string Model = "";
	public string Vehicle = "";
	public Vec3? ExitPos;
	public Vec3 HoverPos;
	public double NextLand;
	public double MaxSpeed, ForwardSpeed, BackwardSpeed, RightSpeed, UpSpeed;
	public bool Hover, HoverAlways, GoesUp, GoesRight, CanRoll, ShouldRotorwash;
	public bool AirBrake, Boost, LandingMode;
	public bool Inflight, Done, RunningAnim, CanDoAnim;
	public Entity? Pilot;
	public double PlayerHealth;
	public int Anim;
	public Entity? RotorWash;

	public override void Initialize()
	{
		SetModel( Model );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		StartMotionController();
		HoverPos = GetPos();
		NextLand = CurTime();
	}

	public virtual void Bang( Entity? p = null ) //######## The effect, and killing the player if they're flying @RononDex
	{
		EmitSound( Sound( "jumper/JumperExplosion.mp3" ), 100, 100 ); //Play the jumper's explosion sound(Only good explosion sound i have)
		var fx = new EffectData();
		fx.SetOrigin( GetPos() );
		util.Effect( "dirtyxplo", fx );

		if ( Inflight )
		{
			Exit( true ); //Let the player out...
		}
		Done = true;
		Remove(); //Get rid of the vehicle
	}

	public override void OnRemove()
	{
		if ( Inflight && !Done )
		{
			Exit(); // Let the player out
		}
	}

	//####### Standard stargate vehicle stuff @RononDex
	public override bool Think()
	{
		if ( Inflight )
		{
			if ( IsValid( Pilot ) )
			{
				Pilot!.SetPos( GetPos() );
				if ( Pilot.KeyDown( Vehicle, "BOOM" ) )
				{
					Bang(); return false;
				}

				if ( NextExit < CurTime() )
				{
					if ( Pilot.KeyDown( Vehicle, "EXIT" ) )
					{
						NextExit = CurTime() + 1;
						Exit();
					}
				}
			}
		}

		if ( RunningAnim )
		{
			NextThink( CurTime() );
			return true;
		}
		return false;
	}

	public virtual void Enter( Entity p ) //####### Get in @RononDex
	{
		if ( !Inflight && CanUse )
		{
			p.SetNetworkedEntity( Vehicle, this ); //Set a networked entity as the name of the vehicle
			p.SetNetworkedBool( "Flying" + Vehicle, true ); //Set a bool on the player
			p.Spectate( OBS_MODE_CHASE ); //Spectate the vehicle
			p.DrawWorldModel( false );
			p.DrawViewModel( false );
			p.SetMoveType( MOVETYPE_OBSERVER );
			p.SetCollisionGroup( COLLISION_GROUP_WEAPON );
			foreach ( var v in p.GetWeapons() )
			{
				WeaponsTable.Add( v.GetClass() );
			}
			p.StripWeapons();
			PlayerHealth = p.Health();
			if ( p.FlashlightIsOn() )
			{
				p.Flashlight( false ); //Turn the player's flashlight off when Flying
			}
			//p:SetScriptedVehicle(self);
			p.SetNetworkedEntity( "ScriptedVehicle", this );
			p.SetViewEntity( this );
			GetPhysicsObject().Wake();
			GetPhysicsObject().EnableMotion( true ); //UnFreeze us
			StartMotionController();
			if ( ShouldRotorwash )
			{
				Rotorwash( true );
			}
			Inflight = true;
			Pilot = p;
			Pilot.SetRenderMode( RENDERMODE_TRANSALPHA );
			Pilot.SetColor( Color( 255, 255, 255, 0 ) );
			NextExit = CurTime() + 1;
		}
	}

	public virtual void Exit( bool kill = false ) //####### Get out @RononDex
	{
		if ( IsValid( Pilot ) )
		{
			StarGateKeyBoard.ResetKeys( Pilot, Vehicle );
			Pilot!.UnSpectate();
			Pilot.DrawViewModel( true );
			Pilot.DrawWorldModel( true );
			Pilot.Spawn();
			Pilot.SetNetworkedBool( "Flying" + Vehicle, false );
			Pilot.SetPos( ExitPos ?? GetPos() );
			Pilot.SetParent( null );
			Pilot.SetMoveType( MOVETYPE_WALK );
			Pilot.SetCollisionGroup( COLLISION_GROUP_PLAYER );
		}
		if ( ShouldRotorwash )
		{
			Rotorwash( false );
		}
		Inflight = false;
		SetNetworkedEntity( Vehicle, null );
		if ( IsValid( Pilot ) )
		{
			//self.Pilot:SetScriptedVehicle(NULL);
			Pilot!.SetNetworkedEntity( "ScriptedVehicle", null );
			Pilot.SetViewEntity( null );
			Pilot.SetHealth( PlayerHealth );
			Pilot.SetColor( Color( 255, 255, 255, 255 ) );
			foreach ( var v in WeaponsTable )
			{
				Pilot.Give( v );
			}
			if ( kill ) { Pilot.Kill(); }
		}
		Pilot = null;
		Accel.FWD = 0;
		Accel.RIGHT = 0;
		Accel.UP = 0;
		WeaponsTable.Clear(); //Get rid of our old weapons
		HoverPos = GetPos();
	}

	public override void Use( Entity? p ) //####### When you press E on it @RononDex
	{
		if ( !CanUse ) return;

		if ( !Inflight )
		{
			Enter( p! ); //Get in
		}
	}

	// local FlightPhys: one table for every vehicle, its pos / angle stay what the last call set
	static readonly ShadowParams FlightPhys = new()
	{
		SecondsToArrive = 1,
		MaxAngular = 9000,
		MaxAngularDamp = 1000,
		MaxSpeed = 1000000,
		MaxSpeedDamp = 500000,
		DampFactor = 1,
		TeleportDistance = 5000,
	};
	static readonly Vec3 ZAxis = Vector( 0, 0, 1 );

	public override void PhysicsSimulate( PhysObj phys, double deltatime ) //############## Flight code@ RononDex
	{
		var FWD = GetForward();
		var UP = ZAxis;
		var RIGHT = FWD.Cross( UP ).GetNormalized();

		if ( Inflight && IsValid( Pilot ) )
		{
			// Accelerate
			if ( !AirBrake && !Boost )
			{
				if ( Pilot!.KeyDown( Vehicle, "FWD" ) && Pilot.KeyDown( Vehicle, "SPD" ) )
				{
					num = MaxSpeed;
				}
				else if ( Pilot.KeyDown( Vehicle, "FWD" ) )
				{
					num = ForwardSpeed;
				}
				else if ( Pilot.KeyDown( Vehicle, "BACK" ) )
				{
					num = BackwardSpeed;
				}
				else
				{
					num = 0;
				}
			}
			Accel.FWD = math.Approach( Accel.FWD, num, Accel.SpeedForward );

			// Strafe
			if ( GoesRight )
			{
				if ( Pilot!.KeyDown( Vehicle, "RIGHT" ) )
				{
					num2 = RightSpeed;
				}
				else if ( Pilot.KeyDown( Vehicle, "LEFT" ) )
				{
					num2 = -RightSpeed;
				}
				else
				{
					num2 = 0;
				}
			}
			Accel.RIGHT = math.Approach( Accel.RIGHT, num2, Accel.SpeedRight );

			// Up and Down
			if ( GoesUp )
			{
				if ( Pilot!.KeyDown( Vehicle, "UP" ) )
				{
					num3 = UpSpeed;
				}
				else if ( Pilot.KeyDown( Vehicle, "DOWN" ) )
				{
					num3 = -UpSpeed;
				}
				else
				{
					num3 = 0;
				}
			}
			Accel.UP = math.Approach( Accel.UP, num3, Accel.SpeedUp );

			if ( CanRoll && !LandingMode )
			{
				if ( Pilot!.KeyDown( Vehicle, "RL" ) )
				{
					Roll = Roll - 5;
				}
				else if ( Pilot.KeyDown( Vehicle, "RR" ) )
				{
					Roll = Roll + 5;
				}
				else if ( Pilot.KeyDown( Vehicle, "RROLL" ) )
				{
					Roll = 0;
				}
			}

			phys.Wake();
			if ( !Hover )
			{
				if ( Accel.FWD > -200 && Accel.FWD < 200 ) return; //with these you float and won't move
				if ( GoesUp )
				{
					if ( Accel.UP > -200 && Accel.UP < 200 ) return;
				}
				if ( GoesRight )
				{
					if ( Accel.RIGHT > -200 && Accel.RIGHT < 200 ) return;
				}
			}

			var pos = GetPos();

			//######### Do a tilt when turning, due to aerodynamic effects @aVoN
			var velocity = GetVelocity();
			var aim = Pilot!.GetAimVector();
			var ang = aim.Angle();
			var ExtraRoll = math.Clamp( Math.Asin( WorldToLocal( pos + aim ).Y ) * 180 / Math.PI, -25, 25 ); // Extra-roll - When you move into curves, make the shuttle do little curves too according to aerodynamic effects
			var mul = math.Clamp( velocity.Length / 1700, 0, 1 ); // More roll, if faster.
			var oldRoll = ang.R;
			var newRoll = ang.R + Roll - ExtraRoll * mul;
			newRoll = newRoll - Math.Floor( newRoll / 360 ) * 360; // Lua's % with a positive divisor
			ang = ang with { R = newRoll };
			if ( double.IsNaN( ang.R ) ) { ang = ang with { R = oldRoll }; } // fix for nan values what cause despawing/crash.

			if ( Pilot.KeyDown( Vehicle, "LAND" ) )
			{
				if ( NextLand < CurTime() )
				{
					if ( !LandingMode )
					{
						LandingMode = true;
					}
					else
					{
						LandingMode = false;
					}
					NextLand = CurTime() + 1;
				}
			}

			if ( LandingMode )
			{
				FlightPhys.Angle = new Ang( 0, GetAngles().Y, Roll );
			}

			//##### Calculate our new angles and position based on speed
			if ( !LandingMode )
			{
				FlightPhys.Angle = ang; //+ Vector(90 0, 0)
			}
			FlightPhys.DeltaTime = deltatime;
			FlightPhys.Pos = GetPos() + (FWD * Accel.FWD) + (UP * Accel.UP) + (RIGHT * Accel.RIGHT);

			phys.ComputeShadowControl( FlightPhys );
		}
		if ( !Inflight && HoverAlways )
		{
			phys.Wake();
			FlightPhys.Angle = new Ang( 0, GetAngles().Y, 0 );
			FlightPhys.DeltaTime = deltatime;
			FlightPhys.Pos = HoverPos;
			phys.ComputeShadowControl( FlightPhys );
		}
	}

	//############## Collison Dammage @ WeltEntSturm
	public override void PhysicsCollide( CollisionData cdat, PhysObj phys )
	{
		if ( cdat.DeltaTime > 0.5 ) //0.5 seconds delay between taking physics damage
		{
			var mass = (cdat.HitEntity.GetClass() == "worldspawn") ? 1000 : cdat.HitObject.GetMass(); //if it's worldspawn use 1000 (worldspawns physobj only has mass 1), else normal mass
			TakeDamage( (cdat.Speed * cdat.Speed * math.Clamp( mass, 0, 1000 )) / 9000000 );
			if ( Accel.FWD > 500 ) // (self.Accel.FWD or self.Accel.RIGHT or self.Accel.UP)>500: the first operand is a number, so it is the one compared
			{
				Accel.FWD = math.Approach( Accel.FWD, 0, 30 );
			}
		}
	}

	//################# After teleporting it, fix the angles of a player @aVoN
	public static object? FixAngles( Entity self, Vec3 pos, Ang ang, Vec3 vel, Vec3 old_pos, Ang old_ang, Vec3 old_vel, Ang ang_delta )
	{
		// Move a players view
		var diff = new Ang( 0, ang_delta.Y + 180, 0 );
		if ( self is SgVehicleBase v && IsValid( v.Pilot ) )
		{
			v.Pilot!.SetEyeAngles( v.Pilot.GetAimVector().Angle() + diff );
		}
		return null;
	}

	//########## Run the anim that's set in the arguements @RononDex
	public void Anims( SgVehicleBase e, string anim, double playback_rate, double delay, bool nosound, string? sound )
	{
		if ( e.CanDoAnim )
		{
			NextThink( CurTime() );
			e.CanDoAnim = false;
			e.RunningAnim = true;
			e.Anim = e.LookupSequence( anim ); // The anim, set anim as the name of the anim in a string in the arguements
			if ( !nosound ) //Set false to allow sound
			{
				e.EmitSound( Sound( sound! ), 100, 100 ); //create sound as a string in the arguements
			}
			e.SetPlaybackRate( playback_rate );
			e.SetSequence( e.Anim ); // play the sequence
			//e:Fire("setanimation",anim,"0")
			timer.Simple( delay, () => //How long until we can do the anim again?
			{
				e.CanDoAnim = true;
				e.RunningAnim = false;
			} );
		}
	}

	public void Rotorwash( bool b ) //########## Toggle the rotorwash @RononDex
	{
		if ( b )
		{
			var e = ents.Create( "env_rotorwash_emitter" );
			e.SetPos( GetPos() );
			e.SetParent( this );
			e.Spawn();
			e.Activate();
			RotorWash = e;
		}
		else
		{
			if ( IsValid( RotorWash ) )
			{
				RotorWash!.Remove();
			}
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
			if ( ply!.GetCount( "CAP_ships" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Ent.Remove();
				return;
			}
			ply.AddCount( "CAP_ships", Ent );
			Ent.Owner = ply;
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	static object? playerDies( object?[] a )
	{
		var victim = (Entity)a[0]!;
		var veh = victim.GetNetworkedEntity( "ScriptedVehicle", null );
		if ( IsValid( veh ) )
		{
			if ( veh!.GetClass() != "puddle_jumper" && veh.GetClass() != "sg_vehicle_daedalus" && veh is SgVehicleBase b )
			{
				b.Bang();
			}
		}
		return null;
	}

	/// <summary>The file body at load: StarGate.Teleport:Add of the five vehicle classes and the PlayerDeath hooks.</summary>
	public static void Register( GmodWorld w )
	{
		// for k,v in pairs({sg_vehicle_dart,"sg_vehicle_gate_glider","sg_vehicle_glider","sg_vehicle_shuttle","sg_vehicle_f302","sg_vehicle_teltac"}) do StarGate.Teleport:Add(v,ENT.FixAngles); end
		foreach ( var v in new[] { "sg_vehicle_gate_glider", "sg_vehicle_glider", "sg_vehicle_shuttle", "sg_vehicle_f302", "sg_vehicle_teltac" } )
		{
			StarGate.Teleport.Add( v, FixAngles );
		}
		hook.Add( "PlayerDeath", "SG.VEH.playerDies", playerDies );
		hook.Add( "PlayerSilentDeath", "SG.VEH.playerDies", playerDies );
		SgVehicleBaseCl.Hooks();
	}
}

/// <summary>ENT.Accel of the vehicles: the speeds and the acceleration steps.</summary>
public sealed class SgVehicleAccel
{
	public double FWD, RIGHT, UP, SpeedForward, SpeedRight, SpeedUp;
}

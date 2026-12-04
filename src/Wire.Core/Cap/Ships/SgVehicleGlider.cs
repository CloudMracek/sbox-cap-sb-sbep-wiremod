using System;
using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_glider.lua (Death Glider, RononDex / Iziraider / Rafael De Jongh): the SERVER block. ENT.Type = "vehicle", ENT.Base = "sg_vehicle_base".
/// GAPS: SetNetworkedInt takes an int in the shim (a fractional damage is truncated); the duplicator is the engine layer's.
/// </summary>
public class SgVehicleGlider : SgVehicleBase
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.RenderGroup = RENDERGROUP_BOTH   (GAP: RenderGroup is not modelled)
	public const string PrintName_ = "Death Glider";
	// ENT.Author = "RononDex, Iziraider, Rafael De Jongh"

	//########Header########--
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the module is always there)
	// AddCSLuaFile()

	public static readonly string ModelPath = "models/Iziraider/Deathglider/deathglider.mdl"; // Model(path): the path (precaching is the engine layer's)

	public static class SoundsT
	{
		public static readonly string Staff = Sound( "pulse_weapon/staff_weapon.mp3" );
	}

	public double EntHealth, BlastMaxVel, BlastCount, MaxBlasts, BlastsFired, Delay, RollSpeed;
	public Dictionary<object, object?> Blasts = new();
	public bool StartDelay;

	public static Entity? SpawnFunction( Entity ply, TraceRes tr ) //######## Pretty useless unless we can spawn it @RononDex
	{
		if ( !tr.HitWorld ) return null;

		var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
		if ( ply.GetCount( "CAP_ships" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var e = (SgVehicleGlider)ents.Create( "sg_vehicle_glider" );
		e.SetPos( tr.HitPos + Vector( 0, 0, 90 ) );
		e.Spawn();
		e.Activate();
		e.SetWire( "Health", e.GetNetworkedInt( "health" ) );
		ply.AddCount( "CAP_ships", e );
		return e;
	}

	public override void Initialize() //######## What happens when it first spawns(Set Model, Physics etc.) @RononDex
	{
		Model = ModelPath; // ENT.Model
		SetModel( Model );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		StartMotionController();

		Vehicle = "DeathGlider";
		//self.BaseClass.Initialize(self,self.Vehicle,self.FlightVars,self.FlightPhys,self.Accel)
		EntHealth = 300;
		BlastMaxVel = 10000000;
		Blasts = new();
		BlastCount = 0;
		MaxBlasts = (4);
		BlastsFired = 0;
		SetNetworkedInt( "health", (int)EntHealth );
		Delay = 10;

		//######### Flight Vars
		Accel = new SgVehicleAccel();
		Accel.FWD = 0;
		Accel.RIGHT = 0;
		Accel.UP = 0;
		ForwardSpeed = 2000;
		BackwardSpeed = 0;
		UpSpeed = 0;
		MaxSpeed = 2750;
		RightSpeed = 0;
		Accel.SpeedForward = 20;
		Accel.SpeedRight = 0;
		Accel.SpeedUp = 0;
		RollSpeed = 5;
		num = 0;
		num2 = 0;
		num3 = 0;
		Roll = 0;
		Hover = false;
		GoesRight = false;
		GoesUp = false;
		CanRoll = true;
		CreateWireOutputs( "Health" );

		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.Wake();
			phys.SetMass( 10000 );
		}
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg ) //########## Gliders aren't invincible are they? @RononDex
	{
		double health = GetNetworkedInt( "health" );
		SetNetworkedInt( "health", (int)(health - dmg.GetDamage()) ); // Sets heath(Takes away damage from health)
		SetWire( "Health", health - dmg.GetDamage() );

		if ( (health - dmg.GetDamage()) <= 0 )
		{
			Bang(); // Go boom
		}
	}

	public override void OnRemove()
	{
		base.OnRemove();
	}

	public override bool Think()
	{
		base.Think();

		if ( StartDelay )
		{
			Delay = math.Approach( Delay, 10, 3 );
		}

		if ( Delay >= 10 )
		{
			StartDelay = false;
		}

		if ( IsValid( Pilot ) )
		{
			if ( Pilot!.KeyDown( Vehicle, "FIRE" ) )
			{
				if ( Delay >= 10 )
				{
					FireBlast( GetRight() * -130 );
					FireBlast( GetRight() * 130 );
					Delay = 0;
				}
				StartDelay = true;
			}
		}
		return false;
	}

	public override void Exit( bool kill = false )
	{
		base.Exit( kill );
		ExitPos = GetPos() + Vector( 0, 0, 100 );
	}

	public void FireBlast( Vec3 diff )
	{
		var e = (EnergyPulse)ents.Create( "energy_pulse" );
		e.PrepareBullet( GetForward(), 10, 16000, 6, new List<Entity> { this } );
		e.SetPos( GetPos() + diff );
		e.SetOwner( this );
		e.Owner = this;
		e.Spawn();
		e.Activate();
		EmitSound( SoundsT.Staff, 90, math.random( 90, 110 ) );
	}

	public void ShowOutput()
	{
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_vehicle_glider", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	public static void Register( GmodWorld w )
	{
		w.Enter();
		list.Set( "CAP.Entity", PrintName_, "sg_vehicle_glider" );
		w.Register( "sg_vehicle_glider", () => new SgVehicleGlider(), SpawnFunction );
		SgVehicleGliderCl.Load( w );
	}
}

using System;
using System.Collections.Generic;
using Wire.Cap.Shield;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_shuttle.lua (Destiny Shuttle, RononDex / Iziraider / Madman / Rafael De Jongh): the SERVER block. ENT.Type = "vehicle", ENT.Base = "sg_vehicle_base".
/// GAPS: SetNetworkedInt takes an int in the shim (the fractional damage/10 is truncated); the duplicator is the engine layer's; RenderGroup is not modelled.
/// </summary>
public class SgVehicleShuttle : SgVehicleBase
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.RenderGroup = RENDERGROUP_BOTH   (GAP: RenderGroup is not modelled)
	public const string PrintName_ = "Destiny Shuttle";
	// ENT.Author = "RononDex, Iziraider, Madman, Rafael De Jongh"

	public double EntHealth = 2000; // ENT.EntHealth = 2000 (shared)

	//########Header########--
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the module is always there)
	// AddCSLuaFile()

	public static readonly string ModelPath = "models/Iziraider/shuttle/shuttle.mdl"; // Model(path): the path (precaching is the engine layer's)
	public bool Shuttle = true; // ENT.Shuttle = true

	public static class SoundsT
	{
		public static readonly string Engage = Sound( "shields/shield_engage.mp3" );
		public static readonly string Disengage = Sound( "shields/shield_disengage.mp3" );
		public static readonly string[] Fail = { Sound( "buttons/button19.wav" ), Sound( "buttons/combine_button2.wav" ) };
		public static readonly string Railgunsound = Sound( "pulse_weapon/dexgun_flyby1.mp3" );
		public static readonly string Explosion = Sound( "jumper/JumperExplosion.mp3" );
	}

	public bool IsShuttle, CanFire, TurretDisabled, ShieldOffline, Shielded;
	public double BlastCount;
	public ShipShieldGenerator? ShieldGen; // self.Shields

	public static Entity? SpawnFunction( Entity ply, TraceRes tr ) //######## Pretty useless unless we can spawn it @RononDex
	{
		if ( !tr.HitWorld ) return null;

		var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
		if ( ply.GetCount( "CAP_ships" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var e = (SgVehicleShuttle)ents.Create( "sg_vehicle_shuttle" );
		e.SetPos( tr.HitPos + Vector( 0, 0, 90 ) );
		e.Spawn();
		e.Activate();
		e.SetWire( "Health", e.GetNetworkedInt( "health" ) );
		ply.AddCount( "CAP_ships", e );
		e.Owner = ply;
		return e;
	}

	public override void Initialize() //######## What happens when it first spawns(Set Model, Physics etc.) @RononDex
	{
		Model = ModelPath; // ENT.Model
		SetModel( Model );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedInt( "health", (int)EntHealth );
		SetUseType( SIMPLE_USE );
		StartMotionController();
		SpawnChairs();
		SpawnShieldGen();
		CreateWireInputs( "Shield" );
		CreateWireOutputs( "Health", "Shield Strength", "Shield Enabled" );
		IsShuttle = true;
		Vehicle = "Shuttle";

		BlastCount = 0;
		CanFire = true;

		//######### Flight Vars
		Accel = new SgVehicleAccel();
		Accel.FWD = 0;
		Accel.RIGHT = 0;
		Accel.UP = 0;
		ForwardSpeed = 1250;
		BackwardSpeed = -600;
		UpSpeed = 500;
		MaxSpeed = 1750;
		RightSpeed = 750;
		Accel.SpeedForward = 20;
		Accel.SpeedRight = 8;
		Accel.SpeedUp = 8;
		num = 0;
		num2 = 0;
		num3 = 0;
		Roll = 0;
		Hover = true;
		GoesRight = true;
		GoesUp = true;
		CanRoll = true;

		var phys = GetPhysicsObject();
		if ( phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 10000 );
		}
	}

	public override void OnRemove()
	{
		base.OnRemove();
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg ) //########## Shuttle's aren't invincible are they? @RononDex
	{
		double health = GetNetworkedInt( "health" ) - (dmg.GetDamage() / 10);
		if ( !ShieldGen!.Enabled() || ShieldGen.Depleted == true )
		{
			SetNetworkedInt( "health", (int)health );
			SetWire( "Health", health );
		}
		if ( health <= 250 )
		{
			TurretDisabled = true;
		}

		if ( health <= 150 )
		{
			ShieldOffline = true;
		}

		if ( health <= 0 )
		{
			DoKill(); // Go boom
		}
	}

	public void DoKill( Entity? ply = null ) //######### @ RononDex
	{
		Done = true;
		var velocity = GetForward();

		var effectdata = new EffectData();
		effectdata.SetOrigin( GetPos() );
		effectdata.SetStart( GetUp() );
		util.Effect( "dirtyxplo", effectdata );

		EmitSound( SoundsT.Explosion, 100, 100 );

		var e = ents.Create( "info_particle_system" );
		e.SetPos( GetPos() );
		e.SetAngles( GetAngles() );
		e.SetKeyValue( "effect_name", "citadel_shockwave_06" ); // http://developer.valvesoftware.com/wiki/Half-Life_2:_Episode_Two_Particle_Effect_List
		e.SetKeyValue( "start_active", 1 );
		e.Spawn();
		e.Activate();
		e.Fire( "Stop", "", 0.9 );
		e.Fire( "kill", "", 3 );

		if ( IsValid( this ) )
		{
			ExitShut();
			if ( IsValid( Pilot ) )
			{
				Pilot!.Kill();
			}
		}
		Remove();
	}

	public void ExitShut() //################# Get out the jumper@RononDex
	{
		if ( !IsValid( Pilot ) ) return;
		Pilot!.UnSpectate();
		Pilot.DrawViewModel( true );
		Pilot.DrawWorldModel( true );
		Pilot.Spawn();
		Pilot.SetPos( GetPos() + GetForward() * 15 + GetUp() * -40 );
		Pilot.SetMoveType( MOVETYPE_WALK );
		//self.Pilot:SetScriptedVehicle(NULL)
		Pilot.SetNetworkedEntity( "ScriptedVehicle", null ); // NULL
		Pilot.SetViewEntity( null ); // NULL
	}

	public override bool Think()
	{
		base.Think();

		if ( IsValid( Pilot ) )
		{
			SetNWInt( "shield", (int)math.Round( ShieldGen!.Strength ) );
		}

		if ( Inflight )
		{
			if ( Pilot != null && Pilot.IsValid() )
			{
				if ( Pilot.KeyDown( "Shuttle", "SHIELD" ) )
				{
					if ( ShieldOffline )
					{
						Pilot.ChatPrint( "Shuttle is to badly Damaged!/nShield's are offline" );
					}
					if ( ShieldGen!.Depleted == true )
					{
						Pilot.ChatPrint( "Shield's Depleted wait for them to recharge" );
					}
					else
					{
						if ( !ShieldOffline )
						{
							ToggleShield();
						}
					}
				}
			}
		}

		ExitPos = GetPos() + GetForward() * 100;

		if ( ShieldGen!.Depleted == true )
		{
			SetWire( "Shield Enabled", -1 );
			SetWire( "Shield Strength", ShieldGen.Strength );
		}
		else
		{
			SetWire( "Shield Enabled", ShieldGen.Enabled() );
			SetWire( "Shield Strength", ShieldGen.Strength );
		}

		if ( Inflight )
		{
			if ( TurretDisabled && Pilot!.KeyDown( Vehicle, "FIRE" ) )
			{
				Pilot.ChatPrint( "Taken to much damage! Turrets are offline" );
			}
			if ( Pilot!.KeyDown( Vehicle, "FIRE" ) && !TurretDisabled )
			{
				FireBlast( GetRight() * -525 );
				FireBlast( GetRight() * 525 );
			}
		}
		return false;
	}

	public void FireBlast( Vec3 diff ) //####### Fire! @Mad
	{
		if ( BlastCount < 10 && CanFire )
		{
			var e = (EnergyPulse)ents.Create( "energy_pulse" );
			e.PrepareBullet( GetForward(), 10, 16000, 6, new List<Entity> { this } );
			e.SetPos( GetPos() + diff );
			e.SetOwner( this );
			e.Owner = this;
			e.Spawn();
			e.Activate();
			e.SetColor( Color( 255, 255, math.random( 75, 125 ), 255 ) );
			EmitSound( SoundsT.Railgunsound, 100, 100 );
			BlastCount = BlastCount + 1;
		}
		else
		{
			BlastCount = math.Approach( BlastCount, 0, 0.5 );
			CanFire = false;
		}
		if ( BlastCount == 0 )
		{
			CanFire = true;
		}
	}

	public void SpawnChairs()
	{
		// The whole body is a --[[ ... ]] block comment in the Lua: ten prop_vehicle_prisoner_pod seats (models/props_phx/carseat2.mdl), never spawned.
	}

	public void SpawnShieldGen()
	{
		if ( IsValid( this ) )
		{
			var e = (ShipShieldGenerator)ents.Create( "ship_shield_generator" );
			e.SetPos( GetPos() );
			e.SetAngles( GetAngles() - Angle( 0, 90, 0 ) );
			e.SetParent( this );
			e.Spawn();
			e.Activate();
			ShieldGen = e; // self.Shields
			e.StrengthMultiplier = new double[] { 0.1, 0.5, -5 };
			e.SetShieldColor( 1, 0.6, 0 );
		}
	}

	public void ToggleShield()
	{
		if ( IsValid( this ) )
		{
			if ( !Shielded )
			{
				ShieldGen!.Status( true );
				Shielded = true;
			}
			else
			{
				ShieldGen!.Status( false );
				Shielded = false;
			}
		}
	}

	public void ShowOutput()
	{
	}

	public override void TriggerInput( string k, object? v ) //######### Wire Inputs @ RononDex
	{
		if ( k == "Shield" )
		{
			if ( Convert.ToDouble( v ?? 0 ) >= 1 )
			{
				if ( !Shielded )
				{
					ShieldGen!.Status( true );
				}
				else
				{
					ShieldGen!.Status( false );
				}
			}
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_vehicle_shuttle", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	public static void Register( GmodWorld w )
	{
		Wire.Cap.Shield.ShieldHost.For( w.Wire ); // the ship_shield_generator / ship_shield entities the shuttle spawns
		w.Enter();
		list.Set( "CAP.Entity", PrintName_, "sg_vehicle_shuttle" );
		w.Register( "sg_vehicle_shuttle", () => new SgVehicleShuttle(), SpawnFunction );
		SgVehicleShuttleCl.Load( w );
	}
}

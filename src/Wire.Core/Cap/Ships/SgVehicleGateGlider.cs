using System;
using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_gate_glider.lua (Gate Glider, RononDex / Iziraider / Rafael De Jongh): the SERVER block. ENT.Base = "sg_vehicle_base", ENT.Type = "vehicle".
/// GAPS: SetNetworkedInt takes an int in the shim (a fractional damage is truncated); the duplicator is the engine layer's.
/// </summary>
public class SgVehicleGateGlider : SgVehicleBase
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public const string PrintName_ = "Gate Glider";
	// ENT.Author = "RononDex, Iziraider, Rafael De Jongh"

	//ENT.IsSGVehicleCustomView = true

	//########Header########--
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the module is always there)
	// AddCSLuaFile()

	public static readonly string ModelPath = "models/Iziraider/gateglider/gateglider.mdl"; // Model(path): the path (precaching is the engine layer's)

	public static class SoundsT
	{
		public static readonly string Staff = Sound( "pulse_weapon/staff_weapon.mp3" );
	}

	public double EntHealth, LastBlast, Delay, RollSpeed;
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

		var e = (SgVehicleGateGlider)ents.Create( "sg_vehicle_gate_glider" );
		e.SetPos( tr.HitPos + Vector( 0, 0, 80 ) );
		e.Spawn();
		e.Activate();
		e.SetWire( "Health", e.GetNetworkedInt( "health" ) );
		ply.AddCount( "CAP_ships", e );
		return e;
	}

	public override void Initialize() //######## What happens when it first spawns(Set Model, Physics etc.) @RononDex
	{
		Vehicle = "GateGlider";
		Model = ModelPath; // ENT.Model
		SetModel( Model );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		EntHealth = 300;
		SetNetworkedInt( "health", (int)EntHealth );
		SetUseType( SIMPLE_USE );
		StartMotionController();

		//####### Attack vars
		LastBlast = 0;
		Delay = 10;

		//######### Flight Vars
		Accel = new SgVehicleAccel();
		Accel.FWD = 0;
		Accel.RIGHT = 0;
		Accel.UP = 0;
		ForwardSpeed = 1500;
		BackwardSpeed = -750;
		UpSpeed = 600;
		MaxSpeed = 2000;
		RightSpeed = 750;
		Accel.SpeedForward = 10;
		Accel.SpeedRight = 7;
		Accel.SpeedUp = 7;
		RollSpeed = 5;
		num = 0;
		num2 = 0;
		num3 = 0;
		Roll = 0;
		Hover = true;
		GoesRight = true;
		GoesUp = true;
		CanRoll = true;
		CreateWireOutputs( "Health" );

		var phys = GetPhysicsObject();

		if ( IsValid( phys ) )
		{
			phys!.Wake();
			phys.SetMass( 10000 );
		}
	}

	public override bool Think()
	{
		base.Think();
		ExitPos = GetPos() + GetForward() * 75;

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
			if ( Pilot!.KeyDown( Vehicle, "DHD" ) )
			{
				OpenDHD( Pilot );
			}

			if ( Pilot.KeyDown( Vehicle, "FIRE" ) )
			{
				if ( Delay >= 10 )
				{
					FireBlast( GetRight() * 80 );
					FireBlast( GetRight() * -80 );
					Delay = 0;
				}
				StartDelay = true;
			}
		}
		else
		{
			StartDelay = false;
		}
		return false;
	}

	public override void OnRemove() { base.OnRemove(); }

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

	public void OpenDHD( Entity p ) //######### @ aVoN
	{
		if ( !IsValid( p ) ) return;
		var e = FindGate( 5000 );
		if ( !IsValid( e ) ) return;
		if ( hook.Call( "StarGate.Player.CanDialGate", null, p, e ) is false ) return;
		net.Start( "StarGate.VGUI.Menu" );
		net.WriteEntity( e );
		net.WriteInt( 1, 8 );
		net.Send( p );
	}

	public Entity? FindGate( double dist ) //######### @ aVoN
	{
		Entity? gate = null;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( !v.IsStargate || v["IsSupergate"] is true ) continue;
			var sg_dist = (pos - v.GetPos()).Length;
			if ( dist >= sg_dist )
			{
				dist = sg_dist;
				gate = v;
			}
		}
		return gate;
	}

	public void FireBlast( Vec3 diff )
	{
		if ( Delay >= 10 )
		{
			// local fx = EffectData();
			// fx:SetStart(self:GetPos()+diff);
			// fx:SetAngles(Angle(255,200,120));
			// fx:SetRadius(80);
			// util.Effect("avon_energy_muzzle",fx,true);
			var e = (EnergyPulse)ents.Create( "energy_pulse" );
			e.PrepareBullet( GetForward(), 10, 16000, 6, new List<Entity> { this } );
			e.SetPos( GetPos() + diff );
			e.SetOwner( this );
			e.Owner = this;
			e.Spawn();
			e.Activate();
			EmitSound( SoundsT.Staff, 90, math.random( 90, 110 ) );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_vehicle_gate_glider", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	public static void Register( GmodWorld w )
	{
		w.Enter();
		list.Set( "CAP.Entity", PrintName_, "sg_vehicle_gate_glider" );
		w.Register( "sg_vehicle_gate_glider", () => new SgVehicleGateGlider(), SpawnFunction );
		SgVehicleGateGliderCl.Load( w );
	}
}

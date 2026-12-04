using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_dart.lua (Wraith Dart, RononDex): the SERVER block. ENT.Type = "anim", ENT.Base = "sg_vehicle_base".
/// GAPS: SetNetworkedInt takes an int in the shim (the regeneration of +2.5 per second is truncated); SetModelScale is recorded only;
/// the duplicator is the engine layer's.
/// </summary>
public class SgVehicleDart : SgVehicleBase
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public const string PrintName_ = "Wraith Dart";
	// ENT.Author = "RononDex"

	//########Header########--
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the module is always there)
	// AddCSLuaFile()

	public static readonly string ModelPath = "models/Madman07/wraith_dart/wraith_dart.mdl"; // Model(path): the path (precaching is the engine layer's)

	public static class SoundsT
	{
		public static readonly string Railgunsound = Sound( "weapons/wraith_dart_shoot.mp3" );
	}

	public double EntHealth, On, Delay, RollSpeed, ShootingCann;
	public bool StartDelay, NearValidStargate;
	public DartHarvester? Harvester;

	public static Entity? SpawnFunction( Entity p, TraceRes tr ) //######## Pretty useless unless we can spawn it @RononDex
	{
		if ( !tr.HitWorld ) return null;
		var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
		if ( p.GetCount( "CAP_ships" ) + 1 > PropLimit )
		{
			p.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var e = (SgVehicleDart)ents.Create( "sg_vehicle_dart" );
		e.SetPos( tr.HitPos + Vector( 0, 0, 90 ) );
		e.SetAngles( Angle( 0, p.GetAimVector().Angle().Y, 0 ) );
		e.Spawn();
		e.SetModelScale( 0.65, 0 ); //Resize the Dart so It can go through the gate
		e.Activate();

		e.SetWire( "Health", e.GetNetworkedInt( "health" ) );
		p.AddCount( "CAP_ships", e );
		return e;
	}

	public override void Initialize() //######## What happens when it first spawns(Set Model, Physics etc.) @RononDex
	{
		Model = ModelPath; // ENT.Model
		SetModel( Model );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		EntHealth = 500;
		SetNetworkedInt( "health", (int)EntHealth );
		Roll = 0;
		On = 0;
		SetUseType( SIMPLE_USE );
		Vehicle = "Dart";
		ExitPos = GetPos() + Vector( 0, 0, 80 );
		StartMotionController();
		SpawnHarvester();
		Delay = 10;

		//######### Flight Vars
		Accel = new SgVehicleAccel();
		Accel.FWD = 0;
		Accel.RIGHT = 0;
		Accel.UP = 0;
		ForwardSpeed = 2000;
		BackwardSpeed = 0;
		UpSpeed = 750;
		MaxSpeed = 2500;
		RightSpeed = 750;
		Accel.SpeedForward = 20;
		Accel.SpeedRight = 10;
		Accel.SpeedUp = 10;
		RollSpeed = 5;
		Roll = 0;
		Hover = true;
		GoesRight = true;
		GoesUp = true;
		CanRoll = true;
		ShootingCann = 1;
		CreateWireOutputs( "Health" );
		ShouldRotorwash = true;

		var phys = GetPhysicsObject();
		phys!.Wake();
		phys.EnableMotion( true );
		if ( IsValid( phys ) )
		{
			phys.Wake();
			phys.SetMass( 10000 ); //@Madman07 well i set model mass for 1500
		}

		timer.Create( "SGDartHealth" + EntIndex(), 1, 0, () =>
		{
			if ( !IsValid( this ) ) return;
			double health = GetNetworkedInt( "health" );
			health = health + 2.5;
			if ( health > 500 ) { health = 500; }
			SetNetworkedInt( "health", (int)health );
			SetWire( "Health", health );
		} );
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg ) //########## Darts aren't invincible are they? @RononDex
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
		timer.Remove( "SGDartHealth" + EntIndex() );
		base.OnRemove();
	} //For some reason, it doesn't automatically use this function from the base so we have to tell it to

	public override bool Think() //####### Now let me think... @RononDex
	{
		base.Think(); //Retrieve stuff from the base
		ExitPos = GetPos() + GetRight() * 120; //Where we get out

		if ( StartDelay )
		{
			Delay = math.Approach( Delay, 3, 2 );
		}

		if ( Delay >= 3 )
		{
			StartDelay = false;
		}

		if ( IsValid( Pilot ) )
		{
			if ( !Inflight ) return false;
			if ( Delay >= 3 )
			{
				if ( Pilot!.KeyDown( Vehicle, "FIRE" ) )
				{
					Delay = 0;
					StartDelay = true;
					FireTurrets();
				}
			}

			if ( Pilot!.KeyDown( Vehicle, "SUCK" ) && IsValid( Harvester ) )
			{
				Harvester!.TurnOn( true );
			}

			if ( Pilot.KeyDown( Vehicle, "DHD" ) )
			{
				OpenDHD( Pilot );
			}

			if ( Pilot.KeyDown( Vehicle, "SPIT" ) && IsValid( Harvester ) )
			{
				Harvester!.Spit();
			}
		}

		NextThink( CurTime() + 0.25 );
		return true;
	}

	public void SpawnHarvester()
	{
		if ( !IsValid( this ) ) return;

		var data = GetAttachment( LookupAttachment( "Suck" ) ); //@Madman07
		if ( data == null ) return;

		var e = (DartHarvester)ents.Create( "dart_harvester" );
		e.SetModel( "models/miriam/minidrone/minidrone.mdl" );
		e.SetPos( data.Pos );
		e.SetAngles( GetAngles() + Angle( 0, 0, 180 ) );
		e.SetOwner( this );
		e.SetParent( this );
		e.Spawn();
		e.Activate();
		e.GetPhysicsObject()!.EnableCollisions( false );
		e.SetColor( new WireColor( 255, 255, 255, 1 ) );
		e.SetRenderMode( RENDERMODE_TRANSALPHA );
		Harvester = e;
		Harvester.MaxEnts = 10;
		Harvester.Disallowed = new();
		Harvester.Disallowed["sg_vehicle_*"] = true; // table.insert(self.Harvester.Disallowed, "sg_vehicle_*"): the Lua keys the table by number, so no class name ever matches it
	}

	public void FireTurrets() //####### Fire!@ Madman07
	{
		AttachmentPose? data = null;

		if ( ShootingCann == 1 )
		{
			data = GetAttachment( LookupAttachment( "FireL" ) );
		}
		else if ( ShootingCann == 2 )
		{
			data = GetAttachment( LookupAttachment( "FireR" ) );
		}
		if ( data == null ) return;

		// local fx = EffectData();
		// fx:SetStart(data.Pos);
		// fx:SetAngles(Angle(0,95,math.random(175,195)));
		// fx:SetRadius(80);
		// util.Effect("avon_energy_muzzle",fx,true)

		var e = (EnergyPulse)ents.Create( "energy_pulse" );
		e.PrepareBullet( GetForward(), 10, 16000, 10, new List<Entity> { this } );
		e.SetPos( data.Pos - GetForward() * 100 );
		e.SetOwner( this );
		e.Owner = this;
		e.Spawn();
		e.Activate();
		e.SetRenderMode( RENDERMODE_TRANSALPHA );
		e.SetColor( new WireColor( 0, 95, (int)math.random( 175, 195 ), 255 ) );
		EmitSound( SoundsT.Railgunsound, 100, 100 );

		ShootingCann = ShootingCann + 1;
		if ( ShootingCann == 3 ) { ShootingCann = 1; }
	}

	public void StargateCheck() //######### @ aVoN
	{
		var gate = FindGate( 5000 );
		NearValidStargate = false;
		if ( IsValid( gate ) )
		{
			if ( gate!.IsStargate )
			{
				if ( gate["Outbound"] is true )
				{
					NearValidStargate = true;
				}
			}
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

	public void Power( object? supply )
	{
		/*if(StarGate.RDThree()) then
			RD.Link(self.Harvester,supply)
		else
			Dev_Link(self.Harvester,supply)
		end*/
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_vehicle_dart", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	public static void Register( GmodWorld w )
	{
		w.Enter();
		list.Set( "CAP.Entity", PrintName_, "sg_vehicle_dart" );
		w.Register( "sg_vehicle_dart", () => new SgVehicleDart(), SpawnFunction );
		DartHarvester.Register( w );
		SgVehicleDartCl.Load( w );
	}
}

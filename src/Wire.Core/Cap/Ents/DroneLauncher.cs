using System;
using System.Collections.Generic;
using Wire.Cap.Ships;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/drone_launcher.lua (Drone Launcher for GarrysMod10, Copyright (C) 2007 Zup): SERVER and CLIENT blocks.
/// ENT.Type = "anim", ENT.Base = "base_gmodentity". The drone it launches is <see cref="Drone"/> (drone.lua).
/// </summary>
public class DroneLauncherEntity : Entity, IDroneParent
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_gmodentity";
	public string PrintName = "Sublight Engine"; // ENT.PrintName = "Drone Launcher" and then ENT.PrintName = "Sublight Engine"
	public string Author = "Zup";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then

	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	public Dictionary<string, string> Sound_ = new() { ["Shot"] = "weapons/drone_shot.mp3" }; // ENT.Sound = {Shot=Sound("weapons/drone_shot.mp3")};

	public Vec3 Target { get; set; }
	public double energy_drain;
	public double reloadtime;
	public double DroneMaxSpeed;
	public bool AllowAutoTrack;
	public bool AllowEyeTrack;
	public double TrackTime { get; set; }
	public Dictionary<Entity, bool> Drones { get; set; } = new();
	public int MaxDrones;
	public int DroneCount { get; set; }
	public int DronesLeft; // For wire/overlay output only
	public bool Track { get; set; }
	public bool Launched;
	public bool EyeTrack;
	public bool PositionSet;
	public bool HasTrackedBefore;
	public double LastShot;

	//################# SENT CODE ###############

	//################# Init @Zup & aVoN
	public override void Initialize()
	{
		//self.Entity:SetModel("models/props_phx/box_amraam.mdl");
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Target = new Vec3( 0, 0, 0 );
		energy_drain = StarGateCfg.Get( "drone", "energy_per_shot", 200.0 );
		reloadtime = StarGateCfg.Get( "drone", "delay", 0.2 );
		DroneMaxSpeed = StarGateCfg.Get( "drone", "maxspeed", 6000.0 );
		AllowAutoTrack = StarGateCfg.Get( "drone", "auto_track", true );
		AllowEyeTrack = StarGateCfg.Get( "drone", "eye_track", true );
		TrackTime = 1000000;
		Drones = new();
		MaxDrones = (int)StarGateCfg.Get( "drone", "max_drones", 8.0 );
		DroneCount = 0;
		DronesLeft = 0; // For wire/overlay output only
		Track = false;
		Launched = false;
		AddResource( "energy", 1 );
		CreateWireInputs( "Launch", "Lock", "X", "Y", "Z", "LockTime", "Kill", "Disable Use" );
		CreateWireOutputs( "Active", "Drones In Air", "Drones Remaining" );
		var phys = GetPhysicsObject();
		if ( phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 10 );
		}
	}

	//################# Spawnfunction for the SENT menu @Zup
	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = ents.Create( "drone_launcher" );
		e.SetPos( t.HitPos + t.HitNormal * 16 );
		e.Spawn();
		e.Activate();
		e.SetVar( "Owner", p );
		return e;
	}

	//################# Let all drons fall down @aVoN
	public void KillDrones()
	{
		foreach ( var k in new List<Entity>( Drones.Keys ) )
		{
			if ( k != null && k.IsValid() )
			{
				k["Fuel"] = 0.0;
			}
			Drones.Remove( k );
		}
		DroneCount = 0;
		SetWire( "Drones In Air", 0 );
	}

	//################# Wire interaction @Zup
	public override void TriggerInput( string k, object? value )
	{
		var v = value is Vec3 || value is Entity || value == null ? 0.0 : Convert.ToDouble( value );
		if ( !EyeTrack && k == "X" )
		{
			PositionSet = true;
			Target = Target with { X = v };
		}
		else if ( !EyeTrack && k == "Y" )
		{
			PositionSet = true;
			Target = Target with { Y = v };
		}
		else if ( !EyeTrack && k == "Z" )
		{
			PositionSet = true;
			Target = Target with { Z = v };
		}
		else if ( k == "Launch" )
		{
			if ( v > 0 )
			{
				if ( !Launched )
				{
					Launched = true;
					if ( LastShot + reloadtime < CurTime() )
					{
						NextThink( CurTime() );
						ShowOutput();
					}
				}
			}
			else
			{
				Launched = false;
				ShowOutput();
			}
		}
		else if ( k == "Lock" )
		{
			if ( v > 0 )
			{
				Track = true;
				ShowOutput();
			}
			else
			{
				Track = false;
				HasTrackedBefore = false; // To make Wire always overwrite the Lock
				ShowOutput();
			}
		}
		else if ( k == "LockTime" )
		{
			if ( v > 0 )
			{
				TrackTime = v;
			}
			else
			{
				TrackTime = 1000000;
			}
		}
		else if ( k == "Kill" )
		{
			KillDrones();
		}
	}

	//#################  Shoot like hell! @aVoN
	public override void Use( Entity? p )
	{
		if ( GetWire( "Disable Use", 0.0 ) > 0 ) return;
		TriggerInput( "Launch", 1.0 );
		var id = "StarGate.DroneLauncher" + EntIndex();
		var e = this;
		timer.Destroy( id );
		timer.Create( id, 0.1, 1,
			() =>
			{
				if ( IsValid( e ) ) { TriggerInput( "Launch", 0.0 ); }
			}
		);
	}

	//#################  Updates the overlay text @aVoN
	public void ShowOutput()
	{
		var add = "Off";
		if ( Launched )
		{
			add = "On";
			if ( StarGate.HasWire )
			{
				Wire_TriggerOutput( this, "Active", 1 );
			}
		}
		else
		{
			if ( StarGate.HasWire )
			{
				Wire_TriggerOutput( this, "Active", 0 );
			}
		}
		SetWire( "Active", util.tobool( Launched ) );
		var track = "";
		if ( Track )
		{
			track = " - Tracking";
		}
		var left = Lua.Num( DronesLeft );
		if ( game.SinglePlayer() ) { left = "INF"; }
		SetOverlayText( "Drone Launcher (" + add + ")" + track + "\n" + left + " left" );
		SetWire( "Drones In Air", DroneCount );
	}

	//################# An Evil Think function for firering @Zup & aVoN
	public override bool Think()
	{
		// No target aquired (by Wire) - Use the nearest player (Do this only when drones got fired)
		double next_think = 1;
		var pos = GetPos();
		if ( Track && DroneCount > 0 )
		{
			// Track the owner's eyes
			var p = Owner;
			if ( EyeTrack && p != null && p.IsValid() && p.Alive() )
			{
				if ( AllowEyeTrack )
				{
					var trace = util.TraceLine( util.GetPlayerTrace( p ) );
					if ( trace.HitPos != new Vec3( 0, 0, 0 ) )
					{
						Target = trace.HitPos;
					}
					next_think = 0.3;
				}
			}
			else
			{
				if ( AllowAutoTrack )
				{
					// Track for players
					if ( Target == new Vec3( 0, 0, 0 ) || !PositionSet )
					{
						// I love bubble-sort (not rly)
						double? dist = null;
						foreach ( var v in player.GetAll() )
						{
							if ( v != Owner && v.Alive() )
							{
								var p_pos = v.GetPos();
								// Fix for people in a shuttle
								if ( v.GetNetworkedBool( "isDriveShuttle", false ) )
								{
									var shuttle = v.GetNWEntity( "Shuttle", null );
									if ( IsValid( shuttle ) )
									{
										p_pos = shuttle!.GetPos();
									}
								}
								// Fix for people in a Jumper - Lightdaemon rewrote Catdaemon's shuttle-code that way it uses another VariableName now after V3 - Which needs me to make my code more hacky...
								if ( v.GetNWBool( "isDriveJumper", false ) )
								{
									var shuttle = v.GetNWEntity( "Jumper", null );
									if ( IsValid( shuttle ) )
									{
										p_pos = shuttle!.GetPos();
									}
								}
								var len = ( p_pos - pos ).Length;
								if ( dist == null || len < dist )
								{
									Target = p_pos;
									dist = len;
								}
							}
						}
						next_think = 0.2;
						PositionSet = false; // self.PositionSet = nil;
					}
				}
			}
		}
		var energy = GetResource( "energy", energy_drain );
		if ( Launched )
		{
			if ( DroneCount >= MaxDrones && !game.SinglePlayer() ) return false;
			if ( energy < energy_drain )
			{
				Launched = false;
				return false;
			}
			ConsumeResource( "energy", energy_drain );
			var vel = GetVelocity();
			var up = GetUp();
			// calculate the drone's position offset. Otherwise it might collide with the launcher
			var offset = StarGate.VelocityOffset( vel, up, OBBMaxs().Z );
			var e = ents.Create( "drone" );
			e["Parent"] = this;
			e.SetPos( pos + offset );
			e.SetAngles( GetUp().Angle() + Angle( math.random( -2, 2 ), math.random( -2, 2 ), math.random( -2, 2 ) ) );
			e.SetOwner( this ); // Don't collide with this thing here please
			e.Owner = Owner;
			e.Spawn();
			e.SetVelocity( vel );
			// This is necessary to make the drone not collide and explode with the cannon when it's moving
			e["CurrentVelocity"] = math.Clamp( vel.Length, 0, DroneMaxSpeed - 500 ) + 500;
			e["CannonVeloctiy"] = vel;
			DroneCount = DroneCount + 1;
			Drones[e] = true;
			LastShot = CurTime();
			EmitSound( Sound_["Shot"], 90, math.random( 90, 110 ) );
			// Take energy from the shot and prepare for next one
			next_think = reloadtime;
		}
		DronesLeft = (int)math.Clamp( MaxDrones - DroneCount, 0, Math.Floor( energy / energy_drain ) );
		// ######################## Handle wire
		SetWire( "Drones Remaining", DronesLeft );
		ShowOutput();
		NextThink( CurTime() + next_think );
		return true;
	}

	// end

	// if CLIENT then
	// ENT.RenderGroup = RENDERGROUP_OPAQUE; -- avoids the clipping bug
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("drone_launcher",SGLanguage.GetMessage("entity_drone")); end
	// Kill Icon: if(file.Exists("materials/weapons/drone_killicon.vmt","GAME")) then killicon.Add("drone_launcher","weapons/drone_killicon",Color(255,255,255)); killicon.Add("drone","weapons/drone_killicon",Color(255,255,255)); end
	// (GAP: the kill icons are the client layer's; RenderGroup is not modelled)
	// end

	public static void Register( GmodWorld w ) => w.Register( "drone_launcher", () => new DroneLauncherEntity(), DroneLauncherEntity.SpawnFunction );
}

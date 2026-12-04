using System;
using System.Collections.Generic;
using Wire.Cap.Ships;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/launcher_drones.lua (Drone Launcher for GarrysMod10, Copyright (C) 2007 Zup, 2010 Madman07): SERVER and CLIENT blocks.
/// ENT.Type = "anim", ENT.Base = "base_anim". The drone it launches is <see cref="Drone"/> (drone.lua).
/// </summary>
public class LauncherDronesEntity : Entity, IDroneParent
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Drone Launcher";
	public string Author = "Zup, Madman07";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Drone Launcher";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();
	public Dictionary<string, string> Sound_ = new() { ["Shot"] = "weapons/drone_shot.mp3" }; // ENT.Sound = {Shot=Sound("weapons/drone_shot.mp3")};

	public Vec3 Target { get; set; }
	public double energy_drain;
	public double reloadtime;
	public double DroneMaxSpeed;
	public double TrackTime { get; set; }
	public Dictionary<Entity, bool> Drones { get; set; } = new();
	public int MaxDrones;
	public int DroneCount { get; set; }
	public int DronesLeft; // For wire/overlay output only
	public bool Track { get; set; }
	public bool Launched;
	public bool Open;
	public bool Anim;
	public Entity? TargetEnt;
	public bool IsAtlantisChair;
	public bool IsChair;
	public Entity? APC;
	public Entity? APCply;
	public bool PositionSet;
	public bool HasTrackedBefore;
	public double LastShot;

	public override void Initialize()
	{
		SetModel( "models/Madman07/drone_launcher/drone_launcher.mdl" );

		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Target = new Vec3( 0, 0, 0 );
		energy_drain = StarGateCfg.Get( "drone", "energy_per_shot", 200.0 );
		reloadtime = StarGateCfg.Get( "drone", "delay", 0.2 );
		DroneMaxSpeed = StarGateCfg.Get( "drone", "maxspeed", 6000.0 );
		TrackTime = 1000000;
		Drones = new();
		MaxDrones = (int)StarGateCfg.Get( "drone", "max_drones", 8.0 );

		DroneCount = 0;
		DronesLeft = 0; // For wire/overlay output only
		Track = false;
		Launched = false;
		Open = false;
		Anim = false;
		TargetEnt = null;
		IsAtlantisChair = false;
		IsChair = false;
		WantsTouch = true; // GAP: the shim raises StartTouch only for entities that ask

		AddResource( "energy", 1 );
		CreateWireInputs( "Launch", "Lock", "Vector [VECTOR]", "Entity [ENTITY]", "Kill", "Open" );
		CreateWireOutputs( "Active", "Drones In Air", "Drones Remaining" );

		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys.Wake();
		}
	}

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_launchdrone_max" ).GetInt();
		if ( ply.GetCount( "CAP_launchdrone" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_drone_laun\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "launcher_drones" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.SetVar( "Owner", ply );
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys.EnableMotion( false );

		ply.AddCount( "CAP_launchdrone", ent );
		return ent;
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_launchdrone_max" ).GetInt();
			if ( ply!.GetCount( "CAP_launchdrone" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_drone_laun\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_launchdrone", this );
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "launcher_drones", StarGate.CAP_GmodDuplicator, "Data" ) end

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

	public override void StartTouch( Entity ent )
	{
		if ( IsValid( ent ) )
		{
			if ( ent.IsVehicle() ) { IsChair = true; IsAtlantisChair = false; }
			else if ( ent.GetClass() == "control_chair" ) { IsAtlantisChair = true; IsChair = false; }
			else return;
			if ( APC != ent )
			{
				var ed = new EffectData();
				ed.SetEntity( ent );
				util.Effect( "propspawn", ed, true, true );
			}
			APC = ent;
		}
	}

	public void ShowOutput() { } // Dummy for drones

	public override void TriggerInput( string k, object? value )
	{
		if ( k == "Vector" )
		{
			PositionSet = true;
			Target = value is Vec3 tv ? tv : default;
		}
		else if ( k == "Entity" )
		{
			PositionSet = true;
			TargetEnt = value as Entity;
		}
		else if ( k == "Launch" )
		{
			if ( Convert.ToDouble( value ) > 0 )
			{
				if ( !Launched && Open )
				{
					Launched = true;
					if ( LastShot + reloadtime < CurTime() )
					{
						NextThink( CurTime() );
					}
				}
			}
			else
			{
				Launched = false;
			}
		}
		else if ( k == "Lock" )
		{
			if ( Convert.ToDouble( value ) > 0 )
			{
				Track = true;
			}
			else
			{
				Track = false;
				HasTrackedBefore = false;
			}
		}
		else if ( k == "Kill" )
		{
			KillDrones();
		}
		else if ( k == "Open" && !IsValid( APC ) )
		{
			var v = Convert.ToDouble( value );
			if ( v == 1 && !Open )
			{
				Anim = true;
				Open = true;
				timer.Simple( 1, () => { Anim = false; } );
				var seq = LookupSequence( "Close" );
				ResetSequence( seq );
			}
			else if ( v == 0 && Open )
			{
				Anim = true;
				Open = false;
				timer.Simple( 1, () => { Anim = false; } );
				var seq = LookupSequence( "Open" );
				ResetSequence( seq );
			}
		}
	}

	public override bool Think()
	{
		double next_think = 1;

		if ( IsValid( APC ) )
		{
			if ( IsAtlantisChair )
			{
				var rand = VectorRand() * 30;
				// self.APC.StartPos.X/Y/Z = ...: StartPos, Controlling and Enabled are fields of the control_chair table
				var startPos = APC!["StartPos"] as Vec3? ?? new Vec3( 0, 0, 0 );
				startPos = startPos with { X = GetPos().X + rand.X };
				startPos = startPos with { Y = GetPos().Y + rand.Y };
				startPos = startPos with { Z = GetPos().Z };
				APC["StartPos"] = startPos;
				next_think = 0.1;

				if ( Lua.Truthy( APC["Controlling"] ) && Lua.Truthy( APC["Enabled"] ) && !Open )
				{
					Anim = true;
					Open = true;
					timer.Simple( 1, () => { Anim = false; } );
					var seq = LookupSequence( "Close" );
					ResetSequence( seq );
				}
				else if ( ( !Lua.Truthy( APC["Controlling"] ) || !Lua.Truthy( APC["Enabled"] ) ) && Open )
				{
					Anim = true;
					Open = false;
					timer.Simple( 1, () => { Anim = false; } );
					var seq = LookupSequence( "Open" );
					ResetSequence( seq );
				}
			}
			else if ( IsChair )
			{
				APCply = APC!.GetPassenger( 0 );
				if ( IsValid( APCply ) )
				{
					if ( !Open )
					{
						Anim = true;
						Open = true;
						timer.Simple( 1, () => { Anim = false; } );
						var seq = LookupSequence( "Close" );
						ResetSequence( seq );
					}

					APCply!.CrosshairEnable();
					Target = APCply.GetEyeTrace().HitPos;
					Track = true;

					if ( APCply.KeyDown( IN_ATTACK ) )
					{
						if ( !Launched && Open )
						{
							Launched = true;
							if ( LastShot + reloadtime < CurTime() )
							{
								NextThink( CurTime() );
							}
						}
					}
					else
					{
						Launched = false;
					}
				}
				else
				{
					Launched = false;
					Track = false;

					if ( Open )
					{
						Anim = true;
						Open = false;
						timer.Simple( 1, () => { Anim = false; } );
						var seq = LookupSequence( "Open" );
						ResetSequence( seq );
					}
				}
			}
		}
		else
		{
			if ( IsValid( TargetEnt ) ) Target = TargetEnt!.GetPos();
			next_think = 1;
			var pos = GetPos();

			if ( Track && DroneCount > 0 )
			{
				if ( Target == pos || !PositionSet )
				{
					next_think = 0.2;
					PositionSet = false; // self.PositionSet = nil;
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
			var pos = GetPos();
			// calculate the drone's position offset. Otherwise it might collide with the launcher
			var offset = StarGate.VelocityOffset( vel, up, OBBMaxs().Z );
			var e = ents.Create( "drone" );
			e["Parent"] = this;
			var rand = VectorRand() * 30; rand = rand with { Z = 0 };
			e.SetPos( pos + offset + rand );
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
		SetWire( "Drones Remaining", DronesLeft );

		if ( Anim )
		{
			next_think = 0;
		}

		NextThink( CurTime() + next_think );
		return true;
	}

	// end

	// if CLIENT then
	// ENT.RenderGroup = RENDERGROUP_OPAQUE; (GAP: not modelled)
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then ENT.Category = SGLanguage.GetMessage("entity_weapon_cat"); ENT.PrintName = SGLanguage.GetMessage("entity_drone"); end
	// Kill Icon: killicon.Add("launcher_drones","weapons/drone_killicon",Color(255,255,255)); killicon.Add("drone","weapons/drone_killicon",Color(255,255,255)); (client layer)
	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_launchdrone_max", "2" ); // convars.lua {"Drone Launcher", "launchdrone", 2}
		w.Register( "launcher_drones", () => new LauncherDronesEntity(), LauncherDronesEntity.SpawnFunction );
	}
}

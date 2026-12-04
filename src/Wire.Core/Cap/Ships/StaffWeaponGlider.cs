using System;
using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/staff_weapon_glider.lua (Staff Weapon for GarrysMod10, Copyright (C) 2007 aVoN): the SERVER block. ENT.Type = "anim", ENT.Base = "base_gmodentity".
/// The CLIENT block (RenderGroup, language.Add, killicons) has no C# counterpart: RenderGroup is not modelled and language.Add / killicon.Add are recorded stubs.
/// GAPS: Resource Distribution does not exist (GetResource answers its default, so the energy check always passes).
/// </summary>
public class StaffWeaponGlider : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public bool HasRD = StarGate.HasResourceDistribution;
	public bool HasWire = true;

	public override string? Type => "anim";
	public string Base = "base_gmodentity";
	public string PrintName = "Death Glider Staff Weapon";
	public string Author = "aVoN";
	public string Contact = "http://forums.facepunchstudios.com/aVoN";
	public string Purpose = "Shoots the staffweapon fire from the stargate deathgliders";
	public string Instructions = "";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<Entity, bool> Shots = new();
	public double NextFire, energy_drain, Delay, DirectionVectorAngleOffset;
	public bool fire, Explosion;
	public double ShootDirection;
	public Vec3 DirectionVector, TargetVector;
	public double? Distance;
	public WireColor Color_ = new WireColor( 255, 200, 120, 255 );
	public PhysObj? Phys;
	public double LastOverlayCheck;

	//################### Init @aVoN
	public override void Initialize()
	{
		//self.Entity:SetModel("models/props_combine/combine_binocular01.mdl")
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Shots = new();
		NextFire = 0;
		fire = false;
		ShootDirection = 1; // Necessary for the Model part because the old model "combine_binocular01.mdl" is turned upside down by 180 degree (needs -1), other models are normal (need 1)
		energy_drain = StarGateCfg.Get( "staff_stationary", "energy_per_shot", 100.0 );
		Delay = StarGateCfg.Get( "staff_stationary", "delay", 0.3 );
		DirectionVector = Vector( 0, 0, 0 );
		TargetVector = Vector( 0, 0, 0 );
		DirectionVectorAngleOffset = 0.5; // Equals 60°
		AddResource( "energy", 100 );
		CreateWireInputs( "Fire", "Distance", "Explode", "Dir_X", "Dir_Y", "Dir_Z", "X", "Y", "Z", "Disable Use" );
		CreateWireOutputs( "Can Fire", "Shots Remaining" );
		Color_ = new WireColor( math.random( 230, 255 ), 200, 120, 255 ); // self.Color = self.Color or Color(...)
		Phys = GetPhysicsObject();
		Explosion = false;
		if ( Phys != null && Phys.IsValid() )
		{
			Phys.Wake();
			Phys.SetMass( 10 );
		}
	}

	//################### Spawning the SENT in the SENT Tab @aVoN
	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var SpawnPos = t.HitPos + t.HitNormal * 60;
		var e = ents.Create( "staff_weapon_glider" );
		e.SetVar( "Owner", p ); // To get kills
		e.SetPos( SpawnPos );
		e.Spawn();
		e.Activate();
		return e;
	}

	//################### Adds one of those annoying speechbubbles to the staff-weapon @aVoN
	public void UpdateOverlayText()
	{
		var shots = "";
		if ( HasRD )
		{
			shots = "\nShots: " + Math.Floor( GetResource( "energy" ) / energy_drain );
		}
		var add = "";
		if ( fire ) add = "(On)";
		SetOverlayText( "Staff Weapon " + add + "" + shots );
	}

	//################### Fire! @aVoN
	public void FireWeapon()
	{
		var energy = GetResource( "energy", energy_drain );
		if ( energy < energy_drain ) return;
		ConsumeResource( "energy", energy_drain );
		// ####### Shooting Effects
		EmitSound( Sound( "pulse_weapon/staff_weapon.mp3" ), 90, math.random( 90, 110 ) );
		var vel = GetVelocity();
		var up = GetUp() * ShootDirection;
		// I know, a bit much, but otherwise the shot can collide with your vehicle and explode which sucks
		var pos = GetPos() + StarGate.VelocityOffset( vel, up, OBBMaxs().Z );
		// Check, if we have manual direction-vector input
		var wire_dir = DirectionVector.GetNormalized();
		Vec3? override_dir = null;
		if ( wire_dir != Vector( 0, 0, 0 ) )
		{
			override_dir = wire_dir;
		}
		else if ( TargetVector != Vector( 0, 0, 0 ) )
		{
			override_dir = (TargetVector - GetPos()).GetNormalized();
		}
		if ( override_dir != null && up.Dot( override_dir.Value ) >= DirectionVectorAngleOffset )
		{
			// Ok, that direction is valid - But when anything is blocking the way (parts of a ship???) it may destroy the contraption- So add an Anti-Dumb-Player-Destroying-Their-Own-Ship code
			var trace = util.QuickTrace( pos, override_dir.Value * 150, new Entity?[] { this } );
			if ( !trace.Hit )
			{
				up = override_dir.Value;
			}
		}
		// Muzzle
		var fx = new EffectData();
		fx.SetScale( 1 );
		fx.SetOrigin( pos );
		fx.SetEntity( this );
		fx.SetAngles( new Ang( Color_.R, Color_.G, Color_.B ) );
		util.Effect( "energy_muzzle", fx, true, true );
		// ######################## The shot
		var e = (EnergyPulse)ents.Create( "energy_pulse" );
		e.PrepareBullet( up, 10, 12000, 10, new List<Entity> { this } );
		e.SetPos( pos ); // damn, why getpos if there is fixed pos variable? fix by AlexALX
		e.SetOwner( this );
		e.Owner = this;
		e.Spawn();
		e.Activate();
		e.Explosion = Explosion;
		e.SetColor( new WireColor( Color_.R, Color_.G, Color_.B, 255 ) );
		NextFire = CurTime() + Delay;
		Shots[e] = true;
		UpdateOverlayText();
		// ####### Next shots - And handle wire
		SetWire( "Can Fire", 0 );
		SetWire( "Shots Remaining", Math.Floor( (energy / energy_drain) - 1 ) );
	}

	//################### Continous fireing? @aVoN
	public override bool Think()
	{
		var shots_left = Math.Floor( GetResource( "energy", energy_drain ) / energy_drain );
		SetWire( "Shots Remaining", shots_left );
		SetWire( "Can Fire", util.tobool( shots_left ) );
		if ( fire && NextFire <= CurTime() )
		{
			FireWeapon();
			UpdateOverlayText();
		}
		else if ( LastOverlayCheck + 1 <= CurTime() )
		{
			LastOverlayCheck = CurTime();
			UpdateOverlayText();
		}
		return false;
	}

	//################### Explode shots? @aVoN
	public void ExplodeShots()
	{
		foreach ( var k in new List<Entity>( Shots.Keys ) )
		{
			if ( IsValid( k ) )
			{
				((EnergyPulse)k).Explode();
			}
		}
	}

	static double N( object? v ) => Convert.ToDouble( v ?? 0.0 ); // tonumber(v) / the number a wire value is

	//################### Wire Input @aVoN
	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Fire" )
		{
			fire = false;
			if ( N( v ) == 1 )
			{
				fire = true;
				if ( NextFire <= CurTime() )
				{
					FireWeapon();
				}
			}
			else
			{
				UpdateOverlayText();
			}
		}
		else if ( k == "Distance" )
		{
			Distance = N( v );
		}
		else if ( k == "Explode" && N( v ) == 1 )
		{
			ExplodeShots();
		}
		else if ( k == "Dir_X" )
		{
			DirectionVector = new Vec3( N( v ), DirectionVector.Y, DirectionVector.Z );
		}
		else if ( k == "Dir_Y" )
		{
			DirectionVector = new Vec3( DirectionVector.X, N( v ), DirectionVector.Z );
		}
		else if ( k == "Dir_Z" )
		{
			DirectionVector = new Vec3( DirectionVector.X, DirectionVector.Y, N( v ) );
		}
		else if ( k == "X" )
		{
			TargetVector = new Vec3( N( v ), TargetVector.Y, TargetVector.Z );
		}
		else if ( k == "Y" )
		{
			TargetVector = new Vec3( TargetVector.X, N( v ), TargetVector.Z );
		}
		else if ( k == "Z" )
		{
			TargetVector = new Vec3( TargetVector.X, TargetVector.Y, N( v ) );
		}
	}

	//#################  Shoot like hell! @aVoN
	public override void Use( Entity? p )
	{
		if ( N( GetWire( "Disable Use" ) ) > 0 ) return;
		TriggerInput( "Fire", 1.0 );
		var id = "StarGate.StaffWeapon" + EntIndex();
		var e = this;
		timer.Destroy( id );
		timer.Create( id, 0.1, 1,
			() =>
			{
				if ( IsValid( e ) ) { TriggerInput( "Fire", 0.0 ); }
			}
		);
	}

	// end

	// if CLIENT then
	// ENT.RenderGroup = RENDERGROUP_OPAQUE   (GAP: RenderGroup is not modelled)
	// language.Add("staff_weapon_glider", SGLanguage.GetMessage("glider_staff"))
	// killicon.Add("staff_weapon_glider", "weapons/staff_stationary_killicon", Color(255,255,255)) and "staff_pulse_stationary"  (kill icons are recorded stubs)

	/// <summary>The file body at load: the registration of the class.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "staff_weapon_glider", () => new StaffWeaponGlider(), SpawnFunction );
	}
}

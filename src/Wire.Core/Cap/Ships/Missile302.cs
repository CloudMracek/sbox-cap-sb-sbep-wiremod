using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/302missile.lua (Drone for GarrysMod10, Copyright (C) 2007 Zup; aVoN, RononDex): the missile of the F-302. ENT.Type = "anim", ENT.Base = "drone".
/// The server half overrides Initialize and OnRemove of the drone (its touch, physics and blast are the drone's); the client half is <see cref="Missile302Cl"/>.
/// </summary>
public class Missile302 : Drone
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public new string PrintName = "Missile";
	public new string Author = "Zup,aVoN -edit RononDex";

	//--################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end
	// AddCSLuaFile();
	public Missile302()
	{
		this["IgnoreTouch"] = true;
		this["CAP_NotSave"] = true;
		this["NoAutoClose"] = true; // Will not cause an autoclose event on the stargates!
		this["CDSIgnore"] = true; // CDS Immunity
		this["DoNotDuplicate"] = true;
		// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
		this["hasdamagecase"] = true;
		this["Untouchable"] = true; // ENT.Untouchable = true;
	}

	/// <summary>self.Parent of a missile is the F-302 (it reads TrackTime, Missiles, MissileCount and ShowOutput of it).</summary>
	SgVehicleF302? F302 => this["Parent"] as SgVehicleF302;

	//################# SENT CODE ###############

	//################# Init @Zup
	public override void Initialize()
	{
		SetModel( "models/Madman07/F302/missile.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetCollisionGroup( COLLISION_GROUP_PROJECTILE ); // Makes drones not to collide with each other (= saves resources)
		//self.Entity:SetSolid(SOLID_VPHYSICS); -- Do not need?
		DrawShadow( false );
		LastPosition = GetPos();
		TrackTime = CurTime() + F302!.TrackTime;
		Fuel = 20000;
		CurrentVelocity = 500;
		MaxVelocity = 6000;
		Created = CurTime();
		// Defines, how "curvey" the drone will fly. This makes them not all flying the same route (looks actually to artificial)
		Randomness = math.random( 3, 9 ) / 10.0;
		// And this defines, if a drone is able to start tracking 0.5 or 1.5 seconds after it got launcher
		TrackStart = math.random( 5, 15 ) / 10.0;
		AntiRandomness = 1 - Randomness;
		// Damage system
		Radius = 200;
		Damage = 150;
		CanTrack = false;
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

	//################# What shall happen when we die? @aVoN
	public override void OnRemove()
	{
		var str = "DroneDestroy" + EntIndex();
		if ( timer.Exists( str ) )
		{
			timer.Destroy( str );
		}
		var Parent = F302;
		if ( Parent != null && Parent.IsValid() && Parent.Missiles != null )
		{
			if ( Parent.Missiles.ContainsKey( this ) ) // Only decrease, if we haven't already
			{
				Parent.MissileCount = Parent.MissileCount - 1; // Decrease count
				Parent.Missiles.Remove( this );
				Parent.ShowOutput();
			}
		}
	}

	public bool IsMissile()
	{
		return true;
	}

	public new static void Register( GmodWorld w )
	{
		w.Register( "302missile", () => new Missile302() );
		w.Register( "302missile#cl", () => new Missile302Cl() );
	}
}

/// <summary>lua/entities/302missile.lua, the <c>if CLIENT then</c> half: the thruster sprites (Initialize / Draw / ThrusterEffect replace the drone's).</summary>
public class Missile302Cl : DroneCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("302missile",SGLanguage.GetMessage("entity_f302")); end
	// GAP: language.Add is the engine layer's job.
	Wire.Gmod.ParticleEmitter? Emitter;

	//################### Init @aVoN
	public override void Initialize()
	{
		Created = CurTime();
		Emitter = new Wire.Gmod.ParticleEmitter( GetPos() );
	}

	//################# Draw @aVoN
	public override void Draw()
	{
		var pos = GetPos();
		if ( !SizeSet ) { Size = 60; SizeSet = true; }
		if ( !AlphaSet ) { Alpha = 255; AlphaSet = true; }
		var time = GetNetworkedInt( "turn_off", 0 );
		if ( time != 0 ) // Lua: GetNetworkedInt("turn_off",false) is a number once it was set (the default false stands for 0 here)
		{
			// Drone turns off (But only, when the Trail has been removed before)
			if ( time + 1 < CurTime() )
			{
				Size = math.Clamp( (2 - CurTime() + (time + 1)) * 60, 0, 60 );
			}
		}

		if ( IsValid( this ) )
		{
			ThrusterEffect();
		}
		else if ( time != 0 )
		{
			ThrusterEffect();
		}

		// Drone has to fade out
		if ( GetNWBool( "fade_out" ) )
		{
			Alpha = math.Clamp( Alpha - FrameTime() * 80, 0, 255 );
			SetColor( Color( 255, 255, 255, Alpha ) );
		}
		DrawModel();
	}

	public void ThrusterEffect()
	{
		// if (not self:GetAttachment(self:LookupAttachment("Engine"))==nil) then return end   (never true in the Lua: `not x == nil` is `(not x) == nil`)
		var pos = GetAttachment( LookupAttachment( "Engine" ) ).Pos;
		var roll = math.Rand( -90, 90 );
		var normal = (GetForward() * -1).GetNormalized();

		var fx = Emitter!.Add( "sprites/orangecore1", pos );
		fx.SetVelocity( normal * 2 );
		fx.SetDieTime( 0.05 );
		fx.SetStartAlpha( 255 );
		fx.SetEndAlpha( 255 );
		fx.SetStartSize( 15 );
		fx.SetEndSize( 5 );
		fx.SetColor( math.Rand( 220, 255 ), math.Rand( 220, 255 ), 195 );
		fx.SetRoll( roll );

		var heatwv = Emitter.Add( "sprites/heatwave", pos );
		heatwv.SetVelocity( normal * 2 );
		heatwv.SetDieTime( 0.2 );
		heatwv.SetStartAlpha( 255 );
		heatwv.SetEndAlpha( 255 );
		heatwv.SetStartSize( 20 );
		heatwv.SetEndSize( 10 );
		heatwv.SetColor( 255, 255, 255 );
		heatwv.SetRoll( roll );
	}
}

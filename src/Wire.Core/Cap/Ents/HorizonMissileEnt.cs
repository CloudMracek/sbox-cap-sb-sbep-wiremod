using System;
using Wire.Cap.Ships;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/horizon_missile.lua (Drone for GarrysMod10, Copyright (C) 2007 Zup; aVoN, RononDex, Madman07): the warhead of the Horizon. ENT.Type = "anim", ENT.Base = "drone".
/// Initialize, OnRemove and Blast replace the drone's; the touch, physics and tracking are the drone's. The client half is <see cref="HorizonMissileCl"/>.
/// </summary>
public class HorizonMissileEnt : Drone
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public new string PrintName = "Missile";
	public new string Author = "Zup,aVoN -edit RononDex, again edit by Madman07";

	public new bool Spawnable = false;
	public new bool AdminSpawnable = false;

	//--################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end
	// AddCSLuaFile();
	public HorizonMissileEnt()
	{
		this["CAP_NotSave"] = true;
		this["Untouchable"] = true;
		this["IgnoreTouch"] = true;
		this["NoAutoClose"] = true; // Will not cause an autoclose event on the stargates!
		this["CDSIgnore"] = true; // CDS Immunity
		// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
		this["hasdamagecase"] = true;
	}

	//################# SENT CODE ###############

	//################# Init @Zup
	public override void Initialize()
	{
		SetModel( "models/Iziraider/Horizon/warhead.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetCollisionGroup( COLLISION_GROUP_PROJECTILE ); // Makes drones not to collide with each other (= saves resources)
		//self.Entity:SetSolid(SOLID_VPHYSICS); -- Do not need?
		DrawShadow( false );
		LastPosition = GetPos();
		TrackTime = CurTime() + 1000000;
		Fuel = 20000;
		CurrentVelocity = 100;
		MaxVelocity = 1000;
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
	}

	public override void Blast( Vec3 pos )
	{
		if ( tobool( this["IsDecoy"] ) )
		{
			var fx = new EffectData();
			fx.SetOrigin( pos );
			util.Effect( "HelicopterMegaBomb", fx, true, true );
			util.Effect( "Explosion", fx, true, true );
			var ( attacker, owner ) = StarGate.GetAttackerAndOwner( this );
			StarGate.BlastDamage( attacker, owner, pos, Radius, Damage );
		}
		else
		{
			// local ent = ents.Create("sat_blast_wave");
			// ent:SetPos(pos+Vector(0,0,300));
			// ent:Spawn();
			// ent:Activate();
			// ent:SetOwner(self.Entity);
			// GAP: gate_nuke (lua/entities/gate_nuke.lua) is not translated yet. In GMod ents.Create of an unknown class answers NULL and the next line errors; here the warhead
			// is skipped (the missile still removes itself) until the class exists.
			if ( GmodWorld.Current.IsRegistered( "gate_nuke" ) )
			{
				var warhead = ents.Create( "gate_nuke" );
				// warhead:Setup(self.Entity:GetPos(), 100)
				warhead.SetVar( "owner", Owner );
				warhead.Spawn();
				warhead.Activate();
			}
			Remove();
		}
	}

	// end

	public new static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "horizon_missile", () => new HorizonMissileEnt() );
		w.Register( "horizon_missile#cl", () => new HorizonMissileCl() );
	}
}

/// <summary>lua/entities/horizon_missile.lua, the <c>if CLIENT then</c> half: the thruster sprites.</summary>
public class HorizonMissileCl : DroneCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("horizon_missile",SGLanguage.GetMessage("entity_horizon_missile")); end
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
		var data = GetAttachment( LookupAttachment( "Engine" ) );
		if ( data == null ) return; // if(not (data and data.Pos)) then return end

		var roll = math.Rand( -90, 90 );
		var normal = (GetForward() * -1).GetNormalized();

		var fx = Emitter!.Add( "sprites/orangecore1", data.Pos );
		fx.SetVelocity( normal * 2 );
		fx.SetDieTime( 0.05 );
		fx.SetStartAlpha( 255 );
		fx.SetEndAlpha( 255 );
		fx.SetStartSize( 15 );
		fx.SetEndSize( 5 );
		fx.SetColor( math.Rand( 220, 255 ), math.Rand( 220, 255 ), 195 );
		fx.SetRoll( roll );

		var heatwv = Emitter.Add( "sprites/heatwave", data.Pos );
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

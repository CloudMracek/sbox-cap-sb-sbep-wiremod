using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/ori_satellite.lua (Ori Satellite, Copyright (C) 2010 Madman07): SERVER block.
/// Derives from <see cref="ShieldParent"/> because the shield it carries reads self.Parent.Strength / ShieldColor / DrawBubble (the Lua's duck typing).
/// GAPS: ENT:PhysicsUpdate(phys, deltatime) has no engine caller; the shim's motion controller (<see cref="PhysicsSimulate"/>) drives it;
/// Entity:SetGravity has no engine counterpart; ent:Setup of energy_beam2 is <c>SetupEnergyBeam2</c>; the effect old_propspawn is a Source effect.
/// </summary>
public class OriSatelliteEntity : ShieldParent
{
	/*
		Ori Satellite
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Ori Satellite";
	public string WireDebugName = "Ori Satellite";
	public string Author = "Madman07, Iziraider, Rafael De Jongh";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// ENT.RenderGroup = RENDERGROUP_BOTH   (GAP: RenderGroup is not modelled)
	// ENT.AutomaticFrameAdvance = true

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Engage"] = Sound( "shields/shield_engage.mp3" ),
		["Disengage"] = Sound( "shields/shield_disengage.mp3" ),
		["Shoot"] = Sound( "weapons/ori_beam.wav" ),
	};

	public double Time_;
	public Entity? APC, APCply;
	public double HealthWep, WepPower, StrengthShield;
	public object? WireActive, WireShoot, WireShield;
	public Entity? WireEnt;
	public Vec3? WireVec;
	public Entity? Beam;
	public bool CantDamage;
	public ShadowParams SatellitePhys = new();
	public Ang Angles;
	public Vec3 Position, TouchPosition;
	public bool Touched, Timing, CallThink, Pressed, LowThink;
	public int Seq;
	public Entity? Light, Light2;

	static bool Is1( object? v ) => v is double d ? d == 1 : v is int i && i == 1;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		if ( WireAddon )
		{
			CreateWireInputs( "Fire", "Active", "Shield", "Vector [VECTOR]", "Entity [ENTITY]" );
			CreateWireOutputs( "Shield Status", "Weapon Status", "Health" );
		}

		SetModel( "models/Iziraider/ori_sat/ori_sat.mdl" );

		SetName( "Ori Satellite" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		WantsTouch = true; // ENT:StartTouch of the engine

		var phys = GetPhysicsObject();
		if ( phys!.IsValid() )
		{
			phys.EnableGravity( false );
			phys.SetMass( 200 );
			phys.Wake();
		}
		SetGravity( 0 );
		StartMotionController();

		Time_ = CurTime(); // self.Time

		APC = null;
		APCply = null;

		HealthWep = StarGateCfg.Get<double>( "ori_satellite", "health", 500 ); // StarGate.CFG:Get
		WepPower = 0;
		Shield = null;
		Strength = 100;
		StrengthShield = 100;

		WireActive = null;
		WireShoot = null;
		WireShield = null;
		WireEnt = null;
		WireVec = null;

		Beam = null; // NULL
		CantDamage = false;

		SatellitePhys = new();
		Angles = new Ang( 90, 0, 0 );
		Position = GetPos();
		TouchPosition = GetPos();
		Touched = false;

		Timing = false;
		CallThink = false;
		Pressed = false;
		LowThink = true;

		ShieldColor = new Vec3( 1, 0.6, 0 );
		Seq = LookupSequence( "Spin" );
		ResetSequence( Seq );

		timer.Create( EntIndex() + "Anim", 33, 0, () => { if ( IsValid( this ) ) ResetSequence( Seq ); } );

		Wire_TriggerOutput( this, "Shield Status", StrengthShield );
		Wire_TriggerOutput( this, "Weapon Status", WepPower );
		Wire_TriggerOutput( this, "Health", null ); // MaxHealth is a nil global in the Lua

		var dynlight = ents.Create( "light_dynamic" );
		dynlight.SetPos( LocalToWorld( new Vec3( 0, 0, 67.5 ) ) );
		dynlight.SetKeyValue( "_light", 255 + " " + 85 + " " + 0 + " " + 255 );
		dynlight.SetKeyValue( "style", 0 );
		dynlight.SetKeyValue( "distance", 100 );
		dynlight.SetKeyValue( "brightness", 10 );
		dynlight.SetParent( this );
		dynlight.Spawn();
		Light = dynlight;

		var dynlight2 = ents.Create( "light_dynamic" );
		dynlight2.SetPos( LocalToWorld( new Vec3( 0, 0, -120 ) ) );
		dynlight2.SetKeyValue( "_light", 255 + " " + 85 + " " + 0 + " " + 255 );
		dynlight2.SetKeyValue( "style", 0 );
		dynlight2.SetKeyValue( "distance", 50 );
		dynlight2.SetKeyValue( "brightness", 10 );
		dynlight2.SetParent( this );
		dynlight2.Spawn();
		Light2 = dynlight2;
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_ori_max" ).GetInt();
		if ( ply.GetCount( "CAP_ori" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ori_sat\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ent = ents.Create( "ori_satellite" );
		ent.SetPos( tr.HitPos + new Vec3( 0, 0, 800 ) );
		ent.SetAngles( new Ang( 0, 0, 0 ) );
		ent.Spawn();
		ent.Activate();
		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false ); // Freezes the object in place.
		}

		ply.AddCount( "CAP_ori", ent );
		return ent;
	}

	public Entity SpawnShield()
	{
		var e = ents.Create( "shield" );
		var es = (IShieldEntity)e;
		es.Size = 240;
		e["DrawBubble"] = true; // a field of the shield's table; the shield reads self.Parent.DrawBubble, not its own
		e.SetPos( GetPos() - GetUp() * 50 );
		e.SetAngles( GetAngles() );
		e.SetParent( this );
		e.Spawn();
		e.SetNetworkedVector( "shield_color", ShieldColor );
		e.SetNWBool( "containment", false );
		timer.Simple( 0.1, () =>
		{
			if ( IsValid( e ) )
			{
				es.DrawBubbleEffect();
			}
		} );
		e.SetTrigger( true );
		EmitSound( Sounds["Engage"], 90, math.random( 90, 110 ) );
		return e;
	}

	//-----------------------------------REMOVE----------------------------------

	public void RemoveShield()
	{
		Shield!.Remove();
		Shield = null;
		EmitSound( Sounds["Disengage"], 90, math.random( 90, 110 ) );
	}

	public override void OnRemove()
	{
		if ( timer.Exists( EntIndex() + "Anim" ) ) { timer.Destroy( EntIndex() + "Anim" ); }
		if ( timer.Exists( "CantDamage" + EntIndex() ) ) { timer.Destroy( "CantDamage" + EntIndex() ); }
		if ( IsValid( this ) ) { Remove(); }
		if ( IsValid( Shield ) ) { Shield!.Remove(); }
		if ( IsValid( Light ) )
		{
			Light!.Fire( "TurnOn", "", 0 );
			Light.Remove();
			Light = null;
		}
		if ( IsValid( Light2 ) )
		{
			Light2!.Fire( "TurnOn", "", 0 );
			Light2.Remove();
			Light2 = null;
		}
		StarGate.WireRD.OnRemove( this );
	}

	//-----------------------------------DAMAGE----------------------------------

	public override void Hit( double strength, Vec3 normal, Vec3 pos, double? fireFrequency = null ) { }

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		if ( Shield == null && !CantDamage )
		{
			HealthWep = HealthWep - dmg.GetDamage();

			if ( HealthWep <= 1 )
			{
				var effectdata = new EffectData();
				effectdata.SetOrigin( GetPos() );
				effectdata.SetStart( GetUp() );
				util.Effect( "dirtyxplo", effectdata );
				Remove();
			}
		}
	}

	//-----------------------------------TOUCH, WIRE----------------------------------

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Vector" ) WireVec = value is Vec3 v ? v : null;
		else if ( variable == "Entity" ) WireEnt = value as Entity;
		else if ( variable == "Fire" ) WireShoot = value;
		else if ( variable == "Shield" ) WireShield = value;
		else if ( variable == "Active" ) WireActive = value;
	}

	public override void StartTouch( Entity ent )
	{
		if ( ent != null && ent.IsValid() && ent.IsVehicle() )
		{
			if ( APC != ent )
			{
				var ed = new EffectData();
				ed.SetEntity( ent );
				util.Effect( "old_propspawn", ed, true, true );
			}
			APC = ent;
		}
	}

	//-----------------------------------THINK----------------------------------

	public void LowProrityThink()
	{
		LowThink = false;
		Strength = 100;

		if ( Pressed == true ) timer.Simple( 1, () => { Pressed = false; } );

		Wire_TriggerOutput( this, "Shield Status", StrengthShield );
		Wire_TriggerOutput( this, "Weapon Status", WepPower );
		Wire_TriggerOutput( this, "Health", HealthWep );

		if ( IsValid( APC ) )
		{
			APCply = APC!.GetPassenger( 0 );
			if ( IsValid( APCply ) )
			{
				if ( APCply!.KeyDown( IN_ATTACK2 ) )
				{
					if ( Shield == null && StrengthShield == 100 && Pressed == false ) { Shield = SpawnShield(); Pressed = true; }
					else if ( IsValid( Shield ) && Pressed == false ) { RemoveShield(); Pressed = true; }
				}

				APCply.CrosshairEnable();
				if ( APCply.KeyDown( IN_ATTACK ) && WepPower == 100 )
				{
					Beam = Launch();
					WepPower = 0;
				}
			}
		}
		else if ( Is1( WireActive ) )
		{
			if ( Is1( WireShoot ) && WepPower == 100 )
			{
				Beam = Launch();
				WepPower = 0;
			}

			if ( Is1( WireShield ) )
			{
				if ( Shield == null && StrengthShield == 100 ) { Shield = SpawnShield(); }
			}
			else
			{
				if ( IsValid( Shield ) ) RemoveShield();
			}
		}

		if ( StrengthShield == 0 && Shield != null && Shield.IsValid() ) RemoveShield();

		if ( CurTime() - Time_ > 1 )
		{
			var ShieldTime = StarGateCfg.Get<double>( "ori_satellite", "shield_time", 120 ); // StarGate.CFG:Get
			var WeaponTime = StarGateCfg.Get<double>( "ori_satellite", "recharge_time", 60 );

			Time_ = CurTime();
			WepPower = WepPower + 100 / WeaponTime;
			if ( Shield != null && Shield.IsValid() ) StrengthShield = StrengthShield - 100 / ShieldTime;
			else StrengthShield = StrengthShield + 100 / ShieldTime;
			StrengthShield = math.Clamp( StrengthShield, 0, 100 );
			WepPower = math.Clamp( WepPower, 0, 100 );
		}

		timer.Simple( 0.1, () => { LowThink = true; } );
	}

	public override bool Think()
	{
		if ( !IsValid( this ) ) return false;
		if ( LowThink ) LowProrityThink();
		NextThink( CurTime() );
		return true;
	}

	//-----------------------------------PHYS----------------------------------

	public override void PhysicsSimulate( PhysObj phys, double deltatime ) => PhysicsUpdate( phys, deltatime );

	public void PhysicsUpdate( PhysObj phys, double deltatime )
	{
		if ( !IsValid( this ) ) return;
		Vec3? TargetPos = null;

		if ( IsValid( APC ) )
		{
			APCply = APC!.GetPassenger( 0 );
			if ( IsValid( APCply ) )
			{
				TargetPos = APCply!.GetEyeTrace().HitPos;
			}
		}
		else if ( Is1( WireActive ) )
		{
			if ( IsValid( WireEnt ) )
			{
				TargetPos = WireEnt!.LocalToWorld( WireEnt.OBBCenter() );
			}
			else if ( WireVec != null )
			{
				TargetPos = WireVec;
			}
		}

		var AimVec = new Ang( 0, 0, 0 );

		if ( TargetPos == null ) AimVec = Angles;
		else AimVec = SourceMath.VectorAngles( TargetPos.Value - GetPos() );

		Angles = Angles with { P = AimVec.P, Y = AimVec.Y };

		var Satellite = GetPhysicsObject()!;
		Satellite.Wake();

		SatellitePhys = new ShadowParams
		{
			SecondsToArrive = 1.6,
			MaxAngular = 100,
			MaxAngularDamp = 1000,
			DampFactor = 1,
			Angle = Angles - new Ang( 90, 0, 0 ),
			DeltaTime = deltatime,
		};
		Satellite.ComputeShadowControl( SatellitePhys );

		Satellite.AddVelocity( -1 * GetVelocity() / 10 );
	}

	/// <summary>ENT:PhysicsUpdate(phys): the shim calls the motion controller instead (see <see cref="PhysicsSimulate"/>).</summary>
	public override void PhysicsUpdate( PhysObj phys ) { }

	public Entity Launch()
	{
		var pos = LocalToWorld( new Vec3( 0, 0, -240 ) );

		var ent = ents.Create( "energy_beam2" );
		ent.Owner = this;
		ent.SetPos( pos );
		ent.Spawn();
		ent.Activate();
		ent.SetOwner( this );
		ent.SetupEnergyBeam2( pos, -1 * GetUp(), 400, 1.5, "Ori" ); // ent:Setup(pos, -1*self.Entity:GetUp(), 400, 1.5, "Ori") (GAP, see the shim)

		EmitSound( Sounds["Shoot"], 100, 100 );

		var glow = new EffectData();
		glow.SetEntity( this );
		glow.SetStart( new Vec3( 0, 0, -240 ) );
		glow.SetAngles( new Ang( 240, 200, 120 ) );
		glow.SetScale( 30 );
		glow.SetMagnitude( 1.5 );
		util.Effect( "energy_glow", glow );

		CantDamage = true;
		timer.Create( "CantDamage" + EntIndex(), 5, 1, () => { CantDamage = false; } );
		return ent; // self.Beam = self.Entity:Launch() reads the (nil) return value in the Lua; kept as the entity so Beam stays inspectable
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		if ( IsValid( this ) )
		{
			dupeInfo["EntityID"] = EntIndex();
		}
		if ( IsValid( APC ) )
		{
			dupeInfo["APCID"] = APC;
		}
		if ( WireAddon )
		{
			dupeInfo["WireData"] = WireLib.BuildDupeInfo( this );
		}
		duplicator.StoreEntityModifier( this, "OriDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "OriDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["OriDupeInfo"]!;

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_ori_max" ).GetInt();
			if ( ply!.GetCount( "CAP_ori" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ori_sat\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
		}

		// if dupeInfo.EntityID then self.Entity = CreatedEntities[ dupeInfo.EntityID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)
		if ( dupeInfo.TryGetValue( "APCID", out var apc ) && apc != null )
		{
			APC = apc as Entity;
		}

		if ( Ent.EntityMods != null && dupeInfo.TryGetValue( "WireData", out var wd ) && wd != null )
		{
			var created = (IReadOnlyDictionary<int, Entity>)CreatedEntities!;
			WireLib.ApplyDupeInfo( ply, Ent, (Dictionary<string, object?>)wd, id => created[Convert.ToInt32( id )] );
		}

		Time_ = CurTime();

		WepPower = 0;
		Shield = null;
		Strength = 100;
		StrengthShield = 100;

		Position = GetPos();
		TouchPosition = GetPos();
		Touched = false;

		Timing = false;
		CallThink = false;
		Pressed = false;

		if ( IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "CAP_ori", this );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "ori_satellite", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end   (SERVER)

	/// <summary>The file body at load: scripted_ents.Register of "ori_satellite" (both halves).</summary>
	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_ori_max", "1" ); // convars.lua {"Ori Sattelite", "ori", 1}
		duplicator.RegisterEntityModifier( "OriDupeInfo", ( _, _, _ ) => { } );
		w.Register( "ori_satellite", () => new OriSatelliteEntity(), OriSatelliteEntity.SpawnFunction );
		w.Register( "ori_satellite#cl", () => new OriSatelliteCl() );
	}
}

/// <summary>lua/entities/ori_satellite.lua: CLIENT block.</summary>
public class OriSatelliteCl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then ENT.Category = entity_weapon_cat; ENT.PrintName = entity_ori_satellite end

	public MaterialRef GlowSprite = Material( "effects/multi_purpose_noz" ); //MaterialFromVMT doesn't support changing render mode of sprities! @Mad
	public WireColor Col = new WireColor( 255, 85, 0, 50 );

	public override void Draw()
	{
		DrawModel();
		render.SetMaterial( GlowSprite );
		var endpos = LocalToWorld( new Vec3( 0, 0, 67.5 ) );
		// the filter {LocalPlayer(), self.Entity} is a table in the Lua; the shim's LOSVector takes one entity (GAP, as in Telchak)
		if ( StarGate.LOSVector( EyePos(), endpos, LocalPlayer(), 50 ) )
		{
			render.DrawSprite( endpos, 250, 250, Col );
		}
		endpos = LocalToWorld( new Vec3( 0, 0, -120 ) );
		if ( StarGate.LOSVector( EyePos(), endpos, LocalPlayer(), 50 ) )
		{
			render.DrawSprite( endpos, 250, 250, Col );
		}
	}
}

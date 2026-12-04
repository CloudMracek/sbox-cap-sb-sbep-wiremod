using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/ag_3.lua (AG-3 Satelitte, Copyright (C) 2010 Madman07): SERVER block (the file has no client entity code).</summary>
public class Ag3Entity : Entity
{
	/*
		AG-3 Satelitte
		Copyright (C) 2010 Madman07
	*/

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "AG-3 Satelitte";
	public string WireDebugName = "AG-3 Satelitte";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "";
	public string Contact = "";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	// ENT.RenderGroup = RENDERGROUP_BOTH (GAP: RenderGroup is not modelled)
	public bool AutomaticFrameAdvance = true;

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_weapon_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_ag3");
	// end
	// end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Shoot"] = "weapons/ag3_fire.wav",
	};

	public double Time;
	public Entity? APC;
	public Entity? APCply;
	public double HealthWep;
	public double Power;
	public object? WireActive;
	public object? WireShoot;
	public object? WireEnt;
	public object? WireVec;
	public ShadowParams SatellitePhys = new();
	public Ang Angles_ = new Ang( 90, 0, 0 ); // self.Angles (Entity:GetAngles is the entity's own)
	public Vec3 Position; // self.Position (the field shadows ENT:Position(pos) of the file)
	public Entity? InfoTar;
	public Entity? PlasmaBeam;
	public Vec3 AimPoint;
	public double OrbitAngle;
	public bool FireMainBeam;
	public bool EndFire;
	public bool Canfire;
	public bool Prepared;
	public bool Firing;
	public bool IsMaster;
	public List<Ag3Entity> Satellite = new();
	public Vec3? Killpos;
	public Entity? e;

	static bool Is1( object? v ) => v is not null and not bool && System.Convert.ToDouble( v ) == 1;

	// the Lua indexes self.Satellite[i] 1 based and nil past the end
	Ag3Entity? SatAt( int i ) => i >= 1 && i <= Satellite.Count ? Satellite[i - 1] : null;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		WantsTouch = true; // GAP: the shim raises StartTouch only for entities that ask

		SetName( "AG-3 Satelitte" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.EnableGravity( false );
			phys.Wake();
		}
		SetGravity( 0 );
		StartMotionController();

		Time = CurTime();

		APC = null;
		APCply = null;

		HealthWep = StarGateCfg.Get( "ag_3", "health", 500.0 );
		Power = 0;

		WireActive = null;
		WireShoot = null;
		WireEnt = null;
		WireVec = null;

		SatellitePhys = new ShadowParams();
		Angles_ = new Ang( 90, 0, 0 );
		Position = GetPos();

		InfoTar = null;
		PlasmaBeam = null;

		AimPoint = Position - new Vec3( 0, 0, 250 );
		OrbitAngle = 0;

		FireMainBeam = false;
		EndFire = false;
		Canfire = false;
		Prepared = false;
		Firing = false;
	}

	public bool FindSatellites( Ag3Entity ent )
	{
		var isfirst = true;

		foreach ( var v0 in ents.FindByClass( "ag_3" ) )
		{
			if ( IsValid( v0 ) && v0 != ent && v0 is Ag3Entity v )
			{
				if ( v.Owner == ent.Owner )
				{
					isfirst = false;
					if ( v.IsMaster )
					{

						v.Satellite.Add( ent ); // table.insert(v.Satellite, ent)

						if ( v.Satellite.Count == 1 ) v.SetNetworkedEntity( "Sat1", ent );
						else if ( v.Satellite.Count == 2 ) v.SetNWEntity( "Sat2", ent );
						else if ( v.Satellite.Count == 3 ) v.SetNWEntity( "Sat3", ent );
						else if ( v.Satellite.Count == 4 ) v.SetNWEntity( "Sat4", ent );
						else if ( v.Satellite.Count == 5 ) v.SetNWEntity( "Sat5", ent );
					}
				}
			}
		}

		return isfirst;
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_ag3_max" ).GetInt();
		if ( ply.GetCount( "CAP_ag3" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ag3\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ent = (Ag3Entity)ents.Create( "ag_3" );
		util.PrecacheModel( "models/Madman07/ag_3/ag_3.mdl" );
		ent.SetModel( "models/Madman07/ag_3/ag_3.mdl" );
		ent.SetPos( tr.HitPos + new Vec3( 0, 0, 500 ) );
		ent.Spawn();
		ent.Activate();

		ent.Owner = ply;
		ent.IsMaster = ent.FindSatellites( ent );

		if ( ent.IsMaster )
		{
			ent.Satellite = new List<Ag3Entity>();
			ent.CreateWireInputs( "Fire", "Active", "Vector [VECTOR]", "Entity [ENTITY]" );
			ent.CreateWireOutputs( "Weapon Status", "Health" );
			Wire_TriggerOutput( ent, "Weapon Status", 100 );
		}
		else
		{
			ent.CreateWireOutputs( "Health" );
		}

		Wire_TriggerOutput( ent, "Health", 100 );

		ply.AddCount( "CAP_ag3", ent );
		return ent;
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var PropLimit = GetConVar( "CAP_ag3_max" ).GetInt();
		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "CAP_ag3" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ag3\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_ag3", this );
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	//-----------------------------------REMOVE----------------------------------

	public override void OnRemove()
	{
		if ( IsValid( this ) ) Remove();
		if ( IsValid( e ) ) e!.Remove();
		if ( IsValid( InfoTar ) ) InfoTar!.Remove();
		if ( IsValid( PlasmaBeam ) ) PlasmaBeam!.Remove();
	}

	//-----------------------------------DAMAGE----------------------------------

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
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

	//-----------------------------------TOUCH, WIRE----------------------------------

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Vector" ) WireVec = value;
		else if ( variable == "Entity" ) WireEnt = value;
		else if ( variable == "Fire" ) WireShoot = value;
		else if ( variable == "Active" ) WireActive = value;
	}

	public override void StartTouch( Entity ent )
	{
		if ( IsValid( ent ) && ent.IsVehicle() )
		{
			if ( IsMaster && APC != ent )
			{
				var ed = new EffectData();
				ed.SetEntity( ent );
				util.Effect( "propspawn", ed, true, true );
			}
			APC = ent;
		}
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		Wire_TriggerOutput( this, "Weapon Status", Power );
		Wire_TriggerOutput( this, "Health", HealthWep );

		if ( IsMaster ) Orbit();

		if ( Canfire )
		{
			if ( !Prepared )
			{
				Prepared = true;
				Firing = true;
				Power = 0;
				CreateSmallLasers();
				timer.Simple( 1.7, () => { FireMainBeam = true; } );
				timer.Simple( 3.2, () => { EndFire = true; } );
			}

			if ( Firing ) InfoTar!.SetPos( AimPoint );

			if ( FireMainBeam && IsMaster )
			{
				FireBeam();
				FireMainBeam = false;
			}

			if ( EndFire )
			{
				RemoveSmallLasers();
				FireMainBeam = false;
				EndFire = false;
				Canfire = false;
				Prepared = false;
				Firing = false;
			}

		}
		else
		{
			if ( IsMaster )
			{

				if ( IsValid( APCply ) )
				{

					if ( APCply!.KeyDown( IN_ATTACK ) && ( Firing == false ) && ( Power == 100 ) )
					{
						Canfire = true;
						for ( var i = 1; i <= 5; i++ )
						{
							if ( !IsValid( SatAt( i ) ) ) return false;
							SatAt( i )!.Canfire = true;
						}
					}

				}
				else if ( Is1( WireActive ) )
				{

					if ( Is1( WireShoot ) && ( Firing == false ) && ( Power == 100 ) )
					{
						Canfire = true;
						for ( var i = 1; i <= 5; i++ )
						{
							if ( !IsValid( SatAt( i ) ) ) return false;
							SatAt( i )!.Canfire = true;
						}
					}

				}

				if ( CurTime() - Time > 1 )
				{
					var WeaponTime = StarGateCfg.Get( "ag_3", "recharge_time", 60.0 );
					Time = CurTime();
					Power = Power + 100 / WeaponTime;
					Power = math.Clamp( Power, 0, 100 );
				}

			}
		}

		NextThink( CurTime() + 0.1 );
		return true;
	}

	public void CreateSmallLasers()
	{
		if ( InfoTar == null && PlasmaBeam == null )
		{
			InfoTar = SpawnTarget();
			PlasmaBeam = SpawnBeam();

			var data = GetAttachment( LookupAttachment( "Fire" ) );
			if ( data == null ) throw new LuaError( "attempt to index local 'data' (a nil value)" ); // if (not (data and data.Pos)) then data.Pos = self.Entity:GetPos() + self.Entity:GetForward()*20 end

			util.ScreenShake( GetPos(), 2, 2.5, 8, 700 );

			if ( IsMaster )
			{
				var fx = new EffectData();
				fx.SetEntity( this );
				fx.SetStart( AimPoint );
				util.Effect( "AG3_beams", fx );
			}
		}
	}

	public void FireBeam()
	{
		EmitSound( Sounds["Shoot"], 100, math.random( 98, 102 ) );
		var ent = ents.Create( "energy_beam2" );
		ent.Owner = this;
		ent.SetPos( AimPoint );
		ent.Spawn();
		ent.Activate();
		ent.SetOwner( this );
		ent.SetupEnergyBeam2( AimPoint, GetForward(), 400, 1.5, "AG3" ); // ent:Setup(self.AimPoint, self.Entity:GetForward(), 400, 1.5, "AG3") (GAP, see the shim)
	}

	public void RemoveSmallLasers()
	{
		if ( IsValid( InfoTar ) ) { InfoTar!.Remove(); InfoTar = null; }
		if ( IsValid( PlasmaBeam ) ) { PlasmaBeam!.Remove(); PlasmaBeam = null; }
	}

	public void Orbit()
	{

		Position = GetPos();

		for ( var i = 1; i <= 5; i++ )
		{
			if ( !IsValid( SatAt( i ) ) ) return;
			var sat = SatAt( i )!;
			var z = 275 - sat.Position.Distance( Position + GetForward() * 250 );
			var x = System.Math.Sin( math.rad( i * 72 - 144 + OrbitAngle ) ) * 200;
			var y = System.Math.Cos( math.rad( i * 72 - 144 + OrbitAngle ) ) * 200;

			sat.Position = Position + new Vec3( x, y, z );
			sat.AimPoint = Position + GetForward() * 250;
		}

		OrbitAngle = OrbitAngle + 0.5;
		if ( OrbitAngle == 360 ) OrbitAngle = 0;

	}

	//-----------------------------------PHYS----------------------------------

	// function ENT:Position(pos) self.Position = pos end   (shadowed by the field self.Position set in Initialize, never callable)

	public Entity SpawnTarget()
	{
		var ent = ents.Create( "info_target" );
		ent.SetName( "AG3EndPos" + EntIndex() );
		ent.Spawn();
		ent.Activate();
		ent.SetPos( GetPos() + GetForward() * 50 );
		return ent;
	}

	public Entity SpawnBeam()
	{
		var beam = ents.Create( "env_laser" );
		beam.SetName( "PlasmaBeam" + EntIndex() );
		beam.SetPos( GetPos() + GetForward() * 50 );
		beam.SetAngles( GetAngles() );
		beam.SetOwner( GetOwner() );
		beam.SetVar( "Owner", GetVar( "Owner", null ) );
		beam.SetKeyValue( "width", "15" );
		beam.SetKeyValue( "damage", 0 );
		beam.SetKeyValue( "dissolvetype", "2" );
		beam.Spawn();
		beam.SetParent( this );
		beam.SetTrigger( true );
		return beam;
	}

	/// <summary>The shim drives a motion controller through PhysicsSimulate; the Lua names it ENT:PhysicsUpdate(phys, deltatime).</summary>
	public override void PhysicsSimulate( PhysObj phys, double deltatime ) => PhysicsUpdate( phys, deltatime );

	public void PhysicsUpdate( PhysObj phys, double deltatime )
	{

		Vec3? TargetPos = null;

		if ( IsMaster )
		{
			if ( IsValid( APC ) )
			{

				APCply = APC!.GetPassenger( 0 );
				if ( IsValid( APCply ) )
				{
					APCply!.CrosshairEnable();
					TargetPos = APCply.GetEyeTrace().HitPos;
					Killpos = TargetPos;
				}

			}
			else if ( Is1( WireActive ) )
			{

				if ( WireEnt is Entity we && we.IsValid() )
				{
					TargetPos = we.LocalToWorld( we.OBBCenter() );
				}
				else if ( WireVec is Vec3 wv )
				{
					TargetPos = wv;
				}

			}

		}

		var AimVec = new Ang( 0, 0, 0 );

		if ( TargetPos == null )
		{
			if ( IsMaster )
			{
				AimVec = Angles_;
			}
			else
			{
				AimVec = SourceMath.VectorAngles( AimPoint - GetPos() );
			}
		}
		else
		{
			AimVec = SourceMath.VectorAngles( TargetPos.Value - GetPos() );
			AimPoint = GetPos() + GetForward() * 250;
		}

		Angles_ = Angles_ with { P = math.ApproachAngle( Angles_.P, AimVec.P, 1 ) };
		Angles_ = Angles_ with { Y = math.ApproachAngle( Angles_.Y, AimVec.Y, 1 ) };

		var Sat = GetPhysicsObject();
		Sat!.Wake();

		SatellitePhys = new ShadowParams
		{
			SecondsToArrive = 1,
			MaxAngular = 100,
			MaxAngularDamp = 1000,
			MaxSpeed = 100,
			MaxSpeedDamp = 1000,
			DampFactor = 1,
			Pos = Position,
			Angle = Angles_,
			DeltaTime = deltatime,
		};
		Sat.ComputeShadowControl( SatellitePhys );

	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "ag_3", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_ag3_max", "6" ); // convars.lua {"AG-3 Sattelites", "ag3", 6}
		w.Register( "ag_3", () => new Ag3Entity(), Ag3Entity.SpawnFunction );
	}
}

using System;
using System.Collections.Generic;
using Wire.Cap.Ents;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/sg_vehicle_daedalus/init.lua (BC-304 "Daedalus", Madman07): the SERVER block; shared.lua is SgVehicleDaedalusShared.cs, cl_init.lua is
/// <see cref="SgVehicleDaedalusCl"/>. ENT.Base = "base_anim" (not sg_vehicle_base: it has its own driver, flight and exit code).
/// GAPS: the S&amp;box models carry no attachments, so SpawnRailguns / FireAsgard / FireRocket find no attachment and return as the Lua does when
/// GetAttachment gives nothing; the duplicator is the engine layer's; CPPI only records the owner.
/// </summary>
public partial class SgVehicleDaedalus : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	//########Header########--
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the module is always there)
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua")

	public string Vehicle = "";
	public double MissileMaxVel, TrackTime;
	public bool Fired;
	public List<Entity> Rocket = new();
	public Vec3? RocketTarget;
	public ShadowParams FlightPhys = new();
	public double Forw;
	public Ang Angles;
	public double LastYaw, Hull, KeyRoll, GoUp;
	public Vec3 HoverPos;
	public Vec3? lastpos;
	public bool Active, Pressed;
	public Entity? Driver;
	public List<string> weps = new();
	public int TargetMode;
	public Vec3 Target;
	public bool RailgunTracing, RailgunShoot;
	public List<Entity> Railgun = new();

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		Vehicle = "Daedalus";

		SetModel( "models/Madman07/daedalus/daedalus.mdl" );
		SetName( "BC-304 Daedalus" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		StartMotionController();

		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys.Wake();
			phys.SetMass( 50000 );
		}

		// self.AsgardBeam = {};
		Railgun = new();
		// self.Ring = {};
		// self.RingRing = {};
		// self.Transporter = NULL;
		// self.ZPM = NULL;
		// self.BeamEnt = NULL;

		// self.AsgardBeamEnable = false;
		// self.RailgunEnable = false;
		// self.RocketEnable = false;
		// self.TransporterEnable = false;

		// self.Entity:SpawnAsgardBeams();
		//self.Entity:SpawnRailguns();
		// self.Entity:SpawnRings();
		// self.Entity:SpawnTransporter();
		//self.Entity:SpawnRotor();
		//self.Entity:SpawnLight();

		// if (self.HasRD) then
		// self.Entity:SpawnPower();
		// self.Entity:ConnectPower(self.ZPM);
		// end

		MissileMaxVel = 10000000;
		TrackTime = 1000000;
		Fired = false;
		Rocket = new();
		RocketTarget = null;

		FlightPhys = new ShadowParams
		{
			SecondsToArrive = 1,
			MaxAngular = 10000000,
			MaxAngularDamp = 100000,
			MaxSpeed = 10000000,
			MaxSpeedDamp = 500000,
			DampFactor = 1,
			TeleportDistance = 5000,
		};

		Forw = 0;
		Angles = Angle( 0, 0, 0 );
		LastYaw = GetAngles().Y;
		Hull = 20000;
		KeyRoll = 0;
		HoverPos = GetPos();
		lastpos = null;
		GoUp = 0;

		Active = false;
		Pressed = false;

		Driver = null; // NULL
		weps = new();

		TargetMode = 0;

		SetNetworkedInt( "ViewMode", 0 );

		Target = GetPos();
		RailgunTracing = false;
		RailgunShoot = false;
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		// local PropLimit = GetConVar("ships_daedalus_max"):GetInt()
		// if(ply:GetCount("ships_daedalus")+1 > PropLimit) then
		// ply:ChatPrint("Daedalus class ships limit reached!")
		// return
		// end

		var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
		if ( ply.GetCount( "CAP_ships" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ent = (SgVehicleDaedalus)ents.Create( "sg_vehicle_daedalus" );
		ent.SetPos( ply.GetPos() + Vector( 0, 50, 800 ) );
		ent.Spawn();
		ent.Activate();
		// ent:SetOwner(self.Entity);
		ent.Owner = ply;
		// ent.Owner:SetNetworkedEntity("DaedalusOutside",ent);

		ent.SpawnRailguns( ply );
		ent.SpawnRotor( ply );

		// ply:AddCount("ships_daedalus", ent)
		ply.AddCount( "CAP_ships", ent );
		return ent;
	}

	//-----------------------------------POWER----------------------------------

	// function ENT:ConnectPower(source)   (commented out in the Lua: Dev_Link of the transporter, the railguns and the asgard beams)
	// function ENT:SpawnPower()   (commented out in the Lua: a Zero_Point_Module welded on the ship)

	//-----------------------------------SPAWN ROTORWASH----------------------------------

	public void SpawnRotor( Entity? p )
	{
		Entity? ent = null;
		var SpawnPos = new[]
		{
			LocalToWorld( Vector( 2500, 0, -450 ) ),
			LocalToWorld( Vector( 2000, 0, -450 ) ),
			LocalToWorld( Vector( -500, 1250, -450 ) ),
			LocalToWorld( Vector( -1000, 1250, -450 ) ),
			LocalToWorld( Vector( -1500, 1250, -450 ) ),
			LocalToWorld( Vector( -500, -1250, -450 ) ),
			LocalToWorld( Vector( -1000, -1250, -450 ) ),
			LocalToWorld( Vector( -1500, -1250, -450 ) )
		};

		for ( var i = 1; i <= 8; i++ )
		{
			ent = ents.Create( "env_rotorwash_emitter" );
			ent.SetPos( SpawnPos[i - 1] );
			ent.Spawn();
			ent.Activate();
			ent.SetOwner( this );
			ent.SetParent( this );
			ent.SetKeyValue( "Altitude", "1000" );
			if ( CPPI && IsValid( p ) && ent.CPPISetOwner != null ) ent.CPPISetOwner( p! );
		}
	}

	// function ENT:SpawnLight()   (commented out in the Lua: four env_projectedtexture lights)

	//-----------------------------------SPAWN RAILGUNS----------------------------------

	public void SpawnRailguns( Entity? p )
	{
		var att = new[]
		{
			"TLF",
			"TLM",
			"TLT",
			"TLB",
			"TRF",
			"TRM",
			"TRT",
			"TRB"
		};

		Entity? ent = null;
		var ang = GetAngles();

		for ( var i = 1; i <= 8; i++ )
		{
			var data = GetAttachment( LookupAttachment( att[i - 1] ) );
			if ( data == null ) return; // if not (data and data.Pos) then return end

			var turret = (SgTurretDaedalus)ents.Create( "sg_turret_daedalus" );
			ent = turret;
			ent.SetModel( "models/Madman07/daedalus/turret.mdl" );
			ent.SetPos( data.Pos );
			ent.SetAngles( ang );
			turret.Parent = this;
			ent.Spawn();
			ent.Activate();
			ent.SetOwner( this );
			ent.SetParent( this );
			if ( CPPI && IsValid( p ) && ent.CPPISetOwner != null ) ent.CPPISetOwner( p! );
			var phys = ent.GetPhysicsObject();
			if ( IsValid( phys ) ) { phys.Wake(); }

			Railgun.Add( ent );
		}
	}

	// function ENT:SpawnRailguns()   (the second definition, commented out in the Lua: six ship_railgun on ship_stand.mdl)
	// SpawnAsgardBeams, SpawnTransporter, SpawnRings, OpenLegs   (commented out in the Lua)

	//-----------------------------------FIRE RAILGUN----------------------------------

	public void AimRailgun( Vec3 target )
	{
		foreach ( var v in Railgun )
		{
			if ( IsValid( v ) ) { ((SgTurretDaedalus)v).Aim( target ); }
		}
	}

	public void FireRailgun( Vec3? target = null )
	{
		foreach ( var v in Railgun )
		{
			if ( IsValid( v ) ) { ((SgTurretDaedalus)v).DoShoot(); }
		}
	}

	//-----------------------------------FIRE ASGARD----------------------------------

	public void FireAsgard( Vec3 target )
	{
		var att = new[]
		{
			"ALB",
			"ALF",
			"ALT",
			"ARB",
			"ARF",
			"ART"
		};

		var data = GetAttachment( LookupAttachment( att[math.random( 1, 6 ) - 1] ) );
		if ( data == null ) return; // if not (data and data.Pos) then return end

		var trace = new Trace();
		trace.start = data.Pos + data.Ang.Forward() * 50;
		trace.endpos = target;
		var tr = util.TraceLine( trace );

		if ( tr.Entity == null || tr.Entity != this )
		{
			var ShootDir = (target - data.Pos).GetNormalized();
			var ent = ents.Create( "energy_beam2" );
			ent.Owner = this;
			ent.SetPos( data.Pos );
			ent.Spawn();
			ent.Activate();
			ent.SetOwner( this );
			ent.SetupEnergyBeam2( data.Pos, ShootDir, 1200, 1.5, "Asgard" ); // ent:Setup(data.Pos, ShootDir, 1200, 1.5, "Asgard") (GAP, see the shim)
		}
	}

	//-----------------------------------FIRE ROCKET----------------------------------

	public void FireRocket( int num )
	{
		var Ratt = new[]
		{
			"RR1",
			"RR2",
			"RR3",
			"RR4",
			"RR5",
			"RR6",
			"RR7",
			"RR8"
		};

		var Latt = new[]
		{
			"RL1",
			"RL2",
			"RL3",
			"RL4",
			"RL5",
			"RL6",
			"RL7",
			"RL8"
		};

		Entity? ent = null;

		/*local trace = {}
			trace.start = self.Driver:GetPos();
			trace.endpos = self.Driver:GetAimVector() * 10^14;
			trace.filter = {self.Entity, self.Driver};
		local tr = util.TraceLine( trace );*/

		var data = GetAttachment( LookupAttachment( Ratt[num - 1] ) );
		if ( data == null ) return; // if not (data and data.Pos and data.Ang) then return end

		ent = ents.Create( "302missile" );
		ent["Parent"] = this;
		ent.SetPos( data.Pos - GetUp() * 50 );
		ent.SetAngles( data.Ang );
		ent.Spawn();
		ent.Activate();
		ent.SetVelocity( Vector( 0, 0, 1 ) * MissileMaxVel );
		//ent.Owner = self.Entity;
		ent.SetCollisionGroup( COLLISION_GROUP_PROJECTILE );
		ent.SetOwner( this );
		//ent.Target = tr.HitPos;
		//timer.Simple( 1, function() if (IsValid(ent)) then ent:SetVelocity(ent.Target:GetNormalized()*self.MissileMaxVel); end end)
		//self.Rocket[i] = ent;

		data = GetAttachment( LookupAttachment( Latt[num - 1] ) );
		if ( data == null ) return;

		ent = ents.Create( "302missile" );
		ent["Parent"] = this;
		ent.SetPos( data.Pos - GetUp() * 50 );
		ent.SetAngles( data.Ang );
		ent.Spawn();
		ent.Activate();
		ent.SetVelocity( Vector( 0, 0, 1 ) * MissileMaxVel );
		//ent.Owner = self.Entity;
		ent.SetCollisionGroup( COLLISION_GROUP_PROJECTILE );
		ent.SetOwner( this );
		//timer.Simple( 1, function() HitTarget() end)
		//self.Rocket[i] = ent;
	}

	// function HitTarget()   (commented out in the Lua)

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		// if ((self.Beam == true) and (self.Pressed == false)) then   (commented out in the Lua: the transporter beam)

		if ( Active && IsValid( Driver ) )
		{
			for ( var i = 1; i <= 8; i++ )
			{
				if ( Driver!.KeyDown( Vehicle, i.ToString() ) )
				{
					FireRocket( i );
					break;
				}
			}

			// self:SetNWInt("Hull",math.Round(self.Hull/200)); Shield, Power, Hangar, PowerSource, ShieldStatus, Hyperdrive   (commented out in the Lua)

			if ( Driver!.KeyDown( Vehicle, "EXIT" ) ) { Exit(); return false; }

			if ( Driver.KeyDown( Vehicle, "MODE" ) && Pressed == false )
			{
				if ( TargetMode == 0 ) { TargetMode = 1; }
				else if ( TargetMode == 1 ) { TargetMode = 2; }
				else { TargetMode = 0; }
				Pressed = true;
				SetNWInt( "ViewMode", TargetMode );
			}

			// for i=1,6 do self.Railgun[i]:TriggerInput("Fire",0); self.AsgardBeam[i]:TriggerInput("Fire",0); end   (commented out in the Lua)

			if ( TargetMode == 1 )
			{
				Driver.SetPos( GetPos() - GetUp() * 500 );

				var trace = new Trace();
				trace.start = Driver.GetPos();
				trace.endpos = Driver.GetAimVector() * 1e14; // 10^14
				trace.filter = new List<Entity> { this, Driver };
				var tr = util.TraceLine( trace );

				if ( Driver.KeyDown( Vehicle, "FIRE2" ) ) { FireAsgard( tr.HitPos ); }
				if ( Driver.KeyDown( Vehicle, "FIRE" ) ) { FireRailgun(); }

				AimRailgun( tr.HitPos );

				// self.Entity:FireRailgun(tr.HitPos, left); self.Entity:FireAsgard(tr.HitPos, right); and the rocket block   (commented out in the Lua)
			}
			else if ( TargetMode == 2 )
			{
				Driver.SetPos( GetPos() + GetUp() * 1000 );

				var trace = new Trace();
				trace.start = Driver.GetPos();
				trace.endpos = Driver.GetAimVector() * 1e14; // 10^14
				trace.filter = new List<Entity> { this, Driver };
				var tr = util.TraceLine( trace );

				if ( Driver.KeyDown( Vehicle, "FIRE2" ) ) { FireAsgard( tr.HitPos ); }
				if ( Driver.KeyDown( Vehicle, "FIRE" ) ) { FireRailgun(); }

				AimRailgun( tr.HitPos );
				// the second trace from GetPos()+GetUp()*1000 and the IN_ATTACK / IN_ATTACK2 block   (commented out in the Lua)
			}
			else
			{
				Driver.SetPos( GetPos() );
			}

			if ( Pressed == true ) { timer.Simple( 1, () => { Pressed = false; } ); }
		}

		NextThink( CurTime() + 0.1 );
		return true;
	}

	// concommand.Add("Daedalus_FireRocket", ...)   (inside a /* */ block comment in the Lua)

	//-----------------------------------PHYSIC----------------------------------

	public override void PhysicsSimulate( PhysObj phys, double deltatime )
	{
		if ( Active && IsValid( Driver ) && (TargetMode == 0) )
		{
			var FWD = GetForward();

			double speed = 0;
			double up = 0;
			double acc = 10;

			if ( Driver!.KeyDown( Vehicle, "FWD" ) ) { speed = 2000; }
			else if ( Driver.KeyDown( Vehicle, "BACK" ) ) { speed = -500; }
			if ( Driver.KeyDown( Vehicle, "SPD" ) ) { speed = 3000; acc = 40; }
			Forw = math.Approach( Forw, speed, acc );

			if ( Driver.KeyDown( Vehicle, "UP" ) ) { up = 300; }
			else if ( Driver.KeyDown( Vehicle, "DOWN" ) ) { up = -300; }
			GoUp = math.Approach( GoUp, up, 10 );

			if ( Driver.KeyDown( Vehicle, "FWD" ) || Driver.KeyDown( Vehicle, "BACK" ) || Driver.KeyDown( Vehicle, "SPD" ) )
			{
				var aim = Driver.GetAimVector();
				var ang = aim.Angle();
				Angles = Angles with { P = math.ApproachAngle( Angles.P, ang.P, 0.5 ) };
				Angles = Angles with { Y = math.ApproachAngle( Angles.Y, ang.Y, 0.5 ) };
			}
			else if ( Driver.KeyDown( Vehicle, "LEFT" ) ) { Angles = Angles with { Y = Angles.Y + 0.5 }; }
			else if ( Driver.KeyDown( Vehicle, "RIGHT" ) ) { Angles = Angles with { Y = Angles.Y - 0.5 }; }

			var velocity = GetVelocity();
			if ( up != 0 ) { velocity = velocity with { Z = 0 }; }

			// local Sublight = math.Round(velocity:Length()/19.3); self:SetNWInt("Sublight", ...)   (commented out in the Lua)

			var AerodynamicRoll = GetAngles().Y - LastYaw;
			var max = math.Clamp( (velocity.Length / 40), 0, 60 );
			var oldRoll = Angles.R;
			Angles = Angles with { R = -1 * AerodynamicRoll * max + KeyRoll };
			if ( Angles.R != Angles.R ) { Angles = Angles with { R = oldRoll }; } // fix for nan values what cause despawing/crash.

			LastYaw = GetAngles().Y;
			HoverPos = GetPos();
			FlightPhys.Pos = GetPos() + (FWD * Forw) + Vector( 0, 0, GoUp );
		}
		else
		{
			FlightPhys.Pos = HoverPos;
		}

		FlightPhys.Angle = Angles;
		FlightPhys.DeltaTime = deltatime;

		phys.Wake();
		phys.ComputeShadowControl( FlightPhys );
	}

	//-----------------------------------OTHER----------------------------------

	public override void OnRemove()
	{
		if ( Active ) { Exit(); }
		Remove();
	}

	// function ENT:OnTakeDamage(dmg) and function ENT:Detonate()   (commented out in the Lua)

	//-----------------------------------USE/ENTER----------------------------------

	public override void Use( Entity? ply )
	{
		SetUseType( SIMPLE_USE );
		if ( !Active )
		{
			Active = true;
			Driver = ply;
			Driver!.SetPos( GetPos() );
			//self.Driver:SetScriptedVehicle(self);
			Driver.SetNetworkedEntity( "ScriptedVehicle", this );
			Driver.SetViewEntity( this );
			// Garry broke this function
			/*if(not(game.SinglePlayer())) then
				self.Driver:SetClientsideVehicle(self);
			end*/
			Driver.SetMoveType( MOVETYPE_OBSERVER );
			Driver.DrawViewModel( false );
			Driver.DrawWorldModel( false );
			Driver.Spectate( OBS_MODE_CHASE );
			foreach ( var v in Driver.GetWeapons() )
			{
				weps.Add( v.GetClass() );
			}
			Driver.StripWeapons();
			//self.Driver:SetParent(self.Entity);
			Driver.SetNetworkedEntity( "Daedalus", this );
		}
		NextThink( CurTime() + 0.5 );
	}

	//-----------------------------------EXIT----------------------------------

	public void Exit()
	{
		Active = false;
		if ( !IsValid( Driver ) ) return;
		StarGateKeyBoard.ResetKeys( Driver, Vehicle );
		Driver!.UnSpectate();
		Driver.DrawViewModel( true );
		Driver.DrawWorldModel( true );
		Driver.SetMoveType( MOVETYPE_VPHYSICS );
		Driver.Spawn();
		foreach ( var v in weps )
		{
			Driver.Give( v );
		}
		// if (self.Entity and self.Entity:IsValid()) then self.Driver:SetPos(self.Ring[1]:GetPos()+Vector(0,0,50)); self.Ring[1]:Dial("BC304DOWN"); else ... end   (commented out in the Lua)
		Driver.SetParent( null );
		//self.Driver:SetScriptedVehicle(NULL);
		Driver.SetNetworkedEntity( "ScriptedVehicle", null );
		Driver.SetViewEntity( null );
		// Garry broke this function
		/*if(not(game.SinglePlayer())) then
			self.Driver:SetClientsideVehicle(NULL);
		end*/
		Driver.SetNetworkedEntity( "Daedalus", null );
		Driver = null;
	}

	// concommand.Add("Daedalus_shields" / "Daedalus_asgard" / "Daedalus_railguns" / "Daedalus_rockets" / "Daedalus_beam" / "Daedalus_resetpitch", ...)   (commented out in the Lua)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
			if ( ply!.GetCount( "CAP_ships" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Ent.Remove();
				return;
			}
			ply.AddCount( "CAP_ships", Ent );
		}
		SpawnRailguns( ply );
		SpawnRotor( ply );
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_vehicle_daedalus", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	//################# After teleporting it, fix the angles of a player @aVoN
	public static object? FixAngles( Entity self, Vec3 pos, Ang ang, Vec3 vel, Vec3 old_pos, Ang old_ang, Vec3 old_vel, Ang ang_delta )
	{
		// Move a players view
		var diff = new Ang( 0, ang_delta.Y + 180, 0 );
		if ( self is SgVehicleDaedalus v && IsValid( v.Driver ) )
		{
			v.Driver!.SetEyeAngles( v.Driver.GetAimVector().Angle() + diff );
		}
		return null;
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		ListSet();
		w.Register( "sg_vehicle_daedalus", () => new SgVehicleDaedalus(), SpawnFunction );
		StarGate.Teleport.Add( "sg_vehicle_daedalus", FixAngles );
		SgVehicleDaedalusCl.Load( w );
	}
}

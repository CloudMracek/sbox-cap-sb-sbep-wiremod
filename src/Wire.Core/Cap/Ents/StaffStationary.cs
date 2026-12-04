using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/staff_stationary.lua (Madman07, Rafael De Jongh): the SERVER block and the CLIENT block.</summary>
public class StaffStationaryEntity : Entity
{
	/*
		Stationary Staff Weapon
		Copyright (C) 2010 Madman07
	*/

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Stationary Staff Weapon";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "Kill the Tau'ri!";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled
	public bool AutomaticFrameAdvance = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Shoot"] = "pulse_weapon/staff_weapon.mp3",
		["Open"] = "pulse_weapon/staff_cannon_open.wav",
		["Close"] = "pulse_weapon/staff_cannon_close.wav",
	};

	public Entity? Driver;
	public bool Active;
	public double Pitch, Yaw;
	public bool Anim, Open;
	public double NextFire, Delay;
	/// <summary>self.Color (the field shadows nothing, but Entity has its own colour).</summary>
	public WireColor Color_ = new WireColor( 255, 200, 120, 255 );
	public bool Pressed;
	public Entity? Stand, Turn, Cann;
	public List<string> weps = new();
	public ShadowParams CannPhys = new();
	public Dictionary<Entity, bool>? CannShots;

	//-----------------------------------INITIALISE----------------------------------

	public override void Initialize()
	{

		SetModel( "models/Iziraider/staffweapon/stand.mdl" );

		SetName( "Stationary Staff Weapon" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		StartMotionController();
		SetUseType( SIMPLE_USE );

		Driver = null;
		Active = false;

		Pitch = 15;
		Yaw = 0;

		Anim = false;
		Open = false;

		NextFire = CurTime() + 2;
		Delay = 0.4;
		Color_ = new WireColor( math.random( 230, 255 ), 200, 120, 255 );

		Pressed = false;

		Stand = this;

	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_staffstat_max" ).GetInt();
		if ( ply.GetCount( "CAP_staffstat" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_staff_stat\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360

		var ent = (StaffStationaryEntity)ents.Create( "staff_stationary" );
		ent.SetPos( tr.HitPos );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) { phys!.EnableMotion( false ); phys.SetMass( 50 ); }

		( ent.Turn, ent.Cann ) = ent.SpawnRest( ply );

		ply.AddCount( "CAP_staffstat", ent );
		return ent;
	}

	public (Entity, Entity) SpawnRest( Entity? p )
	{

		var pos = GetPos();
		var ang = GetAngles(); ang = ang with { R = 0 };

		var ent1 = (StaffStationaryPartEntity)ents.Create( "staff_stationary_part" );
		ent1.SetModel( "models/Iziraider/staffweapon/socket.mdl" );
		ent1.SetPos( pos );
		ent1.SetAngles( ang );
		ent1.Base_ = this;
		ent1.Spawn();
		ent1.Activate();
		if ( /* CPPI and */ IsValid( p ) /* and ent1.CPPISetOwner */ ) ent1.CPPISetOwner( p ); // GAP: CPPI only records the owner

		var ent2 = (StaffStationaryPartEntity)ents.Create( "staff_stationary_part" );
		ent2.SetModel( "models/Iziraider/staffweapon/weapon.mdl" );
		ent2.SetPos( pos );
		ent2.SetAngles( ang );
		ent2.Base_ = this;
		ent2.Spawn();
		ent2.Activate();
		if ( IsValid( p ) ) ent2.CPPISetOwner( p );

		constraint.NoCollide( this, ent1, 0, 0 );
		constraint.NoCollide( ent1, ent2, 0, 0 );
		constraint.NoCollide( this, ent2, 0, 0 );

		constraint.Ballsocket( ent1, this, 0, 0, new Vec3( -14, 0, 45 ), 0, 0, 1 );
		constraint.Ballsocket( ent1, this, 0, 0, new Vec3( -24, 0, 65 ), 0, 0, 1 );
		constraint.Ballsocket( ent2, ent1, 0, 0, new Vec3( -16, -20, 49 ), 0, 0, 1 );
		constraint.Ballsocket( ent2, ent1, 0, 0, new Vec3( -16, 20, 49 ), 0, 0, 1 );

		return (ent1, ent2);
	}

	//-----------------------------------DIFFERENT CRAP----------------------------------

	public override void OnRemove()
	{
		if ( Active && IsValid( Driver ) ) Exit();
		if ( IsValid( Stand ) ) Stand!.Remove();
		if ( IsValid( Turn ) ) Turn!.Remove();
		if ( IsValid( Cann ) ) Cann!.Remove();
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{

		if ( !IsValid( Turn ) || !IsValid( Cann ) )
		{
			OnRemove();
			return false;
		}

		if ( Active && IsValid( Driver ) )
		{

			if ( System.Math.Abs( Driver!.GetPos().X - Stand!.GetPos().X ) > 100 ) { Exit(); return false; }
			else if ( System.Math.Abs( Driver.GetPos().Y - Stand.GetPos().Y ) > 100 ) { Exit(); return false; }

			if ( Driver.KeyDown( IN_ATTACK ) && Open && NextFire <= CurTime() ) { FireWeapon(); }
			if ( Driver.KeyDown( IN_ATTACK2 ) && !Pressed )
			{

				Pressed = true;

				if ( Open )
				{
					Open = false;
					var seq = Cann!.LookupSequence( "close" );
					Cann.ResetSequence( seq );
					Cann.EmitSound( Sounds["Close"], 90, math.random( 90, 110 ) );
				}
				else
				{
					Open = true;
					var seq = Cann!.LookupSequence( "open" );
					Cann.ResetSequence( seq );
					Cann.EmitSound( Sounds["Open"], 90, math.random( 90, 110 ) );

					var data = Cann.GetAttachment( Cann.LookupAttachment( "Fire" ) );
					if ( data == null ) return false;

					var fx = new EffectData();
					fx.SetStart( data.Pos );
					fx.SetAngles( new Ang( 255, 200, 120 ) );
					fx.SetRadius( 80 );
					util.Effect( "avon_energy_muzzle", fx, true );

				}

				Anim = true;
				timer.Simple( 0.5, () => { Anim = false; Pressed = false; } );

			}

		}

		if ( Anim )
		{
			NextThink( CurTime() );
			return true;
		}
		else
		{
			NextThink( CurTime() + 0.1 );
			return true;
		}

	}

	//-----------------------------------PHYSIC----------------------------------

	/// <summary>The shim drives a motion controller through PhysicsSimulate; the Lua names it ENT:PhysicsUpdate(phys, deltatime).</summary>
	public override void PhysicsSimulate( PhysObj phys, double deltatime ) => PhysicsUpdate( phys, deltatime );

	public void PhysicsUpdate( PhysObj phys, double deltatime )
	{

		var StandPitch = Stand!.GetAngles().P;
		var StandYaw = Stand.GetAngles().Y;
		var StandRoll = Stand.GetAngles().R;

		if ( Active && IsValid( Driver ) )
		{

			var traceres = util.GetPlayerTrace( Driver! );
			traceres.filter = new List<Entity> { Driver!, Cann!, Turn!, Stand, this };
			var trace = util.TraceLine( traceres );
			var shootpos = Stand.LocalToWorld( new Vec3( -16, 0, 49 ) );

			var ShootAngle = SourceMath.VectorAngles( trace.HitPos - shootpos ) - Stand.GetAngles();
			Pitch = math.Clamp( math.NormalizeAngle( ShootAngle.P ), -45, 10 );
			Yaw = math.Clamp( math.NormalizeAngle( ShootAngle.Y ), -60, 60 );

		}
		else
		{
			Pitch = 15;
		}

		if ( IsValid( Cann ) && IsValid( Cann!.GetPhysicsObject() ) )
		{
			var Cannon = Cann.GetPhysicsObject()!;
			Cannon.Wake();

			CannPhys = new ShadowParams
			{
				SecondsToArrive = 0.01,
				Angle = new Ang( Pitch - StandPitch, Yaw + StandYaw, StandRoll ),
				MaxAngular = 1000000,
				MaxAngularDamp = 100000000,
				DampFactor = 0.8,
				DeltaTime = deltatime,
			};

			if ( double.IsNaN( CannPhys.Angle.P ) || double.IsNaN( CannPhys.Angle.Y ) || double.IsNaN( CannPhys.Angle.R ) )
			{
				CannPhys.Angle = phys.GetAngles(); // prevent nan value and despawn
			}

			Cannon.ComputeShadowControl( CannPhys );
		}

	}

	public override void Use( Entity? ply )
	{
		if ( !Active )
		{
			Driver = ply;
			ply!.DrawWorldModel( false );
			ply.DrawViewModel( false );
			weps = new();
			foreach ( var v in ply.GetWeapons() )
			{
				weps.Add( v.GetClass() );
			}
			ply.StripWeapons();
			Cann!.SetOwner( ply );
			Active = true;
		}
	}

	public void Exit()
	{
		foreach ( var v in weps )
		{
			Driver!.Give( v );
		}
		Driver!.DrawViewModel( true );
		Driver.DrawWorldModel( true );
		Driver = null;
		if ( IsValid( Cann ) )
		{
			Cann!.SetOwner( null );
		}
		Active = false;
	}

	public void FireWeapon()
	{

		CannShots ??= new(); // if (not self.Cann.Shots) then self.Cann.Shots = {} end
		NextFire = CurTime() + Delay;

		Cann!.EmitSound( Sounds["Shoot"], 90, math.random( 90, 110 ) );

		var vel = Cann.GetVelocity();
		var dir = 15000 * Cann.GetForward() + VectorRand() * 0.005;

		var data = Cann.GetAttachment( Cann.LookupAttachment( "Fire" ) );
		if ( data == null ) return;

		var fx = new EffectData();
		fx.SetScale( 1 );
		fx.SetOrigin( data.Pos );
		fx.SetEntity( Cann );
		fx.SetAngles( new Ang( Color_.R, Color_.G, Color_.B ) );
		util.Effect( "energy_muzzle", fx, true, true );

		util.ScreenShake( data.Pos, 2, 2.5, 1, 700 );

		var e = (EnergyPulse)ents.Create( "energy_pulse" );
		e.PrepareBullet( Cann.GetForward(), 1, 12000, 10, new List<Entity> { Cann, Turn!, Stand! } );
		e.SetPos( data.Pos );
		e.SetOwner( this );
		e.Owner = this;
		e.Spawn();
		e.Activate();
		e.SetColor( new WireColor( Color_.R, Color_.G, Color_.B, 255 ) );

		CannShots[e] = true;

	}

	public void ExplodeShots()
	{
		foreach ( var k in new List<Entity>( CannShots!.Keys ) )
		{
			if ( IsValid( k ) )
			{
				k.Touch( null! ); // k:Touch() (GAP: energy_pulse has no ENT:Touch, the engine call reaches nothing)
			}
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		if ( IsValid( Stand ) )
		{
			dupeInfo["StandID"] = Stand!.EntIndex();
		}
		if ( IsValid( Turn ) )
		{
			dupeInfo["TurnID"] = Turn!.EntIndex();
		}
		if ( IsValid( Cann ) )
		{
			dupeInfo["CannID"] = Cann!.EntIndex();
		}
		duplicator.StoreEntityModifier( this, "StaffDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "StaffDupeInfo" , function() end)  see Register

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{

		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["StaffDupeInfo"]!;

		if ( dupeInfo.ContainsKey( "StandID" ) )
		{
			Stand = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["StandID"] );
		}
		if ( dupeInfo.ContainsKey( "TurnID" ) )
		{
			Turn = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["TurnID"] );
		}
		if ( dupeInfo.ContainsKey( "CannID" ) )
		{
			Cann = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["CannID"] );
		}

		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { OnRemove(); return; }

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_staffstat_max" ).GetInt();
			if ( ply!.GetCount( "CAP_staffstat" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_staff_stat\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				OnRemove();
				return;
			}
		}

		Driver = null;
		weps = new();
		Active = false;
		Pitch = 15;
		Yaw = 0;
		Anim = false;
		Open = false;
		NextFire = CurTime() + 2;
		Pressed = false;

		if ( IsValid( ply ) )
		{
			ply!.AddCount( "CAP_staffstat", this );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "staff_stationary", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_staffstat_max", "2" ); // convars.lua {"Staff Stationary", "staffstat", 2}
		duplicator.RegisterEntityModifier( "StaffDupeInfo", ( _, _, _ ) => { } );
		w.Register( "staff_stationary", () => new StaffStationaryEntity(), StaffStationaryEntity.SpawnFunction );
		w.Register( "staff_stationary#cl", () => new StaffStationaryCl() );
	}
}

/// <summary>lua/entities/staff_stationary.lua, the <c>if CLIENT then</c> block.</summary>
public class StaffStationaryCl : Entity
{
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string PrintName = "Stationary Staff Weapon";

	public StaffStationaryCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_weapon_cat" );
			PrintName = SGLanguage.GetMessage( "entity_staff_weapon" );
		}
	}
}

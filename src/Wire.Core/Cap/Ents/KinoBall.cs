using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/kino_ball.lua (Madman07, Rafael De Jongh): the shared half and the SERVER block.</summary>
public class KinoBallEntity : Entity
{
	/*
		Kino Ball
		Copyright (C) 2010 Madman07
	*/

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Kino";
	public string WireDebugName = "Kino";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled
	public bool AutomaticFrameAdvance = true;

	public void SetOn( bool _in_ )
	{
		SetNetworkedBool( "Enabled", _in_ );
	}

	public bool GetOn()
	{
		return GetNetworkedBool( "Enabled", true ); // GetNetworkedVar
	}

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["TurnOn"] = "kino/kino_turn_on.wav",
		["Zoom"] = "kino/kinozoom.wav",
	};

	public PhysObj? Phys;
	public double LastYaw;
	public Vec3 AccSwep;
	/// <summary>self.Acc: the kino dispenser sets it through the entity table (kino.Acc = ...).</summary>
	public Vec3 Acc { get => this["Acc"] is Vec3 v ? v : default; set => this["Acc"] = value; }
	public Ang AnglesSwep;
	public Vec3 Vel;

	public bool KillKino;
	public double CurTel;
	public double KinoHealth;
	public bool RemoveEnt;

	public bool Traveled;
	public bool CanZoom;
	public bool IsControlled;
	public double FOV;

	public Entity? Remote; // set by the kino remote swep
	public Entity? Player; // set by the kino remote swep
	bool physicsUpdateDisabled; // self.PhysicsUpdate = function() end

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Kino" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		util.PrecacheModel( "models/Boba_Fett/kino/kino.mdl" );
		SetModel( "models/Boba_Fett/kino/kino.mdl" );

		Phys = GetPhysicsObject();
		if ( IsValid( Phys ) )
		{
			Phys!.EnableGravity( false );
			Phys.Wake();
		}

		SetGravity( 0 );
		construct.SetPhysProp( null, this, 0, null, GravityToggle: false );

		StartMotionController();
		SetNetworkedEntity( "KinoEnt", this );

		LastYaw = GetAngles().Y;
		AccSwep = this["AccSwep"] is Vec3 a ? a : new Vec3( 0, 0, 0 );
		Acc = this["Acc"] is Vec3 b ? b : new Vec3( 0, 0, 0 );
		AnglesSwep = new Ang( 0, 0, 0 );
		Vel = this["Vel"] is Vec3 c ? c : new Vec3( 0, 0, 0 );

		KillKino = false;
		CurTel = 0;
		KinoHealth = 10;
		RemoveEnt = false;

		Traveled = false;
		CanZoom = true;
		IsControlled = false;
		FOV = 0;
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var ent = ents.Create( "kino_ball" );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		return ent;
	}

	// function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS; end   (GAP: Entity.UpdateTransmitState is not virtual, the engine layer transmits every entity)

	//-----------------------------------TELEPORT----------------------------------

	public static object? FixAngles( Entity self_, Vec3 pos, Ang ang, Vec3 vel, Vec3 old_pos, Ang old_ang, Vec3 old_vel, Ang ang_delta )
	{
		var self = (KinoBallEntity)self_;
		var newphys = self.GetPhysicsObject();

		var kinoang = ang;
		kinoang = kinoang with { P = kinoang.P + ang_delta.P };
		kinoang = kinoang with { Y = kinoang.Y + ang_delta.Y + 180 };
		kinoang = kinoang with { R = kinoang.R + ang_delta.R };

		if ( self.IsControlled ) self.Owner!.SetEyeAngles( kinoang );

		self.LastYaw = kinoang.Y;
		self.AnglesSwep = kinoang;
		self.Vel = vel / 10;
		self.Acc = vel / 10;
		self.AccSwep = vel / 40;

		self.Vel = SourceMath.LerpVector( FrameTime() * 10, self.Vel + vel / 10, new Vec3( 0, 0, 0 ) );
		newphys!.SetVelocity( self.Acc * 10 + self.Vel );
		return null;
	}
	// StarGate.Teleport:Add("kino_ball",ENT.FixAngles);  see Register

	//-----------------------------------REMOVE AND DAMAGE----------------------------------

	public override void OnRemove()
	{
		var ent = this;
		if ( ent != null && ent.IsValid() )
		{
			for ( var i = 0; i <= 4; i++ )
			{
				var effectdata = new EffectData();
				effectdata.SetEntity( ent );
				util.Effect( "entity_remove", effectdata );
			}
			ent.Remove();
			physicsUpdateDisabled = true;
		}
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		KinoHealth = KinoHealth - dmg.GetDamage();
		if ( KinoHealth <= 1 ) PrepareRemove();
	}

	public void PrepareRemove()
	{
		var ent = this;
		if ( ent != null && ent.IsValid() && KillKino == false )
		{
			KillKino = true;
			var phys = ent.GetPhysicsObject();
			phys!.EnableGravity( true );
			phys.EnableDrag( true );
			timer.Simple( 2, () => { RemoveEnt = true; } );
		}
	}

	//-----------------------------------CONTROLL----------------------------------

	public void MoveKino( Vec3? dir = null )
	{
		var ply = Owner;
		if ( !IsValid( ply ) ) return;
		if ( dir == null ) AnglesSwep = ply!.EyeAngles();

		var pos = new Vec3( 0, 0, 0 );

		if ( ply!.KeyDown( IN_FORWARD ) )
		{
			if ( ply.KeyDown( IN_SPEED ) ) pos = pos + GetForward() * 5;
			else pos = pos + GetForward() * 1.5;
		}
		else if ( ply.KeyDown( IN_BACK ) )
		{
			pos = pos - GetForward();
		}

		if ( ply.KeyDown( IN_MOVERIGHT ) ) pos = pos + GetRight();
		else if ( ply.KeyDown( IN_MOVELEFT ) ) pos = pos - GetRight();

		if ( ply.KeyDown( IN_JUMP ) ) pos = pos + GetUp();
		else if ( ply.KeyDown( IN_DUCK ) ) pos = pos - GetUp();

		if ( dir != null ) pos = dir.Value;
		AccSwep = pos * 1.5;
	}

	public void Keys( Entity? ply_ )
	{
		var ply = Owner;

		if ( ply!.KeyPressed( IN_RELOAD ) && CanZoom == true )
		{
			CanZoom = false;
			timer.Simple( 1, () => { CanZoom = true; } );

			EmitSound( Sounds["Zoom"], 150 );

			var fov = ply.GetFOV();
			if ( fov > 74 && fov < 91 ) { FOV = Owner!.GetFOV(); ply.SetFOV( 30, 0.3 ); }
			else ply.SetFOV( FOV, 0.5 );
		}
	}

	public void SwitchedKino( Entity ply )
	{
		EmitSound( Sounds["TurnOn"], 150 );
		var ang = GetAngles();
		ply.SetEyeAngles( ang );
		AnglesSwep = ang;
		LastYaw = ang.Y;
		SetAngles( ang );
	}

	public void ExitKino( Entity? ply )
	{
		if ( IsValid( ply ) )
		{
			if ( ply!.Alive() )
			{
				ply.SetMoveType( MOVETYPE_WALK );
				ply.SetObserverMode( OBS_MODE_NONE );
				ply.Spawn();
				ply.SetFOV( ply["CAP_KINO_FOV"] is double f ? f : 0, 0.3 );
				ply.SetPos( ply["CAP_KINO_StartPos"] is Vec3 sp ? sp : ply.GetPos() + new Vec3( 0, 0, 5 ) ); // whoa it repaired everythin
			}
			ply.SetViewEntity( ply );
			ply.SetNWBool( "KActive", false );
			ply.SetNWEntity( "Kino", null );
		}
		MoveKino( new Vec3( 0, 0, 0 ) );
		IsControlled = false;
		Remote = null;
		Player = null;
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		if ( ( ( !IsValid( Remote ) || !IsValid( Remote!.Owner ) ) && IsValid( Player ) ) || !IsValid( Player ) || !Player!.Alive() )
		{
			ExitKino( Player );
		}
		if ( IsControlled == false ) AccSwep = new Vec3( 0, 0, 0 );
		if ( RemoveEnt == true ) OnRemove();


		if ( IsValid( Phys ) )
		{
			if ( !KillKino )
			{
				Phys!.EnableGravity( false );
			}
		}
		return false;
	}

	//-----------------------------------PHYS----------------------------------

	/// <summary>The shim drives a motion controller through PhysicsSimulate; the Lua names it ENT:PhysicsUpdate(phys, deltatime).</summary>
	public override void PhysicsSimulate( PhysObj phys, double deltatime ) { if ( !physicsUpdateDisabled ) PhysicsUpdate( phys, deltatime ); }

	public void PhysicsUpdate( PhysObj phys, double deltatime )
	{
		if ( !KillKino && FrameTime() > 0 )
		{
			var newphys = GetPhysicsObject();

			Vel = SourceMath.LerpVector( FrameTime() * 10, Vel + GetVelocity() / 10, new Vec3( 0, 0, 0 ) );
			Acc = SourceMath.LerpVector( FrameTime(), Acc, AccSwep * 4 );
			newphys!.SetVelocity( Acc * 10 + Vel );

			var AerodynamicRoll = GetAngles().Y - LastYaw;
			var roll = math.Clamp( -8 * AerodynamicRoll, -40, 40 );
			LastYaw = GetAngles().Y;

			var ang = GetAngles();

			var p = math.AngleDifference( AnglesSwep.P, ang.P );
			var y = math.AngleDifference( AnglesSwep.Y, ang.Y );
			var r = math.AngleDifference( roll, ang.R );

			newphys.AddAngleVelocity( -1 * newphys.GetAngleVelocity() );
			newphys.AddAngleVelocity( new Vec3( r, p, y ) );
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = StarGateCfg.Get( "kino_dispenser", "max_kino", 4.0 );
			if ( ply!.GetCount( "CAP_kino" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_kino\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
		}

		if ( IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "CAP_kino", this );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "kino_ball", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		StarGate.Teleport.Add( "kino_ball", FixAngles );
		// the hook of the SERVER block: second fix if player dead when kino and swep removed
		hook.Add( "PlayerDeath", "CAP.Kino.DeathFix", a =>
		{
			var ply = a.Length > 0 ? a[0] as Entity : null;
			if ( IsValid( ply ) )
			{
				ply!.SetViewEntity( ply );
				ply.SetNWBool( "KActive", false );
				ply.SetNWEntity( "Kino", null );
			}
			return null;
		} );
		w.Register( "kino_ball", () => new KinoBallEntity(), KinoBallEntity.SpawnFunction );
		w.Register( "kino_ball#cl", () => new KinoBallCl() );
	}
}

/// <summary>lua/entities/kino_ball.lua, the <c>if CLIENT then</c> block.</summary>
public class KinoBallCl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("kino_ball", SGLanguage.GetMessage("entity_kino")) end

	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled

	public Dictionary<string, string> Sounds = new()
	{
		["Fly"] = "kino/kino_fly.wav",
	};

	public CSoundPatch? FlySound;
	public bool FlySoundOn;

	public void SetOn( bool _in_ )
	{
		SetNetworkedBool( "Enabled", _in_ );
	}

	public bool GetOn()
	{
		return GetNetworkedBool( "Enabled", true );
	}

	public override void Initialize()
	{
		FlySound = FlySound ?? CreateSound( this, Sounds["Fly"] );
		FlySoundOn = false;
		StartClientsideSound();
	}

	public override void OnRemove()
	{
		FlySound!.Stop();
	}

	public void StartClientsideSound()
	{
		FlySound!.SetSoundLevel( 80 );
		FlySound.PlayEx( 1, 80 );
		FlySoundOn = true;
	}

	public override bool Think()
	{
		var velo = GetVelocity() * 10;
		var pitch = -1 * GetVelocity().Length;
		double doppler = 0;

		var dir = LocalPlayer().GetPos() - GetPos();
		doppler = SourceMath.Dot( velo, dir ) / ( 150 * dir.Length );


		if ( FlySoundOn )
		{
			FlySound!.ChangePitch( math.Clamp( 60 + pitch / 25, 75, 100 ), 0.1 );// + doppler,0);
		}
		return false;
	}
}

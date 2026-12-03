using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>dupeInfo of PreEntityCopy / PostEntityPaste (the "StatRailDupeInfo" entity modifier).</summary>
public sealed class StatRailDupeInfo
{
	public int? StandID, TurnID, CannID;
}

/// <summary>The table CalcView hooks return: view.origin, view.angles.</summary>
public sealed class CalcViewTable
{
	public Vec3 origin;
	public Ang angles;
	/// <summary>view.fov (event_horizon cl_init.lua).</summary>
	public double? fov;
}

/// <summary>
/// lua/entities/stationary_railgun.lua (Stargate Railgun, Copyright (C) 2010 Madman07): one class for shared.lua and the SERVER block.
/// The CLIENT block (Draw, Think, the crosshair and the CalcView hook) is <see cref="StationaryRailgunCl"/>.
/// GAPS: the Turn and Cann props are scripted entities (no engine body, see <see cref="PropPhysics"/>), the ball and socket constraints are
/// recorded relations (see <c>constraint.Ballsocket</c>), the attachments of the models come from ModelAttachments, the ENT:PhysicsUpdate
/// motion controller is driven by <see cref="PhysicsSimulate"/> (the shim's name for it).
/// </summary>
public class StationaryRailgun : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Stationary Railgun";
	public string WireDebugName = "Stationary Railgun";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "Kill the Wraith!";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// ENT.RenderGroup = RENDERGROUP_BOTH; ENT.AutomaticFrameAdvance = true
	public const int RenderGroup = RENDERGROUP_BOTH;
	public bool AutomaticFrameAdvance = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end  (GAP: see Register)
	// AddCSLuaFile()

	public static class Sounds
	{
		public static readonly string Shoot = Sound( "weapons/railgun_shoot.wav" );
		// Move=Sound("railgun/move.wav"),
	}

	public Entity? Driver, Stand, Turn, Cann, Ragdoll;
	public double Pitch, Yaw, Control, Bullets;
	public bool Active, Pressed, CanFire, Reloadb;
	public ShadowParams CannPhys = new();
	public List<string> weps = new();
	public object? WireActive, WireShoot, WireReload, WireEnt, WireVec;
	public Vec3 ShootPos;
	public TraceRes? StargateTrace;

	static bool Is1( object? v ) => v is double d ? d == 1 : v is int i && i == 1;

	//-----------------------------------INITIALISE----------------------------------

	public override void Initialize()
	{
		SetModel( "models/Madman07/railgun/stand.mdl" );

		SetName( "Stationary Railgun" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetUseType( SIMPLE_USE );
		StartMotionController();

		CreateWireInputs( "Fire [NORMAL]", "Active [NORMAL]", "Reload [NORMAL]", "Vector [VECTOR]", "Entity [ENTITY]" );
		CreateWireOutputs( "Ammo" );

		Driver = null;

		Pitch = 15;
		Yaw = 0;
		Control = 0;
		Active = false;
		Pressed = false;
		CanFire = true;

		CannPhys = new();

		Bullets = 1000;
		Reloadb = false;

		weps = new();

		WireActive = null;
		WireShoot = null;
		WireReload = null;
		WireEnt = null;

		SetNetworkedEntity( "Cann", Cann );
		SetNWEntity( "Turn", Turn );
		SetNWEntity( "Stand", Stand );
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_statrail_max" ).GetInt();
		if ( ply.GetCount( "CAP_statrail" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_stat_rail\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() );
		ang = new Ang( 0, Lua.Mod( ang.Y, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = ang.y % 360

		var ent = (StationaryRailgun)ents.Create( "stationary_railgun" );
		ent.SetPos( tr.HitPos );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();
		ent.Stand = ent;

		var phys = ent.Stand.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		( ent.Turn, ent.Cann ) = ent.SpawnRest( ply );
		ent.Owner = ply;

		ply.AddCount( "CAP_statrail", ent );
		return ent;
	}

	public (Entity?, Entity?) SpawnRest( Entity? p )
	{
		var pos = GetPos();
		var ang = GetAngles();

		var ent1 = ents.Create( "prop_physics" );
		util.PrecacheModel( "models/Madman07/railgun/turn.mdl" );
		ent1.SetModel( "models/Madman07/railgun/turn.mdl" );
		ent1.SetPos( pos );
		ent1.SetAngles( ang );
		ent1.Spawn();
		ent1.Activate();
		if ( CPPI && IsValid( p ) ) ent1.CPPISetOwner( p );

		var data = ent1.GetAttachment( ent1.LookupAttachment( "Ball" ) );
		if ( data == null ) { OnRemove(); return (null, null); }

		var ent2 = ents.Create( "prop_physics" );
		util.PrecacheModel( "models/Madman07/railgun/cann.mdl" );
		ent2.SetModel( "models/Madman07/railgun/cann.mdl" );
		ent2.SetPos( data.Pos + ent1.GetRight() * 10.25 );
		ent2.SetAngles( ang + new Ang( 25, 0, 0 ) );
		ent2.Spawn();
		ent2.Activate();
		if ( CPPI && IsValid( p ) ) ent2.CPPISetOwner( p );

		var ballpos = ent1.WorldToLocal( data.Pos );

		constraint.NoCollide( this, ent1, 0, 0 );
		constraint.NoCollide( ent1, ent2, 0, 0 );
		constraint.NoCollide( this, ent2, 0, 0 );

		constraint.Ballsocket( ent1, this, 0, 0, Vector( 0, 0, 20 ), 0, 0, 1 );
		constraint.Ballsocket( ent1, this, 0, 0, Vector( 0, 0, 0 ), 0, 0, 1 );
		constraint.Ballsocket( ent2, ent1, 0, 0, ballpos + Vector( 0, 20, 0 ), 0, 0, 1 );
		constraint.Ballsocket( ent2, ent1, 0, 0, ballpos + Vector( 0, -20, 0 ), 0, 0, 1 );

		return (ent1, ent2);
	}

	//-----------------------------------DIFFERENT CRAP----------------------------------

	public int UpdateTransmitState() => TRANSMIT_ALWAYS;

	public override void OnRemove()
	{
		if ( Active && IsValid( Driver ) ) Exit();
		if ( IsValid( Stand ) ) Stand!.Remove();
		if ( IsValid( Turn ) ) Turn!.Remove();
		if ( IsValid( Cann ) ) Cann!.Remove();
	}

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Vector" ) WireVec = value;
		else if ( variable == "Entity" ) WireEnt = value;
		else if ( variable == "Fire" ) WireShoot = value;
		else if ( variable == "Reload" ) WireReload = value;
		else if ( variable == "Active" ) WireActive = value;
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		if ( !IsValid( Turn ) || !IsValid( Cann ) )
		{
			OnRemove();
			return false;
		}

		SetNWEntity( "Turn", Turn );

		if ( Active && IsValid( Driver ) )
		{
			if ( Driver!.KeyDown( IN_USE ) && !Pressed ) { Exit(); return false; }

			if ( Driver.KeyDown( IN_RELOAD ) && ( Bullets == 0 ) )
			{
				Reloadb = true;
				CanFire = false;
			}
		}
		else
		{
			if ( Is1( WireActive ) )
			{
				if ( Is1( WireReload ) && ( Bullets == 0 ) ) Reloadb = true;
				WireReload = null;
			}
		}

		if ( Reloadb )
		{
			Bullets = Bullets + 25;
			if ( Bullets > 1000 )
			{
				Bullets = 1000;
				Reloadb = false;
				CanFire = true;
			}
		}

		if ( Pressed ) timer.Simple( 1, () => { Pressed = false; } );

		return false;
	}

	//-----------------------------------PHYSIC----------------------------------

	/// <summary>The shim drives a motion controller through PhysicsSimulate; the Lua names it ENT:PhysicsUpdate(phys, deltatime).</summary>
	public override void PhysicsSimulate( PhysObj phys, double deltatime ) => PhysicsUpdate( phys, deltatime );

	public void PhysicsUpdate( PhysObj phys, double deltatime )
	{
		if ( !IsValid( Cann ) ) return;
		var data = Cann!.GetAttachment( Cann.LookupAttachment( "FIRE" ) );
		if ( data == null ) return;

		ShootPos = data.Pos - Cann.GetForward() * 5;

		if ( Active && IsValid( Driver ) )
		{
			if ( Control == 1 )
			{
				var ang = SourceMath.VectorAngles( Driver!.GetAimVector() );
				var angstand = Stand!.GetAngles();
				var a = math.NormalizeAngle( ang.P );
				var b = math.NormalizeAngle( ang.Y );
				var c = -1 * ( a - angstand.P );
				var d = b - angstand.Y;
				var e = math.ApproachAngle( Pitch, c, 0.5 );
				var f = math.ApproachAngle( Yaw, d, 0.5 );
				Pitch = math.Clamp( e, 15, 85 );
				Yaw = math.Clamp( f, -160, 160 );

				if ( Driver.KeyDown( IN_ATTACK ) && CanFire ) Shoot();
			}
			else
			{
				if ( Driver!.KeyDown( IN_MOVELEFT ) ) Yaw = math.Approach( Yaw, 90, 0.5 );
				if ( Driver.KeyDown( IN_MOVERIGHT ) ) Yaw = math.Approach( Yaw, -90, 0.5 );
				if ( Driver.KeyDown( IN_FORWARD ) ) Pitch = math.Approach( Pitch, 85, 0.5 );
				if ( Driver.KeyDown( IN_BACK ) ) Pitch = math.Approach( Pitch, 15, 0.5 );

				if ( Driver.KeyDown( IN_JUMP ) && CanFire ) Shoot();
			}
		}
		else
		{
			if ( Is1( WireActive ) )
			{
				Vec3? TargetPos = null;

				if ( Is1( WireShoot ) && CanFire ) Shoot();

				if ( WireEnt is Entity we && we.IsValid() )
				{
					TargetPos = we.LocalToWorld( we.OBBCenter() );
				}
				else if ( WireVec is Vec3 wv )
				{
					TargetPos = wv;
				}

				if ( TargetPos != null )
				{
					var ShootAngle = SourceMath.VectorAngles( TargetPos.Value - ShootPos ) - Stand!.GetAngles();
					var a = -1 * math.NormalizeAngle( ShootAngle.P );
					var b = math.NormalizeAngle( ShootAngle.Y + 180 );
					var c = math.ApproachAngle( Pitch, a, 0.5 );
					var d = math.ApproachAngle( Yaw, b, 0.5 );
					Pitch = math.Clamp( c, 15, 85 );
					Yaw = math.Clamp( d, 160, -160 ); // always -160 (Min(Max(d,160),-160)), kept as the Lua has it
				}
			}
		}

		if ( IsValid( Cann ) && Entity.IsValid( Cann.GetPhysicsObject() ) )
		{
			var Cannon = Cann.GetPhysicsObject()!;
			Cannon.Wake();

			CannPhys = new ShadowParams
			{
				SecondsToArrive = 0.2,
				Angle = Stand!.GetAngles() + new Ang( Pitch, Yaw, 0 ),
				MaxAngular = 1000000,
				MaxAngularDamp = 100000000,
				DampFactor = 0.8,
				DeltaTime = deltatime,
			};
			Cannon.ComputeShadowControl( CannPhys );
		}
	}

	//-----------------------------------USE, ENTER, EXIT----------------------------------

	public override void Use( Entity? ply )
	{
		if ( !Active && !IsValid( Driver ) && !Pressed ) Enter( ply! );
	}

	public void Enter( Entity ply )
	{
		SetNWEntity( "Cann", Cann );
		SetNWEntity( "Turn", Turn );
		SetNWEntity( "Stand", Stand );

		Active = true;
		//ply:SetScriptedVehicle(self);
		ply.SetNetworkedEntity( "ScriptedVehicle", this );
		ply.SetViewEntity( this );
		// Garry broke this function
		/*if(not(game.SinglePlayer())) then
			ply:SetClientsideVehicle(self);
		end*/
		ply.SetMoveType( MOVETYPE_OBSERVER );
		ply.DrawViewModel( false );
		ply.DrawWorldModel( false );
		ply.Spectate( OBS_MODE_CHASE );
		foreach ( var v in ply.GetWeapons() )
		{
			weps.Add( v.GetClass() );
		}
		ply.StripWeapons();
		Control = 0;
		Driver = ply;
		ply.SetNWBool( "InRailgun", true );
		Pressed = true;

		//self:SpawnRagdoll()
	}

	public void Exit()
	{
		Active = false;
		Driver!.UnSpectate();
		Driver.DrawViewModel( true );
		Driver.DrawWorldModel( true );
		Driver.SetMoveType( MOVETYPE_VPHYSICS );
		Driver.Spawn();
		foreach ( var v in weps )
		{
			Driver.Give( v );
		}
		Driver.SetPos( Stand!.GetPos() - Stand.GetForward() * 100 - Stand.GetRight() * 100 );
		Driver.SetParent();
		//self.Driver:SetScriptedVehicle(NULL);
		Driver.SetNetworkedEntity( "ScriptedVehicle", null );
		Driver.SetViewEntity( null );
		// Garry broke this function
		/*if(not(game.SinglePlayer())) then
			self.Driver:SetClientsideVehicle(NULL);
		end*/
		Driver.SetNWBool( "InRailgun", false );
		Driver = null;
		Pressed = true;
		//if IsValid(self.Ragdoll) then self.Ragdoll:Remove(); end
	}

	//####### Spawn the ragdoll @RononDex
	public void SpawnRagdoll()
	{
		if ( IsValid( this ) )
		{
			var b = Turn!.GetAttachment( Turn.LookupAttachment( "pelvis" ) );
			if ( b == null ) return;

			var e = ents.Create( "prop_ragdoll" );
			e.SetModel( Driver!.GetModel() );
			e.SetPos( b.Pos );
			e.SetAngles( Turn.GetAngles() + new Ang( 0, 180, 0 ) );
			e.Spawn();
			e.Activate();
			e.SetParent( this );
			e.GetPhysicsObject()!.EnableMotion( false );
			constraint.NoCollide( Turn, e, 0, 0 );
			constraint.NoCollide( Cann!, e, 0, 0 );
			constraint.NoCollide( Stand!, e, 0, 0 );
			constraint.Weld( e, Turn, 0, 0, 0, true );
			Ragdoll = e;
			RagdollPose();
		}
	}

	//############## This is what puts the ragdoll into the right pose @RononDex
	public void RagdollPose()
	{
		var a = Turn!.GetAttachment( Turn.LookupAttachment( "head" ) );
		if ( a == null ) return;
		var head = Ragdoll!.GetPhysicsObjectNum( 10 )!;
		//head:EnableMotion(false)
		head.SetPos( a.Pos );

		var b = Turn.GetAttachment( Turn.LookupAttachment( "pelvis" ) );
		if ( b == null ) return;
		var pelvis = Ragdoll.GetPhysicsObjectNum( 0 )!;
		//pelvis:EnableMotion(false)
		pelvis.SetPos( b.Pos );

		var c = Turn.GetAttachment( Turn.LookupAttachment( "chest" ) );
		if ( c == null ) return;
		var chest = Ragdoll.GetPhysicsObjectNum( 1 )!;
		//chest:EnableMotion(false)
		chest.SetPos( c.Pos );

		var d = Turn.GetAttachment( Turn.LookupAttachment( "lefthand" ) );
		if ( d == null ) return;
		var lefthand = Ragdoll.GetPhysicsObjectNum( 5 )!;
		//lefthand:EnableMotion(false)
		lefthand.SetPos( d.Pos );

		var e = Turn.GetAttachment( Turn.LookupAttachment( "righthand" ) );
		if ( e == null ) return;
		var righthand = Ragdoll.GetPhysicsObjectNum( 7 )!;
		//righthand:EnableMotion(false)
		righthand.SetPos( e.Pos );

		var f = Turn.GetAttachment( Turn.LookupAttachment( "leftfoot" ) );
		if ( f == null ) return;
		var leftfoot = Ragdoll.GetPhysicsObjectNum( 13 )!;
		//leftfoot:EnableMotion(false)
		leftfoot.SetPos( f.Pos );

		var g = Turn.GetAttachment( Turn.LookupAttachment( "rightfoot" ) );
		if ( g == null ) return;
		var rightfoot = Ragdoll.GetPhysicsObjectNum( 14 )!;
		//rightfoot:EnableMotion(false)
		rightfoot.SetPos( g.Pos );
	}

	//-----------------------------------SHOOT----------------------------------

	public void Shoot()
	{
		CanFire = false;

		StargateTrace = StarGate.Trace.New( ShootPos, ShootPos - Cann!.GetForward() * Math.Pow( 10, 14 ), (Entity?)null );

		var mat = StargateTrace.MatType;
		var smoke = 1;
		if ( StargateTrace.HitSky || ( mat == MAT_FLESH ) || ( mat == MAT_METAL ) || ( mat == MAT_GLASS ) ) smoke = 0;

		var fx = new EffectData();
		fx.SetStart( ShootPos );
		fx.SetOrigin( StargateTrace.HitPos );
		fx.SetMagnitude( smoke );
		fx.SetRadius( 2 );
		util.Effect( "Bullet_tracer", fx );

		var effectdata = new EffectData();
		effectdata.SetOrigin( ShootPos );
		effectdata.SetAngles( Cann.GetAngles() );
		effectdata.SetScale( 2 );
		util.Effect( "MuzzleEffect", effectdata );

		var damage = StarGateCfg.Get( "stationary_railgun", "damage", 10.0 );

		var bullet = new GameBullet
		{
			Src = ShootPos,
			Attacker = Backing,
			Dir = -1 * Cann.GetForward(),
			Spread = new Vec3( 0.01, 0.01, 0 ),
			Num = 1,
			Damage = damage,
			Force = damage,
			Tracer = 0,
		};

		Cann.FireBullets( bullet );

		Bullets = Bullets - 1;
		EmitSound( Sounds.Shoot, 100, math.random( 98, 102 ) );
		util.ScreenShake( ShootPos, 2, 2.5, 0.5, 800 );

		var rand = math.random( 4, 10 ) / 100.0;
		timer.Simple( rand, () => { CanFire = true; } );

		Wire_TriggerOutput( this, "Ammo", Bullets );
		SetNWInt( "ammo", (int)Bullets );
	}

	//-----------------------------------DUPE INFO----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new StatRailDupeInfo();
		if ( IsValid( Stand ) )
		{
			dupeInfo.StandID = Stand!.EntIndex();
		}
		if ( IsValid( Turn ) )
		{
			dupeInfo.TurnID = Turn!.EntIndex();
		}
		if ( IsValid( Cann ) )
		{
			dupeInfo.CannID = Cann!.EntIndex();
		}
		duplicator.StoreEntityModifier( this, "StatRailDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var dupeInfo = (StatRailDupeInfo)Ent.EntityMods["StatRailDupeInfo"]!;

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_statrail_max" ).GetInt();
			if ( ply!.GetCount( "CAP_statrail" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_stat_rail\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
		}

		var created = (Dictionary<int, Entity>)CreatedEntities!;
		if ( dupeInfo.StandID != null )
		{
			Stand = created.TryGetValue( dupeInfo.StandID.Value, out var s ) ? s : null;
		}
		if ( dupeInfo.TurnID != null )
		{
			Turn = created.TryGetValue( dupeInfo.TurnID.Value, out var t ) ? t : null;
		}
		if ( dupeInfo.CannID != null )
		{
			Cann = created.TryGetValue( dupeInfo.CannID.Value, out var c ) ? c : null;
		}

		Driver = null;
		Pitch = 15;
		Yaw = 0;
		Control = 0;
		Active = false;
		Pressed = false;
		CanFire = true;

		CannPhys = new();

		Bullets = 1000;
		Reloadb = false;

		weps = new();

		if ( IsValid( ply ) )
		{
			ply!.AddCount( "CAP_statrail", this );
		}

		StarGate.WireRDPostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "stationary_railgun", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's (the StatRailDupeInfo modifier above carries the data)

	// end

	/// <summary>
	/// The file body at load: list.Set("CAP.Entity"), scripted_ents.Register of "stationary_railgun" (server and client class), the
	/// "Digital" font, the HUDPaint and CalcView hooks, duplicator.RegisterEntityModifier.
	/// </summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "stationary_railgun", () => new StationaryRailgun(), StationaryRailgun.SpawnFunction );
		list.Set( "CAP.Entity", new StationaryRailgun().PrintName, "stationary_railgun" );
		duplicator.RegisterEntityModifier( "StatRailDupeInfo", ( ply, ent, data ) => { } );
		StationaryRailgunCl.Load( w );
	}
}

/// <summary>
/// lua/entities/stationary_railgun.lua, the <c>if CLIENT then</c> half: the ammo screen, the crosshair and the view of the driver. The engine
/// layer makes one per networked stationary_railgun and calls Draw every frame and Think as the entity thinks.
/// </summary>
public sealed class StationaryRailgunCl : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	public static string Category = "Stargate Carter Addon Pack: Weapons";
	public static string PrintName = "Stationary Railgun";
	// ENT.RenderGroup = RENDERGROUP_BOTH;
	public const int RenderGroup = RENDERGROUP_BOTH;

	public Entity? Stand, Turn, Cann;
	public double Ammo;

	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_weapon_cat" );
		PrintName = SGLanguage.GetMessage( "entity_stat_railgun" );
		// end

		var font = new Dictionary<string, object?>
		{
			["font"] = "quiver",
			["size"] = ScreenScale( 20 ),
			["weight"] = 400.0,
			["antialias"] = true,
			["additive"] = false,
		};
		surface.CreateFont( "Digital", font );

		w.Register( "stationary_railgun#cl", () => new StationaryRailgunCl() );

		hook.Add( "HUDPaint", "HUDPaint", a => { HUDPaint(); return null; } );
		hook.Add( "CalcView", "StatRailGCalcView", a => StatRailGCalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, Convert.ToDouble( a[3] ) ) );
	}

	public override void Initialize()
	{
		var lp = LocalPlayer();
		lp["GUp"] = 150;
		lp["GForw"] = 150;
		lp["View"] = 0;
		Ammo = 1000;
	}

	public override void Draw()
	{
		DrawModel();
		if ( IsValid( Turn ) )
		{
			var data = Turn!.GetAttachment( Turn.LookupAttachment( "ScreenCenter" ) );
			if ( data == null ) return;
			cam.Start3D2D( data.Pos, data.Ang + new Ang( 0, 90, 90 ), 0.05 );
			surface.SetDrawColor( 0, 0, 0, 255 );
			// `col` is a global the Lua never defines (nil): draw.SimpleText then draws in white
			draw.SimpleText( Ammo.ToString(), "Digital", 0, 0, new WireColor( 255, 255, 255, 255 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			cam.End3D2D();
		}
	}

	public override bool Think()
	{
		if ( !IsValid( Stand ) ) Stand = GetNetworkedEntity( "Stand" );
		if ( !IsValid( Turn ) ) Turn = GetNWEntity( "Turn" );
		if ( !IsValid( Cann ) ) Cann = GetNWEntity( "Cann" );
		Ammo = GetNWInt( "ammo", 1000 );
		return false;
	}

	static void HUDPaint()
	{
		if ( LocalPlayer().GetNWBool( "InRailgun" ) )
		{
			var x = ScrW() / 2;
			var y = ScrH() / 2;
			var gap = 5;
			var length = gap + 5;

			surface.SetDrawColor( 255, 255, 255, 255 );
			surface.DrawLine( x - length, y, x - gap, y );
			surface.DrawLine( x + length, y, x + gap, y );
			surface.DrawLine( x, y - length, x, y - gap );
			surface.DrawLine( x, y + length, x, y + gap );
		}
	}

	static CalcViewTable? StatRailGCalcView( Entity Player, Vec3 Origin, Ang Angles, double FieldOfView )
	{
		var view = new CalcViewTable();
		var p = LocalPlayer();
		var self = p.GetNetworkedEntity( "ScriptedVehicle" );

		if ( self != null && self.IsValid() && self.GetClass() == "stationary_railgun" )
		{
			// the entity of the client table is the scripted railgun here (one process)
			Entity? cann, turn, stand;
			if ( self is StationaryRailgun sr ) { cann = sr.Cann; turn = sr.Turn; stand = sr.Stand; }
			else if ( self is StationaryRailgunCl cl ) { cann = cl.Cann; turn = cl.Turn; stand = cl.Stand; }
			else return null;

			if ( !IsValid( cann ) ) return null;
			if ( !IsValid( turn ) ) return null;
			if ( !IsValid( stand ) ) return null;
			var ang = cann!.GetAngles();
			var data = turn!.GetAttachment( turn.LookupAttachment( "head" ) );
			// if(not (data and data.Pos)) then data.Pos = ... end: the Lua indexes the nil data here (it errors); the fallback position is the intent
			var pos = data != null ? data.Pos : stand!.GetPos() + stand.GetUp() * 500;

			view.origin = pos + Vector( 0, 0, 10 );
			view.angles = new Ang( -1 * ang.P, ang.Y + 180, ang.R );
			return view;
		}
		return null;
	}
}

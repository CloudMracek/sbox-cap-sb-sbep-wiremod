using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/horizon.lua (Madman07, Iziraider): the shared part and the SERVER block.</summary>
public class HorizonEntity : Entity
{
	/*
		Horizon Missile
		Copyright (C) 2010 Madman07
	*/

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Horizon Missile";
	public string WireDebugName = "Horizon Missile";
	public string Author = "Madman07, Iziraider";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled
	public bool AutomaticFrameAdvance = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public static readonly Dictionary<string, string> Sounds = new()
	{
		["Release"] = "horizon/horizon_missle_release cap.wav",
		["LaunchSmall"] = "horizon/horizon_missle_smallrockets.wav",
		["Fly"] = "horizon/horizon_missle_fly.wav",
	};

	public static readonly string[] WarHeadPos = { "Rocket01", "Rocket02", "Rocket03", "Rocket04", "Rocket05", "Rocket06", "Rocket07", "Rocket08", "Rocket09", "Rocket10" };

	// the Lua tables are indexed from 1; index 0 of these arrays is unused
	public Entity?[] Missile = new Entity?[11];
	public Dictionary<Entity, bool> Missiles = new();
	public Entity?[] Covers = new Entity?[5];

	public double TrackTime, MissileMaxVel;
	public int MissileCount, MaxMissiles, MissilesFired;
	public object? WireFire, WireRelease, WireEngine;
	public Vec3?[] WireHitPos = new Vec3?[7];
	public bool CanEngine, RemovedCovers, Fired;

	/// <summary>value == 1 of the Lua (a wire number).</summary>
	static bool IsOne( object? v ) => v is double d && d == 1 || v is int n && n == 1 || v is float f && f == 1;

	//-----------------------------------INITIALISE----------------------------------

	public override void Initialize()
	{

		SetModel( "models/Iziraider/Horizon/Horizon.mdl" );

		SetName( "Horizon Missile" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.Wake();
		}

		util.PrecacheModel( "models/Iziraider/Horizon/warhead.mdl" );

		Missile = new Entity?[11];
		Missiles = new();
		Covers = new Entity?[5];
		//self.CoversWeld = {}

		TrackTime = 1000000;
		MissileMaxVel = 1000000000;

		MissileCount = 0;
		MaxMissiles = 4;
		MissilesFired = 0;

		WireFire = null;
		WireRelease = null;
		WireEngine = null;
		WireHitPos = new Vec3?[7];

		CanEngine = true;
		RemovedCovers = false;
		Fired = false;

		SetNetworkedBool( "DrawEngines", false );

		//self.Entity:SpawnCovers()
		//self.Entity:SpawnMissiles()

		if ( WireAddon )
		{
			Inputs = WireLib.CreateInputs( this, new[] { "Fire", "Release Covers", "Engine", "HitPos1 [VECTOR]", "HitPos2 [VECTOR]", "HitPos3 [VECTOR]", "HitPos4 [VECTOR]", "HitPos5 [VECTOR]", "HitPos6 [VECTOR]" } );
		}

	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		// if ( !tr.HitPos ) then return end   (a trace always has a HitPos)

		var PropLimit = GetConVar( "CAP_horizon_max" ).GetInt();
		if ( ply.GetCount( "CAP_horizon" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_horizon\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ent = (HorizonEntity)ents.Create( "horizon" );
		ent.SetPos( tr.HitPos + new Vec3( 0, 0, 80 ) );
		ent.Spawn();
		ent.Activate();
		ent.SetVar( "Owner", ply );

		ent.Owner = ply;

		ent.SpawnCovers();
		ent.SpawnMissiles();

		ply.AddCount( "CAP_horizon", ent );
		return ent;
	}

	public override void PreEntityCopy()
	{

		var Covers_ = new Dictionary<int, int>();
		var Missile_ = new Dictionary<int, int>();
		var dupeInfo = new Dictionary<string, object?> { ["Covers"] = Covers_, ["Missile"] = Missile_ };

		for ( var i = 1; i <= 4; i++ )
		{
			if ( IsValid( Covers[i] ) )
			{
				Covers_[i] = Covers[i]!.EntIndex();
			}
		}

		for ( var i = 1; i <= 10; i++ )
		{
			if ( IsValid( Missile[i] ) )
			{
				Missile_[i] = Missile[i]!.EntIndex();
			}
		}

		duplicator.StoreEntityModifier( this, "HorizonDupe", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );

	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var created = (IReadOnlyDictionary<int, Entity>)CreatedEntities!;
		var dupeInfo = Ent.EntityMods.GetValueOrDefault( "HorizonDupe" ) as Dictionary<string, object?> ?? new Dictionary<string, object?>();

		if ( dupeInfo.TryGetValue( "Covers", out var cv ) && cv is Dictionary<int, int> covers )
		{
			for ( var i = 1; i <= 4; i++ )
			{
				Covers[i] = covers.TryGetValue( i, out var id ) && created.TryGetValue( id, out var e ) ? e : null;
				//self.Covers[i]:SetParent(self.Entity);
				//self.CoversWeld[i] = constraint.Weld(self.Covers[i],self.Entity,0,0,0,true);
			}
		}

		if ( dupeInfo.TryGetValue( "Missile", out var ms ) && ms is Dictionary<int, int> missile )
		{
			for ( var i = 1; i <= 10; i++ )
			{
				Missile[i] = missile.TryGetValue( i, out var id ) && created.TryGetValue( id, out var e ) ? e : null;
				//self.Missile[i]:SetParent(self.Entity);
			}
		}

		if ( StarGate.NotSpawnable( GetClass(), ply ) ) { Remove(); return; }

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_horizon_max" ).GetInt();
			if ( ply!.GetCount( "CAP_horizon" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_horizon\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_horizon", this );
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "horizon", StarGate.CAP_GmodDuplicator, "Data" ) end

	//-----------------------------------MISSILES----------------------------------

	public void SpawnMissiles()
	{

		Entity ent;

		for ( var i = 1; i <= 10; i++ )
		{
			var data = GetAttachment( LookupAttachment( WarHeadPos[i - 1] ) );
			if ( data == null ) return;

			ent = ents.Create( "prop_physics" );
			ent.SetModel( "models/Iziraider/Horizon/warhead.mdl" );
			ent.SetPos( data.Pos );
			ent.Spawn();
			ent.Activate();
			ent.SetOwner( this );
			//ent:SetParent(self.Entity);
			//ent:SetSolid(SOLID_NONE)
			Missile[i] = ent;
			constraint.Weld( ent, this, 0, 0, 0, true );
		}

	}

	public void FireMissile()
	{

		EmitSound( Sounds["LaunchSmall"], 100, math.random( 98, 102 ) );

		Entity ent;
		var decoy = false;

		for ( var i = 1; i <= 10; i++ )
		{
			var data = GetAttachment( LookupAttachment( WarHeadPos[i - 1] ) );
			if ( data == null ) return;

			var pos = new Vec3( 1, 1, 1 );

			if ( i > 6 )
			{
				decoy = true;
				pos = VectorRand() * 10000; pos = pos with { Z = 0 };
			}
			else
			{
				decoy = false;
				if ( WireHitPos[i] != null ) pos = WireHitPos[i]!.Value;
				else { pos = VectorRand() * 10000; pos = pos with { Z = 0 }; }
			}

			Missile[i]!.Remove();

			ent = ents.Create( "horizon_missile" );
			ent["Parent"] = ent;
			ent["Track"] = true;
			ent["Target"] = pos;
			ent["IsDecoy"] = decoy;
			ent.SetPos( data.Pos );
			ent.SetAngles( GetAngles() );
			ent.Spawn();
			ent.Activate();
			ent.SetVelocity( GetForward() * MissileMaxVel );
			ent.Owner = Owner;
			ent.SetCollisionGroup( COLLISION_GROUP_PROJECTILE );
			ent.SetOwner( this );
			MissileCount = MissileCount + 1;
			Missiles[ent] = true;
		}

	}

	//-----------------------------------COVERS----------------------------------

	public void SpawnCovers()
	{

		Entity ent;
		var model = new[] { "models/Iziraider/Horizon/cover1.mdl", "models/Iziraider/Horizon/cover2.mdl", "models/Iziraider/Horizon/cover3.mdl", "models/Iziraider/Horizon/cover4.mdl" };

		for ( var i = 1; i <= 4; i++ )
		{
			ent = ents.Create( "prop_physics" );
			ent.SetModel( model[i - 1] );
			ent.SetPos( GetPos() );
			ent.Spawn();
			ent.Activate();
			ent.SetOwner( this );
			//ent:SetParent(self.Entity);
			Covers[i] = ent;
			//self.CoversWeld[i] = constraint.Weld(ent,self.Entity,0,0,0,true);
			constraint.Weld( ent, this, 0, 0, 0, true );
		}

	}

	public void RemoveCovers()
	{
		EmitSound( Sounds["Release"], 100, math.random( 98, 102 ) );
		for ( var i = 1; i <= 4; i++ )
		{
			var n = i;
			/*if IsValid(self.CoversWeld[i]) then self.CoversWeld[i]:Remove() end */
			if ( IsValid( Covers[i] ) )
			{
				constraint.RemoveAll( Covers[i]! );
				var Cover = Covers[i]!.GetPhysicsObject();
				if ( Cover!.IsValid() ) { Cover.EnableMotion( true ); }
			}
			timer.Simple( 10, () => { if ( IsValid( this ) && IsValid( Covers[n] ) ) Covers[n]!.Remove(); } );
		}
	}

	//-----------------------------------OTHER CRAP----------------------------------

	public override void OnRemove()
	{
		if ( IsValid( this ) ) Remove();
		for ( var i = 1; i <= 4; i++ )
		{
			if ( IsValid( Covers[i] ) ) Covers[i]!.Remove();
		}
		for ( var i = 1; i <= 10; i++ )
		{
			if ( IsValid( Missile[i] ) ) Missile[i]!.Remove();
		}
	}

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Fire" ) WireFire = value;
		else if ( variable == "Release Covers" ) WireRelease = value;
		else if ( variable == "Engine" ) WireEngine = value;
		else if ( variable == "HitPos1" ) WireHitPos[1] = (Vec3?)value;
		else if ( variable == "HitPos2" ) WireHitPos[2] = (Vec3?)value;
		else if ( variable == "HitPos3" ) WireHitPos[3] = (Vec3?)value;
		else if ( variable == "HitPos4" ) WireHitPos[4] = (Vec3?)value;
		else if ( variable == "HitPos5" ) WireHitPos[5] = (Vec3?)value;
		else if ( variable == "HitPos6" ) WireHitPos[6] = (Vec3?)value;
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{

		if ( IsOne( WireEngine ) && CanEngine )
		{
			SetNWBool( "DrawEngines", true );
			EmitSound( Sounds["Fly"], 100, math.random( 98, 102 ) );
			var Missile_ = GetPhysicsObject()!;
			Missile_.Wake();
			var MissPhys = new ShadowParams
			{
				SecondsToArrive = 1,
				Pos = GetPos() + GetForward() * 2000,
				MaxSpeed = 1000000,
				MaxSpeedDamp = 500000,
				DampFactor = 1,
				DeltaTime = 0.5,
			};
			Missile_.ComputeShadowControl( MissPhys );
		}
		else
		{
			SetNWBool( "DrawEngines", false );
			var Missile_ = GetPhysicsObject()!;
			Missile_.Wake();
		}

		if ( IsOne( WireRelease ) && !RemovedCovers )
		{
			RemovedCovers = true;
			RemoveCovers();
		}

		if ( IsOne( WireFire ) && RemovedCovers && !Fired )
		{
			CanEngine = false;
			Fired = true;
			var Missile_ = GetPhysicsObject()!;
			Missile_.Wake();
			Missile_.AddVelocity( GetForward() * -1 * 10000 );
			FireMissile();
			timer.Simple( 10, () => { if ( IsValid( this ) ) OnRemove(); } );
		}

		return false;
	}

	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_horizon_max", "1" ); // convars.lua {"Horizon Platform", "horizon", 1}
		duplicator.RegisterEntityModifier( "HorizonDupe", ( _, _, _ ) => { } );
		w.Register( "horizon", () => new HorizonEntity(), HorizonEntity.SpawnFunction );
		w.Register( "horizon#cl", () => new HorizonCl() );
	}
}

/// <summary>lua/entities/horizon.lua, the <c>if CLIENT then</c> block.</summary>
public class HorizonCl : Entity
{
	public int RenderGroup = RENDERGROUP_BOTH;
	public static readonly string[] EnginePos = { "Engine01", "Engine02", "Engine03" };

	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string PrintName = "Horizon Missile";

	public HorizonCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_weapon_cat" );
			PrintName = SGLanguage.GetMessage( "entity_horizon_missile" );
		}
	}

	public static readonly Dictionary<string, string> Sounds = new()
	{
		["Flyby"] = "weapons/horizon_missle_Flyby.wav",
	};

	public Wire.Gmod.ParticleEmitter FXEmitter = null!;
	public double Created, Last;
	public bool Flying;

	public override void Initialize()
	{
		//self:SetShouldDrawInViewMode( true );
		FXEmitter = new Wire.Gmod.ParticleEmitter( GetPos() );
		Created = CurTime();
		Last = CurTime();
		Flying = false;
	}

	public override void Draw()
	{
		DrawModel();
		if ( Flying ) Effects();
	}

	//################### Think: Play sounds! @aVoN
	public override bool Think()
	{
		Flying = GetNetworkedBool( "DrawEngines", false );
		var time = CurTime();
		// ######################## Flyby-noise and screenshake!
		if ( ( time - Created >= 0.1 ) && time - Last > 0.3 )
		{
			if ( Flying )
			{
				var p = LocalPlayer();
				var pos = GetPos();
				var norm = SourceMath.Normalized( GetVelocity() );
				var dist = p.GetPos() - pos;
				var len = dist.Length;
				var dot_prod = dist.Dot( norm ) / len;
				if ( Math.Abs( dot_prod ) < 0.5 && dot_prod != 0 )
				{
					// Vector math: Get the distance from the player orthogonally to the projectil's velocity vector
					var intensity = Math.Sqrt( 1 - Math.Pow( dot_prod, 2 ) ) * len;
					EmitSound( Sounds["Flyby"], 100 * ( 1 - intensity / 2500 ), math.random( 80, 120 ) );
					Last = time;
				}
			}
		}
		NextThink( time );
		return true;
	}

	static readonly Vec3 UP = new( 0, 0, 25 );
	public void Effects()
	{

		var roll = math.Rand( -90, 90 );
		var velocity = GetForward() * -5;
		var fwd = GetForward();

		for ( var i = 1; i <= 3; i++ )
		{

			var data = GetAttachment( LookupAttachment( EnginePos[i - 1] ) );
			if ( data == null ) return;

			var left = FXEmitter.Add( "sprites/orangecore1", data.Pos );
			left.SetVelocity( velocity );
			left.SetDieTime( 0.1 );
			left.SetStartAlpha( 255 );
			left.SetEndAlpha( 80 );
			left.SetStartSize( 40 );
			left.SetEndSize( 25 );
			left.SetColor( math.Rand( 80, 100 ), math.Rand( 80, 100 ), math.Rand( 240, 255 ) );
			left.SetRoll( roll );

			var right = FXEmitter.Add( "sprites/heatwave", data.Pos );
			right.SetVelocity( velocity );
			right.SetDieTime( 0.1 );
			right.SetStartAlpha( 255 );
			right.SetEndAlpha( 255 );
			right.SetStartSize( 80 );
			right.SetEndSize( 40 );
			right.SetColor( 255, 255, 255 );
			right.SetRoll( roll );

			var particle = FXEmitter.Add( "effects/blood2", data.Pos );
			particle.SetVelocity( velocity - fwd * 500 + UP );
			particle.SetDieTime( 0.5 );
			particle.SetStartAlpha( 50 );
			particle.SetEndAlpha( 0 );
			particle.SetStartSize( 30 );
			particle.SetEndSize( 20 );
			particle.SetColor( 200, 200, 200 );
			particle.SetRoll( roll );

		}

		//self.FXEmitter:Finish();
	}
}

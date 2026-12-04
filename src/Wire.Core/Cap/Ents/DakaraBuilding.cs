using System.Collections.Generic;
using Wire.Cap.Dakara;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/dakara_building.lua (Madman07): SERVER block.</summary>
public class DakaraBuildingEntity : Entity
{
	/*
		Dakara Weapon
		Copyright (C) 2011 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Dakara Weapon";
	public string Author = "Madman07, Rafael De Jongh, Iziraider";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Dakara Weapon";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled
	public bool AutomaticFrameAdvance = true;

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then ENT.Category = SGLanguage.GetMessage("entity_weapon_cat"); ENT.PrintName = SGLanguage.GetMessage("entity_dakara"); end
	// end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)

	// AddCSLuaFile();

	public Dictionary<string, string> Sounds = new()
	{
		["Charge"] = "dakara/dakara_charge.wav",
		["Release"] = "dakara/dakara_release_energy.wav",
		["Loop"] = "tech/background_loop.wav",
	};
	public CSoundPatch? LoopSound;

	public bool NoDissolve_ = true; // ENT.NoDissolve = true; hope it will fix dissapearing dakara thingy

	public bool Anim, OpenMain, OpenSecret, Busy, AlreadyOpened, CanDoAnim;
	public double MaxRadius;
	public List<Entity> ProtectedByTouch = new();
	public List<string> Targets = new();
	public Entity? Control, MainDoor, SecretDoor, MainButton1, MainButton2, SecretButton1, SecretButton2;
	public Entity? Wave;

	public DakaraBuildingEntity() { NoDissolve = true; }

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/Iziraider/dakara/dakara.mdl" );

		SetName( "Dakara Weapon" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Anim = false;
		OpenMain = false;
		OpenSecret = false;
		Busy = false;
		AlreadyOpened = false;
		CanDoAnim = true;
		this["CanDoAnim"] = true;

		MaxRadius = 15000;
		ProtectedByTouch = new();
		WantsTouch = true; // GAP: the shim raises StartTouch only for entities that ask

		//self.Entity:SpawnStuff()

		LoopSound = CreateSound( this, Sounds["Loop"] );
		LoopSound!.Play();
		LoopSound.SetSoundLevel( 140 );
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_dakara_max" ).GetInt();
		if ( ply.GetCount( "CAP_dakara" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dakara\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = (DakaraBuildingEntity)ents.Create( "dakara_building" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos - new Vec3( 0, 0, 15 ) );
		ent.Spawn();
		ent.Activate();

		ent.SetPos( ent.GetPos() - ent.GetForward() * 2000 );

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );

		ent.Owner = ply;
		ply.AddCount( "CAP_dakara", ent );
		ent.SpawnStuff( ply );
		return ent;
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( Control ) )
		{
			dupeInfo["Control"] = Control!.EntIndex();
		}

		if ( IsValid( MainDoor ) )
		{
			dupeInfo["MainDoor"] = MainDoor!.EntIndex();
		}

		if ( IsValid( SecretDoor ) )
		{
			dupeInfo["SecretDoor"] = SecretDoor!.EntIndex();
		}

		if ( IsValid( MainButton1 ) )
		{
			dupeInfo["MainButton1"] = MainButton1!.EntIndex();
		}

		if ( IsValid( MainButton2 ) )
		{
			dupeInfo["MainButton2"] = MainButton2!.EntIndex();
		}

		if ( IsValid( SecretButton1 ) )
		{
			dupeInfo["SecretButton1"] = SecretButton1!.EntIndex();
		}

		if ( IsValid( SecretButton2 ) )
		{
			dupeInfo["SecretButton2"] = SecretButton2!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "DakaraDupe", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = Ent.EntityMods.TryGetValue( "DakaraDupe", out var di ) && di is Dictionary<string, object?> d ? d : new Dictionary<string, object?>();

		if ( dupeInfo.ContainsKey( "Control" ) )
		{
			Control = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["Control"] );
			Control!["Parent"] = this;
		}

		if ( dupeInfo.ContainsKey( "MainDoor" ) )
		{
			MainDoor = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["MainDoor"] );
			MainDoor!["Type"] = 1.0;
			MainDoor["Parent"] = this;
		}

		if ( dupeInfo.ContainsKey( "SecretDoor" ) )
		{
			SecretDoor = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["SecretDoor"] );
			SecretDoor!["Type"] = 2.0;
			SecretDoor["Parent"] = this;
		}

		if ( dupeInfo.ContainsKey( "MainButton1" ) )
		{
			MainButton1 = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["MainButton1"] );
			MainButton1!["Parent"] = this;
			MainButton1["Type"] = 1.0;
		}

		if ( dupeInfo.ContainsKey( "MainButton2" ) )
		{
			MainButton2 = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["MainButton2"] );
			MainButton2!["Parent"] = this;
			MainButton2["Type"] = 1.0;
		}

		if ( dupeInfo.ContainsKey( "SecretButton1" ) )
		{
			SecretButton1 = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["SecretButton1"] );
			SecretButton1!["Parent"] = this;
			SecretButton1["Type"] = 2.0;
		}

		if ( dupeInfo.ContainsKey( "SecretButton2" ) )
		{
			SecretButton2 = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["SecretButton2"] );
			SecretButton2!["Parent"] = this;
			SecretButton2["Type"] = 2.0;
		}

		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		var PropLimit = GetConVar( "CAP_dakara_max" ).GetInt();
		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "CAP_dakara" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dakara\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_dakara", this );
		}

		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "dakara_building", StarGate.CAP_GmodDuplicator, "Data" ) end

	public void SpawnStuff( Entity? p )
	{
		var ang = GetAngles();

		var ent = ents.Create( "ancient_control_panel" );
		ent.SetAngles( ang );
		ent.SetPos( LocalToWorld( new Vec3( 70, 0, 240 ) ) );
		ent["Parent"] = this;
		ent.Spawn();
		ent.Activate();
		if ( /* CPPI and */ IsValid( p ) /* and ent.CPPISetOwner */ ) ent.CPPISetOwner( p ); // GAP: CPPI only records the owner
		constraint.Weld( this, ent, 0, 0, 0, true );
		Control = ent;

		ent = ents.Create( "dakara_door" );
		ent.SetAngles( ang );
		ent.SetPos( GetPos() );
		ent.SetModel( "models/Iziraider/dakara/door_main.mdl" );
		ent.Spawn();
		ent.Activate();
		ent["Parent"] = this;
		ent["Type"] = 1.0;
		if ( IsValid( p ) ) ent.CPPISetOwner( p );
		constraint.Weld( this, ent, 0, 0, 0, true );
		MainDoor = ent;

		ent = ents.Create( "dakara_door" );
		ent.SetAngles( ang );
		ent.SetPos( GetPos() );
		ent.SetModel( "models/Iziraider/dakara/door_secret.mdl" );
		ent.Spawn();
		ent.Activate();
		ent["Parent"] = this;
		ent["Type"] = 2.0;
		if ( IsValid( p ) ) ent.CPPISetOwner( p );
		constraint.Weld( this, ent, 0, 0, 0, true );
		SecretDoor = ent;

		util.PrecacheModel( "models/beer/wiremod/numpad.mdl" );

		ent = ents.Create( "dakara_button" );
		ent.SetAngles( ang + new Ang( 90, -270, 180 ) );
		ent.SetPos( LocalToWorld( new Vec3( 608, 105, 277 ) ) );
		ent["Parent"] = this;
		ent["Type"] = 1.0;
		ent.Spawn();
		ent.Activate();
		if ( IsValid( p ) ) ent.CPPISetOwner( p );
		constraint.Weld( this, ent, 0, 0, 0, true );
		MainButton1 = ent;

		ent = ents.Create( "dakara_button" );
		ent.SetAngles( ang + new Ang( 90, -180, 180 ) );
		ent.SetPos( LocalToWorld( new Vec3( 550, 330, 277 ) ) );
		ent["Parent"] = this;
		ent["Type"] = 2.0;
		ent.Spawn();
		ent.Activate();
		if ( IsValid( p ) ) ent.CPPISetOwner( p );
		constraint.Weld( this, ent, 0, 0, 0, true );
		SecretButton2 = ent;

		ent = ents.Create( "dakara_button" );
		ent.SetAngles( ang + new Ang( 90, 50, 180 ) );
		ent.SetPos( LocalToWorld( new Vec3( -75, 125, 231 ) ) );
		ent["Parent"] = this;
		ent["Type"] = 2.0;
		ent.Spawn();
		ent.Activate();
		if ( IsValid( p ) ) ent.CPPISetOwner( p );
		constraint.Weld( this, ent, 0, 0, 0, true );
		SecretButton1 = ent;

		ent = ents.Create( "dakara_button" );
		ent.SetAngles( ang + new Ang( 90, 0, 180 ) );
		ent.SetPos( LocalToWorld( new Vec3( 514, -158, 277 ) ) );
		ent["Parent"] = this;
		ent["Type"] = 1.0;
		ent.Spawn();
		ent.Activate();
		if ( IsValid( p ) ) ent.CPPISetOwner( p );
		constraint.Weld( this, ent, 0, 0, 0, true );
		MainButton2 = ent;
	}

	//-----------------------------------OTHER CRAP----------------------------------

	public override void OnRemove()
	{
		if ( LoopSound != null )
		{
			LoopSound.Stop();
			LoopSound = null;
		}
		if ( IsValid( Control ) ) Control!.Remove();
		if ( IsValid( MainDoor ) ) MainDoor!.Remove();
		if ( IsValid( SecretDoor ) ) SecretDoor!.Remove();
		if ( IsValid( MainButton1 ) ) MainButton1!.Remove();
		if ( IsValid( MainButton2 ) ) MainButton2!.Remove();
		if ( IsValid( SecretButton1 ) ) SecretButton1!.Remove();
		if ( IsValid( SecretButton2 ) ) SecretButton2!.Remove();
	}

	public override bool Think()
	{
		if ( !IsValid( this ) ) return false;
		var e = ents.FindInSphere( GetPos() + new Vec3( 0, 0, 1000 ), 1000 );
		foreach ( var v in e )
		{
			if ( v.IsPlayer() && v.GetMoveType() == MOVETYPE_NOCLIP )
			{
				v.SetMoveType( MOVETYPE_WALK );
			}
		}
		NextThink( CurTime() );
		return true;
	}

	//########## Run the anim that's set in the arguements @RononDex
	public void Anims( Entity e, string anim, double delay, bool nosound, string? sound = null )
	{
		if ( e["CanDoAnim"] is true )
		{
			NextThink( CurTime() );
			e["CanDoAnim"] = false;
			if ( !nosound ) //Set false to allow sound
			{
				e.EmitSound( sound!, 100, 100 ); //create sound as a string in the arguements
			}
			e.SetPlaybackRate( 1 );
			e.ResetSequence( e.LookupSequence( anim ) ); // play the sequence
			timer.Create( anim + e.EntIndex(), delay, 1, () => //How long until we can do the anim again?
			{
				e["CanDoAnim"] = true;
			} );
		}
	}

	public override void StartTouch( Entity ent )
	{
		if ( IsValid( ent ) )
		{
			if ( !ProtectedByTouch.Contains( ent ) ) ProtectedByTouch.Add( ent );
		}
	}

	public override void EndTouch( Entity ent )
	{
		if ( IsValid( ent ) )
		{
			var new_t = new List<Entity>();
			foreach ( var v in ProtectedByTouch )
			{
				if ( v != ent )
				{
					new_t.Add( v );
				}
			}
			ProtectedByTouch = new_t;
		}
	}

	public void PrepareWeapon( double power, double d_ply, double d_prp, double d_veh, double d_rep, double d_npc )
	{
		util.ScreenShake( GetPos(), 4, 4.5, 20, 1500 );
		Anims( this, "open", 10, false, "dakara/dakara_charge.wav" );

		timer.Create( "DoWeaponClose" + EntIndex(), 12, 1, () =>
		{
			if ( IsValid( this ) )
			{
				util.ScreenShake( GetPos(), 4, 4.5, 20, 1500 );
				Anims( this, "close", 10, true );
			}
		} );

		Targets = new();
		if ( d_ply == 1 ) Targets.Add( "player" );
		if ( d_prp == 1 ) Targets.Add( "prop" );
		if ( d_veh == 1 ) Targets.Add( "vehicle" );
		if ( d_rep == 1 ) Targets.Add( "replicator" );
		if ( d_npc == 1 ) Targets.Add( "npc" );

		MaxRadius = 15000 + power * 1000;

		timer.Create( "CreateWave" + EntIndex(), 8, 1, () => { if ( IsValid( this ) ) CreateWave(); } );
		timer.Create( "CreateEffect" + EntIndex(), 1, 1, () => { if ( IsValid( this ) ) SpawnChargingEffect(); } );
	}

	public void SpawnChargingEffect()
	{
		//Should stop this effect from not showing sometimes.
		timer.Simple( 0.1, () =>
		{
			var effectInfo = new EffectData();
			effectInfo.SetEntity( this );
			effectInfo.SetMagnitude( 10 );
			effectInfo.SetScale( 10 );
			util.Effect( "dakara_charging", effectInfo );
		} );
	}

	public void CreateWave()
	{
		var immuneEnts = ProtectedByTouch; // immuneEnts = self.ProtectedByTouch (the same table, so the inserts below reach it too)
		foreach ( var x in new[] { this, Control, MainDoor, SecretDoor, MainButton1, MainButton2, SecretButton1, SecretButton2 } )
		{
			if ( x != null ) immuneEnts.Add( x ); // table.insert(t, nil) adds nothing
		}

		var wave = (DakaraWave)ents.Create( "dakara_wave" );
		Wave = wave;
		wave.Setup( GetPos() + new Vec3( 0, 0, 2300 ), immuneEnts, Targets, true, MaxRadius );
		wave.Spawn();
		wave.Activate();
		EmitSound( Sounds["Release"], 100, math.random( 98, 102 ) );
	}

	public StargateBase? FindGate()
	{
		StargateBase? gate = null;
		double dist = 10000;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( v is StargateBase sg && sg.IsStargate && v.GetClass() != "stargate_supergate" && v.GetClass() != "stargate_orlin" && v.GetClass() != "stargate_universe" && !sg.GateGalaxy )
			{
				var sg_dist = ( pos - v.GetPos() ).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gate = sg;
				}
			}
		}
		return gate;
	}

	public List<StargateBase> FindAllGate()
	{
		var gate = new List<StargateBase>();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( v is StargateBase sg && sg.IsStargate && v.GetClass() != "stargate_supergate" && v.GetClass() != "stargate_orlin" && v != this["DialGate"] && v.GetClass() != "stargate_universe" && !sg.GateGalaxy )
			{
				gate.Add( sg );
				v["Target"] = v;
			}
		}
		return gate;
	}

	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_dakara_max", "1" ); // convars.lua {"Dakara Device", "dakara", 1}
		w.Register( "dakara_building", () => new DakaraBuildingEntity(), DakaraBuildingEntity.SpawnFunction );
	}
}

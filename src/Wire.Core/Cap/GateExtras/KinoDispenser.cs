using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.GateExtras;

/// <summary>lua/entities/kino_dispenser.lua (Madman07): the dispenser of the kino balls, SERVER and CLIENT blocks.</summary>
public class KinoDispenserEntity : Entity
{
	/*
		Kino Dispenser
		Copyright (C) 2010 Madman07
	*/

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Kino Dispenser";
	public string WireDebugName = "Kino Dispenser";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public const int RenderGroup = RENDERGROUP_BOTH;
	public bool AutomaticFrameAdvance = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see GateExtrasClasses.Register)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Tick"] = "kino/kino_mode1.wav",
	};

	public bool CanSpawn;
	public double MaxKino;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/Iziraider/kinodispenser/kinodispenser.mdl" );

		SetName( "Kino Dispenser" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		CanSpawn = true;
		util.PrecacheModel( "models/Boba_Fett/kino/kino.mdl" );

		MaxKino = StarGateCfg.Get( "kino_dispenser", "max_kino", 4.0 );
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_dispenser_max" ).GetInt();
		if ( ply.GetCount( "CAP_dispenser" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_kino_dis\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "kino_dispenser" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		ply.AddCount( "CAP_dispenser", ent );
		return ent;
	}

	//-----------------------------------USE----------------------------------

	public override void Use( Entity? ply )
	{
		if ( CanSpawn == true )
		{
			if ( FindKino( ply ) ) return;
			CanSpawn = false;

			var kino = ents.Create( "kino_ball" );
			kino.SetModel( "models/Boba_Fett/kino/kino.mdl" );
			kino.SetPos( GetPos() + GetUp() * 52 );
			kino.SetAngles( GetAngles() );
			kino.Spawn();
			kino.Activate();
			if ( IsValid( ply ) )
			{
				ply!.AddCount( "CAP_kino", kino );
			}

			//kino:EmitSound(self.Sounds.Tick,100,100);

			kino.Owner = ply;
			kino["Acc"] = GetForward() * 5 + GetUp() * 2 + VectorRand();

			ply!.Give( "kinoremote" );
			ply.SelectWeapon( "kinoremote" );

			timer.Simple( 5, () => { CanSpawn = true; } );
		}
	}

	//-----------------------------------FIND STUFF----------------------------------

	public bool FindKino( Entity? ply )
	{
		var number = 0;

		foreach ( var v in ents.FindByClass( "kino_ball*" ) )
		{
			if ( v.Owner == ply )
			{
				number = number + 1;
			}
		}

		if ( number < MaxKino ) return false;
		else return true;
	}

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		duplicator.StoreEntityModifier( this, "DispDupeInfo", dupeInfo );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_dispenser_max" ).GetInt();
			if ( ply!.GetCount( "CAP_dispenser" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_kino_dis\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
		}

		var dupeInfo = Ent.EntityMods["DispDupeInfo"] as Dictionary<string, object?>;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)

		CanSpawn = true;

		if ( IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "CAP_dispenser", this );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "kino_dispenser", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_main_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_kino_dis");
	// end
	// end

	/// <summary>The file body at load: scripted_ents.Register of "kino_dispenser", the convar of its limit and the language strings.</summary>
	public static void Register( GmodWorld w ) => w.Register( "kino_dispenser", () => new KinoDispenserEntity(), KinoDispenserEntity.SpawnFunction );
}

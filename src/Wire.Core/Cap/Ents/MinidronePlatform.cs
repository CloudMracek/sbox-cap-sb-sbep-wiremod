using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/minidrone_platform.lua (Madman07, aVoN, RononDex, Rafael De Jongh): SERVER and CLIENT blocks.</summary>
public class MinidronePlatformEntity : Entity
{
	/*
		Minidrone Platform
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Minidrone Platform";
	public string Author = "aVoN, RononDex, Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Minidrone Platform";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	public Dictionary<string, string> Sounds = new()
	{
		["Enable"] = "weapons/minidrone_turnon.wav",
	};

	public double LastFire;
	public Vec3 Target;
	public bool SoundPlayed;
	public bool HaveCore;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Minidrone Platform" );
		SetModel( "models/Madman07/minidrone_platform/platform.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		LastFire = CurTime();
		Target = new Vec3( 0, 0, 0 );
		SoundPlayed = false;
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_minidrone_max" ).GetInt();
		if ( ply.GetCount( "CAP_minidrone" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_minidrone\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "minidrone_platform" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		ply.AddCount( "CAO_minidrone", ent );
		return ent;
	}

	//-----------------------------------USE----------------------------------

	public override void Use( Entity? ply )
	{
		if ( Owner == ply )
		{
			ply!["MiniDronePlatform"] = this;
			ply.SetNetworkedEntity( "DronePlatform", this );
			ply.Give( "minidrone_key" );
			ply.SelectWeapon( "minidrone_key" );
		}
	}

	public override bool Think()
	{
		var pos = GetPos();
		var shouldlight = false;
		foreach ( var v in player.GetAll() )
		{
			if ( Lua.Truthy( v["CanMinidroneControll"] ) && v["MiniDronePlatform"] == this )
			{
				if ( ( pos - v.GetPos() ).Length < 500 )
				{
					shouldlight = true;
				}
			}
		}

		if ( shouldlight )
		{
			if ( !SoundPlayed )
			{
				SoundPlayed = true;
				EmitSound( Sounds["Enable"], 100, math.random( 98, 102 ) );
			}
			SetSkin( 1 );
		}
		else
		{
			SoundPlayed = false;
			SetSkin( 0 );
		}
		return false;
	}

	//-----------------------------------OTHER CRAP----------------------------------

	public void FireDrones( Entity ply )
	{
		var aimvector = new Vec3( 0, 0, 1 );
		var multiply = 10;

		var data = GetAttachment( LookupAttachment( "Fire" ) );
		if ( data == null ) return;

		var e = ents.Create( "mini_drone" );
		e.SetPos( data.Pos );
		e.SetAngles( new Ang( -90, 0, 0 ) );
		e["Ply"] = ply;
		e.Spawn();
		e.SetVelocity( aimvector * 800 + VectorRand() * multiply ); // Velocity and "randomness"
		e.SetOwner( this );

		//self:EmitSound(self.Sounds.Shot[math.random(1,#self.Sounds.Shot)],90,math.random(97,103));
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( HaveCore ) return; // dupe it by clicking on apple core u dumb

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		duplicator.StoreEntityModifier( this, "MiniDroneDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "MiniDroneDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var dupeInfo = Ent.EntityMods["MiniDroneDupeInfo"] as Dictionary<string, object?>;

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_minidrone_max" ).GetInt();
			if ( ply!.GetCount( "CAP_minidrone" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_minidrone\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
		}

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)

		if ( IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "CAP_minidrone", this );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "minidrone_platform", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_weapon_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_minidrone");
	// end
	// end

	public static void Register( GmodWorld w ) => w.Register( "minidrone_platform", () => new MinidronePlatformEntity(), MinidronePlatformEntity.SpawnFunction );
}

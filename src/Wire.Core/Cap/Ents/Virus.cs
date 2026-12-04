using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/virus.lua (Llapp, Rafael De Jongh, Assassin21): the gate virus, SERVER and CLIENT blocks.</summary>
public class VirusEntity : Entity
{
	/*
		Gate Virus
		Copyright (C) 2011 Llapp
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end   (the shim Entity carries it)
	// ENT.Type = "anim"; ENT.Base = "base_gmodentity"
	public string PrintName = "Virus";
	public string Author = "Llapp, Rafael De Jongh, Assassin21";
	public string Contact = "";
	public string Purpose = "";
	public string Instructions = "";
	public string Category = "Stargate Carter Addon Pack";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see GateExtrasClasses.Register)

	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Cloak"] = "stargate/cloak/shield_cloaking_on_01.wav",
		["Uncloak"] = "stargate/cloak/shield_cloaking_off_01.wav",
	};

	public bool Virus;
	public Entity? Gate;
	public WireColor RGB;
	public bool Init;
	public double? Cloak;
	public int CollisionGroup_;

	public override void Initialize()
	{
		SetName( "virus" );
		SetModel( "models/Assassin21/AGV/agv.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		Virus = false;
		Gate = null;
		RGB = GetColor();
		Init = false;
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 90, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+90) % 360;
		var pos = t.HitPos;
		var e = ents.Create( "virus" );
		e.SetPos( pos );
		e.SetAngles( ang );
		e.DrawShadow( true );
		e.Spawn();
		e.Activate();
		e.Owner = p;
		return e;
	}

	public override bool Think()
	{
		if ( !IsValid( this ) ) return false;
		FindVirus();
		var owner = GetVar( "Owner" ) as Entity;
		if ( IsValid( owner ) )
		{
			var dist = ( GetPos() - owner!.GetPos() ).Length;
			if ( dist >= 80 )
			{
				if ( !Init )
				{
					CloakEnt( true );
					Init = true;
				}
			}
			else
			{
				if ( Init )
				{
					CloakEnt( false );
					Init = false;
				}
			}
		}
		return false;
	}

	public override void OnRemove()
	{
		if ( IsValid( Gate ) )
		{
			( (StargateBase)Gate! ).Viru( false );
		}
	}

	public void FindVirus()
	{
		var epos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( IsValid( v ) && v.IsStargate && v is StargateBase gate )
			{
				var vpos = v.GetPos();
				var dist = ( vpos - epos ).Length;
				if ( dist <= 200 )
				{
					Gate = v;
					gate.Viru( true );
				}
			}
		}
	}

	public override void Use( Entity? ply )
	{
		ply!.Give( "v_virus" );
		ply.SelectWeapon( "v_virus" );
		Remove();
	}

	public bool Enabled()
	{
		// return (self.Cloak and self.Cloak:IsValid());   (Cloak is the time CloakEnt took: a number has no IsValid, the Lua errors if this is ever called)
		return Cloak != null;
	}

	public void CloakEnt( bool b, bool nosound = false, double alpha = 0, double s = 0, Entity? owner = null, string? sound = null )
	{
		var time = CurTime();
		sound = null; // local sound
		owner = GetVar( "Owner" ) as Entity;
		s = 2;
		alpha = 0;
		if ( b )
		{
			if ( owner != null && owner.IsValid() && owner.IsPlayer() )
			{
				alpha = 100;
			}
			CollisionGroup_ = GetCollisionGroup();
			SetCollisionGroup( COLLISION_GROUP_WORLD );
			Cloak = time;
			if ( !nosound )
			{
				sound = Sounds["Cloak"];
			}
		}
		else
		{
			alpha = RGB.A;
			s = s * ( -1 );
			SetCollisionGroup( CollisionGroup_ );
			sound = Sounds["Uncloak"];
		}
		var delay = math.Clamp( time - ( Cloak ?? 0 ), 0, 2 );
		void reset( VirusEntity self )
		{
			if ( IsValid( self ) )
			{
				self.SetRenderMode( RENDERMODE_TRANSALPHA );
				self.SetColor( new WireColor( self.RGB.R, self.RGB.G, self.RGB.B, alpha ) );
			}
		}
		timer.Create( "cloak", delay - 0.1, 1, () => reset( this ) );
		CloakingEffect( this, s );
		if ( !nosound )
		{
			EmitSound( sound!, 60, math.random( 180, 200 ) );
		}
	}

	public void CloakingEffect( Entity e, double scale )
	{
		var fx = new EffectData();
		var pos = e.GetPos();
		fx.SetOrigin( pos );
		fx.SetStart( pos );
		fx.SetEntity( e );
		fx.SetScale( scale );
		util.Effect( "cloaking", fx, true, true );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		Remove(); // don't allow spawn duplication of agv
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "virus", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	// if CLIENT then ENT.RenderGroup = RENDERGROUP_BOTH end
	public const int RenderGroup = RENDERGROUP_BOTH;

	public static void Register( GmodWorld w ) => w.Register( "virus", () => new VirusEntity(), VirusEntity.SpawnFunction );
}

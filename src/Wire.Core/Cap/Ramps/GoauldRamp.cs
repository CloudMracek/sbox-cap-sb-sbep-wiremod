using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ramps;

/// <summary>lua/entities/goauld_ramp.lua (Copyright 2010 by Llapp): the Goa'uld ramp, two fires that burn bigger while the gate is active.</summary>
public class GoauldRamp : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "2010 Ramp";
	public string Author = "Llapp, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	public bool IsRamp = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see RampClasses.Register)
	// AddCSLuaFile();

	public Entity? Gate;
	public string Act = "20";
	public bool On;
	public Entity? Fir1, Fir2;

	public override void Initialize()
	{
		SetModel( "models/boba_fett/ramps/ramp8.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 5000 );
		}
		Gate = null;
		Act = "20";
		On = false;
		Fire1();
		Fire2();
	}

	public void Fire1()
	{
		var fire = ents.Create( "env_fire" );
		fire.SetKeyValue( "health", "5" );
		fire.SetKeyValue( "firesize", Act );
		fire.SetKeyValue( "fireattack", "1" );
		fire.SetKeyValue( "damagescale", "5" );
		fire.SetKeyValue( "spawnflags", "159" );
		fire.SetPos( GetPos() + GetUp() * ( 180 ) + GetRight() * 200 );
		fire.Spawn();
		fire.Activate();
		fire.SetParent( this );
		fire.Fire( "StartFire", "", 0 );
		Fir1 = fire;
	}

	public void Fire2()
	{
		var fire2 = ents.Create( "env_fire" );
		fire2.SetKeyValue( "health", "5" );
		fire2.SetKeyValue( "firesize", Act );
		fire2.SetKeyValue( "fireattack", "1" );
		fire2.SetKeyValue( "damagescale", "5" );
		fire2.SetKeyValue( "spawnflags", "159" );
		fire2.SetPos( GetPos() + GetUp() * ( 180 ) + GetRight() * ( -200 ) );
		fire2.Spawn();
		fire2.Activate();
		fire2.SetParent( this );
		fire2.Fire( "StartFire", "", 0 );
		Fir2 = fire2;
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = ents.Create( "goauld_ramp" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 0 ) );
		e.DrawShadow( true );
		e.Spawn();
		e.Activate();
		return e;
	}

	public override bool Think()
	{
		if ( IsValid( Gate ) )
		{
			if ( StargateMembers.NewActive( Gate ) && !On )
			{
				Act = "80";
				OnRemove();
				Fire1();
				Fire2();
				On = true;
			}
			else if ( !StargateMembers.NewActive( Gate ) && On )
			{
				Act = "20";
				OnRemove();
				Fire1();
				Fire2();
				On = false;
			}
		}
		else
		{
			GateFinder();
		}
		return false;
	}

	public override void OnRemove()
	{
		if ( IsValid( Fir1 ) )
		{
			Fir1!.Remove();
		}
		if ( IsValid( Fir2 ) )
		{
			Fir2!.Remove();
		}
	}

	public void GateFinder()
	{
		foreach ( var v in StarGate.GetConstrainedEnts( this, 2 ) ?? new List<Entity>() )
		{
			if ( IsValid( v ) && v.GetClass().Contains( "stargate" ) ) // v:GetClass():find("stargate_*")
			{
				Gate = v;
			}
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( "anim_ramps", ply, "tool" ) ) { Remove(); return; }
		var PropLimit = GetConVar( "sbox_maxanim_ramps" ).GetInt();
		if ( IsValid( ply ) && ply!.GetCount( "CAP_anim_ramps" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_ramp_anim_limit\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			Remove();
			return;
		}
		if ( IsValid( ply ) )
		{
			ply!.AddCount( "CAP_anim_ramps", this );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "goauld_ramp", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's

	// else   (this file has "else", not "if CLIENT then": the client block is the else of "if SERVER then")

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("goauld_ramp",SGLanguage.GetMessage("ramp_kill")); end
	public const int RenderGroup = RENDERGROUP_BOTH;

	// end

	/// <summary>The file body at load: scripted_ents.Register of "goauld_ramp" and the client language.Add.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "goauld_ramp", () => new GoauldRamp(), GoauldRamp.SpawnFunction );
		language.Add( "goauld_ramp", SGLanguage.GetMessage( "ramp_kill" ) );
	}
}

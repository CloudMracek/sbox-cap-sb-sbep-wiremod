using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ramps;

/// <summary>lua/entities/ramp.lua (Copyright 2010 by Llapp): the plain ramp (also what the ring_ramps and non_anim_ramps stools spawn).</summary>
public class Ramp : Entity
{
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Ramps";
	public string Author = "Llapp";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	public bool IsRamp = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see RampClasses.Register)
	// AddCSLuaFile();

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( true );
			phys.Wake();
			phys.SetMass( 5000 );
		}
	}

	/// <summary>self.Sat = e: the class table is "self" of SpawnFunction.</summary>
	public static Entity? Sat;

	public static Entity? SpawnFunction( Entity p, TraceRes t ) //############ @  Llapp
	{
		if ( !t.HitWorld ) return null;
		var e = ents.Create( "ramp" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, -10 ) );
		var ang = SourceMath.VectorAngles( p.GetAimVector() );
		ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;
		e.SetAngles( ang );
		e.DrawShadow( false );
		Sat = e;
		e.Spawn();
		e.Activate();
		return e;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "ramp", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's

	// end

	// if CLIENT then

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("ramp",SGLanguage.GetMessage("ramp_kill")); end
	public const int RenderGroup = RENDERGROUP_BOTH;

	/// <summary>The file body at load: scripted_ents.Register of "ramp" and the client language.Add.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "ramp", () => new Ramp(), Ramp.SpawnFunction );
		language.Add( "ramp", SGLanguage.GetMessage( "ramp_kill" ) );
	}
}

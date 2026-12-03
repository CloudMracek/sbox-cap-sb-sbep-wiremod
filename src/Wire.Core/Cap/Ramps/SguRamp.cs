using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ramps;

/// <summary>lua/entities/sgu_ramp.lua: the SGU ramps; SguRampSkin is what the universe gate calls to light the ramp.</summary>
public class SguRamp : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "SGU Ramp";
	public string Author = "Llapp";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	public bool IsRamp = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see RampClasses.Register)

	// AddCSLuaFile();

	public string[] SguRamps =
	{
		"models/boba_fett/ramps/sgu_ramp/sgu_ramp.mdl",
		"models/boba_fett/ramps/sgu_ramp/sgu_ramp_old.mdl",
		"models/boba_fett/ramps/sgu_ramp/sgu_ramp_small.mdl",
		"models/markjaw/sgu_ramp.mdl",
		"models/iziraider/sguramp/sgu_ramp.mdl",
	};

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 5000 );
		}
		if ( GetModel() == SguRamps[0] || GetModel() == SguRamps[1] || GetModel() == SguRamps[2] ) return; // return false
		Fire( "skin", 1 );
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = ents.Create( "sgu_ramp" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 150 ) );
		e.DrawShadow( true );
		e.Spawn();
		return e;
	}

	public void SguRampSkin( int skin )
	{
		// local RampOffset = StarGate.RampOffset.Gates[self.Entity:GetModel()]
		var RampOffset = StarGate.RampOffsetGates.TryGetValue( GetModel(), out var ro ) ? ro : null;
		if ( RampOffset != null && ( GetModel() == SguRamps[0] || GetModel() == SguRamps[1] || GetModel() == SguRamps[2] ) )
		{
			if ( skin == 2 )
			{
				Fire( "skin", skin );
			}
			else if ( skin == 1 )
			{
				Fire( "skin", skin );
			}
			else if ( skin == 0 )
			{
				Fire( "skin", skin );
			}
		}
		else if ( RampOffset != null && ( GetModel() == SguRamps[3] || GetModel() == SguRamps[4] ) )
		{
			if ( skin == 1 || skin == 2 )
			{
				Fire( "skin", 0 );
			}
			else if ( skin == 0 )
			{
				Fire( "skin", 1 );
			}
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( "anim_ramps", ply, "tool" ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "sbox_maxanim_ramps" ).GetInt();
			if ( ply!.GetCount( "CAP_anim_ramps" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_ramp_anim_limit\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_anim_ramps", this );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sgu_ramp", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's

	// end

	// if CLIENT then

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("sgu_ramp",SGLanguage.GetMessage("ramp_kill")); end
	public const int RenderGroup = RENDERGROUP_BOTH;

	/// <summary>The file body at load: scripted_ents.Register of "sgu_ramp" and the client language.Add.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "sgu_ramp", () => new SguRamp(), SguRamp.SpawnFunction );
		language.Add( "sgu_ramp", SGLanguage.GetMessage( "ramp_kill" ) );
	}
}

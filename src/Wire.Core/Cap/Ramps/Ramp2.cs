using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ramps;

/// <summary>lua/entities/ramp_2.lua: the second animated ramp, its skin follows the gate it is welded to.</summary>
public class Ramp2 : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Ramp";
	public string Author = "Llapp";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	public bool IsRamp = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see RampClasses.Register)
	// AddCSLuaFile();

	public Entity? Gate;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetSkin( 1 );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 5000 );
		}
		Gate = null;
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = ents.Create( "ramp_2" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 90 ) );
		e.DrawShadow( true );
		e.Spawn();
		return e;
	}

	public override bool Think()
	{
		if ( Gate != null )
		{
			SkinChanger();
		}
		GateFinder();
		NextThink( CurTime() + 0.5 );
		return false;
	}

	public void SkinChanger()
	{
		if ( Gate != null )
		{
			if ( !StargateMembers.NewActive( Gate ) )
			{
				SetSkin( 1 );
			}
			else if ( StargateMembers.NewActive( Gate ) && !StargateMembers.IsOpen( Gate ) )
			{
				SetSkin( 0 );
			}
			else if ( StargateMembers.NewActive( Gate ) && StargateMembers.IsOpen( Gate ) && !StargateMembers.Outbound( Gate ) )
			{
				SetSkin( 3 );
			}
			else if ( StargateMembers.NewActive( Gate ) && StargateMembers.IsOpen( Gate ) && StargateMembers.Outbound( Gate ) )
			{
				SetSkin( 2 );
			}
		}
	}

	public void GateFinder()
	{
		foreach ( var v in StarGate.GetConstrainedEnts( this, 2 ) ?? new List<Entity>() )
		{
			if ( IsValid( v ) && v.GetClass().Contains( "stargate" ) && v.GetClass() != "stargate_dhd" ) // v:GetClass():find("stargate_*")
			{
				Gate = v;
				//else
				//    self.Gate = nil;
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

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "ramp_2", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's

	// end

	// if CLIENT then

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("ramp_2",SGLanguage.GetMessage("ramp_kill")); end
	public const int RenderGroup = RENDERGROUP_BOTH;

	/// <summary>The file body at load: scripted_ents.Register of "ramp_2" and the client language.Add.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "ramp_2", () => new Ramp2(), Ramp2.SpawnFunction );
		language.Add( "ramp_2", SGLanguage.GetMessage( "ramp_kill" ) );
	}
}

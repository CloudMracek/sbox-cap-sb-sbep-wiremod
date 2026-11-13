using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Shield;

/*
	lua/entities/tokra_emmiter.lua
	Tokra Shield Emmiter
	Copyright (C) 2011 Madman07
*/

// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
// ENT.Type = "anim"; ENT.Base = "base_anim"; ENT.PrintName = "Tokra Shield Emmiter"; ENT.WireDebugName = "Tokra Shield"
// ENT.Author = "Madman07"; ENT.Category = "Stargate Carter Addon Pack"; ENT.Spawnable = false; ENT.AdminSpawnable = false
// if SERVER then
// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end  (GAP: see Register)
// AddCSLuaFile()

public class TokraEmmiter : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public Entity? Link, KeyLink;
	public bool Enabled;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Link = null; // NULL
		KeyLink = null; // NULL
		Enabled = false;
		WantsTouch = true; // the entity defines ENT:Touch: the shim probes the touch (GAP: needs GmodWorld.TouchProbe of the engine layer)
	}

	public override void Touch( Entity ent )
	{
		if ( IsValid( Link ) ) return;
		if ( IsValid( ent ) )
		{
			if ( ent.GetClass() == "tokra_emmiter" )
			{
				var other = (TokraEmmiter)ent;
				Link = ent;
				other.Link = this;
				if ( IsValid( KeyLink ) ) other.KeyLink = KeyLink;
				else if ( IsValid( other.KeyLink ) ) KeyLink = other.KeyLink;
				var ed = new EffectData();
				ed.SetEntity( this );
				util.Effect( "propspawn", ed, true, true );
				ed = new EffectData();
				ed.SetEntity( ent );
				util.Effect( "propspawn", ed, true, true );
			}
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( Link ) )
		{
			dupeInfo["Link"] = Link!.EntIndex();
		}

		if ( IsValid( KeyLink ) )
		{
			dupeInfo["KeyLink"] = KeyLink!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "TokraEmmiter", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		var dupeInfo = Ent.EntityMods.TryGetValue( "TokraEmmiter", out var di ) ? di as Dictionary<string, object?> : null;
		var created = CreatedEntities as IDictionary<int, Entity>;
		if ( dupeInfo != null && dupeInfo.TryGetValue( "Link", out var l ) && l is int li && created != null && created.TryGetValue( li, out var le ) )
		{
			Link = le;
		}

		if ( dupeInfo != null && dupeInfo.TryGetValue( "KeyLink", out var k ) && k is int ki && created != null && created.TryGetValue( ki, out var ke ) )
		{
			KeyLink = ke;
		}

		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	/// <summary>The file body: scripted_ents.Register of "tokra_emmiter".</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "tokra_emmiter", () => new TokraEmmiter() );
	}
}

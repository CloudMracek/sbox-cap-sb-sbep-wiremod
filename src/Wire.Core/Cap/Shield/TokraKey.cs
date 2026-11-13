using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Shield;

/*
	lua/entities/tokra_key.lua
	Tokra Shield Controller
	Copyright (C) 2011 Madman07
*/

// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
// ENT.Type = "anim"; ENT.Base = "base_anim"; ENT.PrintName = "Tokra Shield Controller"; ENT.WireDebugName = "Tokra Shield"
// ENT.Author = "Madman07"; ENT.Category = "Stargate Carter Addon Pack"; ENT.Spawnable = false; ENT.AdminSpawnable = false
// ENT.RenderGroup = RENDERGROUP_BOTH
// ENT.AutomaticFrameAdvance = true  (set in the constructor)
// if SERVER then
// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end  (GAP: see Register)
// AddCSLuaFile()

public class TokraKey : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.Sounds = { Click = Sound("tech/tokra_button.wav") }
	public static class Sounds
	{
		public const string Click = "tech/tokra_button.wav";
	}

	public TokraKey() { AutomaticFrameAdvance = true; }

	public bool Enabled;
	public Entity? Link;
	public Constraint? Weld1, Weld2, Weld3, Weld4;
	public Entity? Shield;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		CreateWireInputs( "Press Button" );
		CreateWireOutputs( "Pressed" );
		SetUseType( SIMPLE_USE );

		Enabled = false;
		Link = null; // NULL
		WantsTouch = true; // the entity defines ENT:Touch (GAP: needs GmodWorld.TouchProbe of the engine layer)
	}

	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Press Button" )
		{
			if ( math.tonumber( v ) >= 0 )
			{
				PressButton();
			}
		}
	}

	public override void Use( Entity? ply )
	{
		PressButton();
	}

	public void PressButton()
	{
		Enabled = !Enabled;
		EmitSound( Sounds.Click, 100, math.random( 95, 105 ) );

		if ( Enabled )
		{
			var Gen1 = FindGen( this );
			var Gen2 = FindGen( Gen1 );
			if ( !IsValid( Gen1 ) || !IsValid( Gen2 ) ) { Enabled = false; return; }
			SetSkin( 1 );
			SetWire( "Pressed", 1 );
			if ( IsValid( Gen1 ) )
			{
				Gen1!.SetSkin( 1 );
				( (TokraEmmiter)Gen1 ).Enabled = true;
			}
			if ( IsValid( Gen2 ) )
			{
				Gen2!.SetSkin( 1 );
				( (TokraEmmiter)Gen2 ).Enabled = true;
			}

			Weld1 = constraint.Weld( Gen1!, Gen2!, 0, 0, 0, true );
			Weld2 = constraint.Weld( Gen1!, this, 0, 0, 0, true );
			Weld3 = constraint.Weld( Gen2!, this, 0, 0, 0, true );

			SpawnShield( Gen1!, Gen2! );
			Weld4 = constraint.Weld( Shield!, this, 0, 0, 0, true );
			( (ITokraShield)Shield! ).CreateCollision( Gen1!, Gen2! );
			//self.Weld4 = constraint.Weld(self.Shield,self.Entity,0,0,0,true);
		}
		else
		{
			var Gen1 = FindGen( this, true );
			var Gen2 = FindGen( Gen1, true );
			SetSkin( 0 );
			SetWire( "Pressed", 0 );
			if ( IsValid( Gen1 ) )
			{
				Gen1!.SetSkin( 0 );
				( (TokraEmmiter)Gen1 ).Enabled = false;
			}
			if ( IsValid( Gen2 ) )
			{
				Gen2!.SetSkin( 0 );
				( (TokraEmmiter)Gen2 ).Enabled = false;
			}

			if ( Weld1 != null && Weld1.IsValid() ) Weld1.Remove();
			if ( Weld2 != null && Weld2.IsValid() ) Weld2.Remove();
			if ( Weld3 != null && Weld3.IsValid() ) Weld3.Remove();
			if ( Weld4 != null && Weld4.IsValid() ) Weld4.Remove();
			if ( IsValid( Shield ) ) Shield!.Remove();
		}
	}

	/// <summary>
	/// The first ENT:OnRemove of the Lua (if IsValid(self.Shield) then self.Shield:Remove(); end). The Lua defines ENT:OnRemove a
	/// second time further down, which replaces this one, so it never runs; kept for order and as the record.
	/// </summary>
	void OnRemove_ReplacedByLaterDefinition()
	{
		if ( IsValid( Shield ) ) Shield!.Remove();
	}

	public Entity? FindGen( Entity? ent, bool disable = false )
	{
		if ( !IsValid( ent ) ) return null;
		if ( ent == this && IsValid( Link ) ) return Link;
		else if ( ent != this && IsValid( ( (TokraEmmiter)ent! ).Link ) ) return ( (TokraEmmiter)ent! ).Link;
		Entity? gen = null;
		double dist = 1000;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "tokra_emmiter" ) )
		{
			var ve = (TokraEmmiter)v;
			if ( v != ent && ((!ve.Enabled && !disable) || (ve.Enabled && disable)) && !IsValid( ve.KeyLink ) && !IsValid( ve.Link ) )
			{
				var sg_dist = (pos - v.GetPos()).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gen = v;
				}
			}
		}
		return gen;
	}

	public void SpawnShield( Entity Gen1, Entity Gen2 )
	{
		var ang = SourceMath.VectorAngles( Gen1.GetPos() - Gen2.GetPos() );
		var pos = -1 * (Gen1.GetPos() - Gen2.GetPos()) / 2 + Gen1.GetPos();

		var ent = ents.Create( "tokra_shield" );
		ent.SetAngles( ang );
		ent.SetPos( pos );
		( (ITokraShield)ent ).Immunity( Gen1, Gen2 );
		ent.Spawn();
		ent.Activate();
		Shield = ent;
	}

	public override void OnRemove()
	{
		if ( IsValid( Link ) )
		{
			var link = (TokraEmmiter)Link!;
			if ( IsValid( link.Link ) )
			{
				( (TokraEmmiter)link.Link! ).KeyLink = null;
			}
			link.KeyLink = null;
		}
		StarGate.WireRD.OnRemove( this );
	}

	public override void Touch( Entity ent )
	{
		if ( IsValid( ent ) )
		{
			var em = ent as TokraEmmiter;
			// IsValid(ent.KeyLink) reads a field of any entity: nil (invalid) on the ones without it
			if ( IsValid( em?.KeyLink ) || IsValid( Link ) ) return;
			if ( ent.GetClass() == "tokra_emmiter" )
			{
				Link = ent;
				em!.KeyLink = ent; // (sic) the Lua sets ent.KeyLink = ent, not self
				if ( IsValid( em.Link ) ) ( (TokraEmmiter)em.Link! ).KeyLink = ent;
				var ed = new EffectData();
				ed.SetEntity( this );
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

		duplicator.StoreEntityModifier( this, "TokraKey", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		var dupeInfo = Ent.EntityMods.TryGetValue( "TokraKey", out var di ) ? di as Dictionary<string, object?> : null;
		var created = CreatedEntities as IDictionary<int, Entity>;
		if ( dupeInfo != null && dupeInfo.TryGetValue( "Link", out var l ) && l is int li && created != null && created.TryGetValue( li, out var le ) )
		{
			Link = le;
		}

		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	/// <summary>The file body: scripted_ents.Register of "tokra_key".</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "tokra_key", () => new TokraKey() );
	}
}

using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/comstones_stone.lua (cooldudetb, Madman07, Rafael De Jongh): the communication stone, SERVER and CLIENT blocks.</summary>
public class ComstonesStoneEntity : Entity
{
	/*
		Comunication Device
		Copyright (C) 2011 Madman07
	*/

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Stone";
	public string Author = "cooldudetb, Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);
	public string WireDebugName = "Communication Stone";

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: see GateExtrasClasses.Register)

	// AddCSLuaFile();

	public Entity? Tablet;
	public Entity? Ply;
	public Entity? PairedStone;
	public bool Connected;

	public override void Initialize()
	{
		SetModel( "models/Madman07/com_device/stone.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Tablet = null; // NULL
		Ply = null; // NULL
		PairedStone = null; // NULL
		Connected = false;
	}

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "comstones_stone" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );

		return ent;
	}

	public override void Use( Entity? ply )
	{
		if ( IsValid( ply ) && ply!.IsPlayer() )
		{
			if ( Ply == ply )
			{
				Ply = null; // NULL
				SetNetworkedString( "Name", "---" );
				if ( IsValid( Tablet ) ) ( (ComstonesTabletEntity)Tablet! ).Disconnect( this );
			}
			else
			{
				Ply = ply;
				SetNWString( "Name", ply.GetName() );
				if ( IsValid( Tablet ) ) ( (ComstonesTabletEntity)Tablet! ).Connect( this );
			}

		}
	}

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		duplicator.StoreEntityModifier( this, "StoneDupeInfo", dupeInfo );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var dupeInfo = Ent.EntityMods["StoneDupeInfo"] as Dictionary<string, object?>;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "comstones_stone", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	/// <summary>The file body at load: scripted_ents.Register of "comstones_stone" and its client half.</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "comstones_stone", () => new ComstonesStoneEntity(), ComstonesStoneEntity.SpawnFunction );
		w.Register( "comstones_stone#cl", () => new ComstonesStoneCl() );
	}
}

/// <summary>lua/entities/comstones_stone.lua, the <c>if CLIENT then</c> block.</summary>
public class ComstonesStoneCl : Entity
{
	public int Stone_hud;
	public string PrintName = "Stone";
	public string Category = "Stargate Carter Addon Pack";

	public ComstonesStoneCl()
	{
		Stone_hud = surface.GetTextureID( "VGUI/resources_hud/MCD" );
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_main_cat" );
			PrintName = SGLanguage.GetMessage( "entity_stone" );
		}
	}

	public override void Draw()
	{
		DrawModel();
		hook.Remove( "HUDPaint", tostring( this ) + "Stone" );
		if ( LocalPlayer().GetEyeTrace().Entity == this && EyePos().Distance( GetPos() ) < 1024 )
		{
			hook.Add( "HUDPaint", tostring( this ) + "Stone", a =>
			{
				surface.SetTexture( Stone_hud );
				surface.SetDrawColor( new WireColor( 255, 255, 255, 155 ) );
				surface.DrawTexturedRect( ScrW() / 2 - 3, ScrH() / 2 - 112, 100, 100 );

				var name = "---";
				if ( IsValid( this ) ) { name = GetNetworkedString( "Name", "---" ); }

				draw.DrawText( "Stone", "header", ScrW() / 2 + 27, ScrH() / 2 - 103, new WireColor( 0, 255, 255, 255 ), 0 );
				draw.DrawText( "Finger print:", "center2", ScrW() / 2 + 10, ScrH() / 2 - 77, new WireColor( 209, 238, 238, 255 ), 0 );
				draw.DrawText( name, "center2", ScrW() / 2 + 10, ScrH() / 2 - 57, new WireColor( 209, 238, 238, 255 ), 0 );
				return null;
			} );
		}
	}

	public override void OnRemove()
	{
		hook.Remove( "HUDPaint", tostring( this ) + "Stone" );
	}
}

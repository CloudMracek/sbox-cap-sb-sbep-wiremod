using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/anti_prior.lua (assassin21, Rafael De Jongh): SERVER block, the PlayerNoClip hook and the properties.Add entry.</summary>
public class AntiPriorEntity : Entity
{
	/*
		Anti Prior Device
		Copyright (C) 2010 assassin21
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Anti Prior Device";
	public string WireDebugName = "Anti Prior Device";
	public string Author = "assassin21, Rafael De Jongh";
	public string Instructions = "";
	public string Contact = "zoellner21@gmail.com";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.RenderGroup = RENDERGROUP_BOTH
	// ENT.AutomaticFrameAdvance = true

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if CLIENT then  (SGLanguage: ENT.Category = entity_main_cat, ENT.PrintName = entity_antiprior)

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public bool IsOn;
	public double Radius;
	public double Immunity;

	//##############################Init @ assassin21

	public override void Initialize()
	{
		SetModel( "models/Madman07/anti_priest/anti_priest.mdl" );

		SetName( "Anti Prior Device" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetUseType( SIMPLE_USE );

		IsOn = false;
		Radius = 800; //math.random(600, 800); sorry disable this, because added hook, lazy to make it with radius...
		if ( WireAddon )
		{
			CreateWireInputs( "Activate", "Immunity Mode" );
			CreateWireOutputs( "Activated" );
		}

		Immunity = 0;
	}

	//###############################Spawn @ assassin21

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "anti_prior" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		return ent;
	}

	//##############################Use @ assassin21

	public override void Use( Entity? ply )
	{
		if ( IsOn == false )
		{
			IsOn = true;
			SetWire( "Activated", 1 );
		}
		else
		{
			IsOn = false;
			SetWire( "Activated", 0 );
		}
	}

	//################################Wire @ assassin21

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Activate" )
		{
			IsOn = util.tobool( value );
			if ( IsOn )
			{
				SetWire( "Activated", 1 );
			}
			else
			{
				SetWire( "Activated", 0 );
			}
		}
		else if ( variable == "Immunity Mode" )
		{
			Immunity = math.Clamp( Convert.ToDouble( value ), -1, 1 );
			SetNWInt( "Immunity", (int)Immunity );
		}
	}

	//################################Think @ assassin21

	public override bool Think()
	{
		if ( IsOn == true )
		{
			var e = ents.FindInSphere( GetPos(), Radius );
			foreach ( var v in e )
			{
				if ( v.IsPlayer() && v.GetMoveType() == MOVETYPE_NOCLIP )
				{
					if ( ( Immunity < 0 || v != Owner ) && !v.HasGodMode() )
					{
						var allow = hook.Call( "StarGate.AntiPrior.Noclip", null, v, this );
						if ( allow is false ) continue;
						v.SetMoveType( MOVETYPE_WALK );
					}
				}
			}
		}

		if ( IsOn == true )
		{
			Fire( "skin", 1 );
		}
		else
		{
			Fire( "skin", 0 );
		}

		NextThink( CurTime() + 0.5 );
		return true;
	}

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}
		if ( WireAddon )
		{
			dupeInfo["WireData"] = WireLib.BuildDupeInfo( this );
		}

		dupeInfo["IsOn"] = IsOn;
		dupeInfo["Radius"] = Radius;

		duplicator.StoreEntityModifier( this, "AntiProriDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "AntiProriDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["AntiProriDupeInfo"]!;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)

		if ( Ent.EntityMods != null && dupeInfo.TryGetValue( "WireData", out var wd ) && wd != null )
		{
			var created = (IReadOnlyDictionary<int, Entity>)CreatedEntities!;
			WireLib.ApplyDupeInfo( ply, Ent, (Dictionary<string, object?>)wd, id => created[Convert.ToInt32( id )] );
		}

		IsOn = Lua.Truthy( dupeInfo["IsOn"] );
		Radius = Convert.ToDouble( dupeInfo["Radius"] );

		Owner = ply;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "anti_prior", StarGate.CAP_GmodDuplicator, "Data" ) end

	// shared hook not help for fix animation glitch it seems, so now again only server-side
	static object? PlayerNoClip( Entity? ply, bool noclip )
	{
		if ( noclip )
		{
			if ( !IsValid( ply ) || ply!.HasGodMode() ) return null;
			foreach ( var v in ents.FindInSphere( ply.GetPos(), 800 ) )
			{
				if ( v.GetClass() == "anti_prior" && v is AntiPriorEntity ap && ap.IsOn && ( ap.Immunity < 0 || ply != ap.Owner ) && !ply.HasGodMode() )
				{
					var allow = hook.Call( "StarGate.AntiPrior.Noclip", null, ply, v );
					if ( allow is false ) continue;
					return false;
				}
			}
		}
		return null;
	}

	// end   (SERVER)

	/// <summary>
	/// properties.Add( "AntiPrior.Immunity", ...): Filter and Receive; the menu belongs to the client (MenuLabel antiprior_c_t, Order -170, MenuIcon
	/// icon16/plugin_link.png, the options antiprior_c_1 / _2 / _3 send 0 / 1 / -1 through net.WriteEntity + net.WriteInt(i, 8), the checked one is
	/// the entity's NWInt "Immunity").
	/// </summary>
	public static class Properties
	{
		public static bool Filter( Entity? ent, Entity? ply )
		{
			if ( !IsValid( ent ) || !IsValid( ply ) || ent!.GetClass() != "anti_prior" ) return false;
			if ( hook.Call( "CanProperty", ply, "antipriormodify", ent ) is false ) return false;
			return true;
		}
		/// <summary>MenuOpen( self, option, ent, tr ): a submenu of the three modes, the one of the entity's NWInt "Immunity" checked. GAP: the context menu of the engine layer is the client's, the Lua is kept beside the calls.</summary>
		public static void MenuOpen( object? self, DMenuOption option, Entity ent, object? tr )
		{
			var submenu = option.AddSubMenu(); // option:AddSubMenu()
			var val = ent.GetNWInt( "Immunity", 0 );
			var opt = submenu.AddOption( SGLanguage.GetMessage( "antiprior_c_1" ), _ => SetImmunity( self, ent, 0 ) );
			if ( val == 0 ) opt.SetChecked( true );
			opt = submenu.AddOption( SGLanguage.GetMessage( "antiprior_c_2" ), _ => SetImmunity( self, ent, 1 ) );
			if ( val == 1 ) opt.SetChecked( true );
			opt = submenu.AddOption( SGLanguage.GetMessage( "antiprior_c_3" ), _ => SetImmunity( self, ent, -1 ) );
			if ( val == -1 ) opt.SetChecked( true );
		}

		/// <summary>SetImmunity( self, ent, i ): self:MsgStart() net.WriteEntity( ent ) net.WriteInt(i,8) self:MsgEnd()</summary>
		public static void SetImmunity( object? self, Entity ent, int i )
		{
			properties.MsgStart( self );
			net.WriteEntity( ent );
			net.WriteInt( i, 8 );
			properties.MsgEnd( self );
		}

		public static bool Receive( Entity? ent, Entity player, int i )
		{
			if ( !Filter( ent, player ) ) return false;
			ent!.TriggerInput( "Immunity Mode", (double)i );
			return true;
		}
	}

	/// <summary>The file body at load: scripted_ents.Register of "anti_prior", the PlayerNoClip hook.</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "anti_prior", () => new AntiPriorEntity(), AntiPriorEntity.SpawnFunction );
		hook.Add( "PlayerNoClip", "AntiPrior.DisableNoclip", a => PlayerNoClip( a[0] as Entity, Lua.Truthy( a[1] ) ) );
	}
}

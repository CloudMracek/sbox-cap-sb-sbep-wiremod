using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/comstones_tablet.lua (cooldudetb, Madman07, Rafael De Jongh): the communication tablet, SERVER and CLIENT blocks.</summary>
public class ComstonesTabletEntity : Entity
{
	/*
		Comunication Device
		Copyright (C) 2011 Madman07
	*/

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Stone Tablet";
	public string Author = "cooldudetb, Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);
	public string WireDebugName = "Communication Tablet";

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: see GateExtrasClasses.Register)

	// AddCSLuaFile();

	public Dictionary<string, string> Sounds = new()
	{
		["Place"] = "tech/comstone_placestone.wav",
		["Transfer"] = "tech/comstone_transferminds.wav",
	};

	//-----------------------------------INIT----------------------------------

	public List<object?> Stones = new();
	public double Channel;
	public double ActiveStones;

	public override void Initialize()
	{
		SetModel( "models/Madman07/com_device/device.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Stones = new List<object?>();
		Channel = 1;
		ActiveStones = 0;
		WantsTouch = true;
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "comstones_tablet" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );

		return ent;
	}

	//-----------------------------------USE----------------------------------

	public override void Use( Entity? ply )
	{
		umsg.Start( "ComDeviceSet", ply );
		umsg.Entity( this );
		umsg.End();
	}

	//-----------------------------------REMOVE----------------------------------

	public override void OnRemove()
	{
		foreach ( var v in Stones.ToArray() )
		{
			Disconnect( (Entity)v! );
		}
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		concommand.Add( "Chan" + EntIndex(), ( ply, cmd, args ) =>
		{
			Channel = tonumber( args[0] ) ?? 0;
			SetNetworkedInt( "Chann", (int)Channel );
		} );
		return false;
	}

	//-----------------------------------TOUCH----------------------------------

	public override void StartTouch( Entity ent )
	{
		if ( ent.GetClass() == "comstones_stone" )
		{
			EmitSound( Sounds["Place"], 100, math.random( 98, 102 ) );
			( (ComstonesStoneEntity)ent ).Tablet = this;
			var effectdata = new EffectData();
			effectdata.SetEntity( ent );
			util.Effect( "entity_remove", effectdata );
			if ( IsValid( ( (ComstonesStoneEntity)ent ).Ply ) && ( (ComstonesStoneEntity)ent ).Ply!.IsPlayer() ) { Connect( ent ); }
		}
	}

	public override void EndTouch( Entity ent )
	{
		if ( ent.GetClass() == "comstones_stone" && table.HasValue( Stones, ent ) )
		{
			EmitSound( Sounds["Place"], 100, math.random( 98, 102 ) );
			( (ComstonesStoneEntity)ent ).Tablet = null; // NULL
			var effectdata = new EffectData();
			effectdata.SetEntity( ent );
			util.Effect( "entity_remove", effectdata );
			if ( IsValid( ( (ComstonesStoneEntity)ent ).Ply ) && ( (ComstonesStoneEntity)ent ).Ply!.IsPlayer() ) { Disconnect( ent ); }
		}
	}

	//-----------------------------------CONNECT----------------------------------

	public void Connect( Entity ent_ )
	{
		var ent = (ComstonesStoneEntity)ent_;
		if ( table.HasValue( Stones, ent ) ) return;
		table.insert( Stones, ent );

		var (device_, pair_) = FindDevice();
		if ( !IsValid( device_ ) ) return;
		if ( !IsValid( pair_ ) ) return;
		var device = (ComstonesTabletEntity)device_!;
		var pair = (ComstonesStoneEntity)pair_!;

		var ply1 = ent.Ply;
		var ply2 = pair.Ply;

		EmitSound( Sounds["Transfer"], 100, math.random( 98, 102 ) );
		device.EmitSound( device.Sounds["Place"], 100, math.random( 98, 102 ) );

		if ( IsValid( ply1 ) && IsValid( ply2 ) ) // swap players
		{
			SwapPlayers( ply1, ply2 );
		}
		else return;

		ply1!["Stone"] = ent; // for both side death purposes;
		ply2!["Stone"] = pair;
		ply1.Tbl["Ply"] = ply2;
		ply2.Tbl["Ply"] = ply1;
		ply1["UsingStone"] = true;
		ply2["UsingStone"] = true;

		ent.Connected = true;
		ent.PairedStone = pair;
		pair.Connected = true;
		pair.PairedStone = ent;

		ActiveStones = ActiveStones + 1;
		SetNWInt( "Active", (int)ActiveStones );

		device.ActiveStones = device.ActiveStones + 1;
		device.SetNWInt( "Active", (int)device.ActiveStones );
	}

	public void Disconnect( Entity ent_ )
	{
		var ent = (ComstonesStoneEntity)ent_;
		var new_t = new List<object?>();
		foreach ( var v in Stones )
		{
			if ( v != ent ) { table.insert( new_t, v ); }
		}
		Stones = new_t;

		EmitSound( Sounds["Transfer"], 100, math.random( 98, 102 ) );

		if ( ent.Connected )
		{
			ent.Connected = false;
			var pair = (ComstonesStoneEntity?)ent.PairedStone;
			if ( IsValid( pair ) )
			{
				var ply1 = ent.Ply;
				var ply2 = pair!.Ply;

				if ( IsValid( ply1 ) && IsValid( ply2 ) ) // swap players back
				{
					SwapPlayers( ply1, ply2 );
				}

				ply1!["Stone"] = null;
				ply1["Ply"] = null;
				ply1["UsingStone"] = true;
				ply1 = null; // NULL

				if ( IsValid( pair.Tablet ) ) // disconnect second stone
				{
					( (ComstonesTabletEntity)pair.Tablet! ).Disconnect( pair );
				}
				pair = null; // NULL

				ActiveStones = ActiveStones - 1;
				SetNWInt( "Active", (int)ActiveStones );
			}
		}
	}

	//-----------------------------------DEATH----------------------------------

	public static void PlayerDeath_Stone( Entity ply ) // What happen if one of connected player will die?
	{
		if ( Lua.Truthy( ply["UsingStone"] ) )
		{
			var stone = ply["Stone"] as Entity;
			var ply2 = ply["Ply"] as Entity;
			if ( IsValid( ply2 ) )
			{
				ply2!["Ply"] = null;
				ply2.Kill();
			}
			if ( IsValid( stone ) )
			{
				var tablet = ( (ComstonesStoneEntity)stone! ).Tablet;
				if ( IsValid( tablet ) ) { ( (ComstonesTabletEntity)tablet! ).Disconnect( stone ); }
			}
			ply["Ply"] = null;
			ply["Stone"] = null;
			ply["UsingStone"] = null;
		}
	}

	//-----------------------------------FIND----------------------------------

	public (Entity?, Entity?) FindDevice()
	{
		Entity? ston;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "comstones_tablet" ) )
		{
			if ( v != this && ( (ComstonesTabletEntity)v ).Channel == Channel )
			{
				ston = ( (ComstonesTabletEntity)v ).FindStone();
				if ( IsValid( ston ) )
				{
					return (v, ston);
				}
			}
		}
		return (null, null);
	}

	public Entity? FindStone()
	{
		Entity? stone = null;
		foreach ( var v in Stones )
		{
			if ( !( (ComstonesStoneEntity)v! ).Connected )
			{
				stone = (Entity)v!;
			}
		}
		return stone;
	}

	//-----------------------------------SWAP----------------------------------

	public void SwapPlayers( Entity? pl1, Entity? pl2 )
	{

		if ( !IsValid( pl1 ) || !IsValid( pl2 ) ) return;

		var fx1 = new EffectData();
		fx1.SetEntity( pl1 );
		util.Effect( "com_device_light", fx1, true );
		var fx2 = new EffectData();
		fx2.SetEntity( pl2 );
		util.Effect( "com_device_light", fx2, true );

		var v1 = pl1!.GetPos();
		var v2 = pl2!.GetPos();
		var a1 = pl1.EyeAngles();
		var a2 = pl2.EyeAngles();
		var m1 = pl1.GetModel();
		var m2 = pl2.GetModel();
		var n1 = pl1.GetName();
		var n2 = pl1.GetName();
		var vh1 = pl1.GetVehicle();
		var vh2 = pl2.GetVehicle();
		var h1 = pl1.Health();
		var h2 = pl2.Health();
		var m1_ = pl1.GetMoveType(); // local m1 = pl1:GetMoveType(); (the Lua redeclares m1 and m2 as the move types)
		var m2_ = pl2.GetMoveType();

		var w1 = new List<object?>();
		foreach ( var v in pl1.GetWeapons() ) table.insert( w1, v.GetClass() );
		var w2 = new List<object?>();
		foreach ( var v in pl2.GetWeapons() ) table.insert( w2, v.GetClass() );

		if ( !IsValid( pl1.GetActiveWeapon() ) || !IsValid( pl2.GetActiveWeapon() ) ) return;

		var aw1 = pl1.GetActiveWeapon()!.GetClass();
		var aw2 = pl2.GetActiveWeapon()!.GetClass();

		// pl1.__PreviousMoveType = pl1:GetMoveType();
		// pl1:SetMoveType(MOVETYPE_NOCLIP)
		// pl2.__PreviousMoveType = pl2:GetMoveType();
		// pl2:SetMoveType(MOVETYPE_NOCLIP)

		pl1.SetPos( v2 );
		pl2.SetPos( v1 );
		pl1.SetEyeAngles( a2 );
		pl2.SetEyeAngles( a1 );

		pl1.SetMoveType( m2_ );
		pl2.SetMoveType( m1_ );

		// pl1:SetModel(m2); pl2:SetModel(m1): m1 and m2 are the move types by now (a number is not a model path)
		pl1.SetModel( tostring( m2_ ) );
		pl2.SetModel( tostring( m1_ ) );
		pl1.SetName( n2 );
		pl2.SetName( n1 );

		pl1.SetHealth( h2 );
		pl2.SetHealth( h1 );

		if ( IsValid( vh1 ) ) pl1.ExitVehicle();
		if ( IsValid( vh2 ) ) pl2.ExitVehicle();

		pl1.StripWeapons();
		pl2.StripWeapons();
		foreach ( var v in w2 ) { pl1.Give( tostring( v ) ); }
		foreach ( var v in w1 ) { pl2.Give( tostring( v ) ); }
		pl1.SelectWeapon( aw2 );
		pl2.SelectWeapon( aw1 );

		if ( IsValid( vh1 ) ) pl2.EnterVehicle( vh1 );
		if ( IsValid( vh2 ) ) pl1.EnterVehicle( vh2 );
	}

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		dupeInfo["Channel"] = Channel;

		duplicator.StoreEntityModifier( this, "StoneTabletDupeInfo", dupeInfo );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["StoneTabletDupeInfo"]!;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)

		Channel = Convert.ToDouble( dupeInfo["Channel"] );
		SetNWInt( "Chann", (int)Channel );

	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "comstones_tablet", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	/// <summary>The file body at load: scripted_ents.Register of "comstones_tablet" and its client half, the hooks of PlayerDeath_Stone.</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "comstones_tablet", () => new ComstonesTabletEntity(), ComstonesTabletEntity.SpawnFunction );
		w.Register( "comstones_tablet#cl", () => new ComstonesTabletCl() );
		hook.Add( "PlayerDeath", "PlayerDeath_Stone", a => { PlayerDeath_Stone( (Entity)a[0]! ); return null; } );
		hook.Add( "PlayerSilentDeath", "PlayerDeath_Stone", a => { PlayerDeath_Stone( (Entity)a[0]! ); return null; } );
		vgui.Register( "ComDeviceSetEntry", ComstonesTabletCl.VGUIInit );
		usermessage.Hook( "ComDeviceSet", ComstonesTabletCl.ComDeviceSet );
	}
}

/// <summary>lua/entities/comstones_tablet.lua, the <c>if CLIENT then</c> block.</summary>
public class ComstonesTabletCl : Entity
{
	public string PrintName = "Stone Tablet";
	public string Category = "Stargate Carter Addon Pack";
	public int Device_hud;

	public ComstonesTabletCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_main_cat" );
			PrintName = SGLanguage.GetMessage( "entity_stone_tablet" );
		}

		Device_hud = surface.GetTextureID( "VGUI/resources_hud/MCD" );
	}

	public override void Draw()
	{
		DrawModel();
		hook.Remove( "HUDPaint", tostring( this ) + "StonDev" );
		if ( LocalPlayer().GetEyeTrace().Entity == this && EyePos().Distance( GetPos() ) < 1024 )
		{
			hook.Add( "HUDPaint", tostring( this ) + "StonDev", a =>
			{
				surface.SetTexture( Device_hud );
				surface.SetDrawColor( new WireColor( 255, 255, 255, 155 ) );
				surface.DrawTexturedRect( ScrW() / 2 - 3, ScrH() / 2 - 112, 100, 100 );

				var chann = 1;
				if ( IsValid( this ) ) { chann = GetNetworkedInt( "Chann", 1 ); }
				var act = 0;
				if ( IsValid( this ) ) { act = GetNWInt( "Active", 0 ); }

				draw.DrawText( "Com. Device", "header", ScrW() / 2 + 27, ScrH() / 2 - 103, new WireColor( 0, 255, 255, 255 ), 0 );
				draw.DrawText( "Channel: " + chann, "center2", ScrW() / 2 + 10, ScrH() / 2 - 77, new WireColor( 209, 238, 238, 255 ), 0 );
				draw.DrawText( "Active: " + act, "center2", ScrW() / 2 + 10, ScrH() / 2 - 57, new WireColor( 209, 238, 238, 255 ), 0 );
				return null;
			} );
		}
	}

	public override void OnRemove()
	{
		hook.Remove( "HUDPaint", tostring( this ) + "StonDev" );
	}

	// local VGUI = {}
	// function VGUI:Init()
	public static void VGUIInit( Panel self )
	{

		var DermaPanel = vgui.Create( "DFrame" );
		DermaPanel.SetPos( ScrW() / 2 - 115, ScrH() / 2 - 60 );
		DermaPanel.SetSize( 230, 120 );
		DermaPanel.SetTitle( "Communication Device" );
		DermaPanel.SetVisible( true );
		DermaPanel.SetDraggable( false );
		DermaPanel.ShowCloseButton( false );
		DermaPanel.MakePopup();
		DermaPanel.Paint = () =>
		{
			surface.SetDrawColor( 80, 80, 80, 185 );
			surface.DrawRect( 0, 0, DermaPanel.GetWide(), DermaPanel.GetTall() );
		};

		var image = vgui.Create( "TGAImage", DermaPanel );
		image.SetSize( 10, 10 );
		image.SetPos( 10, 10 );
		image.LoadTGAImage( "materials/gui/cap_logo.tga", "MOD" );

		var timlab = vgui.Create( "DLabel" );
		timlab.SetParent( DermaPanel );
		timlab.SetPos( 20, 40 );
		timlab.SetText( "Operating channel:" );
		timlab.SizeToContents();

		var chn = vgui.Create( "DNumberWang" );
		chn.SetParent( DermaPanel );
		chn.SetPos( 145, 38 );
		chn.SetDecimals( 0 );
		chn.SetFloatValue( 0 );
		chn.SetFraction( 0 );
		chn.SetValue( "1" );
		chn.SetMinMax( 1, 10 );

		var cancel = vgui.Create( "DButton" );
		cancel.SetParent( DermaPanel );
		cancel.SetSize( 70, 25 );
		cancel.SetPos( 130, 80 );
		cancel.SetText( "Cancel" );
		cancel.DoClick = _ =>
		{
			DermaPanel.Remove();
		};

		var OK = vgui.Create( "DButton" );
		OK.SetParent( DermaPanel );
		OK.SetSize( 70, 25 );
		OK.SetPos( 30, 80 );
		OK.SetText( "OK" );
		OK.DoClick = _ =>
		{
			LocalPlayer().ConCommand( "Chan" + e!.EntIndex() + " " + chn.GetValue() );
			DermaPanel.Remove();
		};

	}
	// vgui.Register( "ComDeviceSetEntry", VGUI )   -- ComstonesTabletEntity.Register

	/// <summary>The global e of the Lua file (ComDeviceSet assigns it, the OK button reads it).</summary>
	static Entity? e;

	public static void ComDeviceSet( UserMessage um )
	{
		var Window = vgui.Create( "ComDeviceSetEntry" );
		Window.SetMouseInputEnabled( true );
		Window.SetVisible( true );
		e = um.ReadEntity();
		if ( !IsValid( e ) ) return;
	}
	// usermessage.Hook("ComDeviceSet", ComDeviceSet)   -- ComstonesTabletEntity.Register
}

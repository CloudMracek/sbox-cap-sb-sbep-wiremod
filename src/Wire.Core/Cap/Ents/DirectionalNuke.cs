using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/directional_nuke.lua (Madman07, Rafael De Jongh): SERVER block.</summary>
public class DirectionalNukeEntity : Entity
{
	/*
		Shaped Charge
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Shaped Charge";
	public string Author = "Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Shaped Charge";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	public Dictionary<string, string> Sounds = new()
	{
		["Tick"] = "tech/bomb_tick.wav",
		["Explode"] = "weapons/dir_nuke.wav",
	};

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/Madman07/directional_nuke/directional_nuke.mdl" );

		SetName( "Shaped Charge" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		SetNetworkedInt( "Timer", 0 );
		SetNWBool( "ShouldCount", false );
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_dirn_max" ).GetInt();
		if ( ply.GetCount( "CAP_dirn" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_shaped\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "directional_nuke" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos + new Vec3( 0, 0, 20 ) );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		ply.AddCount( "CAP_dirn", ent );
		return ent;
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var PropLimit = GetConVar( "CAP_dirn_max" ).GetInt();
		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "CAP_dirn" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_shaped\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_dirn", this );
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	//-----------------------------------USE----------------------------------

	public override void Use( Entity? ply )
	{
		if ( Owner == ply )
		{
			umsg.Start( "DirectTimer", ply );
			umsg.Entity( this );
			umsg.End();
			if ( timer.Exists( "Count" + EntIndex() ) ) { timer.Destroy( "Count" + EntIndex() ); }
			if ( timer.Exists( "Tick" + EntIndex() ) ) { timer.Destroy( "Tick" + EntIndex() ); }
			SetNWBool( "ShouldCount", false );
		}
	}

	//-----------------------------------OTHER CRAP----------------------------------

	public override bool Think()
	{
		concommand.Add( "DN_Set" + EntIndex(), ( ply, cmd, args ) =>
		{
			SetNWBool( "ShouldCount", false );
			var time = tonumber( args[0] ) ?? 0;
			SetNWInt( "Timer", (int)( time + 1 ) );
			SetNWBool( "ShouldCount", true );
			if ( timer.Exists( "Count" + EntIndex() ) ) { timer.Destroy( "Count" + EntIndex() ); }
			timer.Create( "Count" + EntIndex(), time, 1, () =>
			{
				SetNWBool( "ShouldCount", false );
				if ( IsValid( this ) ) { DoExplosion(); }
			} );
			if ( timer.Exists( "Tick" + EntIndex() ) ) { timer.Destroy( "Tick" + EntIndex() ); }
			if ( time > 1 )
			{
				timer.Create( "Tick" + EntIndex(), 1, time - 1, () =>
				{
					EmitSound( Sounds["Tick"], 100, 100 );
				} );
			}
			EmitSound( Sounds["Tick"], 100, 100 );
		} );
		return false;
	}

	public void DoExplosion()
	{
		var a = StarGate.FindGate( this, 600 );
		if ( IsValid( a ) ) { ( (StargateBase)a! ).WormHoleJump(); } // a:WormHoleJump(true) (the function takes no argument)

		EmitSound( Sounds["Explode"], 100, 100 );

		var b = GetAttachment( LookupAttachment( "Front" ) );
		if ( b == null ) return;
		var ( attacker, owner ) = StarGate.GetAttackerAndOwner( this );
		util.ScreenShake( b.Pos, 2, 2.5, 1, 700 );
		util.BlastDamage( owner, attacker, b.Pos, 250, 250 );

		var effectdata = new EffectData();
		effectdata.SetStart( b.Pos ); // not sure if we need a start and origin (endpoint) for this effect, but whatever
		effectdata.SetOrigin( b.Pos );
		effectdata.SetScale( 1 );
		util.Effect( "HelicopterMegaBomb", effectdata );
		Remove();
	}

	public override void OnRemove()
	{
		if ( timer.Exists( "Count" + EntIndex() ) ) { timer.Destroy( "Count" + EntIndex() ); }
		if ( timer.Exists( "Tick" + EntIndex() ) ) { timer.Destroy( "Tick" + EntIndex() ); }
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "directional_nuke", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end   (SERVER)

	/// <summary>The file body at load: scripted_ents.Register of "directional_nuke" and its client half, the vgui panel and the usermessage hook.</summary>
	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_dirn_max", "1" ); // convars.lua {"Shaped Charge", "dirn", 1}
		w.Register( "directional_nuke", () => new DirectionalNukeEntity(), DirectionalNukeEntity.SpawnFunction );
		w.Register( "directional_nuke#cl", () => new DirectionalNukeCl() );
		vgui.Register( "DirectTimerEntry", DirectionalNukeCl.VGUIInit );
		usermessage.Hook( "DirectTimer", DirectionalNukeCl.DirectTimer );
	}
}

/// <summary>lua/entities/directional_nuke.lua, the <c>if CLIENT then</c> block.</summary>
public class DirectionalNukeCl : Entity
{
	public string PrintName = "Shaped Charge";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public bool Started;
	public double TargetTime;

	static DirectionalNukeCl()
	{
		var font = new Dictionary<string, object?>
		{
			["font"] = "quiver",
			["size"] = ScreenScale( 20 ),
			["weight"] = 400.0,
			["antialias"] = true,
			["additive"] = false,
		};
		surface.CreateFont( "Digital2", font );
	}

	public DirectionalNukeCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_weapon_cat" );
			PrintName = SGLanguage.GetMessage( "entity_directional_nuke" );
		}
	}

	public override void Initialize()
	{
		Started = false;
	}

	public override void Draw()
	{
		DrawModel();

		var shouldcount = GetNetworkedBool( "ShouldCount", false );
		if ( shouldcount && !Started )
		{
			Started = true;
			TargetTime = CurTime() + GetNWInt( "Timer", 0 );
		}
		if ( !shouldcount )
		{
			Started = false;
		}

		var data = GetAttachment( LookupAttachment( "Screen" ) );
		if ( data == null ) return;
		var ang = data.Ang;
		ang = ang.RotateAroundAxis( GetForward(), -90 );

		double time = 0;
		if ( shouldcount )
		{
			time = TargetTime - CurTime();
			if ( time < 0 ) { time = 0; }
		}

		var str = FormattedTime( time, "%02i:%02i" );

		cam.Start3D2D( data.Pos, ang, 0.08 );
		surface.SetDrawColor( 255, 0, 0, 255 );
		var col = new WireColor( 255, 0, 0, 255 );
		draw.SimpleText( str, "Digital2", 0, 0, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
		cam.End3D2D();
	}

	// local VGUI = {}
	// function VGUI:Init()
	public static void VGUIInit( Panel self )
	{

		var DermaPanel = vgui.Create( "DFrame" );
		DermaPanel.SetPos( ScrW() / 2 - 115, ScrH() / 2 - 60 );
		DermaPanel.SetSize( 230, 120 );
		DermaPanel.SetTitle( SGLanguage.GetMessage( "directional_nuke_menu_t" ) );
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
		timlab.SetText( SGLanguage.GetMessage( "directional_nuke_menu_d" ) );
		timlab.SizeToContents();

		var timr = vgui.Create( "DNumberWang" );
		timr.SetParent( DermaPanel );
		timr.SetPos( 145, 38 );
		timr.SetDecimals( 0 );
		timr.SetFloatValue( 0 );
		timr.SetFraction( 0 );
		timr.SetValue( "1" );
		timr.SetMinMax( 1, 120 );

		var cancel = vgui.Create( "DButton" );
		cancel.SetParent( DermaPanel );
		cancel.SetSize( 70, 25 );
		cancel.SetPos( 130, 80 );
		cancel.SetText( SGLanguage.GetMessage( "directional_nuke_menu_c" ) );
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
			LocalPlayer().ConCommand( "DN_Set" + e!.EntIndex() + " " + timr.GetValue() );
			DermaPanel.Remove();
		};

	}
	// vgui.Register( "DirectTimerEntry", VGUI )   -- DirectionalNukeEntity.Register

	/// <summary>The global e of the Lua file (DirectTimer assigns it, the OK button reads it).</summary>
	static Entity? e;

	public static void DirectTimer( UserMessage um )
	{
		var Window = vgui.Create( "DirectTimerEntry" );
		Window.SetMouseInputEnabled( true );
		Window.SetVisible( true );
		e = um.ReadEntity();
		if ( !IsValid( e ) ) return;
	}
	// usermessage.Hook("DirectTimer", DirectTimer)   -- DirectionalNukeEntity.Register
}

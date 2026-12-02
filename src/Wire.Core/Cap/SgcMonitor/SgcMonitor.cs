using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>lua/entities/sgc_monitor/init.lua (Copyright (C) 2016 by glebqip): the SERVER half of the SGC computer monitor. The shared part is <see cref="SgcMonitorBase"/>.</summary>
public class SgcMonitor : SgcMonitorBase
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see SgcMonitorClasses.Register)
	// AddCSLuaFile("cl_init.lua") ...
	public int ClientVer = 1;

	// include("shared.lua")

	public bool On;
	public int? TmpScreen;
	public int MenuChoosed, MenuScroll;
	/// <summary>self.Keys: the key the monitor was given by the remapped key.</summary>
	public Dictionary<int, int> Keys = new();
	public double DeltaTime, OldTime;
	public bool DisableUse;
	public Entity? SpawnedPly;
	public bool KeyboardSpawned;

	public override void Initialize()
	{
		//self:SetModel(self.Model or "models/props_lab/monitor01a.mdl")
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( 1 );

		On = true;

		Key = Key != 0 ? Key : 83;
		KeyD = KeyD != 0 ? KeyD : 92;
		Screen = Screen != 0 ? Screen : 0;
		LoadScreens();
		// if WireLib then
		CreateWireInputs( "Toggle", "Disable Use" );
		CreateWireOutputs( "On", "Program", "Program Name [STRING]" );
		// end
		Keys = new();

		MenuChoosed = 0;
		MenuScroll = 0;

		Keyboard = null; // NULL
		Server = null; // NULL

		UpdateProgram();
		DeltaTime = 0;
		OldTime = CurTime();
	}

	public static SgcMonitor? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ang = Entity.Angle( ply.GetAimVector() ); ang = ang with { P = 0, R = 0, Y = ( ang.Y + 180 ) % 360 };

		var ent = (SgcMonitor)ents.Create( "sgc_monitor" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos + new Vec3( 0, 0, 20 ) );
		ent.Spawn();
		ent.Activate();
		ent.SpawnedPly = ply;

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );
		return ent;
	}
	static bool IsValid( PhysObj? p ) => p != null && p.IsValid();

	public override bool Think()
	{
		if ( RequestScreenReload )
		{
			RequestScreenReload = false;
			LoadScreens();
			RequestScreenReload = false;
		}
		var srv = Server;
		SetNW2Bool( "ServerConnected", IsValid( srv ) );
		SetNW2Bool( "On", On );
		if ( !IsValid( srv ) )
		{
			NextThink( CurTime() + 0.05 );
			return true;
		}

		if ( !SgcServerLink.Bool( Server!, "On" ) && Screen != 0 )
		{
			TmpScreen = Screen;
			Screen = 0;
			UpdateProgram();
		}

		if ( SgcServerLink.Num( Server!, "State" ) == -1 && Screen == 0 && SgcServerLink.Bool( Server!, "On" ) )
		{
			Screen = TmpScreen ?? 1;
			TmpScreen = null;
			UpdateProgram();
		}
		else if ( ( SgcServerLink.Num( Server!, "State" ) != -1 || !SgcServerLink.Bool( Server!, "On" ) ) && Screen != 0 )
		{
			TmpScreen = Screen;
			Screen = 0;
			MenuChoosed = 0;
			UpdateProgram();
		}
		SetNW2Entity( "Server", srv );
		SetNW2Int( "CurrScreen", Screen );
		SetNW2Int( "MenuChoosed", MenuChoosed );
		SetNW2Int( "MenuScroll", MenuScroll );
		//if self.Inputs.Keyboard.Path then
		if ( IsValid( Keyboard ) )
		{
			var keyb = Keyboard!; //self.Inputs.Keyboard.Path[1].Entity
			var active = SgcServerLink.ActiveKeys( keyb );
			foreach ( var (k, v) in Keys.ToList() )
			{
				if ( !active.Contains( v ) )
				{
					Trigger( k, false );
					Keys.Remove( k );
				}
			}
			foreach ( var k in active.ToList() )
			{
				var key = SgcServerLink.GetRemappedKey( keyb, k );
				if ( !Keys.ContainsKey( key ) )
				{
					Trigger( key, true );
					Keys[key] = k;
				}
			}
		}
		foreach ( var (k, v) in Screens.OrderBy( s => s.Key ).ToList() )
		{
			v.Think( Screen == k, DeltaTime );
		}
		DeltaTime = CurTime() - OldTime;
		OldTime = CurTime();
		NextThink( CurTime() + 0.05 );
		return true;
	}

	public void UpdateProgram()
	{
		SetWire( "Program", Screen );
		if ( Screens.TryGetValue( Screen, out var scr ) )
		{
			SetWire( "Program Name", scr.Name );
		}
		else
		{
			SetWire( "Program Name", "" );
		}
	}

	public void Trigger( int key, bool value )
	{
		if ( key == StarGate.KeysConst[KEY_ENTER] && value && MenuChoosed > 0 && Screens.ContainsKey( MenuChoosed ) )
		{
			Screen = MenuChoosed;
			MenuChoosed = 0;
			UpdateProgram();
			return;
		}
		if ( IsValid( Keyboard ) && key == SgcServerLink.GetRemappedKey( Keyboard!, Key ) && value )
		{
			if ( MenuChoosed > 0 )
			{
				MenuChoosed = 0;
			}
			else
			{
				MenuChoosed = Screen;
				MenuScroll = 0;
			}
		}
		if ( MenuChoosed > 0 && key == 18 && value )
		{
			MenuChoosed = Math.Min( Screens.Count, MenuChoosed + 1 );
		}
		if ( MenuChoosed > 0 && key == 17 && value )
		{
			MenuChoosed = Math.Max( 1, MenuChoosed - 1 );

		}
		if ( MenuScroll < MenuChoosed - 8 )
		{
			MenuScroll = MenuChoosed - 8;
		}
		if ( MenuScroll > MenuChoosed - 1 )
		{
			MenuScroll = MenuChoosed - 1;
		}
		if ( MenuChoosed != 0 ) return;
		foreach ( var (k, v) in Screens.OrderBy( s => s.Key ).ToList() )
		{
			if ( v.Trigger( Screen == k, key, value ) ) return;
		}
	}

	public override void TriggerInput( string key, object? value )
	{
		var n = value is IConvertible c && value is not string ? c.ToDouble( System.Globalization.CultureInfo.InvariantCulture ) : 0;
		if ( key == "Toggle" && n > 0 )
		{
			On = !On;
			SetWire( "On", On );
		}
		else if ( key == "Disable Use" )
		{
			DisableUse = util.tobool( value );
		}
	}

	public override void Use( Entity? ply )
	{
		// function ENT:Use(_,_,val): val is the use value, 1 for a player use
		var val = 1;
		if ( val > 0 && !DisableUse )
		{
			On = !On;
			SetWire( "On", On );
		}
	}

	public bool IsHoldDKey()
	{
		if ( IsValid( Keyboard ) && Keys.ContainsKey( SgcServerLink.GetRemappedKey( Keyboard!, KeyD ) ) )
		{
			return true;
		}
		return false;
	}

	public override void Touch( Entity ent )
	{
		if ( !IsValid( Server ) && SgcServerLink.Num( ent, "ServerVer" ) == ClientVer )
		{
			Server = ent;
			var ed = new EffectData();
			ed.SetEntity( this );
			util.Effect( "propspawn", ed, true, true );
		}
		else if ( !IsValid( Keyboard ) && SgcServerLink.Get( ent, "ActiveKeys" ) != null && !IsValid( SgcServerLink.Ent( ent, "SGCScreen" ) ) )
		{
			Keyboard = ent;
			ent["SGCScreen"] = this;
			var ed = new EffectData();
			ed.SetEntity( this );
			util.Effect( "propspawn", ed, true, true );
		}
	}

	public override void OnRemove()
	{
		if ( IsValid( Keyboard ) )
		{
			Keyboard!["SGCScreen"] = null;
			if ( KeyboardSpawned )
			{
				Keyboard.Remove();
			}
		}
	}

	public Entity? FindNearestClass( string @class, Vec3 pos, double? dist = null )
	{
		var d = dist ?? 2000;
		var ents_ = ents.FindByClass( @class );
		Entity? fent = null;
		var ldist = d;
		foreach ( var v in ents_ )
		{
			var e_pos = v.GetPos();
			if ( ( e_pos - pos ).Length <= d )
			{
				var dist2 = ( e_pos - pos ).Length;
				if ( dist2 < ldist )
				{
					fent = v;
					ldist = dist2;
				}
			}
		}
		return fent;
	}

	public sealed class DupeInfo
	{
		public int? Screen;
		public bool? On;
		public int? Keyboard, Server;
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new DupeInfo();

		dupeInfo.Screen = TmpScreen ?? Screen;
		dupeInfo.On = On;

		dupeInfo.Keyboard = Keyboard?.EntIndex() ?? 0; // NULL:EntIndex() is 0
		dupeInfo.Server = Server?.EntIndex() ?? 0;

		duplicator.StoreEntityModifier( this, "StarGateSGCMonitorInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( "sgc_screen", ply, "tool" ) ) { Ent.Remove(); return; }

		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "CAP_sgc_screens" ) >= GetConVar( "sbox_maxsgc_monitor" ).GetInt() )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_sgcscreen_limit\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Ent.Remove();
				return;
			}
			ply.AddCount( "CAP_sgc_screens", Ent );
		}

		var dupeInfo = (DupeInfo)Ent.EntityMods["StarGateSGCMonitorInfo"]!;
		var created = (Dictionary<int, Entity>)CreatedEntities!;

		if ( dupeInfo.Screen != null )
		{
			TmpScreen = dupeInfo.Screen;
		}

		if ( dupeInfo.On != null )
		{
			On = dupeInfo.On.Value;
			SetWire( "On", On );
		}

		if ( dupeInfo.Keyboard != null && created.ContainsKey( dupeInfo.Keyboard.Value ) )
		{
			Keyboard = created[dupeInfo.Keyboard.Value];
			created[dupeInfo.Keyboard.Value]["SGCScreen"] = Ent;
		}
		if ( dupeInfo.Server != null && created.ContainsKey( dupeInfo.Server.Value ) )
		{
			Server = created[dupeInfo.Server.Value];
		}

		if ( IsValid( ply ) )
		{
			Owner = ply;
			SetNWEntity( "Owner", ply );
		}

		StarGate.WireRDPostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then
	// duplicator.RegisterEntityClass( "sgc_server", StarGate.CAP_GmodDuplicator, "Data" )   -- GAP: the Gmod duplicator class registration is the engine layer's
	// end

	// BindNW2Hook of the base class is the client's; the server never binds
	public override void BindNW2Hook( string hookname, string name, Action<Entity, string, object?, object?> func ) { }
}

using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/call_forwarding_device.lua (Llapp): the call forwarding device, SERVER and CLIENT blocks.</summary>
public class CallForwardingDeviceEntity : Entity
{
	/*
		Modul for GarrysMod10
		Copyright (C) 2011  Llapp
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end   (the shim Entity carries it)
	// ENT.Type = "anim"; ENT.Base = "base_gmodentity" --gmodentity
	public string PrintName = "CFD";
	public string Author = "Llapp";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Call Forwarding Device";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// ENT.Category = SGLanguage.GetMessage("entity_main_cat");
	// ENT.PrintName = SGLanguage.GetMessage("entity_cfd");
	// language.Add("call_forwarding_device",SGLanguage.GetMessage("entity_cfd_full"));
	// end
	// end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see GateExtrasClasses.Register)

	// AddCSLuaFile();

	public bool Activated;
	public string? Unlock;

	public override void Initialize()
	{
		SetModel( "models/Assassin21/dial_device/dial_device.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Activated = false;
		Unlock = null;
		CreateWireInputs( "Activate", "Unlock Code [STRING]" );
		CreateWireOutputs( "Active" );
		var phys = GetPhysicsObject();
		if ( phys!.IsValid() )
		{
			phys.EnableMotion( false );
			phys.SetMass( 50 );
		}
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( Lua.Mod( 90, 360 ), Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = (90) % 360; ang.r = 0; ang.y = (ang.y+180) % 360;
		var pos = t.HitPos + new Vec3( 0, 0, 1 );
		var e = ents.Create( "call_forwarding_device" );
		e.SetPos( pos );
		e.SetAngles( ang );
		e.DrawShadow( true );
		e.SetVar( "Owner", p );
		e.SetUseType( SIMPLE_USE );
		e.Spawn();
		e.Activate();
		return e;
	}

	public override void Use( Entity? ply )
	{
		if ( !Activated )
		{
			Activated = true;
		}
		else if ( Activated )
		{
			Activated = false;
		}
	}

	public void Window( bool v, string unlockcode, bool force = false )
	{
		var add = "(Offline)";
		var c = "can";
		if ( v )
		{
			add = "(Online)";
			c = "can't";
		}
		SetOverlayText( "Module " + add + "\nHumans " + c + " go through the Gate!\nUnlock Code (" + unlockcode + ")" );
	}

	public override bool Think()
	{
		var letters = new[] { "A", "B", "C", "D", "E", "F" };
		var c = new object?[9];
		for ( var i = 1; i <= 8; i++ )
		{
			c[i] = math.random( 0, 15 );
			if ( (int)c[i]! > 9 ) c[i] = letters[(int)c[i]! - 9 - 1];
		}
		var unlockcode = tostring( c[1] ) + "" + tostring( c[2] ) + "" + tostring( c[3] ) + "" + tostring( c[4] ) + "" + tostring( c[5] ) + "" + tostring( c[6] ) + "" + tostring( c[7] ) + "" + tostring( c[8] );
		if ( Unlock == unlockcode )
		{
			Activated = false;
		}
		Window( Activated, unlockcode );
		SetWire( "Active", Activated );
		NextThink( CurTime() + 0.5 );
		return true;
	}

	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Activate" )
		{
			if ( Convert.ToDouble( v ) > 0 )
			{
				Activated = true;
			}
			else
			{
				Activated = false;
			}
		}
		if ( k == "Unlock Code" )
		{
			if ( (string?)v != "" )
			{
				Unlock = (string?)v;
			}
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		StarGate.WireRDPostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "call_forwarding_device", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w ) => w.Register( "call_forwarding_device", () => new CallForwardingDeviceEntity(), CallForwardingDeviceEntity.SpawnFunction );
}

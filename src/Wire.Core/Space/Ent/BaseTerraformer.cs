using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/base_terraformer/shared.lua and init.lua: the Planet Terraformer. cl_init.lua is the client side (the TF_Open_Menu usermessage
/// opens the DFrame; not translated here).
/// </summary>
public partial class BaseTerraformer : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"

	// ENT.PrintName = "Planet Terraformer"
	// ENT.Author = "PortalCake"
	// ENT.Purpose = "Terraformes Planets"
	// ENT.Instructions = ""
	static BaseTerraformer()
	{
		list.Set( "LSEntOverlayText", "base_terraformer", new Dictionary<string, object?> { ["HasOOO"] = true, ["resnames"] = new List<object?> { "energy", "oxygen", "carbon dioxide", "hydrogen", "nitrogen", "water" } } );
		util.PrecacheSound( "Airboat_engine_idle" );
		util.PrecacheSound( "Airboat_engine_stop" );
		util.PrecacheSound( "apc_engine_start" );
	}
	public BaseTerraformer() { PrintName = "Planet Terraformer"; Author = "PortalCake"; Purpose = "Terraformes Planets"; Instructions = ""; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')

	public int overdrive, damaged, Mute;
	public double lastused, Multiplier;
	public string? WireDebugName;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		overdrive = 0;
		damaged = 0;
		lastused = 0;
		Mute = 0;
		Multiplier = 1;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "On", "Overdrive", "Mute", "Multiplier" } );
			Outputs = Wire_CreateOutputs( this, new[] { "On", "Overdrive", "EnergyUsage", "GasProduction" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "On" }, new Dictionary<string, object?> { ["Name"] = "Overdrive" } };
		}

		this["IsTF"] = true;
	}

	/// <summary>The file level of init.lua (it runs once when the entity is loaded): the two console commands the client menu uses.</summary>
	public static void Load()
	{
		concommand.Add( "TFTurnOn", TurnOnPump );
		concommand.Add( "TFTurnOff", TurnOffPump );
	}

	static void TurnOnPump( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null ) return;
		var ent = ents.GetByIndex( (int)(Lua.ToNumber( id ) ?? throw new InvalidOperationException( "bad argument #1 to 'GetByIndex' (number expected, got string)" )) );
		if ( ent == null ) return;
		if ( T( ent["IsTF"] ) && ent.HasMethod( "TurnOn" ) )
		{
			ent.Call( "TurnOn" );
		}
	}

	static void TurnOffPump( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null ) return;
		var ent = ents.GetByIndex( (int)(Lua.ToNumber( id ) ?? throw new InvalidOperationException( "bad argument #1 to 'GetByIndex' (number expected, got string)" )) );
		if ( ent == null ) return;
		if ( T( ent["IsTF"] ) && ent.HasMethod( "TurnOff" ) )
		{
			ent.Call( "TurnOff" );
		}
	}

	public override void TurnOn( Entity? caller = null )
	{
		if ( (Active == 0) )
		{
			if ( (Mute == 0) )
			{
				EmitSound( "Airboat_engine_idle" );
			}
			Active = 1;
			if ( WireAddon ) Wire_TriggerOutput( this, "On", Active );
			SetOOO( 1 );
		}
		else if ( (overdrive == 0) )
		{
			TurnOnOverdrive();
		}
	}

	public override void TurnOff( Entity? caller = null )
	{
		if ( (Active == 1) )
		{
			if ( (Mute == 0) )
			{
				StopSound( "Airboat_engine_idle" );
				EmitSound( "Airboat_engine_stop" );
				StopSound( "apc_engine_start" );
			}
			Active = 0;
			overdrive = 0;
			if ( WireAddon ) Wire_TriggerOutput( this, "On", Active );
			SetOOO( 0 );
		}
	}

	public virtual void TurnOnOverdrive()
	{
		if ( (Active == 1) )
		{
			if ( (Mute == 0) )
			{
				StopSound( "Airboat_engine_idle" );
				EmitSound( "Airboat_engine_idle" );
				EmitSound( "apc_engine_start" );
			}
			SetOOO( 2 );
			overdrive = 1;
			if ( WireAddon ) Wire_TriggerOutput( this, "Overdrive", overdrive );
		}
	}

	public virtual void TurnOffOverdrive()
	{
		if ( (Active == 1 && overdrive == 1) )
		{
			if ( (Mute == 0) )
			{
				StopSound( "Airboat_engine_idle" );
				EmitSound( "Airboat_engine_idle" );
				StopSound( "apc_engine_start" );
			}
			SetOOO( 1 );
			overdrive = 0;
			if ( WireAddon ) Wire_TriggerOutput( this, "Overdrive", overdrive );
		}
	}

	public override void SetActive( double? value, Entity? caller = null )
	{
		umsg.Start( "TF_Open_Menu", caller );
		umsg.Entity( this );
		umsg.End();
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "On") )
		{
			SetActive( value is double d ? d : value is int i ? i : null );
		}
		else if ( (iname == "Overdrive") )
		{
			if ( (N( value ) > 0) )
			{
				TurnOnOverdrive();
			}
			else
			{
				TurnOffOverdrive();
			}
		}
		if ( (iname == "Mute") )
		{
			if ( (N( value ) > 0) )
			{
				Mute = 1;
			}
			else
			{
				Mute = 0;
			}
		}
		if ( (iname == "Multiplier") )
		{
			if ( (N( value ) > 0) )
			{
				Multiplier = N( value );
			}
			else
			{
				Multiplier = 1;
			}
		}
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) ) damaged = 1;
		if ( ((Active == 1) && (math.random( 1, 10 ) <= 4)) )
		{
			TurnOff();
		}
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		damaged = 0;
	}

	public virtual void Destruct()
	{
		if ( LSAddon != null )
		{
			LSAddon.Destruct( this, true );
		}
	}

	public override void OnRemove()
	{
		base.OnRemove(); // self.BaseClass.OnRemove(self)
		StopSound( "Airboat_engine_idle" );
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		if ( (Active == 1) )
		{
			// CODE TO IMPROVE A PLANET HERE!!
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "TurnOnOverdrive" or "TurnOffOverdrive" or "Damage" or "Destruct" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "TurnOnOverdrive": TurnOnOverdrive(); return null;
			case "TurnOffOverdrive": TurnOffOverdrive(); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
		}
		return base.Call( name, args );
	}
}

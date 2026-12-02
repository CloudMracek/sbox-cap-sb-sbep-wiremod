using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/generator_energy_steam_turbine/shared.lua and init.lua: the Steam Turbine. cl_init.lua includes shared.lua and adds the language
/// entry ("Steam Turbine").
/// </summary>
public class GeneratorEnergySteamTurbine : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Steam Turbine"
	static GeneratorEnergySteamTurbine()
	{
		list.Set( "LSEntOverlayText", "generator_energy_steam_turbine", new Dictionary<string, object?> { ["HasOOO"] = true, ["resnames"] = new List<object?> { "steam" }, ["genresnames"] = new List<object?> { "energy", "water" } } );
		util.PrecacheSound( "Airboat_engine_idle" );
		util.PrecacheSound( "Airboat_engine_stop" );
		util.PrecacheSound( "apc_engine_start" );
	}
	public GeneratorEnergySteamTurbine() { PrintName = "Steam Turbine"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')

	const double Water_Increment = 10;
	const double Energy_Increment = 90;
	const double Steam_Increment = 10;

	public int overdrive, damaged, Mute;
	public double lastused;
	/// <summary>self.Multiplier (the wire input; GetMultiplier() is the accessor of the LS multiplier)</summary>
	public double Multiplier;
	/// <summary>self.steam</summary>
	public double steam;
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
			Outputs = Wire_CreateOutputs( this, new[] { "On", "Overdrive", "SteamUsage", "EnergyProduction", "WaterProduction" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "On" }, new Dictionary<string, object?> { ["Name"] = "Overdrive" } };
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
		if ( value != null )
		{
			if ( (value != 0 && Active == 0) )
			{
				TurnOn();
			}
			else if ( (value == 0 && Active == 1) )
			{
				TurnOff();
			}
		}
		else
		{
			if ( (Active == 0) )
			{
				lastused = CurTime();
				TurnOn();
			}
			else
			{
				if ( (((CurTime() - lastused) < 2) && (overdrive == 0)) )
				{
					TurnOnOverdrive();
				}
				else
				{
					overdrive = 0;
					TurnOff();
				}
			}
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "On") )
		{
			SetActive( N( value ) );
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

	public virtual void Pump_Air()
	{
		steam = GetResourceAmount( "steam" );
		double mul = 1;
		var sinc = (Steam_Increment + (overdrive * Steam_Increment)) * Multiplier;
		sinc = math.ceil( sinc * GetMultiplier() );

		if ( WireAddon ) Wire_TriggerOutput( this, "SteamUsage", math.Round( sinc ) );

		if ( (steam >= sinc) )
		{
			var einc = (Energy_Increment + (overdrive * Energy_Increment)) * Multiplier;
			einc = math.ceil( einc * GetMultiplier() );
			var winc = (Water_Increment + (overdrive * Water_Increment)) * Multiplier;
			winc = math.ceil( winc * GetMultiplier() );

			ConsumeResource( "steam", sinc );
			if ( WireAddon ) Wire_TriggerOutput( this, "EnergyProduction", math.Round( einc ) );
			if ( WireAddon ) Wire_TriggerOutput( this, "WaterProduction", math.Round( winc ) );
			SupplyResource( "energy", einc );
			SupplyResource( "water", winc );
		}
		else
		{
			TurnOff();
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		if ( (Active == 1) )
		{
			Pump_Air();
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "TurnOnOverdrive" or "TurnOffOverdrive" or "Damage" or "Repair" or "Destruct" or "Pump_Air" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "TurnOnOverdrive": TurnOnOverdrive(); return null;
			case "TurnOffOverdrive": TurnOffOverdrive(); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Pump_Air": Pump_Air(); return null;
		}
		return base.Call( name, args );
	}
}

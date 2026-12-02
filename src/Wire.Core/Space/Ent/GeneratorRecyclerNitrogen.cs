using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/generator_recycler_nitrogen/shared.lua and init.lua: the Nitrogen Recycler. cl_init.lua only includes shared.lua.
/// </summary>
public class GeneratorRecyclerNitrogen : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Nitrogen Recycler"
	// ENT.AutomaticFrameAdvance = true
	static GeneratorRecyclerNitrogen()
	{
		list.Set( "LSEntOverlayText", "generator_recycler_nitrogen", new Dictionary<string, object?> { ["HasOOO"] = true, ["resnames"] = new List<object?> { "energy", "liquid nitrogen" }, ["genresnames"] = new List<object?> { "nitrogen" } } );
		util.PrecacheSound( "apc_engine_start" );
		util.PrecacheSound( "apc_engine_stop" );
	}
	public GeneratorRecyclerNitrogen() { PrintName = "Nitrogen Recycler"; AutomaticFrameAdvance = true; }

	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua")
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads
	// include('shared.lua')
	const double Energy_Increment = 100;
	const double Water_Increment = 80;
	const double Steam_Increment = 35;

	public int overdrive, damaged;
	public double lastused;
	/// <summary>self.Mute: Initialize does not set it (nil until the Mute input is wired)</summary>
	public int? Mute;
	/// <summary>self.Multiplier: nil until the Multiplier input is wired (the Lua errors on the arithmetic before)</summary>
	public double? Multiplier;
	public double time;
	public string? WireDebugName;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		overdrive = 0;
		damaged = 0;
		lastused = 0;
		time = 0;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "On", "Overdrive", "Mute", "Multiplier" } );
			Outputs = Wire_CreateOutputs( this, new[] { "On", "Overdrive", "EnergyUsage", "LiquidNitrogenUsage", "NitrogenProduction", "WaterProduction" } );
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
		if ( (damaged == 0) )
		{
			damaged = 1;
		}
		if ( (Active == 1) && (math.random( 1, 10 ) <= 4) )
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
		StopSound( "apc_engine_start" );
	}

	/// <summary>self.Multiplier as an operand of arithmetic.</summary>
	double Mul => Multiplier ?? throw new InvalidOperationException( "attempt to perform arithmetic on field 'Multiplier' (a nil value)" );

	public virtual void Proc_Water()
	{
		var energy = GetResourceAmount( "energy" );
		var nitrogen = GetResourceAmount( "liquid nitrogen" );
		var einc = Energy_Increment + (overdrive * Energy_Increment);
		einc = (math.ceil( einc * GetMultiplier() )) * Mul;
		if ( WireAddon ) Wire_TriggerOutput( this, "EnergyUsage", math.Round( einc ) );
		var winc = Water_Increment + (overdrive * Water_Increment);
		winc = (math.ceil( winc * GetMultiplier() )) * Mul;
		if ( WireAddon ) Wire_TriggerOutput( this, "LiquidNitrogenUsage", math.Round( winc ) );
		if ( (energy >= einc && nitrogen >= winc) )
		{
			if ( overdrive > 0 )
			{
				if ( LSAddon != null )
				{
					LSAddon.DamageLS( this, math.random( 2, 3 ) );
				}
				else
				{
					SetHealth( Health() - math_Random( 2, 3 ) );
					if ( Health() <= 0 )
					{
						Remove();
					}
				}
			}
			ConsumeResource( "energy", einc );
			ConsumeResource( "liquid nitrogen", winc );
			SupplyResource( "nitrogen", math.ceil( (Steam_Increment + (overdrive * Steam_Increment)) * GetMultiplier() ) * Mul );
			if ( WireAddon ) Wire_TriggerOutput( this, "NitrogenProduction", math.ceil( (Steam_Increment + (overdrive * Steam_Increment)) * GetMultiplier() ) * Mul );
			SupplyResource( "water", math.ceil( (Steam_Increment + (overdrive * Steam_Increment)) * GetMultiplier() ) * Mul );
			if ( WireAddon ) Wire_TriggerOutput( this, "WaterProduction", math.ceil( (Steam_Increment + (overdrive * Steam_Increment)) * GetMultiplier() ) * Mul );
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
			Proc_Water();
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "TurnOnOverdrive" or "TurnOffOverdrive" or "Damage" or "Repair" or "Destruct" or "Proc_Water" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "TurnOnOverdrive": TurnOnOverdrive(); return null;
			case "TurnOffOverdrive": TurnOffOverdrive(); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Proc_Water": Proc_Water(); return null;
		}
		return base.Call( name, args );
	}
}

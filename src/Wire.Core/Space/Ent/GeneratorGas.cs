using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/generator_gas/shared.lua and init.lua: the Gas Compressor. cl_init.lua only includes shared.lua.
/// </summary>
public class GeneratorGas : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Gas Compressor"
	static GeneratorGas()
	{
		list.Set( "LSEntOverlayText", "generator_gas", new Dictionary<string, object?> { ["HasOOO"] = true, ["resnames"] = new List<object?> { "energy" } } );
		util.PrecacheSound( "Airboat_engine_idle" );
		util.PrecacheSound( "Airboat_engine_stop" );
		util.PrecacheSound( "apc_engine_start" );
	}
	public GeneratorGas() { PrintName = "Gas Compressor"; }

	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua")
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads
	// include('shared.lua')
	const double Pressure_Increment = 80;
	const double Energy_Increment = 10;

	public int overdrive, damaged;
	public double lastused;
	public int Mute;
	/// <summary>self.Multiplier (the wire input; GetMultiplier() is the accessor of the LS multiplier)</summary>
	public double Multiplier;
	/// <summary>self.energy</summary>
	public double energy;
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
		custom["resource"] = "oxygen"; // self.caf.custom.resource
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
		StopSound( "Airboat_engine_idle" );
	}

	public virtual void Pump_Air()
	{
		energy = GetResourceAmount( "energy" );
		double mul = 1;
		var SBa = GetAddon( "Spacebuild" ) as SB;
		var environment = this["environment"];
		if ( SBa != null && SBa.GetStatus() && T( environment ) && (T( SB.Call( environment, "IsSpace" ) ) || T( SB.Call( environment, "IsStar" ) )) )
		{
			mul = 0; //Make the device still absorb energy, but not produce any gas anymore
		}
		else if ( SBa != null && SBa.GetStatus() && T( environment ) && T( SB.Call( environment, "IsEnvironment" ) ) && !T( SB.Call( environment, "IsPlanet" ) ) )
		{
			mul = 0.5;
		}
		var einc = (Energy_Increment + (overdrive * Energy_Increment)) * Multiplier;
		einc = math.ceil( einc * GetMultiplier() );
		if ( WireAddon ) Wire_TriggerOutput( this, "EnergyUsage", math.Round( einc ) );
		if ( (energy >= einc) )
		{
			var ainc = math.ceil( (Pressure_Increment + (overdrive * Pressure_Increment)) * mul * GetMultiplier() );
			if ( (overdrive == 1) )
			{
				ainc = ainc * 2;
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
			if ( ainc > 0 )
			{
				ainc = (ainc * GetMultiplier()) * Multiplier;
				if ( WireAddon ) Wire_TriggerOutput( this, "GasProduction", math.Round( ainc ) );
				var sb_resources = new List<object?> { "oxygen", "carbon dioxide", "hydrogen", "nitrogen" };
				var SB2 = GetAddon( "Spacebuild" ) as SB;
				if ( SB2 != null && SB2.GetStatus() && table.HasValue( sb_resources, custom["resource"] ) )
				{
					var usage = (object?)ainc;
					if ( T( environment ) )
					{
						if ( (string?)custom["resource"] == "oxygen" )
						{
							usage = SB.Call( environment, "Convert", 0.0, -1.0, ainc );
						}
						else if ( (string?)custom["resource"] == "carbon dioxide" )
						{
							usage = SB.Call( environment, "Convert", 1.0, -1.0, ainc );
						}
						else if ( (string?)custom["resource"] == "hydrogen" )
						{
							usage = SB.Call( environment, "Convert", 3.0, -1.0, ainc );
						}
						else if ( (string?)custom["resource"] == "nitrogen" )
						{
							usage = SB.Call( environment, "Convert", 2.0, -1.0, ainc );
						}
					}
					var left = SupplyResource( (string?)custom["resource"], N( usage ) );
					if ( T( environment ) )
					{
						if ( (string?)custom["resource"] == "oxygen" )
						{
							SB.Call( environment, "Convert", -1.0, 0.0, left );
						}
						else if ( (string?)custom["resource"] == "carbon dioxide" )
						{
							SB.Call( environment, "Convert", -1.0, 1.0, left );
						}
						else if ( (string?)custom["resource"] == "hydrogen" )
						{
							SB.Call( environment, "Convert", -1.0, 3.0, left );
						}
						else if ( (string?)custom["resource"] == "nitrogen" )
						{
							SB.Call( environment, "Convert", -1.0, 2.0, left );
						}
					}
				}
				else
				{
					SupplyResource( (string?)custom["resource"], ainc );
				}
			}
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
			double waterlevel = 0;
			if ( true ) // if CAF then
			{
				waterlevel = this.WaterLevel2();
			}
			else
			{
				waterlevel = WaterLevel();
			}
			if ( (waterlevel > 1) )
			{
				SetColor( new WireColor( 50, 50, 50, 255 ) );
				TurnOff();
				Destruct();
			}
			else
			{
				Pump_Air();
			}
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

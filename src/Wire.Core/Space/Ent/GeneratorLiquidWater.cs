using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/generator_liquid_water/shared.lua and init.lua: the Water Pump. cl_init.lua only includes shared.lua.
/// </summary>
public class GeneratorLiquidWater : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Water Pump"
	// ENT.AutomaticFrameAdvance = true
	static GeneratorLiquidWater()
	{
		list.Set( "LSEntOverlayText", "generator_liquid_water", new Dictionary<string, object?> { ["HasOOO"] = true, ["resnames"] = new List<object?> { "energy" }, ["genresnames"] = new List<object?> { "water" } } );
		util.PrecacheSound( "Airboat_engine_idle" );
		util.PrecacheSound( "Airboat_engine_stop" );
		util.PrecacheSound( "apc_engine_start" );
	}
	public GeneratorLiquidWater() { PrintName = "Water Pump"; AutomaticFrameAdvance = true; }

	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua")
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads
	// include('shared.lua')
	const double Pressure_Increment = 80;
	const double Energy_Increment = 10;

	public int overdrive, damaged, sequence, thinkcount, Mute;
	public double lastused;
	/// <summary>self.Multiplier (the wire input; GetMultiplier() is the accessor of the LS multiplier)</summary>
	public double Multiplier;
	public string? WireDebugName;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		overdrive = 0;
		damaged = 0;
		lastused = 0;
		sequence = -1;
		thinkcount = 0;
		Mute = 0;
		Multiplier = 1;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "On", "Overdrive", "Mute", "Multiplier" } );
			Outputs = Wire_CreateOutputs( this, new[] { "On", "Overdrive", "EnergyUsage", "WaterProduction" } );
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
			sequence = LookupSequence( "walk" );
			if ( sequence != -1 ) // `if self.sequence and self.sequence ~= -1`: 0 is true in Lua
			{
				SetSequence( sequence );
				ResetSequence( sequence );
				SetPlaybackRate( 1 );
			}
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
			sequence = LookupSequence( "idle" );
			if ( sequence != -1 )
			{
				SetSequence( sequence );
				ResetSequence( sequence );
				SetPlaybackRate( 1 );
			}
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
			if ( (N( value ) != 0) )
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

	public virtual void Pump_Water()
	{
		var energy = GetResourceAmount( "energy" );
		var einc = Energy_Increment + (overdrive * Energy_Increment * 3);
		double waterlevel = 0;
		double islava;
		if ( T( this["environment"] ) )
		{
			islava = N( SB.Call( this["environment"], "GetTemperature", this ) ); //Check to see if it's in lava
		}
		else
		{
			islava = 66; //any number below 308 would do, i picked nonzero to assert evaluation as a number
		}
		if ( true ) // if CAF then
		{
			waterlevel = this.WaterLevel2();
		}
		else
		{
			waterlevel = WaterLevel();
		}
		einc = (math.ceil( einc * GetMultiplier() )) * Multiplier;
		if ( WireAddon ) Wire_TriggerOutput( this, "EnergyUsage", math.Round( einc ) );
		if ( (waterlevel > 0 && energy >= einc && islava < 308) ) //seems to be problem when welding(/freezing when not with CAF)
		{
			var winc = (math.ceil( Pressure_Increment * (waterlevel / 3) )) * Multiplier; //Base water generation on the amount it is in the water

			if ( (overdrive == 1) )
			{
				winc = winc * 3;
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
			winc = math.ceil( winc * GetMultiplier() );
			ConsumeResource( "energy", einc );
			SupplyResource( "water", winc );
			if ( WireAddon ) Wire_TriggerOutput( this, "WaterProduction", math.Round( winc ) );
		}
		else
		{
			TurnOff();
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		if ( sequence != -1 )
		{
			ResetSequence( sequence );
			//self:SetSequence(self.sequence)
			//self:SetPlaybackRate( 10 )
			//self:ResetSequenceInfo( )
			SetPlaybackRate( 1 );
		}
		thinkcount = thinkcount + 1;
		if ( thinkcount == 10 )
		{
			if ( (Active == 1) ) Pump_Water();
			thinkcount = 0;
		}
		NextThink( CurTime() + 0.1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "TurnOnOverdrive" or "TurnOffOverdrive" or "Damage" or "Repair" or "Destruct" or "Pump_Water" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "TurnOnOverdrive": TurnOnOverdrive(); return null;
			case "TurnOffOverdrive": TurnOffOverdrive(); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Pump_Water": Pump_Water(); return null;
		}
		return base.Call( name, args );
	}
}

using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/generator_energy_hydro/shared.lua and init.lua: the Hydro Generator. cl_init.lua includes shared.lua and adds the language entry
/// ("Hydro Energy Generator").
/// </summary>
public class GeneratorEnergyHydro : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Hydro Generator"
	static GeneratorEnergyHydro()
	{
		list.Set( "LSEntOverlayText", "generator_energy_hydro", new Dictionary<string, object?> { ["HasOOO"] = true, ["genresnames"] = new List<object?> { "energy" } } );
		util.PrecacheSound( "Airboat_engine_idle" );
		util.PrecacheSound( "Airboat_engine_stop" );
	}
	public GeneratorEnergyHydro() { PrintName = "Hydro Generator"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')

	const double Energy_Increment = 100; //60

	public int damaged, thinkcount;
	/// <summary>self.sequence (nil until the first GenEnergy)</summary>
	public int? sequence;
	public string? WireDebugName;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		damaged = 0;
		thinkcount = 0;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Outputs = Wire_CreateOutputs( this, new[] { "Out" } );
		}
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) ) damaged = 1;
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

	public virtual void Extract_Energy()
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
		if ( (waterlevel > 0) )
		{
			waterlevel = waterlevel / 3;
		}
		else
		{
			waterlevel = 1.0 / 3;
		}
		var energy = math.Round( Energy_Increment * GetMultiplier() * waterlevel );
		SupplyResource( "energy", energy );
		if ( WireAddon ) Wire_TriggerOutput( this, "Out", energy );
	}

	public virtual void GenEnergy()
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
		if ( (waterlevel > 0) )
		{
			if ( (Active == 0) )
			{
				Active = 1;
				SetOOO( 1 );
				sequence = LookupSequence( "HydroFans" );
				if ( sequence != null && sequence != -1 )
				{
					SetSequence( sequence.Value );
					ResetSequence( sequence.Value );
					SetPlaybackRate( 1 );
				}
			}
			if ( (damaged == 1) )
			{
				if ( (math.random( 1, 10 ) < 6) ) Extract_Energy();
			}
			else
			{
				Extract_Energy();
			}
		}
		else
		{
			if ( (Active == 1) )
			{
				Active = 0;
				SetOOO( 0 );
				sequence = LookupSequence( "idle" );
				if ( sequence != null && sequence != -1 )
				{
					SetSequence( sequence.Value );
					ResetSequence( sequence.Value );
					SetPlaybackRate( 1 );
				}
				if ( WireAddon ) Wire_TriggerOutput( this, "Out", 0 );
			}
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		if ( sequence != null && sequence != -1 )
		{
			ResetSequence( sequence.Value );
			SetPlaybackRate( 1 );
		}
		thinkcount = thinkcount + 1;
		if ( thinkcount == 10 )
		{
			GenEnergy();
			thinkcount = 0;
		}
		NextThink( CurTime() + 0.1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Repair" or "Destruct" or "Extract_Energy" or "GenEnergy" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Extract_Energy": Extract_Energy(); return null;
			case "GenEnergy": GenEnergy(); return null;
		}
		return base.Call( name, args );
	}
}

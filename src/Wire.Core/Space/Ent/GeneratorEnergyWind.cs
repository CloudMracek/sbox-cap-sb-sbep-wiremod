using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/generator_energy_wind/shared.lua and init.lua: the Wind Generator. cl_init.lua includes shared.lua and adds the language entry
/// ("Wind Energy Generator").
/// </summary>
public class GeneratorEnergyWind : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Wind Generator"
	// ENT.AutomaticFrameAdvance = true
	static GeneratorEnergyWind()
	{
		list.Set( "LSEntOverlayText", "generator_energy_wind", new Dictionary<string, object?> { ["HasOOO"] = true, ["genresnames"] = new List<object?> { "energy" } } );
	}
	public GeneratorEnergyWind() { PrintName = "Wind Generator"; AutomaticFrameAdvance = true; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// include('shared.lua')

	const double Energy_Increment = 100; //40 before  --randomize for weather

	public int damaged, thinkcount, sequence;
	public string? WireDebugName;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		damaged = 0;
		sequence = -1;
		thinkcount = 0;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Outputs = Wire_CreateOutputs( this, new[] { "Out" } );
		}
	}

	public override void TurnOn( Entity? caller = null )
	{
		if ( (Active == 0) )
		{
			Active = 1;
			SetOOO( 1 );
			sequence = LookupSequence( "rotate" );
			if ( sequence != -1 ) // `if self.sequence and self.sequence ~= -1`: 0 is true in Lua
			{
				SetSequence( sequence );
				ResetSequence( sequence );
				SetPlaybackRate( 1 );
			}
		}
	}

	public override void TurnOff( Entity? caller = null )
	{
		if ( (Active == 1) )
		{
			Active = 0;
			SetOOO( 0 );
			sequence = LookupSequence( "idle" );
			if ( sequence != -1 )
			{
				SetSequence( sequence );
				ResetSequence( sequence );
				SetPlaybackRate( 1 );
			}
			if ( WireAddon ) Wire_TriggerOutput( this, "Out", 0 );
		}
	}

	public override void SetActive( double? value, Entity? caller = null ) //disable use, lol
	{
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
		double inc = 0;
		if ( (damaged == 0) ) //or (math.random(1, 10) < 6)
		{
			if ( T( this["environment"] ) )
			{
				var planet = SB.Call( this["environment"], "IsOnPlanet" );
				if ( T( planet ) && N( SB.Call( planet, "GetAtmosphere" ) ) > 0.2 )
				{
					inc = math.random( 1, (Energy_Increment * N( SB.Call( planet, "GetAtmosphere" ) )) );
				}
			}
			else
			{
				inc = 1;
			}
			if ( (inc > 0) )
			{
				var einc = math.floor( inc * Energy_Increment );
				//if (inc > Energy_Increment) then inc = Energy_Increment end
				einc = math.ceil( einc * GetMultiplier() );
				SupplyResource( "energy", einc );
				if ( WireAddon ) Wire_TriggerOutput( this, "Out", einc );
			}
			else
			{
				if ( WireAddon ) Wire_TriggerOutput( this, "Out", 0 );
			}
		}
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
		if ( (waterlevel > 1) )
		{
			TurnOff();
			Destruct();
		}
		else
		{
			Extract_Energy();
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		if ( sequence != -1 )
		{
			ResetSequence( sequence );
			SetPlaybackRate( 1 );
		}
		thinkcount = thinkcount + 1;
		if ( thinkcount == 10 )
		{
			var SBa = GetAddon( "Spacebuild" ) as SB;
			if ( SBa != null && SBa.GetStatus() )
			{
				if ( T( this["environment"] ) )
				{
					var planet = SB.Call( this["environment"], "IsOnPlanet" );
					if ( (T( planet ) && N( SB.Call( planet, "GetAtmosphere" ) ) > 0) )
					{
						SetPlaybackRate( N( SB.Call( planet, "GetAtmosphere" ) ) );
						TurnOn();
					}
					else
					{
						TurnOff();
					}
				}
			}
			else
			{
				SetPlaybackRate( 1 );
				TurnOn();
			}
			if ( (Active == 1) )
			{
				GenEnergy();
			}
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
